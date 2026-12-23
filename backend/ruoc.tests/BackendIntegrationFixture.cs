using System.Net.Sockets;
using FreeRedis;
using FreeSql;
using MapsterMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using ruoc.common;
using ruoc.common.cache;
using ruoc.common.captcha.config;
using ruoc.common.constant;
using ruoc.common.db;
using ruoc.common.db.datapermission;
using ruoc.common.db.util;
using ruoc.common.excel;
using ruoc.common.security;
using ruoc.common.security.config;
using ruoc.config;
using ruoc.config.impl;
using ruoc.sys.bo;
using ruoc.sys.entity.db;
using ruoc.sys.init;
using ruoc.sys.service;
using ruoc.sys.vo;
using Xunit;
using ZiggyCreatures.Caching.Fusion;
using BC = BCrypt.Net.BCrypt;

namespace ruoc.tests;

/// <summary>
/// 集成测试用的真实环境：临时 SQLite 数据库 + 本地 Redis；本地 Redis 不可用时自动使用内存缓存退化实现。
/// 通过 <see cref="CreateMemory"/> 可创建强制使用内存缓存的测试环境。
/// </summary>
public sealed class BackendIntegrationFixture : IDisposable
{
	/// <summary>pc 端种子客户端 id（md5("pc" + ClientSecret)）</summary>
	public const string PcClientId = "e522b6605e2f4c67c99e4911aba9dd5c";

	/// <summary>本地 Redis 连接串，可用环境变量 RUOC_TEST_REDIS_URL 覆盖</summary>
	public static string RedisUrl =>
		Environment.GetEnvironmentVariable("RUOC_TEST_REDIS_URL")
		?? "127.0.0.1:6379,password=foobaredxxx,defaultDatabase=15,connectTimeout=2000";

	public static bool TryCheckRedis()
	{
		try
		{
			using var client = new TcpClient();
			var task = client.ConnectAsync("127.0.0.1", 6379);
			return task.Wait(500) && client.Connected;
		}
		catch
		{
			return false;
		}
	}

	public bool RedisAvailable { get; }
	public string DbPath { get; }
	public IFreeSql Fsql { get; }
	public ICacheClient CacheClient { get; }
	public IMapper Mapper { get; }
	public CaptchaProperties CaptchaProperties { get; } = new() { Enabled = false };
	public PasswordProperties PasswordProperties { get; } = new() { MaxRetryCount = 5 };
	public IHttpContextAccessor HttpContextAccessor { get; } = new HttpContextAccessor();
	public LoginService LoginService { get; }
	public SysUserOnlineService OnlineService { get; }
	public SysRoleService RoleService { get; }
	public SysUserService UserService { get; }

	public BackendIntegrationFixture() : this(false)
	{
	}

	/// <summary>创建强制使用内存缓存的测试环境（不依赖 Redis）</summary>
	public static BackendIntegrationFixture CreateMemory()
	{
		return new BackendIntegrationFixture(true);
	}

	private BackendIntegrationFixture(bool forceMemory)
	{
		DbPath = Path.Combine(Path.GetTempPath(), $"ruoc-it-{Guid.NewGuid():N}.db");
		Fsql = new FreeSqlBuilder()
			.UseConnectionString(DataType.Sqlite, $"Data Source={DbPath};Pooling=true")
			.UseAutoSyncStructure(false)
			.Build();
		Fsql.UseJsonMap();
		FSqlAop.SetupFreesql(Fsql);

		// 与运行时一致：未强制内存且本地 Redis 可用时走 Redis，否则退化到内存缓存
		if (forceMemory || !TryCheckRedis())
		{
			CacheClient = new MemoryCacheClient();
			RedisAvailable = false;
		}
		else
		{
			CacheClient = new RedisCacheClient(new RedisClient(RedisUrl));
			RedisAvailable = true;
		}

		CacheClient.ClearAsync().GetAwaiter().GetResult();

		var memoryCache = new MemoryCache(new MemoryCacheOptions());
		var fusionCache = new FusionCache(new FusionCacheOptions(), memoryCache);
		Mapper = new Mapper();

		var sseManager = new SseManager();
		var clientService = new SysClientService(Fsql, Mapper);
		var loginInfoService = new SysLoginInfoService(Fsql, Mapper, HttpContextAccessor, clientService);
		LoginService = new LoginService(Mapper, Fsql, HttpContextAccessor, CaptchaProperties, PasswordProperties,
			fusionCache, CacheClient, clientService, loginInfoService);
		OnlineService = new SysUserOnlineService(fusionCache, CacheClient, LoginService, sseManager);
		var deptService = new SysDeptService(Fsql, Mapper, LoginService);
		RoleService = new SysRoleService(Fsql, Mapper, LoginService, OnlineService);
		var configService = new SysConfigService(Fsql, Mapper, LoginService);
		var dictDataApi = new SysDictDataApi(Fsql, Mapper);
		var dictConverter = new ExcelDictFormatConverter(dictDataApi);
		UserService = new SysUserService(Fsql, Mapper, LoginService, OnlineService, deptService, RoleService,
			configService, dictConverter);

		// 业务代码通过 IocFactory 静态解析 IIdGen / ILoginService / IDataScopeService
		// 必须在任何数据库审计/雪花ID操作之前完成初始化
		var services = new ServiceCollection();
		services.AddSingleton<IIdGen>(new SnowflakeIdWorker(1, 1));
		services.AddSingleton<ILoginService>(LoginService);
		services.AddSingleton<IDataScopeService>(new SysDataScopeService(Fsql));
		IocFactory.Init(services.BuildServiceProvider());

		// 空库建表 + 写入 RuoYi 种子数据
		SysDbInitializer.Init(Fsql);
	}

	/// <summary>设置当前测试请求的 Authorization 令牌（会新建 HttpContext，清空 Items 缓存）</summary>
	public void SetToken(string token)
	{
		var ctx = new DefaultHttpContext();
		if (!string.IsNullOrEmpty(token))
		{
			ctx.Request.Headers["authorization"] = "Bearer " + token;
		}

		ctx.Request.Headers.UserAgent = "ruoc-integration-test";
		HttpContextAccessor.HttpContext = ctx;
	}

	public async Task<string> LoginAsync(string userName, string password, string clientId = null)
	{
		SetToken(null);
		var vo = await LoginService.login(new LoginBody
		{
			username = userName,
			password = password,
			clientId = clientId ?? PcClientId
		});
		return vo.AccessToken;
	}

	/// <summary>直接通过 SysUserService 创建用户并返回用户ID</summary>
	public async Task<long> CreateUserAsync(string userName, string password, long[] roleIds = null,
		long[] postIds = null)
	{
		var bo = new SysUserBo
		{
			UserName = userName,
			NickName = "IT_" + userName,
			DeptId = SystemConstants.DEFAULT_DEPT_ID,
			Password = BC.HashPassword(password),
			Status = SystemConstants.NORMAL,
			RoleIds = roleIds ?? [],
			PostIds = postIds ?? []
		};
		await UserService.InsertUser(bo);

		SetToken(null);
		var row = await Fsql.Select<TSysUser>().Where(x => x.UserName == userName).ToOneAsync();
		return row!.UserId;
	}

	/// <summary>通过 SysRoleService 创建角色并返回角色ID</summary>
	public async Task<long> CreateRoleAsync(string roleKey, string roleName, long[] menuIds, string dataScope = "1")
	{
		var bo = new SysRoleBo
		{
			RoleKey = roleKey,
			RoleName = roleName,
			RoleSort = 1,
			Status = SystemConstants.NORMAL,
			DataScope = dataScope,
			MenuIds = menuIds,
			MenuCheckStrictly = true,
			DeptCheckStrictly = true
		};
		await RoleService.InsertRole(bo);
		return bo.RoleId!.Value;
	}

	private void ClearCacheKeys()
	{
		try
		{
			CacheClient?.ClearAsync().GetAwaiter().GetResult();
		}
		catch
		{
			// 清理失败不影响测试
		}
	}

	public void Dispose()
	{
		ClearCacheKeys();
		try
		{
			Fsql?.Dispose();
		}
		catch
		{
			// ignore
		}

		try
		{
			if (!string.IsNullOrEmpty(DbPath) && File.Exists(DbPath))
			{
				File.Delete(DbPath);
			}
		}
		catch
		{
			// ignore
		}
	}
}
