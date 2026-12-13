using SharpBoot.Attributes;
using MapsterMapper;
using Microsoft.AspNetCore.Http;
using sevencat.common;
using ruoyisharp.common.captcha.config;
using ruoyisharp.common.constant;
using ruoyisharp.common.entity;
using ruoyisharp.common.exception.user;
using ruoyisharp.common.security;
using ruoyisharp.common.security.config;
using ruoyisharp.common.util;
using ruoyisharp.sys.dto;
using ruoyisharp.sys.entity;
using ruoyisharp.sys.entity.db;
using ruoyisharp.sys.util;
using ruoyisharp.sys.vo;
using ZiggyCreatures.Caching.Fusion;
using BC = BCrypt.Net.BCrypt;

namespace ruoyisharp.sys.service;

[Component]
public class LoginService(
	IMapper mapper,
	IFreeSql fsql,
	IHttpContextAccessor httpCtxAccessor,
	CaptchaProperties captchaProperties,
	PasswordProperties passwordProperties,
	IFusionCache cache,
	SysPermissionService sysPermissionService,
	SysLoginInfoService loginInfoService) : ILoginService
{
	private static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();

	/// <summary>
	/// 令牌有效期
	/// </summary>
	private static readonly TimeSpan TokenExpire = TimeSpan.FromDays(1);

	/// <summary>
	/// 登录成功提示消息（对应 Java 的 <c>MessageUtils.message("user.login.success")</c>）
	/// </summary>
	private const string LOGIN_SUCCESS_MESSAGE = "登录成功";

	public async Task<LoginVo> login(LoginBody loginBody)
	{
		var username = loginBody.username;
		var pwd = loginBody.password;
		try
		{
			// 校验码校验：对应 Java 的 validateCaptcha
			if (captchaProperties.Enabled)
			{
				await ValidateCaptcha(username, loginBody.code, loginBody.uuid);
			}

			var dbuser = await fsql.Select<TSysUser>()
				.Where(x => x.UserName == username)
				.FirstAsync();
			if (dbuser == null)
			{
				Log.Info("登录用户{0}不存在", username);
				throw new UserException("user.not.exists", username);
			}

			if (dbuser.Status == SystemConstants.DISABLE)
			{
				Log.Info("登录用户：{0} 已被停用.", username);
				throw new UserException("user.blocked", username);
			}

			// 密码错误次数超限校验（对应 Java 的 SysPasswordService.validate）。
			// 必须先于密码校验：达到上限后即使密码正确也不允许登录，需管理员「解锁」。
			var retryCount = await GetPasswordErrorCount(username);
			if (retryCount >= passwordProperties.MaxRetryCount)
			{
				Log.Info("登录用户：{0} 密码错误次数已达上限 {1}，账号已锁定.", username, passwordProperties.MaxRetryCount);
				throw new UserException("user.password.retry.limit.exceed", passwordProperties.MaxRetryCount);
			}

			if (!BC.Verify(pwd, dbuser.Password))
			{
				// 密码错误：累加计数后抛出「密码不正确」，而不是「次数超限」
				await SetPasswordErrorCount(username, retryCount + 1);
				Log.Info("登录用户：{0} 密码错误，当前错误次数 {1}/{2}.", username, retryCount + 1,
					passwordProperties.MaxRetryCount);
				throw new UserException("user.password.not.match", username);
			}

			// 登录成功，清除该账号的密码错误计数
			await ClearPasswordErrorCount(username);

			var loginUser = await BuildLoginUser(dbuser);
			var token = Guid.NewGuid().ToString("N");
			loginUser.Token = token;
			FillLoginInfo(loginUser, loginBody.clientId);
			var cachekey = GlobalConstants.USER_TOKEN_KEY + token;
			await cache.SetAsync(cachekey, loginUser, x => x.SetDuration(TokenExpire));

			// 对应 Java 的 AsyncFactory.recordLogininfor(LOGIN_SUCCESS) 与 UserLoginSuccessListener 写回最近登录信息
			await loginInfoService.RecordLoginInfo(username, loginBody.clientId, SystemConstants.NORMAL,
				LOGIN_SUCCESS_MESSAGE, loginUser);
			await UpdateLastLoginInfo(dbuser.UserId, loginUser);

			var loginVo = new LoginVo();
			loginVo.AccessToken = token;
			loginVo.expireqIn = (long)TokenExpire.TotalSeconds;
			loginVo.ClientId = loginBody.clientId;
			return loginVo;
		}
		catch (UserException ex)
		{
			// 对应 Java 的 AsyncFactory.recordLogininfor(LOGIN_FAIL)：
			// 失败时尚未构建登录用户，终端信息由服务内部直接从请求上下文取
			await loginInfoService.RecordLoginInfo(username, loginBody.clientId, SystemConstants.DISABLE,
				ex.BuildMessage());
			throw;
		}
	}

	/// <summary>
	/// 构造密码错误次数缓存 key（对应 Java 的 <c>CacheNames.PWD_ERR_CNT_KEY + userName</c>）
	/// </summary>
	/// <param name="userName">登录账号</param>
	/// <returns>缓存 key</returns>
	private static string BuildPasswordErrorKey(string userName)
	{
		return GlobalConstants.PWD_ERR_CNT_KEY + userName;
	}

	/// <summary>
	/// 读取账号当前的密码错误次数，无记录时返回 0
	/// </summary>
	/// <param name="userName">登录账号</param>
	/// <returns>已累计的错误次数</returns>
	private async Task<int> GetPasswordErrorCount(string userName)
	{
		var count = await cache.GetOrDefaultAsync<int>(BuildPasswordErrorKey(userName));
		return count < 0 ? 0 : count;
	}

	/// <summary>
	/// 写入账号的密码错误次数
	/// </summary>
	/// <param name="userName">登录账号</param>
	/// <param name="count">错误次数</param>
	private async Task SetPasswordErrorCount(string userName, int count)
	{
		await cache.SetAsync(BuildPasswordErrorKey(userName), count);
	}

	/// <summary>
	/// 清除账号的密码错误次数（登录成功或管理员解锁时调用）
	/// </summary>
	/// <param name="userName">登录账号</param>
	public async Task ClearPasswordErrorCount(string userName)
	{
		if (userName.IsNullOrWhiteSpace())
		{
			return;
		}

		await cache.RemoveAsync(BuildPasswordErrorKey(userName));
	}

	/// <summary>
	/// 更新用户最近登录信息（对应 Java 的 <c>UserLoginSuccessListener</c> 中写回 sys_user 的部分）
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <param name="loginUser">登录用户</param>
	private async Task UpdateLastLoginInfo(long userId, LoginUser loginUser)
	{
		await fsql.Update<TSysUser>()
			.Set(x => x.LoginIp, loginUser.Ipaddr)
			.Set(x => x.LoginDate, DateTime.Now)
			.Where(x => x.UserId == userId)
			.ExecuteAffrowsAsync();
	}

	/// <summary>
	/// 补充登录终端信息（对应 Java 的 <c>LoginHelper.fillRequestContext</c> 与 <c>UserLoginSuccessListener.handleLoginSuccess</c>）。
	/// </summary>
	/// <param name="loginUser">登录用户</param>
	/// <param name="clientId">客户端id</param>
	private void FillLoginInfo(LoginUser loginUser, string clientId)
	{
		var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		loginUser.LoginTime = now;
		loginUser.ExpireTime = now + (long)TokenExpire.TotalMilliseconds;
		// Java 端在线会话的 clientKey 取自登录参数中的客户端id
		loginUser.ClientKey = clientId;
		// TODO Java 端 deviceType 取自 sys_client.device_type，C# 端 SysClient 尚未实现，暂固定为 pc
		loginUser.DeviceType = DeviceType.PC;

		var httpctx = httpCtxAccessor.HttpContext;
		if (httpctx == null)
		{
			return;
		}

		var ip = ServletUtils.GetClientIp(httpctx);
		loginUser.Ipaddr = ip;
		if (ip.IsNotNullOrWhiteSpace())
		{
			loginUser.LoginLocation = AddressUtils.GetRealAddressByIP(ip);
		}

		var (browser, os) = UserAgentUtils.Parse(ServletUtils.GetUserAgent(httpctx));
		loginUser.Browser = browser;
		loginUser.Os = os;
	}


	private const string TokenHttpKey = "token_in_http";

	public async Task<LoginUser> GetLoginUser()
	{
		var httpctx = httpCtxAccessor.HttpContext;
		if (httpctx == null)
			return null;
		return await TryGetLoginModel(httpctx);
	}

	public async Task<LoginUser> TryGetLoginModelFromCache(string token)
	{
		if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
		{
			token = token.AsSpan(7).ToString();
		}

		//从本地cache里拿
		var cachekey = GlobalConstants.USER_TOKEN_KEY + token;
		var getrsp = await cache.GetOrDefaultAsync<LoginUser>(cachekey);
		return getrsp;
	}

	public async Task<LoginUser> TryGetLoginModel(HttpContext httpctx)
	{
		if (httpctx.Items.TryGetValue(TokenHttpKey, out var loginmodel))
		{
			return (LoginUser)loginmodel;
		}

		var token = TryGetToken(httpctx);
		if (string.IsNullOrWhiteSpace(token))
			return null;
		//这里有可能是Bearer
		var ret = await TryGetLoginModelFromCache(token);
		if (ret != null)
		{
			httpctx.Items.Add(TokenHttpKey, ret);
		}

		return ret;
	}

	/// <summary>
	/// 按令牌查询登录用户（供后台线程使用：此时没有 HttpContext，走不了 <see cref="GetLoginUser"/>）
	/// </summary>
	/// <param name="token">访问令牌，允许带 <c>Bearer </c> 前缀</param>
	/// <returns>登录用户；令牌为空或已过期时返回 null</returns>
	public async Task<LoginUser> GetLoginUserByToken(string token)
	{
		if (token.IsNullOrWhiteSpace())
		{
			return null;
		}

		if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
		{
			token = token.AsSpan(7).ToString();
		}

		return await cache.GetOrDefaultAsync<LoginUser>(GlobalConstants.USER_TOKEN_KEY + token);
	}

	public string TryGetToken(HttpContext httpctx)
	{
		if (httpctx.Request.Headers.TryGetValue("authorization", out var values))
		{
			if (values.Count > 0)
				return values.First();
		}

		return null;
	}

	//检查校验码
	private async Task ValidateCaptcha(string username, string code, string uuid)
	{
		var verifyKey = GlobalConstants.CAPTCHA_CODE_KEY + uuid;
		var captcha = await cache.GetOrDefaultAsync<string>(verifyKey);
		await cache.RemoveAsync(verifyKey);
		if (captcha.IsNullOrWhiteSpace())
			throw new CaptchaExpireException();
		// 图片里只有大写字母和数字，用户小写输入也给过
		if (!string.Equals(captcha, code?.Trim(), StringComparison.OrdinalIgnoreCase))
			throw new CaptchaException();
	}

	public async Task<LoginUser> BuildLoginUser(TSysUser dbuser)
	{
		var loginUser = new LoginUser
		{
			UserId = dbuser.UserId,
			DeptId = dbuser.DeptId,
			Username = dbuser.UserName,
			Nickname = dbuser.NickName,
			UserType = dbuser.UserType
		};
		if (loginUser.DeptId != null)
		{
			var dbdept = await fsql.Select<TSysDept>().Where(x => x.DeptId == dbuser.DeptId).FirstAsync();
			if (dbdept != null)
			{
				loginUser.DeptName = dbdept.DeptName;
				loginUser.DeptCategory = dbdept.DeptCategory;
			}
		}

		//角色id
		var dbuserRoles = await fsql.Select<TSysUserRole, TSysRole>()
			.LeftJoin(x => x.t1.RoleId == x.t2.RoleId)
			.Where(x => x.t1.UserId == dbuser.UserId)
			.ToListAsync(x => x.t2);
		// 用户-角色关联指向已删除的角色时，左连接会返回 null 元素，直接投影会抛 NullReferenceException
		var validRoles = dbuserRoles.Where(x => x != null).ToList();
		loginUser.Roles = validRoles.Select(x => new RoleDTO()
		{
			RoleId = x.RoleId,
			RoleKey = x.RoleKey,
			RoleName = x.RoleName,
			DataScope = x.DataScope,
		}).ToList();
		if (loginUser.IsSuperAdmin())
		{
			loginUser.RolePermission = [SystemConstants.SUPER_ADMIN_ROLE_KEY];
		}
		else
		{
			// RoleKey 允许为空，拆分前先兜底 null，避免个别脏数据导致整个登录流程失败
			var subrklist = loginUser.Roles.Select(x => (x.RoleKey ?? string.Empty).Trim().Split(",",
					StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
				.SelectMany(x => x)
				.ToHashSet();
			loginUser.RolePermission = subrklist;
		}

		if (loginUser.IsSuperAdmin())
		{
			loginUser.MenuPermission = ["*:*:*"];
		}
		else
		{
			//从roles里面拉
			var roleids = validRoles.Select(x => x.RoleId).ToList();
			var menuslist = await fsql.Select<TSysRoleMenu, TSysMenu>()
				.LeftJoin(x => x.t1.MenuId == x.t2.MenuId)
				.Where(x => roleids.Contains(x.t1.RoleId))
				.ToListAsync(x => x.t2.Perms);
			// Perms 列可为空，先兜底 null 再 Trim，最后过滤空白值
			loginUser.MenuPermission = menuslist.Select(x => (x ?? string.Empty).Trim())
				.Where(x => x.IsNotNullOrWhiteSpace())
				.ToHashSet();
		}

		// TODO DataScopeRoleMap（角色自定义数据权限映射）目前只有 LoginUser 上的定义，尚无填充与消费逻辑，暂不实现

		var dbposts = await fsql.Select<TSysPost, TSysUserPost>()
			.LeftJoin(x => x.t1.PostId == x.t2.PostId)
			.Where(x => x.t2.UserId == loginUser.UserId)
			.ToListAsync(x => x.t1);
		loginUser.Posts = dbposts.Select(x => x.MapTo<PostDTO>(mapper))
			.ToList();

		return loginUser;
	}

	public LoginUser FastgetLoginUser()
	{
		var httpctx = httpCtxAccessor.HttpContext;
		if (httpctx == null)
			return null;
		if (!httpctx.Items.TryGetValue(TokenHttpKey, out var loginmodel))
		{
			return null;
		}

		var lu = (LoginUser)loginmodel;
		return lu;
	}

	public async Task<long?> GetLoginuid()
	{
		var lu = await GetLoginUser();
		return lu?.UserId;
	}

	public async Task Logout()
	{
		try
		{
			var lu = await GetLoginUser();
			if (lu == null)
			{
				return;
			}

			var token = lu.Token;
			var cachekey = GlobalConstants.USER_TOKEN_KEY + token;
			await cache.RemoveAsync(cachekey);
		}
		catch (Exception ex)
		{
			// ignored
		}
	}

	public async Task<bool> CheckPermissions(string perm)
	{
		var lu = await GetLoginUser();
		if (lu == null)
			return false;
		var permissions = lu.MenuPermission;
		if (lu.IsSuperAdmin())
			return true;
		return permissions.Contains(perm);
	}

	public async Task<bool> CheckRoles(params string[] roles)
	{
		var lu = await GetLoginUser();
		if (lu == null)
			return false;
		if (lu.IsSuperAdmin())
			return true;
		var rolePermissions = lu.RolePermission;
		return roles.Any(role => rolePermissions.Contains(role));
	}
}