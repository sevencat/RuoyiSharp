using System.Collections.Concurrent;
using System.Text.Json;
using SharpBoot.Attributes;
using Microsoft.AspNetCore.Http;
using sevencat.common;

namespace ruoc.sys.service;

[Component]
public class SseManager
{
	private static readonly JsonSerializerOptions jsonOptions = JsonSerializerOptions.Web;

	/// <summary>
	/// SSE 心跳间隔：定期发送注释行保活，避免代理 / 浏览器静默断开长连接
	/// </summary>
	private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(15);

	// 存储 UserId 和对应的客户端连接
	private readonly ConcurrentDictionary<long, ConcurrentDictionary<string, SseClient>> _onlineUsers = new();

	public async Task RegisterClientAsync(long userId, string token, HttpContext context,
		CancellationToken cancellationToken)
	{
		// 1. 设置响应头
		context.Response.ContentType = "text/event-stream";
		context.Response.Headers.Append("Cache-Control", "no-cache");
		context.Response.Headers.Append("Connection", "keep-alive");

		// 2. 创建并保持连接（同一 writer 会被广播/心跳/踢人并发写，内部串行化写入）
		var writer = new StreamWriter(context.Response.Body);
		// 同一 token 重复连接时，先向旧连接发送被踢下线通知并关闭
		await KickOff(userId, token);

		using var client = new SseClient(writer, cancellationToken);
		var userTokens = _onlineUsers.GetOrAdd(userId, _ => new ConcurrentDictionary<string, SseClient>());
		userTokens[token] = client;

		// 发送一条连接成功的确认消息
		try
		{
			await client.WriteEventAsync("connected", $"欢迎上线，用户: {userId}");
		}
		catch
		{
			// 客户端刚连上就断开，走后续清理即可
		}

		// 3. 心跳 + 等待客户端断开或服务端主动踢出
		var heartbeatTask = HeartbeatLoopAsync(client);
		using (cancellationToken.Register(client.Cancel))
		{
			await client.Completion.Task;
		}

		client.Cancel();

		// 4. 清理缓存（仅当该 token 对应的仍是本次连接时才移除）
		if (_onlineUsers.TryGetValue(userId, out var tokens) && tokens.TryGetValue(token, out var current) &&
		    ReferenceEquals(current, client))
		{
			tokens.TryRemove(token, out _);
			if (tokens.IsEmpty)
			{
				_onlineUsers.TryRemove(userId, out _);
			}
		}

		try
		{
			await heartbeatTask;
		}
		catch
		{
			// 忽略心跳结束时的取消异常
		}
	}

	/// <summary>
	/// 向指定用户的所有在线连接发送消息
	/// </summary>
	public async Task SendToUserAsync(long userId, string data, string @event = null)
	{
		if (!_onlineUsers.TryGetValue(userId, out var userTokens))
		{
			return;
		}

		foreach (var (token, client) in userTokens)
		{
			try
			{
				await client.WriteEventAsync(@event, data);
			}
			catch
			{
				// 写入失败说明连接已死，移除它并唤醒注册循环做清理
				userTokens.TryRemove(token, out _);
				client.Cancel();
			}
		}
	}

	/// <summary>
	/// 向指定用户的指定 token 连接发送消息
	/// </summary>
	public async Task SendToTokenAsync(long userId, string token, string data, string @event = null)
	{
		if (_onlineUsers.TryGetValue(userId, out var userTokens) && userTokens.TryGetValue(token, out var client))
		{
			try
			{
				await client.WriteEventAsync(@event, data);
			}
			catch
			{
				// 写入失败说明连接已死，移除它并唤醒注册循环做清理
				userTokens.TryRemove(token, out _);
				client.Cancel();
			}
		}
	}

	/// <summary>
	/// 向指定用户集合发送消息（定向消息推送）
	/// </summary>
	/// <param name="userIds">目标用户ID集合</param>
	/// <param name="data">消息体（序列化为 JSON 后发送）</param>
	/// <param name="event">事件名</param>
	public Task SendToUsersAsync(IEnumerable<long> userIds, object data, string @event = null)
	{
		if (userIds == null)
		{
			return Task.CompletedTask;
		}

		var jstr = data.ToJson(jsonOptions);
		var tasks = userIds.Distinct().Select(userId => SendToUserAsync(userId, jstr, @event));
		return Task.WhenAll(tasks);
	}

	/// <summary>
	/// 向所有在线用户广播消息
	/// </summary>
	/// <param name="data">消息体（序列化为 JSON 后发送）</param>
	/// <param name="event">事件名</param>
	/// <remarks>
	/// 各用户并发发送：逐个 await 时，单个慢连接会把后面的用户全部拖住。
	/// 单个连接写入失败已在 <see cref="SendToUserAsync"/> 内部吞掉并清理，不会影响其他用户。
	/// </remarks>
	public Task BroadcastAsync(object data, string @event = null)
	{
		var jstr = data.ToJson(jsonOptions);
		// ConcurrentDictionary.Keys 是快照语义，迭代过程中无需担心并发修改
		var tasks = _onlineUsers.Keys.Select(userId => SendToUserAsync(userId, jstr, @event));
		return Task.WhenAll(tasks);
	}

	/// <summary>
	/// 被踢下线通知的数据内容（对应 Java 的 <c>MessageConstants.KICKED</c>）
	/// </summary>
	public const string KickedMessage = "kicked";

	/// <summary>
	/// 强退指定用户的指定连接：先发送被踢下线通知，再关闭数据流。
	/// </summary>
	/// <param name="userId">用户 id</param>
	/// <param name="token">连接对应的 token</param>
	/// <param name="data">通知数据，默认 <see cref="KickedMessage"/></param>
	/// <param name="event">通知事件名，默认 message</param>
	public async Task KickOff(long userId, string token, string data = KickedMessage, string @event = "message")
	{
		// 取出并移除目标连接，避免后续消息再写入该连接
		if (!_onlineUsers.TryGetValue(userId, out var userTokens) || !userTokens.TryRemove(token, out var client))
		{
			return;
		}

		await KickClientAsync(client, data, @event);

		// 该用户已无在线连接时，移除用户节点
		if (userTokens.IsEmpty)
		{
			_onlineUsers.TryRemove(userId, out _);
		}
	}

	/// <summary>
	/// 强退指定用户下的所有连接：逐个发送被踢下线通知后关闭数据流。
	/// </summary>
	/// <param name="userId">用户 id</param>
	/// <param name="data">通知数据，默认 <see cref="KickedMessage"/></param>
	/// <param name="event">通知事件名，默认 message</param>
	public async Task KickOffAll(long userId, string data = KickedMessage, string @event = "message")
	{
		// 整体移除该用户节点，避免后续消息再写入即将关闭的连接
		if (!_onlineUsers.TryRemove(userId, out var userTokens))
		{
			return;
		}

		foreach (var (_, client) in userTokens)
		{
			await KickClientAsync(client, data, @event);
		}
	}

	/// <summary>
	/// 向单个连接发送被踢下线通知并通知注册循环结束。
	/// </summary>
	private static async Task KickClientAsync(SseClient client, string data, string @event)
	{
		try
		{
			// 通知客户端已被踢下线
			await client.WriteEventAsync(@event, data);
		}
		catch
		{
			// 旧连接可能已断开，忽略通知失败
		}
		finally
		{
			// 唤醒 RegisterClientAsync 的等待并触发连接清理（由注册循环统一 Dispose）
			client.Cancel();
		}
	}

	/// <summary>
	/// 心跳循环：定期发送 SSE 注释行保活，直到连接结束
	/// </summary>
	private static async Task HeartbeatLoopAsync(SseClient client)
	{
		try
		{
			while (!client.Token.IsCancellationRequested)
			{
				await Task.Delay(HeartbeatInterval, client.Token);
				await client.WriteCommentAsync("ping");
			}
		}
		catch (OperationCanceledException)
		{
			// 连接结束，正常退出
		}
	}

	/// <summary>
	/// 单个 SSE 连接：封装 StreamWriter、写入锁与取消信号，保证并发写不会交错
	/// </summary>
	private sealed class SseClient : IDisposable
	{
		private readonly StreamWriter _writer;
		private readonly SemaphoreSlim _writeLock = new(1, 1);
		private readonly CancellationTokenSource _cts;
		private bool _disposed;

		public SseClient(StreamWriter writer, CancellationToken requestCancellation)
		{
			_writer = writer;
			_cts = CancellationTokenSource.CreateLinkedTokenSource(requestCancellation);
		}

		public CancellationToken Token => _cts.Token;

		public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

		/// <summary>
		/// 取消连接并唤醒等待方
		/// </summary>
		public void Cancel()
		{
			try
			{
				_cts.Cancel();
			}
			catch
			{
				// 忽略已释放异常
			}

			Completion.TrySetResult();
		}

		/// <summary>
		/// 按 SSE 规范写入一条事件
		/// </summary>
		public async Task WriteEventAsync(string @event, string data)
		{
			await _writeLock.WaitAsync();
			try
			{
				if (_disposed)
				{
					throw new ObjectDisposedException(nameof(SseClient));
				}

				if (!string.IsNullOrEmpty(@event))
				{
					await _writer.WriteAsync($"event: {@event}\n");
				}

				await _writer.WriteAsync($"data: {data}\n\n");
				await _writer.FlushAsync();
			}
			finally
			{
				_writeLock.Release();
			}
		}

		/// <summary>
		/// 写入 SSE 注释行（心跳保活用）
		/// </summary>
		public async Task WriteCommentAsync(string comment)
		{
			await _writeLock.WaitAsync();
			try
			{
				if (_disposed)
				{
					return;
				}

				await _writer.WriteAsync($": {comment}\n\n");
				await _writer.FlushAsync();
			}
			finally
			{
				_writeLock.Release();
			}
		}

		public void Dispose()
		{
			_writeLock.Wait();
			try
			{
				if (_disposed)
				{
					return;
				}

				_disposed = true;
				try
				{
					_writer.Dispose();
				}
				catch
				{
					// 连接可能已被客户端断开，忽略关闭异常
				}
			}
			finally
			{
				_writeLock.Release();
				_writeLock.Dispose();
				_cts.Dispose();
			}
		}
	}
}
