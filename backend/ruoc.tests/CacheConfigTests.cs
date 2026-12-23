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

	[Theory]
	[InlineData("")]
	[InlineData("redis")]
	public async Task ObjectCache_RoundTripAndDel_InvalidatesObjectCache(string mode)
	{
		var redisUrl = mode == "redis" && BackendIntegrationFixture.TryCheckRedis()
			? BackendIntegrationFixture.RedisUrl
			: "";
		var client = new CacheConfig().CreateCacheClient(BuildConfig(redisUrl));
		await client.ClearAsync();

		const string objKey = "test:object:login";
		var payload = new Dictionary<string, string> { ["user"] = "admin" };
		Assert.Null(await client.GetAsync<Dictionary<string, string>>(objKey));

		await client.SetAsync(objKey, payload, TimeSpan.FromMinutes(1));
		Assert.Equal("admin", (await client.GetAsync<Dictionary<string, string>>(objKey))?["user"]);

		// 登出/踢出时调用 DelAsync，必须同时清掉 FusionCache 对象缓存（含 L1）
		await client.DelAsync(objKey);
		Assert.Null(await client.GetAsync<Dictionary<string, string>>(objKey));

		// 验证码 / SSE 票据走泛型 string 对象缓存
		const string ticketKey = "test:object:ticket";
		await client.SetAsync(ticketKey, "1|token", TimeSpan.FromMinutes(2));
		Assert.Equal("1|token", await client.GetAsync<string>(ticketKey));

		// 命令级字符串缓存与对象缓存彼此独立
		const string cmdKey = "test:cmd:status";
		await client.SetAsync(cmdKey, "1", 60);
		Assert.Equal("1", await client.GetAsync(cmdKey));
		Assert.Equal(1, await client.DelAsync(cmdKey));
		Assert.Null(await client.GetAsync(cmdKey));

		await client.ClearAsync();
	}
}
