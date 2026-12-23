using SharpBoot.Attributes;
using sevencat.common;
using ruoc.common.cache;
using ruoc.common.constant;
using ruoc.common.entity;
using ruoc.sys.dto;
using ZiggyCreatures.Caching.Fusion;

namespace ruoc.sys.service;

/// <summary>
/// 在线用户监控业务层（对应 Java 的 <c>SysUserOnlineController</c> 内联的 RedisUtils / StpUtil 逻辑）
/// </summary>
/// <remarks>
/// Java 端在线会话存放在 Redis 的 <c>online_tokens:{token}</c>（<c>UserOnlineDTO</c>），token 生命周期由 Sa-Token 维护；
/// C# 端登录态存放在 FusionCache 的 <c>global:user_token:{token}</c>（<c>LoginUser</c>），因此对应关系调整为：
/// 1. 会话对象由 <c>UserOnlineDTO</c> 改为 <c>LoginUser</c>，读取后映射为 <c>UserOnlineDTO</c> 返回；
/// 2. 在线列表改为读取 Redis Set <c>global:online_tokens</c>（登录时加入、登出/踢出时移除），不再全库扫描 key；
/// 3. token 是否有效直接以缓存中是否仍存在会话为准（Sa-Token 的 <c>getTokenActiveTimeoutByToken</c> 判断无需实现）；
/// 4. 强退即移除对应的会话缓存与在线索引（对应 Java 的 <c>StpUtil.kickoutByTokenValue</c>）。
/// </remarks>
[Component]
public class SysUserOnlineService(
	IFusionCache cache,
	ICacheClient cacheClient,
	LoginService loginService,
	SseManager sseManager)
{
	/// <summary>
	/// 在线会话缓存 key 前缀
	/// </summary>
	private const string OnlineTokenKey = GlobalConstants.USER_TOKEN_KEY;

	/// <summary>
	/// 在线会话 token 集合（Redis Set）
	/// </summary>
	private const string OnlineTokenSetKey = GlobalConstants.ONLINE_TOKEN_SET_KEY;

	/// <summary>
	/// 获取在线用户监控列表，并按 IP 或用户名条件过滤当前有效会话（对应 Java 的 <c>list</c>）。
	/// </summary>
	/// <param name="ipaddr">IP地址</param>
	/// <param name="userName">用户名</param>
	/// <returns>在线用户列表</returns>
	public async Task<List<UserOnlineDTO>> SelectOnlineList(string ipaddr, string userName)
	{
		var sessions = await GetOnlineSessions();
		IEnumerable<LoginUser> filtered = sessions;
		// 对应 Java 中 ipaddr / userName 同时或单一非空的过滤分支
		if (ipaddr.IsNotNullOrWhiteSpace() && userName.IsNotNullOrWhiteSpace())
		{
			filtered = sessions.Where(x => ipaddr == x.Ipaddr && userName == x.Username);
		}
		else if (ipaddr.IsNotNullOrWhiteSpace())
		{
			filtered = sessions.Where(x => ipaddr == x.Ipaddr);
		}
		else if (userName.IsNotNullOrWhiteSpace())
		{
			filtered = sessions.Where(x => userName == x.Username);
		}

		return ToReversedDtoList(filtered);
	}

	/// <summary>
	/// 获取当前登录用户的在线设备列表，仅返回当前账号仍有效的 token 会话（对应 Java 的 <c>getInfo</c>）。
	/// </summary>
	/// <returns>当前用户在线设备列表；未登录时返回 null（对应 Java 的 NotLoginException）</returns>
	public async Task<List<UserOnlineDTO>> SelectMyOnlineList()
	{
		var loginUser = await loginService.GetLoginUser();
		if (loginUser == null)
		{
			return null;
		}

		// 对应 Java 的 StpUtil.getTokenValueListByLoginId(StpUtil.getLoginIdAsString())
		var loginId = loginUser.GetLoginId();
		var sessions = await GetOnlineSessions();
		return ToReversedDtoList(sessions.Where(x => x.GetLoginId() == loginId));
	}

	/// <summary>
	/// 按 token 强制用户下线，适用于管理员踢除异常会话（对应 Java 的 <c>forceLogout</c>）。
	/// </summary>
	/// <param name="tokenId">token值</param>
	public async Task ForceLogout(string tokenId)
	{
		// 先取出会话，用于定位对应的 SSE 连接后再清除缓存
		var target = await cache.GetOrDefaultAsync<LoginUser>(OnlineTokenKey + tokenId);
		await cache.RemoveAsync(OnlineTokenKey + tokenId);
		await cacheClient.SRemAsync(OnlineTokenSetKey, tokenId);
		if (target?.UserId is long userId)
		{
			// 通知并关闭被强退用户的 SSE 连接
			await sseManager.KickOff(userId, tokenId);
		}
	}

	/// <summary>
	/// 强退当前账号下指定在线设备，避免误踢其他账号的会话（对应 Java 的 <c>remove</c>）。
	/// </summary>
	/// <param name="tokenId">token值</param>
	public async Task RemoveMySelf(string tokenId)
	{
		var loginUser = await loginService.GetLoginUser();
		if (loginUser == null)
		{
			return;
		}

		var target = await cache.GetOrDefaultAsync<LoginUser>(OnlineTokenKey + tokenId);
		if (target == null)
		{
			return;
		}

		// 只有目标会话属于当前登录账号时才允许强退
		if (target.GetLoginId() == loginUser.GetLoginId())
		{
			await cache.RemoveAsync(OnlineTokenKey + tokenId);
			await cacheClient.SRemAsync(OnlineTokenSetKey, tokenId);
			if (target.UserId is long userId)
			{
				// 通知并关闭被强退设备的 SSE 连接
				await sseManager.KickOff(userId, tokenId);
			}
		}
	}

	/// <summary>
	/// 踢出指定用户的全部在线会话：清理 token 缓存并关闭对应的 SSE 连接。
	/// </summary>
	/// <param name="userId">用户ID</param>
	public async Task KickUserAsync(long userId)
	{
		if (userId <= 0)
		{
			return;
		}

		await KickUsersAsync([userId]);
	}

	/// <summary>
	/// 批量踢出多个用户的全部在线会话：清理 token 缓存并关闭对应的 SSE 连接。
	/// </summary>
	/// <param name="userIds">用户ID集合</param>
	public async Task KickUsersAsync(IEnumerable<long> userIds)
	{
		if (userIds == null)
		{
			return;
		}

		var ids = userIds.Where(x => x > 0).Distinct().ToHashSet();
		if (ids.Count == 0)
		{
			return;
		}

		var entries = await GetOnlineSessionEntriesAsync();
		foreach (var (token, session) in entries)
		{
			if (session.UserId is long uid && ids.Contains(uid))
			{
				await cache.RemoveAsync(OnlineTokenKey + token);
				await cacheClient.SRemAsync(OnlineTokenSetKey, token);
			}
		}

		foreach (var id in ids)
		{
			await sseManager.KickOffAll(id);
		}
	}

	/// <summary>
	/// 清理指定用户的账号状态缓存（用户状态变更 / 删除后调用，下次登录态校验会重新读库）
	/// </summary>
	/// <param name="userId">用户ID</param>
	public async Task InvalidateUserStatusCacheAsync(long userId)
	{
		if (userId <= 0)
		{
			return;
		}

		await cacheClient.DelAsync(GlobalConstants.USER_STATUS_KEY + userId);
	}

	/// <summary>
	/// 踢出全部在线会话（菜单等全局权限数据变更后调用）。
	/// </summary>
	public async Task KickAllAsync()
	{
		var entries = await GetOnlineSessionEntriesAsync();
		if (entries.Count == 0)
		{
			return;
		}

		foreach (var (token, _) in entries)
		{
			await cache.RemoveAsync(OnlineTokenKey + token);
		}

		await cacheClient.DelAsync(OnlineTokenSetKey);

		foreach (var userId in entries
			         .Where(x => x.User.UserId.HasValue)
			         .Select(x => x.User.UserId.Value)
			         .Distinct())
		{
			await sseManager.KickOffAll(userId);
		}
	}

	/// <summary>
	/// 获取在线会话列表
	/// </summary>
	/// <returns>仍有效的登录会话列表</returns>
	private async Task<List<LoginUser>> GetOnlineSessions()
	{
		var entries = await GetOnlineSessionEntriesAsync();
		return entries.Select(x => x.User).ToList();
	}

	/// <summary>
	/// 从在线会话索引（Redis Set）取回仍有效的「token + 登录会话」条目，并顺带剔除已过期的 token。
	/// </summary>
	private async Task<List<(string Token, LoginUser User)>> GetOnlineSessionEntriesAsync()
	{
		var tokens = await cacheClient.SMembersAsync(OnlineTokenSetKey);
		if (tokens == null || tokens.Length == 0)
		{
			return [];
		}

		var tasks = tokens.Select(async token =>
		{
			if (token.IsNullOrWhiteSpace())
			{
				return ((string Token, LoginUser User)?)null;
			}

			var session = await cache.GetOrDefaultAsync<LoginUser>(OnlineTokenKey + token);
			return session == null ? null : (token, session);
		});
		var sessions = await Task.WhenAll(tasks);

		var result = new List<(string Token, LoginUser User)>();
		var expiredTokens = new List<string>();
		for (var i = 0; i < sessions.Length; i++)
		{
			if (sessions[i].HasValue)
			{
				result.Add(sessions[i].Value);
			}
			else if (tokens[i].IsNotNullOrWhiteSpace())
			{
				expiredTokens.Add(tokens[i]);
			}
		}

		// 清理索引里已过期的 token（用户登出/过期后 token 缓存被删除，但集合成员需显式移除）
		if (expiredTokens.Count > 0)
		{
			await cacheClient.SRemAsync(OnlineTokenSetKey, expiredTokens.ToArray());
		}

		return result;
	}

	/// <summary>
	/// 将登录会话映射为在线信息并反转顺序（对应 Java 的 <c>BeanUtil.copyToList</c> + <c>Collections.reverse</c>）。
	/// </summary>
	/// <param name="sessions">登录会话集合</param>
	/// <returns>在线信息列表</returns>
	private static List<UserOnlineDTO> ToReversedDtoList(IEnumerable<LoginUser> sessions)
	{
		var list = sessions.Select(ToDto).ToList();
		// Java 端对列表做了 reverse（后登录的排前面）
		list.Reverse();
		return list;
	}

	/// <summary>
	/// 登录会话转在线信息对象（对应 Java 的 <c>BeanUtil.copyToList(userOnlineDTOList, SysUserOnline.class)</c>）。
	/// </summary>
	/// <param name="user">登录会话</param>
	/// <returns>在线信息对象</returns>
	private static UserOnlineDTO ToDto(LoginUser user)
	{
		return new UserOnlineDTO
		{
			TokenId = user.Token,
			DeptName = user.DeptName,
			UserName = user.Username,
			ClientKey = user.ClientKey,
			DeviceType = user.DeviceType,
			Ipaddr = user.Ipaddr,
			LoginLocation = user.LoginLocation,
			Browser = user.Browser,
			Os = user.Os,
			LoginTime = user.LoginTime,
		};
	}
}
