using ruoc.config.impl;
using Xunit;

namespace ruoc.tests;

/// <summary>
/// 内存缓存客户端（无 Redis 时的退化实现）行为测试
/// </summary>
public class MemoryCacheClientTests
{
	[Fact]
	public async Task SetGetDel_BasicStringOperations()
	{
		var client = new MemoryCacheClient();

		Assert.Null(await client.GetAsync("k1"));
		await client.SetAsync("k1", "v1");
		Assert.Equal("v1", await client.GetAsync("k1"));

		await client.SetAsync("k1", "v2", 60);
		Assert.Equal("v2", await client.GetAsync("k1"));

		Assert.Equal(1, await client.DelAsync("k1"));
		Assert.Null(await client.GetAsync("k1"));
		Assert.Equal(0, await client.DelAsync("k1"));
	}

	[Fact]
	public async Task Set_WithExpireSeconds_Expires()
	{
		var client = new MemoryCacheClient();

		await client.SetAsync("ttl", "v", 1);
		Assert.Equal("v", await client.GetAsync("ttl"));

		await Task.Delay(1200);
		Assert.Null(await client.GetAsync("ttl"));
	}

	[Fact]
	public async Task Incr_AccumulatesAndKeepsExpire()
	{
		var client = new MemoryCacheClient();
		const string key = "cnt";

		Assert.Equal(1, await client.IncrAsync(key));
		Assert.Equal(2, await client.IncrAsync(key));
		Assert.Equal("2", await client.GetAsync(key));

		Assert.True(await client.ExpireAsync(key, TimeSpan.FromMilliseconds(100)));
		await Task.Delay(250);
		Assert.Null(await client.GetAsync(key));
		Assert.Equal(1, await client.IncrAsync(key));

		// 累加同时设置过期时间（登录失败计数使用该重载，避免单独 Expire 的并发覆盖）
		const string ttlKey = "cnt-ttl";
		Assert.Equal(1, await client.IncrAsync(ttlKey, TimeSpan.FromMilliseconds(100)));
		Assert.Equal(2, await client.IncrAsync(ttlKey, TimeSpan.FromMilliseconds(100)));
		Assert.Equal("2", await client.GetAsync(ttlKey));
		await Task.Delay(250);
		Assert.Null(await client.GetAsync(ttlKey));
	}

	[Fact]
	public async Task Expire_MissingKey_ReturnsFalse()
	{
		var client = new MemoryCacheClient();
		Assert.False(await client.ExpireAsync("missing", TimeSpan.FromSeconds(10)));
	}

	[Fact]
	public async Task SetOperations_AddRemoveMembers()
	{
		var client = new MemoryCacheClient();
		const string key = "online_tokens";

		Assert.Empty(await client.SMembersAsync(key));
		Assert.False(await client.SIsMemberAsync(key, "t1"));

		Assert.Equal(2, await client.SAddAsync(key, "t1", "t2", "t1"));
		Assert.True(await client.SIsMemberAsync(key, "t1"));
		var members = await client.SMembersAsync(key);
		Assert.Equal(2, members.Length);
		Assert.Contains("t1", members);
		Assert.Contains("t2", members);

		Assert.Equal(1, await client.SRemAsync(key, "t1"));
		Assert.False(await client.SIsMemberAsync(key, "t1"));
		Assert.Equal(1, await client.SRemAsync(key, "t2"));
		Assert.Empty(await client.SMembersAsync(key));
	}

	[Fact]
	public async Task Info_DbSize_Clear()
	{
		var client = new MemoryCacheClient();
		await client.SetAsync("a", "1");
		await client.SAddAsync("b", "x");

		Assert.Equal(2, client.DbSize());
		Assert.Contains("cache_backend:memory", client.Info());
		Assert.Equal(string.Empty, client.Info("commandstats"));

		Assert.Equal(2, await client.ClearAsync());
		Assert.Equal(0, client.DbSize());
	}
}
