using Microsoft.Extensions.Configuration;
using ruoc.config;
using ruoc.config.impl;
using Xunit;

namespace ruoc.tests;

/// <summary>
/// 缓存客户端选择逻辑测试：Redis 不可用时自动退化到内存缓存
/// </summary>
public class CacheConfigTests
{
	private static IConfiguration BuildConfig(string redisUrl)
	{
		return new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string>
			{
				["cache:redisurl"] = redisUrl
			})
			.Build();
	}

	[Fact]
	public void MissingRedisUrl_FallsBackToMemory()
	{
		var client = new CacheConfig().CreateCacheClient(BuildConfig(""));
		Assert.IsType<MemoryCacheClient>(client);
	}

	[Fact]
	public void UnreachableRedis_FallsBackToMemory()
	{
		var client = new CacheConfig().CreateCacheClient(
			BuildConfig("127.0.0.1:6399,password=bad,defaultDatabase=0,connectTimeout=500,receiveTimeout=500,sendTimeout=500"));
		Assert.IsType<MemoryCacheClient>(client);
	}

	[Fact]
	public void ReachableRedis_UsesRedisClient_WhenAvailable()
	{
		if (!BackendIntegrationFixture.TryCheckRedis())
		{
			// 本机没有 Redis 时该分支不验证，退化逻辑已由其它用例覆盖
			return;
		}

		var client = new CacheConfig().CreateCacheClient(BuildConfig(BackendIntegrationFixture.RedisUrl));
		Assert.IsType<RedisCacheClient>(client);
	}
}
