using FreeRedis;
using ruoc.common.cache;

namespace ruoc.config.impl;

/// <summary>
/// Redis 版缓存客户端：命令级操作（计数、集合、监控）走 FreeRedis，
/// 对象缓存（<see cref="GetAsync{T}"/> / <see cref="SetAsync{T}"/>）委托 FusionCache。
/// </summary>
public sealed class RedisCacheClient : ICacheClient
{
	/// <summary>
	/// 底层 FreeRedis 客户端（供分布式缓存等仍需要原生连接的功能使用）
	/// </summary>
	public RedisClient Client { get; }

	private readonly FusionCacheObjectCache _objects;

	public RedisCacheClient(RedisClient client, FusionCacheObjectCache objects)
	{
		Client = client ?? throw new ArgumentNullException(nameof(client));
		_objects = objects ?? throw new ArgumentNullException(nameof(objects));
	}

	public async Task<string> GetAsync(string key)
	{
		return await Client.GetAsync(key);
	}

	public async Task SetAsync(string key, string value, int expireSeconds = -1)
	{
		await Client.SetAsync(key, value, expireSeconds > 0 ? expireSeconds : -1);
	}

	public Task<T> GetAsync<T>(string key)
	{
		return _objects.GetAsync<T>(key);
	}

	public Task SetAsync<T>(string key, T value, TimeSpan? duration = null)
	{
		return _objects.SetAsync(key, value, duration);
	}

	public async Task<long> IncrAsync(string key)
	{
		return await Client.IncrAsync(key);
	}

	public async Task<bool> ExpireAsync(string key, TimeSpan expire)
	{
		return await Client.ExpireAsync(key, expire);
	}

	public async Task<long> DelAsync(params string[] keys)
	{
		if (keys == null || keys.Length == 0)
		{
			return 0L;
		}

		// 同时清 FusionCache 的 L1（含 L2），避免删除登录态后 L1 仍残留旧对象
		foreach (var key in keys)
		{
			await _objects.RemoveAsync(key);
		}

		return await Client.DelAsync(keys);
	}

	public async Task<bool> SIsMemberAsync(string key, string member)
	{
		return await Client.SIsMemberAsync(key, member);
	}

	public async Task<long> SAddAsync(string key, params string[] members)
	{
		if (members == null || members.Length == 0)
		{
			return 0L;
		}

		return await Client.SAddAsync(key, members);
	}

	public async Task<long> SRemAsync(string key, params string[] members)
	{
		if (members == null || members.Length == 0)
		{
			return 0L;
		}

		return await Client.SRemAsync(key, members);
	}

	public async Task<string[]> SMembersAsync(string key)
	{
		return await Client.SMembersAsync(key) ?? [];
	}

	public string Info(string section = null)
	{
		return string.IsNullOrWhiteSpace(section) ? Client.Info() : Client.Info(section);
	}

	public long DbSize()
	{
		return Client.DbSize();
	}

	public async Task<long> ClearAsync()
	{
		await _objects.ClearAsync();

		var keys = new List<string>();
		foreach (var batch in Client.Scan("*", 200, null))
		{
			if (batch != null)
			{
				keys.AddRange(batch);
			}
		}

		if (keys.Count == 0)
		{
			return 0L;
		}

		await Client.DelAsync(keys.ToArray());
		return keys.Count;
	}
}
