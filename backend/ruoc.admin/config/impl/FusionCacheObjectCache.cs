using ZiggyCreatures.Caching.Fusion;

namespace ruoc.config.impl;

/// <summary>
/// 基于 FusionCache 的对象缓存封装：提供 L1 内存 + 可选 L2 分布式缓存与 FailSafe 容错。
/// 由 <see cref="RedisCacheClient"/> / <see cref="MemoryCacheClient"/> 组合使用，
/// 承载登录态 <c>LoginUser</c> 等强类型对象缓存。
/// </summary>
public sealed class FusionCacheObjectCache
{
	public IFusionCache Fusion { get; }

	public FusionCacheObjectCache(IFusionCache fusion)
	{
		Fusion = fusion ?? throw new ArgumentNullException(nameof(fusion));
	}

	public async Task<T> GetAsync<T>(string key)
	{
		return await Fusion.GetOrDefaultAsync<T>(key);
	}

	public async Task SetAsync<T>(string key, T value, TimeSpan? duration)
	{
		await Fusion.SetAsync(key, value, opt =>
		{
			if (duration.HasValue)
			{
				opt.SetDuration(duration.Value);
			}
		});
	}

	public async Task RemoveAsync(string key)
	{
		await Fusion.RemoveAsync(key);
	}

	public async Task ClearAsync()
	{
		await Fusion.ClearAsync(true);
	}
}
