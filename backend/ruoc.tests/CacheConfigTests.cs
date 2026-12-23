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

		// 字符串缓存与对象缓存统一走 FusionCache，共享同一 key 空间且可互相读取
		const string cmdKey = "test:cmd:status";
		await client.SetAsync(cmdKey, "1", 60);
		Assert.Equal("1", await client.GetAsync(cmdKey));
		Assert.Equal("1", await client.GetAsync<string>(cmdKey));
		await client.SetAsync<string>(cmdKey, "2", TimeSpan.FromSeconds(60));
		Assert.Equal("2", await client.GetAsync(cmdKey));
		Assert.Equal(1, await client.DelAsync(cmdKey));
		Assert.Null(await client.GetAsync(cmdKey));
		Assert.Null(await client.GetAsync<string>(cmdKey));

		await client.ClearAsync();
	}

	[Fact]
	public async Task ObjectCache_SharesAcrossInstancesViaRedisL2()
	{
		if (!BackendIntegrationFixture.TryCheckRedis())
		{
			return;
		}

		var cfg = BuildConfig(BackendIntegrationFixture.RedisUrl);
		var writer = new CacheConfig().CreateCacheClient(cfg);
		var reader = new CacheConfig().CreateCacheClient(cfg);
		await writer.ClearAsync();

		const string key = "test:l2:login";
		var redis = ((RedisCacheClient)writer).Client;
		await writer.SetAsync(key, new Dictionary<string, string> { ["user"] = "admin" }, TimeSpan.FromMinutes(1));

		// 写入对象缓存后 Redis 中应出现 FusionCache 的 L2 条目（v2: 前缀）
		Assert.Equal(1, redis.DbSize());

		// reader 拥有独立的 L1 MemoryCache，只有从 Redis L2 才能读到该对象
		var loaded = await reader.GetAsync<Dictionary<string, string>>(key);
		Assert.Equal("admin", loaded?["user"]);

		// 一侧删除后，Redis L2 中的对象应被清除（注：未配 Backplane 时其它实例的 L1 不会自动失效）
		await writer.DelAsync(key);
		Assert.Equal(0, redis.DbSize());
	}
}
