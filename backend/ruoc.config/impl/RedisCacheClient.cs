using FreeRedis;
using ZiggyCreatures.Caching.Fusion;

namespace ruoc.config.impl;

/// <summary>
/// Redis 模式缓存客户端：缓存读写全部由 FusionCache（L1 + Redis L2）完成。
/// 保留 <see cref="Client"/> 仅用于缓存监控信息（INFO / DbSize）。
/// </summary>
public sealed class RedisCacheClient : FusionCacheClient
{
	/// <summary>
	/// 底层 FreeRedis 客户端（监控与测试使用）
	/// </summary>
	public RedisClient Client { get; }

	public RedisCacheClient(RedisClient client, IFusionCache cache) : base(cache, client)
	{
		Client = client ?? throw new ArgumentNullException(nameof(client));
	}
}
