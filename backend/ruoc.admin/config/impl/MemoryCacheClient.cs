using ruoc.common.cache;

namespace ruoc.config.impl;

/// <summary>
/// 内存版缓存客户端：未配置 Redis 或 Redis 不可用时作为降级实现。
/// 命令级操作（计数、集合、监控）在进程内维护；对象缓存（<see cref="GetAsync{T}"/> /
/// <see cref="SetAsync{T}"/>）委托 FusionCache 提供 L1 与 FailSafe 容错。
/// 进程内有效，重启后数据丢失，多实例之间不共享。
/// </summary>
public sealed class MemoryCacheClient : ICacheClient
{
	private readonly object _sync = new();
	private readonly Dictionary<string, StringEntry> _strings = new(StringComparer.Ordinal);
	private readonly Dictionary<string, HashSet<string>> _sets = new(StringComparer.Ordinal);
	private readonly Dictionary<string, ObjectEntry> _objectsLocal = new(StringComparer.Ordinal);
	private readonly FusionCacheObjectCache _objects;
	private readonly DateTimeOffset _startedAt = DateTimeOffset.UtcNow;

	private sealed class StringEntry
	{
		public string Value { get; init; }
		public DateTimeOffset ExpireAt { get; set; } = DateTimeOffset.MaxValue;
	}

	private sealed class ObjectEntry
	{
		public object Value { get; init; }
		public DateTimeOffset ExpireAt { get; set; } = DateTimeOffset.MaxValue;
	}

	public MemoryCacheClient() : this(null)
	{
	}

	public MemoryCacheClient(FusionCacheObjectCache objects)
	{
		_objects = objects;
	}

	public Task<string> GetAsync(string key)
	{
		lock (_sync)
		{
			return Task.FromResult(GetString(key, DateTimeOffset.UtcNow));
		}
	}

	public Task SetAsync(string key, string value, int expireSeconds = -1)
	{
		lock (_sync)
		{
			var now = DateTimeOffset.UtcNow;
			_sets.Remove(key);
			_objectsLocal.Remove(key);
			_strings[key] = new StringEntry
			{
				Value = value,
				ExpireAt = expireSeconds > 0 ? now.AddSeconds(expireSeconds) : DateTimeOffset.MaxValue
			};
		}

		return Task.CompletedTask;
	}

	public Task<T> GetAsync<T>(string key)
	{
		if (_objects != null)
		{
			return _objects.GetAsync<T>(key);
		}

		lock (_sync)
		{
			if (key != null && _objectsLocal.TryGetValue(key, out var entry))
			{
				if (entry.ExpireAt > DateTimeOffset.UtcNow)
				{
					return Task.FromResult((T)entry.Value);
				}

				_objectsLocal.Remove(key);
			}

			return Task.FromResult(default(T));
		}
	}

	public Task SetAsync<T>(string key, T value, TimeSpan? duration = null)
	{
		if (_objects != null)
		{
			return _objects.SetAsync(key, value, duration);
		}

		lock (_sync)
		{
			if (key != null)
			{
				_sets.Remove(key);
				_strings.Remove(key);
				_objectsLocal[key] = new ObjectEntry
				{
					Value = value,
					ExpireAt = duration.HasValue && duration.Value > TimeSpan.Zero
						? DateTimeOffset.UtcNow.Add(duration.Value)
						: DateTimeOffset.MaxValue
				};
			}
		}

		return Task.CompletedTask;
	}

	public Task<long> IncrAsync(string key)
	{
		lock (_sync)
		{
			var now = DateTimeOffset.UtcNow;
			var existing = GetString(key, now);
			var current = long.TryParse(existing, out var parsed) ? parsed : 0L;
			var next = current + 1;
			var expireAt = _strings.TryGetValue(key, out var entry) ? entry.ExpireAt : DateTimeOffset.MaxValue;
			_sets.Remove(key);
			_strings[key] = new StringEntry
			{
				Value = next.ToString(),
				ExpireAt = expireAt
			};
			return Task.FromResult(next);
		}
	}

	public Task<bool> ExpireAsync(string key, TimeSpan expire)
	{
		lock (_sync)
		{
			var now = DateTimeOffset.UtcNow;
			if (_strings.TryGetValue(key, out var entry))
			{
				if (entry.ExpireAt <= now)
				{
					_strings.Remove(key);
					return Task.FromResult(false);
				}

				if (expire <= TimeSpan.Zero)
				{
					_strings.Remove(key);
				}
				else
				{
					entry.ExpireAt = now.Add(expire);
				}

				return Task.FromResult(true);
			}

			// 集合类型不维护过期时间，但 key 存在即视为设置成功
			return Task.FromResult(_sets.ContainsKey(key));
		}
	}

	public async Task<long> DelAsync(params string[] keys)
	{
		if (keys == null || keys.Length == 0)
		{
			return 0L;
		}

		// 同时清理 FusionCache 对象缓存，避免删除登录态后 L1 仍残留旧对象
		if (_objects != null)
		{
			foreach (var key in keys)
			{
				if (key != null)
				{
					await _objects.RemoveAsync(key);
				}
			}
		}

		lock (_sync)
		{
			long removed = 0;
			foreach (var key in keys)
			{
				if (key == null)
				{
					continue;
				}

				var hit = _strings.Remove(key);
				hit |= _sets.Remove(key);
				hit |= _objectsLocal.Remove(key);
				if (hit)
				{
					removed++;
				}
			}

			return removed;
		}
	}

	public Task<bool> SIsMemberAsync(string key, string member)
	{
		lock (_sync)
		{
			if (member == null || !_sets.TryGetValue(key, out var set))
			{
				return Task.FromResult(false);
			}

			return Task.FromResult(set.Contains(member));
		}
	}

	public Task<long> SAddAsync(string key, params string[] members)
	{
		if (members == null || members.Length == 0)
		{
			return Task.FromResult(0L);
		}

		lock (_sync)
		{
			_strings.Remove(key);
			_objectsLocal.Remove(key);
			if (!_sets.TryGetValue(key, out var set))
			{
				set = new HashSet<string>(StringComparer.Ordinal);
				_sets[key] = set;
			}

			long added = 0;
			foreach (var member in members)
			{
				if (member != null && set.Add(member))
				{
					added++;
				}
			}

			return Task.FromResult(added);
		}
	}

	public Task<long> SRemAsync(string key, params string[] members)
	{
		if (members == null || members.Length == 0)
		{
			return Task.FromResult(0L);
		}

		lock (_sync)
		{
			if (!_sets.TryGetValue(key, out var set))
			{
				return Task.FromResult(0L);
			}

			long removed = 0;
			foreach (var member in members)
			{
				if (member != null && set.Remove(member))
				{
					removed++;
				}
			}

			if (set.Count == 0)
			{
				_sets.Remove(key);
			}

			return Task.FromResult(removed);
		}
	}

	public Task<string[]> SMembersAsync(string key)
	{
		lock (_sync)
		{
			if (!_sets.TryGetValue(key, out var set))
			{
				return Task.FromResult(Array.Empty<string>());
			}

			return Task.FromResult(set.ToArray());
		}
	}

	public string Info(string section = null)
	{
		if (!string.IsNullOrWhiteSpace(section))
		{
			// 内存模式没有 Redis 命令统计
			return string.Empty;
		}

		var days = Math.Max(0, (int)(DateTimeOffset.UtcNow - _startedAt).TotalDays);
		return string.Join('\n',
			"# Server",
			"cache_backend:memory",
			"redis_version:in-memory",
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
		lock (_sync)
		{
			PurgeExpired(DateTimeOffset.UtcNow);
			return _strings.Count + _sets.Count + _objectsLocal.Count;
		}
	}

	public async Task<long> ClearAsync()
	{
		if (_objects != null)
		{
			await _objects.ClearAsync();
		}

		lock (_sync)
		{
			PurgeExpired(DateTimeOffset.UtcNow);
			long count = _strings.Count + _sets.Count + _objectsLocal.Count;
			_strings.Clear();
			_sets.Clear();
			_objectsLocal.Clear();
			return count;
		}
	}

	private string GetString(string key, DateTimeOffset now)
	{
		if (!_strings.TryGetValue(key, out var entry))
		{
			return null;
		}

		if (entry.ExpireAt <= now)
		{
			_strings.Remove(key);
			return null;
		}

		return entry.Value;
	}

	private void PurgeExpired(DateTimeOffset now)
	{
		List<string> expired = null;
		foreach (var (key, entry) in _strings)
		{
			if (entry.ExpireAt <= now)
			{
				expired ??= [];
				expired.Add(key);
			}
		}

		if (expired != null)
		{
			foreach (var key in expired)
			{
				_strings.Remove(key);
			}
		}

		List<string> expiredObjects = null;
		foreach (var (key, entry) in _objectsLocal)
		{
			if (entry.ExpireAt <= now)
			{
				expiredObjects ??= [];
				expiredObjects.Add(key);
			}
		}

		if (expiredObjects != null)
		{
			foreach (var key in expiredObjects)
			{
				_objectsLocal.Remove(key);
			}
		}
	}
}
