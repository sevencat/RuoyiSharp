using System.Text.Json;
using SharpBoot.Attributes;
using FreeRedis;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using sevencat.common;
using ruoc.common.cache;
using ruoc.config.impl;
using ZiggyCreatures.Caching.Fusion;

namespace ruoc.config;

[Configuration]
public class CacheConfig
{
	private static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();

	/// <summary>
	/// 探测 Redis 连接时的默认连接超时（毫秒），避免 Redis 不可达时长时间阻塞启动
	/// </summary>
	private const int DefaultRedisConnectTimeoutMs = 2000;

	[Bean]
	public IMemoryCache CreateMemoryCache(IConfiguration cfg)
	{
		var opts = new MemoryCacheOptions();
		var limits = cfg.GetValue<int>("cache:sizelimit");
		if (limits > 0)
		{
			opts.SizeLimit = limits;
		}

		var memoryCache = new MemoryCache(opts);
		return memoryCache;
	}

	/// <summary>
	/// 创建缓存客户端：优先连接 Redis，未配置或连接失败时自动退化到内存缓存。
	/// 同时装配 FusionCache（L1 + 可选 L2）承载对象缓存，命令级操作走 Redis 或内存实现。
	/// </summary>
	/// <param name="cfg">宿主配置</param>
	/// <param name="mc">宿主共享的 IMemoryCache（FusionCache 的 L1）</param>
	/// <returns>缓存客户端</returns>
	[Bean]
	public ICacheClient CreateCacheClient(IConfiguration cfg, IMemoryCache mc)
	{
		var redis = TryCreateRedisClient(cfg);
		var fusion = CreateFusionCache(redis, mc);
		var objects = new FusionCacheObjectCache(fusion);
		return redis != null
			? new RedisCacheClient(redis, objects)
			: new MemoryCacheClient(objects);
	}

	/// <summary>
	/// 单参数重载：便于测试直接构造缓存客户端（自行创建 L1 MemoryCache）
	/// </summary>
	/// <param name="cfg">宿主配置</param>
	/// <returns>缓存客户端</returns>
	public ICacheClient CreateCacheClient(IConfiguration cfg)
	{
		return CreateCacheClient(cfg, CreateMemoryCache(cfg));
	}

	/// <summary>
	/// 创建 Redis 客户端并 Ping 校验；未配置或不可用时返回 null
	/// </summary>
	private RedisClient TryCreateRedisClient(IConfiguration cfg)
	{
		var redisurl = cfg.GetValue<string>("cache:redisurl");
		if (redisurl.IsNullOrWhiteSpace())
		{
			Log.Warn("【缓存】Redis 不可用（cache:redisurl 未配置），cache 回退到内存缓存模式（重启后缓存丢失，多实例不共享）");
			return null;
		}

		RedisClient cli = null;
		try
		{
			// 未显式配置连接超时时补一个较短超时，保证 Redis 不可达时能快速退化到内存
			if (!redisurl.Contains("connectTimeout", StringComparison.OrdinalIgnoreCase))
			{
				redisurl += $",connectTimeout={DefaultRedisConnectTimeoutMs}";
			}

			cli = new RedisClient(redisurl);
			cli.Serialize = obj => obj.ToJson();
			cli.Deserialize = (json, type) => JsonSerializer.Deserialize(json, type);
			// FreeRedis 构造时不会真正连接，Ping 一次确认 Redis 可用（含密码校验）
			cli.Ping();
			Log.Info("【缓存】Redis 连接成功，cache 使用 Redis 模式");
			return cli;
		}
		catch (Exception ex)
		{
			try
			{
				cli?.Dispose();
			}
			catch
			{
				// 忽略释放异常
			}

			Log.Warn("【缓存】Redis 不可用（{0}），cache 回退到内存缓存模式（重启后缓存丢失，多实例不共享）", ex.Message);
			Log.Debug(ex, "【缓存】Redis 连接失败详细信息");
			return null;
		}
	}

	/// <summary>
	/// 创建 FusionCache：仅 Redis 模式启用分布式二级缓存；内存模式只有 L1（并启用 FailSafe/熔断/超时）
	/// </summary>
	private static IFusionCache CreateFusionCache(RedisClient redis, IMemoryCache mc)
	{
		var options = new FusionCacheOptions
		{
			// Redis 异常时熔断一段时间，期间跳过 L2 直接走 L1，避免每次请求都等 Redis 超时
			DistributedCacheCircuitBreakerDuration = TimeSpan.FromSeconds(30),
			DefaultEntryOptions =
			{
				// 回退：分布式缓存读取失败时允许使用 L1 中的旧值继续服务
				IsFailSafeEnabled = true,
				FailSafeMaxDuration = TimeSpan.FromHours(2),
				FailSafeThrottleDuration = TimeSpan.FromSeconds(30),
				DistributedCacheSoftTimeout = TimeSpan.FromMilliseconds(200),
				DistributedCacheHardTimeout = TimeSpan.FromSeconds(2),
			}
		};
		var cache = new FusionCache(options, mc);
		if (redis != null)
		{
			var serializer = new FusionCacheSystemTextJsonSerializer();
			cache.SetupDistributedCache(new DistributedCache(redis), serializer);
		}

		return cache;
	}
}
