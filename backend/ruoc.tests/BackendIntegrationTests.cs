using FreeSql;
using ruoc.common.constant;
using ruoc.common.entity;
using ruoc.common.exception.user;
using ruoc.sys.bo;
using ruoc.sys.entity.db;
using ruoc.sys.init;
using ruoc.sys.vo;
using Xunit;
using BC = BCrypt.Net.BCrypt;

namespace ruoc.tests;

/// <summary>
/// 登录、权限、用户 CRUD 的后端集成测试（真实 SQLite + 本地 Redis）。
/// 需要本机 127.0.0.1:6379 上的 Redis（密码见 <see cref="BackendIntegrationFixture.RedisUrl"/>），
/// 检测不到 Redis 时所有用例自动跳过（便于 CI 环境运行）。
/// </summary>
public class BackendIntegrationTests(BackendIntegrationFixture fixture) : IClassFixture<BackendIntegrationFixture>
{
	private static string Unique(string prefix) => prefix + "_" + Guid.NewGuid().ToString("N")[..8];

	// ---------------- 登录 ----------------

	[RedisFact]
	public async Task AdminLogin_ReturnsToken_WithSuperAdminPermissions_AndOnlineIndex()
	{
		var token = await fixture.LoginAsync(SysSeedData.AdminUserName, SysSeedData.AdminPlainPassword);
		Assert.False(string.IsNullOrWhiteSpace(token));

		fixture.SetToken(token);
		var loginUser = await fixture.LoginService.GetLoginUser();
		Assert.NotNull(loginUser);
		Assert.Equal(SystemConstants.SUPER_ADMIN_USER_ID, loginUser!.UserId);
		Assert.True(loginUser.IsSuperAdmin());
		Assert.True(await fixture.LoginService.CheckPermissions("system:user:list"));
		Assert.True(await fixture.LoginService.CheckRoles(SystemConstants.SUPER_ADMIN_ROLE_KEY));

		// 在线会话独立索引：登录后 token 出现在 online_tokens 集合中，且在线设备列表能查到
		Assert.True(await fixture.Redis.SIsMemberAsync(GlobalConstants.ONLINE_TOKEN_SET_KEY, token));
		var myDevices = await fixture.OnlineService.SelectMyOnlineList();
		Assert.NotNull(myDevices);
		Assert.Contains(myDevices!, d => d.TokenId == token);
	}

	[RedisFact]
	public async Task WrongPassword_IncrementsAtomicCounter_AndSuccessClearsIt()
	{
		var userName = Unique("it_wrongpwd");
		const string password = "Init#2026!aB";
		await fixture.CreateUserAsync(userName, password);

		fixture.SetToken(null);
		var ex = await Assert.ThrowsAsync<UserException>(() => fixture.LoginService.login(new LoginBody
		{
			username = userName,
			password = "bad-password",
			clientId = BackendIntegrationFixture.PcClientId
		}));
		Assert.Contains("user.password.not.match", ex.BuildMessage());

		// Redis 中的错误计数已原子累加
		var count = await fixture.Redis.GetAsync(GlobalConstants.PWD_ERR_CNT_KEY + userName);
		Assert.Equal("1", count);

		// 登录成功会清零计数
		var token = await fixture.LoginAsync(userName, password);
		Assert.False(string.IsNullOrWhiteSpace(token));
		Assert.Null(await fixture.Redis.GetAsync(GlobalConstants.PWD_ERR_CNT_KEY + userName));
	}

	[RedisFact]
	public async Task Login_IsLocked_AfterMaxRetries_UntilUnlocked()
	{
		var userName = Unique("it_lock");
		const string password = "Init#2026!aB";
		await fixture.CreateUserAsync(userName, password);

		var originalMax = fixture.PasswordProperties.MaxRetryCount;
		fixture.PasswordProperties.MaxRetryCount = 2;
		try
		{
			for (var i = 0; i < 2; i++)
			{
				fixture.SetToken(null);
				await Assert.ThrowsAsync<UserException>(() => fixture.LoginService.login(new LoginBody
				{
					username = userName,
					password = "wrong",
					clientId = BackendIntegrationFixture.PcClientId
				}));
			}

			// 达到上限后即使密码正确也被拒绝
			fixture.SetToken(null);
			var ex = await Assert.ThrowsAsync<UserException>(() => fixture.LoginService.login(new LoginBody
			{
				username = userName,
				password = password,
				clientId = BackendIntegrationFixture.PcClientId
			}));
			Assert.Contains("user.password.retry.limit.exceed", ex.BuildMessage());

			// 解锁后可正常登录
			await fixture.LoginService.ClearPasswordErrorCount(userName);
			var token = await fixture.LoginAsync(userName, password);
			Assert.False(string.IsNullOrWhiteSpace(token));
		}
		finally
		{
			fixture.PasswordProperties.MaxRetryCount = originalMax;
		}
	}

	[RedisFact]
	public async Task DisabledUser_TokenIsInvalidated_AndLoginIsBlocked()
	{
		var userName = Unique("it_disabled");
		const string password = "Init#2026!aB";
		var userId = await fixture.CreateUserAsync(userName, password);

		var token = await fixture.LoginAsync(userName, password);
		fixture.SetToken(token);
		Assert.NotNull(await fixture.LoginService.GetLoginUser());

		// 管理员停用账号：清理 token 与状态缓存
		fixture.SetToken(null);
		await fixture.UserService.UpdateUserStatus(userId, SystemConstants.DISABLE);

		fixture.SetToken(token);
		Assert.Null(await fixture.LoginService.GetLoginUser());
		Assert.Null(await fixture.LoginService.GetLoginUserByToken(token));

		fixture.SetToken(null);
		var ex = await Assert.ThrowsAsync<UserException>(() => fixture.LoginService.login(new LoginBody
		{
			username = userName,
			password = password,
			clientId = BackendIntegrationFixture.PcClientId
		}));
		Assert.Contains("user.blocked", ex.BuildMessage());
	}

	// ---------------- 权限 ----------------

	[RedisFact]
	public async Task RoleMenus_DeterminePermissionAndRoleChecks()
	{
		var menu = (await fixture.Fsql.Select<TSysMenu>()
			.Where(x => x.Perms == "system:user:list")
			.FirstAsync())!;
		Assert.NotNull(menu);

		var roleKey = Unique("it_role");
		var roleId = await fixture.CreateRoleAsync(roleKey, "IT角色" + roleKey, [menu.MenuId]);

		var userName = Unique("it_perm");
		const string password = "Init#2026!aB";
		await fixture.CreateUserAsync(userName, password, roleIds: [roleId]);

		var token = await fixture.LoginAsync(userName, password);
		fixture.SetToken(token);
		var loginUser = await fixture.LoginService.GetLoginUser();
		Assert.NotNull(loginUser);
		Assert.False(loginUser!.IsSuperAdmin());

		Assert.True(await fixture.LoginService.CheckPermissions("system:user:list"));
		Assert.False(await fixture.LoginService.CheckPermissions("system:role:remove"));
		Assert.True(await fixture.LoginService.CheckRoles(roleKey));
		Assert.False(await fixture.LoginService.CheckRoles(SystemConstants.SUPER_ADMIN_ROLE_KEY));
	}

	[RedisFact]
	public async Task RemovingRoleFromUser_InvalidatesExistingSession()
	{
		var roleKey = Unique("it_role2");
		var roleId = await fixture.CreateRoleAsync(roleKey, "IT角色" + roleKey, []);
		var userName = Unique("it_perm2");
		const string password = "Init#2026!aB";
		var userId = await fixture.CreateUserAsync(userName, password, roleIds: [roleId]);

		var token = await fixture.LoginAsync(userName, password);
		fixture.SetToken(token);
		Assert.True(await fixture.LoginService.CheckRoles(roleKey));

		// 重新授权角色（清空角色）后旧会话失效
		fixture.SetToken(null);
		await fixture.UserService.InsertUserAuth(userId, []);
		fixture.SetToken(token);
		Assert.Null(await fixture.LoginService.GetLoginUser());
	}

	// ---------------- 用户 CRUD ----------------

	[RedisFact]
	public async Task UserCrud_CreateReadUpdateResetDelete()
	{
		fixture.SetToken(null);
		var userName = Unique("it_crud");
		const string password = "Init#2026!aB";
		var userId = await fixture.CreateUserAsync(userName, password, roleIds: [SystemConstants.SUPER_ADMIN_ROLE_ID]);

		// 读取
		fixture.SetToken(null);
		var created = await fixture.UserService.SelectUserByUserName(userName);
		Assert.NotNull(created);
		Assert.Equal(userId, created!.UserId);
		Assert.Equal(userName, created.UserName);
		Assert.False(await fixture.UserService.CheckUserNameUnique(new SysUserBo { UserName = userName }));
		Assert.True(await fixture.UserService.CheckUserNameUnique(new SysUserBo { UserId = userId, UserName = userName }));

		// 关联表写入：用户-角色
		var roleCount = await fixture.Fsql.Select<TSysUserRole>().Where(x => x.UserId == userId).CountAsync();
		Assert.Equal(1, roleCount);

		// 修改
		var newNick = "IT昵称_" + Guid.NewGuid().ToString("N")[..6];
		var updateBo = new SysUserBo
		{
			UserId = userId,
			UserName = userName,
			NickName = newNick,
			DeptId = SystemConstants.DEFAULT_DEPT_ID,
			Status = SystemConstants.NORMAL,
			RoleIds = [],
			PostIds = []
		};
		Assert.Equal(1, await fixture.UserService.UpdateUser(updateBo));

		fixture.SetToken(null);
		var updated = await fixture.UserService.SelectUserById(userId);
		Assert.Equal(newNick, updated!.NickName);
		Assert.Equal(0, await fixture.Fsql.Select<TSysUserRole>().Where(x => x.UserId == userId).CountAsync());

		// 重置密码：旧 token 失效，旧密码不可登录，新密码可登录
		var oldToken = await fixture.LoginAsync(userName, password);
		Assert.False(string.IsNullOrWhiteSpace(oldToken));

		fixture.SetToken(null);
		const string newPassword = "New#2026!zX";
		Assert.Equal(1, await fixture.UserService.ResetUserPwd(userId, BC.HashPassword(newPassword)));

		fixture.SetToken(oldToken);
		Assert.Null(await fixture.LoginService.GetLoginUser());

		fixture.SetToken(null);
		await Assert.ThrowsAsync<UserException>(() => fixture.LoginService.login(new LoginBody
		{
			username = userName,
			password = password,
			clientId = BackendIntegrationFixture.PcClientId
		}));
		var newToken = await fixture.LoginAsync(userName, newPassword);
		Assert.False(string.IsNullOrWhiteSpace(newToken));

		// 删除（逻辑删除）
		fixture.SetToken(null);
		Assert.Equal(1, await fixture.UserService.DeleteUserByIds([userId]));

		fixture.SetToken(null);
		Assert.Null(await fixture.UserService.SelectUserById(userId));
		Assert.Null(await fixture.UserService.SelectUserByUserName(userName));
		Assert.Equal(0, await fixture.Fsql.Select<TSysUserRole>().Where(x => x.UserId == userId).CountAsync());

		var raw = await fixture.Fsql.Select<TSysUser>().Where(x => x.UserId == userId).ToOneAsync();
		Assert.Equal("1", raw!.DelFlag);

		// 删除后用户名可复用
		Assert.True(await fixture.UserService.CheckUserNameUnique(new SysUserBo { UserName = userName }));
		await fixture.CreateUserAsync(userName, password);

		// 已删除账号不能登录
		var deletedName = Unique("it_deleted");
		var deletedId = await fixture.CreateUserAsync(deletedName, password);
		fixture.SetToken(null);
		await fixture.UserService.DeleteUserByIds([deletedId]);
		fixture.SetToken(null);
		var ex = await Assert.ThrowsAsync<UserException>(() => fixture.LoginService.login(new LoginBody
		{
			username = deletedName,
			password = password,
			clientId = BackendIntegrationFixture.PcClientId
		}));
		Assert.Contains("user.not.exists", ex.BuildMessage());
	}
}
