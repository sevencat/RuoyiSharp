using Microsoft.Extensions.Caching.Memory;
using ZiggyCreatures.Caching.Fusion;

namespace ruoc.config.impl;

/// <summary>
/// 内存模式缓存客户端：缓存读写全部由 FusionCache L1（内存）完成，不挂载 Redis L2。
/// 未配置 Redis 或 Redis 不可用时使用；重启后数据丢失，多实例之间不共享。
/// </summary>
public sealed class MemoryCacheClient : FusionCacheClient
{
	public MemoryCacheClient(IFusionCache cache) : base(cache)
	{
	}

	public MemoryCacheClient() : base(CacheConfig.CreateFusionCache(null, new MemoryCache(new MemoryCacheOptions())))
	{
	}
}
