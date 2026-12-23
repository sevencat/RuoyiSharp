using System.Collections.Concurrent;
using FreeRedis;
using ruoc.common.cache;
using ZiggyCreatures.Caching.Fusion;

namespace ruoc.config.impl;

/// <summary>
/// 统一缓存客户端：字符串、对象、计数、集合与过期等所有缓存读写全部委托给 FusionCache，
/// 共享同一 key 空间（L1 内存 + 可选 Redis L2），不再混用 FreeRedis 原生命令读写缓存数据。
/// Redis 存在时，仅 <see cref="Info"/> / <see cref="DbSize"/> 仍读取 Redis 监控信息。
/// </summary>
public class FusionCacheClient : ICacheClient
{
	private static readonly SemaphoreSlim[] KeyLocks = Enumerable.Range(0, 64)
		.Select(_ => new SemaphoreSlim(1, 1))
		.ToArray();

	private readonly IFusionCache _cache;
	private readonly RedisClient _redisForMonitor;
	private readonly DateTimeOffset _startedAt = DateTimeOffset.UtcNow;
	private readonly ConcurrentDictionary<string, byte> _knownKeys = new(StringComparer.Ordinal);

	/// <summary>
	/// 底层 FusionCache 实例
	/// </summary>
	public IFusionCache Cache => _cache;

	/// <summary>
	/// 是否挂载了 Redis 分布式二级缓存
	/// </summary>
	public bool HasDistributedCache => _redisForMonitor != null;

	public FusionCacheClient(IFusionCache cache, RedisClient redisForMonitor = null)
	{
		_cache = cache ?? throw new ArgumentNullException(nameof(cache));
		_redisForMonitor = redisForMonitor;
	}

	public async Task<string> GetAsync(string key)
	{
		if (key == null)
		{
			return null;
		}

		var value = await _cache.GetOrDefaultAsync<string>(key);
		if (value == null)
		{
			_knownKeys.TryRemove(key, out _);
		}

		return value;
	}

	public async Task SetAsync(string key, string value, int expireSeconds = -1)
	{
		if (key == null)
		{
			return;
		}

		if (value == null)
		{
			await DelAsync(key);
			return;
		}

		TimeSpan? duration = expireSeconds > 0 ? TimeSpan.FromSeconds(expireSeconds) : null;
		await SetCoreAsync(key, value, duration);
	}

	public async Task<T> GetAsync<T>(string key)
	{
		if (key == null)
		{
			return default;
		}

		var value = await _cache.GetOrDefaultAsync<T>(key);
		if (value is null)
		{
			_knownKeys.TryRemove(key, out _);
		}

		return value;
	}

	public async Task SetAsync<T>(string key, T value, TimeSpan? duration = null)
	{
		if (key == null)
		{
			return;
		}

		if (value == null)
		{
			await DelAsync(key);
			return;
		}

		await SetCoreAsync(key, value, duration);
	}

	public async Task<long> IncrAsync(string key, TimeSpan? expire = null)
	{
		if (key == null)
		{
			return 0L;
		}

		var gate = GetKeyLock(key);
		await gate.WaitAsync();
		try
		{
			var raw = await _cache.GetOrDefaultAsync<string>(key);
			var current = long.TryParse(raw, out var parsed) ? parsed : 0L;
			var next = current + 1;
			// 累加与过期设置放在同一次写入中，避免并发时 ExpireAsync 读旧值覆盖新计数
			await SetCoreAsync(key, next.ToString(), expire);
			return next;
		}
		finally
		{
			gate.Release();
		}
	}

	public async Task<bool> ExpireAsync(string key, TimeSpan expire)
	{
		if (key == null)
		{
			return false;
		}

		// FusionCache 的 ExpireAsync 语义是立即过期，不是重设 TTL；
		// 这里读出当前值后按新 TTL 重写，以保持“设置过期时间”的接口语义。
		var raw = await _cache.GetOrDefaultAsync<string>(key);
		if (raw == null)
		{
			return false;
		}

		if (expire <= TimeSpan.Zero)
		{
			await _cache.RemoveAsync(key);
			_knownKeys.TryRemove(key, out _);
			return true;
		}

		await SetCoreAsync(key, raw, expire);
		return true;
	}

	public async Task<long> DelAsync(params string[] keys)
	{
		if (keys == null || keys.Length == 0)
		{
			return 0L;
		}

		long removed = 0;
		foreach (var key in keys)
		{
			if (key == null)
			{
				continue;
			}

			var existed = await ExistsAsync(key);
			await _cache.RemoveAsync(key);
			_knownKeys.TryRemove(key, out _);
			if (existed)
			{
				removed++;
			}
		}

		return removed;
	}

	public async Task<bool> SIsMemberAsync(string key, string member)
	{
		if (key == null || member == null)
		{
			return false;
		}

		var members = await _cache.GetOrDefaultAsync<string[]>(key);
		if (members == null)
		{
			_knownKeys.TryRemove(key, out _);
			return false;
		}

		return Array.IndexOf(members, member) >= 0;
	}

	public async Task<long> SAddAsync(string key, params string[] members)
	{
		if (key == null || members == null || members.Length == 0)
		{
			return 0L;
		}

		var gate = GetKeyLock(key);
		await gate.WaitAsync();
		try
		{
			var existing = await _cache.GetOrDefaultAsync<string[]>(key);
			var seen = new HashSet<string>(StringComparer.Ordinal);
			var result = new List<string>((existing?.Length ?? 0) + members.Length);
			if (existing != null)
			{
				foreach (var member in existing)
				{
					if (member != null && seen.Add(member))
					{
						result.Add(member);
					}
				}
			}

			long added = 0;
			foreach (var member in members)
			{
				if (member != null && seen.Add(member))
				{
					result.Add(member);
					added++;
				}
			}

			if (added > 0)
			{
				await SetCoreAsync(key, result.ToArray(), null);
			}

			return added;
		}
		finally
		{
			gate.Release();
		}
	}

	public async Task<long> SRemAsync(string key, params string[] members)
	{
		if (key == null || members == null || members.Length == 0)
		{
			return 0L;
		}

		var gate = GetKeyLock(key);
		await gate.WaitAsync();
		try
		{
			var existing = await _cache.GetOrDefaultAsync<string[]>(key);
			if (existing == null || existing.Length == 0)
			{
				return 0L;
			}

			var removeSet = new HashSet<string>(members, StringComparer.Ordinal);
			var remaining = new List<string>(existing.Length);
			long removed = 0;
			foreach (var member in existing)
			{
				if (removeSet.Contains(member))
				{
					removed++;
				}
				else
				{
					remaining.Add(member);
				}
			}

			if (removed > 0)
			{
				if (remaining.Count == 0)
				{
					await _cache.RemoveAsync(key);
					_knownKeys.TryRemove(key, out _);
				}
				else
				{
					await SetCoreAsync(key, remaining.ToArray(), null);
				}
			}

			return removed;
		}
		finally
		{
			gate.Release();
		}
	}

	public async Task<string[]> SMembersAsync(string key)
	{
		if (key == null)
		{
			return Array.Empty<string>();
		}

		var members = await _cache.GetOrDefaultAsync<string[]>(key);
		if (members == null)
		{
			_knownKeys.TryRemove(key, out _);
			return Array.Empty<string>();
		}

		return members;
	}

	public string Info(string section = null)
	{
		if (_redisForMonitor != null)
		{
			return string.IsNullOrWhiteSpace(section) ? _redisForMonitor.Info() : _redisForMonitor.Info(section);
		}

		if (!string.IsNullOrWhiteSpace(section))
		{
			// 内存模式没有 Redis 命令统计
			return string.Empty;
		}

		var days = Math.Max(0, (int)(DateTimeOffset.UtcNow - _startedAt).TotalDays);
		return string.Join('\n',
			"# Server",
			"cache_backend:memory",
			"redis_version:fusioncache",
			"redis_mode:standalone",
			"tcp_port:0",
			"connected_clients:1",
			$"uptime_in_days:{days}",
			"used_memory_human:0B",
			"used_cpu_user_children:0",
			"maxmemory_human:0B",
			"aof_enabled:0",
			"rdb_last_bgsave_status:ok",
			"instantaneous_input_kbps:0",
			"instantaneous_output_kbps:0");
	}

	public long DbSize()
	{
		if (_redisForMonitor != null)
		{
			return _redisForMonitor.DbSize();
		}

		return _knownKeys.Count;
	}

	public async Task<long> ClearAsync()
	{
		var trackedCount = _knownKeys.Count;
		await _cache.ClearAsync(false);
		_knownKeys.Clear();

		if (_redisForMonitor == null)
		{
			return trackedCount;
		}

		// FusionCache 的 ClearAsync 无法枚举并清理 L2，这里沿用底层 Redis 全量清理
		var keys = new List<string>();
		foreach (var batch in _redisForMonitor.Scan("*", 200, null))
		{
			if (batch != null)
			{
				keys.AddRange(batch);
			}
		}

		if (keys.Count > 0)
		{
			await _redisForMonitor.DelAsync(keys.ToArray());
		}

		return keys.Count;
	}

	private async Task SetCoreAsync<T>(string key, T value, TimeSpan? duration)
	{
		await _cache.SetAsync(key, value, opt =>
		{
			if (duration.HasValue && duration.Value > TimeSpan.Zero)
			{
				opt.SetDuration(duration.Value);
			}
			else
			{
				opt.SetDurationInfinite();
			}
		});
		_knownKeys[key] = 0;
	}

	private async Task<bool> ExistsAsync(string key)
	{
		try
		{
			// FusionCache 没有非泛型的 key 存在性判断，用 object 读取仅判断 HasValue
			var maybe = await _cache.TryGetAsync<object>(key);
			return maybe.HasValue;
		}
		catch
		{
			return false;
		}
	}

	private static SemaphoreSlim GetKeyLock(string key)
	{
		var index = (int)((uint)key.GetHashCode() % (uint)KeyLocks.Length);
		return KeyLocks[index];
	}
}
