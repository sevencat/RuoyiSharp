using System.Text;
using SharpBoot.Attributes;
using FreeSql;
using ruoc.common.mapping;
using sevencat.common;
using ruoc.common.constant;
using ruoc.common.db.util;
using ruoc.common.entity;
using ruoc.common.excel;
using ruoc.common.exception;
using ruoc.common.security;
using ruoc.common.util;
using ruoc.sys.bo;
using ruoc.sys.entity.db;
using ruoc.sys.vo;

namespace ruoc.sys.service;

/// <summary>
/// 用户信息业务层（对应 Java 的 <c>SysUserServiceImpl</c>）
/// </summary>
[Component]
public partial class SysUserService(
	IFreeSql fsql,
	IObjectMapper mapper,
	LoginService loginService,
	SysUserOnlineService onlineService,
	SysDeptService deptService,
	SysRoleService roleService,
	SysConfigService configService,
	ExcelDictFormatConverter dictFormatConverter,
	IPasswordHasher passwordHasher)
{
	/// <summary>
	/// 删除标志（0代表存在 1代表删除），对应 Java 实体字段上的 <c>@TableLogic</c> 逻辑删除
	/// </summary>
	private const string DEL_FLAG_DELETED = "1";

	/// <summary>
	/// 分页查询用户列表（对应 Java 的 <c>selectPageUserList</c>）
	/// </summary>
	/// <param name="user">用户查询条件</param>
	/// <param name="pageQuery">分页参数</param>
	/// <returns>用户分页列表（已回填部门名称）</returns>
	public async Task<PageResult<SysUserVo>> SelectPageUserList(SysUserBo user, PageQuery2 pageQuery)
	{
		var result = (await BuildUserQuery(user, pageQuery).ToPage(pageQuery)).MapTo<SysUserVo>(mapper);
		await FillDeptName(result.Rows);
		return result;
	}

	/// <summary>
	/// 根据条件查询用户导出列表（对应 Java 的 <c>selectUserExportList</c>）
	/// </summary>
	/// <param name="user">用户查询条件</param>
	/// <returns>用户导出列表</returns>
	public async Task<List<SysUserExportVo>> SelectUserExportList(SysUserBo user)
	{
		// 对应 Java：deptId 不为空时先取出部门及其所有子部门ID
		List<long> deptIds = null;
		if (user.DeptId.HasValue)
		{
			deptIds = await deptService.SelectDeptAndChildById(user.DeptId.Value);
		}

		// 对应 Java 的 selectUserExportList 自定义 SQL：注意其条件比列表查询少，
		// 只有 userName / nickName / status / phoneNumber / createTime / deptIds（del_flag 由 @TableLogic 隐式追加）
		var q = fsql.Select<TSysUser>()
			.Where(x => x.DelFlag == SystemConstants.NORMAL)
			.WhereLike(user.UserName, x => x.UserName)
			.WhereLike(user.NickName, x => x.NickName)
			.WhereHasTextEq(user.Status, x => x.Status)
			.WhereLike(user.PhoneNumber, x => x.PhoneNumber)
			.WhereTimeRange(user.Params, x => x.CreateTime);

		if (deptIds is { Count: > 0 })
		{
			var ids = deptIds.Select(id => (long?)id).ToList();
			q = q.Where(x => ids.Contains(x.DeptId));
		}

		var users = await q.OrderBy(x => x.UserId).ToListAsync();
		var result = users.MapTo<List<SysUserExportVo>>(mapper);

		// 部门名称：对应 Java 的 DeptExcelConverter，按部门ID转换为「父级/子级」全路径名称
		var deptNames = await deptService.SelectDeptPathNames();
		for (var i = 0; i < users.Count; i++)
		{
			if (users[i].DeptId.HasValue && deptNames.TryGetValue(users[i].DeptId.Value, out var deptName))
			{
				result[i].DeptName = deptName;
			}
		}

		// 部门负责人：对应 Java 的 left join sys_user u1 on u1.user_id = d.leader
		await FillLeaderName(users, result);

		// 字典转换：用户性别 / 账号状态（对应 Java 的 @ExcelDictFormat 转换器）
		await dictFormatConverter.ToExcelData(result);
		return result;
	}

	/// <summary>
	/// 根据用户ID查询用户信息（对应 Java 的 <c>selectUserById</c>）
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <returns>用户信息（含角色列表），不存在时返回 null</returns>
	// Java 原注解 @Cacheable(cacheNames = CacheNames.SYS_USER_NAME)：C# 端暂无该缓存，未实现
	public async Task<SysUserVo> SelectUserById(long userId)
	{
		var user = await fsql.Select<TSysUser>()
			.Where(x => x.DelFlag == SystemConstants.NORMAL)
			.Where(x => x.UserId == userId)
			.ToOneAsync();
		if (user == null)
		{
			return null;
		}

		var vo = user.MapTo<SysUserVo>(mapper);
		vo.Roles = await roleService.SelectRolesByUserId(userId);
		vo.AvatarUrl = await SelectAvatarUrl(vo.Avatar);
		return vo;
	}

	/// <summary>
	/// 按头像 OSS 主键回填头像访问地址（对应 Java 的 <c>@Translation(type = TransConstant.OSS_ID_TO_URL, mapper = "avatar")</c>）
	/// </summary>
	/// <param name="avatarOssId">头像对应的 oss 主键，为空时表示未设置头像</param>
	/// <returns>头像访问地址；未设置或对象已删除时返回 null</returns>
	private async Task<string> SelectAvatarUrl(long? avatarOssId)
	{
		if (!avatarOssId.HasValue)
		{
			return null;
		}

		var oss = await fsql.Select<TSysOss>()
			.Where(x => x.OssId == avatarOssId.Value)
			.FirstAsync();
		return oss?.Url;
	}

	/// <summary>
	/// 通过用户账号查询用户信息（对应 Java 的 <c>selectUserByUserName</c>）
	/// </summary>
	/// <param name="userName">用户账号</param>
	/// <returns>用户信息（含角色列表），不存在时返回 null</returns>
	// Java 原注解 @Cacheable(cacheNames = CacheNames.SYS_USER_NAME)：C# 端暂无该缓存，未实现
	public async Task<SysUserVo> SelectUserByUserName(string userName)
	{
		var user = await fsql.Select<TSysUser>()
			.Where(x => x.DelFlag == SystemConstants.NORMAL)
			.Where(x => x.UserName == userName)
			.ToOneAsync();
		if (user == null)
		{
			return null;
		}

		var vo = user.MapTo<SysUserVo>(mapper);
		vo.Roles = await roleService.SelectRolesByUserId(user.UserId);
		return vo;
	}

	/// <summary>
	/// 查询用户所属角色组（对应 Java 的 <c>selectUserRoleGroup</c>）
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <returns>角色名称按「,」拼接的字符串，无角色时返回空串</returns>
	public async Task<string> SelectUserRoleGroup(long userId)
	{
		var list = await roleService.SelectRolesByUserId(userId);
		if (list.Count == 0)
		{
			return string.Empty;
		}

		// 对应 Java 的 StreamUtils.join(list, SysRoleVo::getRoleName)：以 "," 拼接并过滤 null
		return string.Join(",", list.Select(x => x.RoleName).Where(name => name != null));
	}

	/// <summary>
	/// 查询用户所属岗位组（对应 Java 的 <c>selectUserPostGroup</c>）
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <returns>岗位名称按「,」拼接的字符串，无岗位时返回空串</returns>
	public async Task<string> SelectUserPostGroup(long userId)
	{
		// 对应 Java 的 postMapper.selectPostsByUserId：
		// sys_user_post 左连 sys_post 取 post_name；MyBatis-Plus 的 @TableLogic 会附加 del_flag = '0'
		var postNames = await fsql.Select<TSysUserPost, TSysPost>()
			.LeftJoin(x => x.t1.PostId == x.t2.PostId)
			.Where(x => x.t1.UserId == userId)
			.Where(x => x.t2.DelFlag == SystemConstants.NORMAL)
			.ToListAsync(x => x.t2.PostName);

		if (postNames.Count == 0)
		{
			return string.Empty;
		}

		// 对应 Java 的 StreamUtils.join(list, SysPostVo::getPostName)
		return string.Join(",", postNames.Where(name => name != null));
	}

	/// <summary>
	/// 根据用户ID列表和部门ID查询用户基础信息（对应 Java 的 <c>selectUserByIds</c>）
	/// </summary>
	/// <param name="userIds">用户ID列表，为空时不过滤</param>
	/// <param name="deptId">部门ID，为空时不过滤</param>
	/// <returns>用户基础信息列表</returns>
	public async Task<List<SysUserVo>> SelectUserByIds(List<long> userIds, long? deptId)
	{
		// 对应 Java 的 selectUserByIds：status = '0'，userIds / deptId 判空匹配，按 user_id 排序
		var q = fsql.Select<TSysUser>()
			.Where(x => x.DelFlag == SystemConstants.NORMAL)
			.WhereHasTextEq(SystemConstants.NORMAL, x => x.Status)
			.WhereNotNullEq(deptId, x => x.DeptId);

		if (userIds is { Count: > 0 })
		{
			q = q.Where(x => userIds.Contains(x.UserId));
		}

		var users = await q.OrderBy(x => x.UserId).ToListAsync();
		return users.MapTo<List<SysUserVo>>(mapper);
	}

	/// <summary>
	/// 查询指定部门下的全部用户（对应 Java 的 <c>selectUserListByDept</c>）
	/// </summary>
	/// <param name="deptId">部门ID</param>
	/// <returns>用户列表</returns>
	public async Task<List<SysUserVo>> SelectUserListByDept(long deptId)
	{
		var users = await fsql.Select<TSysUser>()
			.Where(x => x.DelFlag == SystemConstants.NORMAL)
			.Where(x => x.DeptId == deptId)
			.ToListAsync();

		return users.MapTo<List<SysUserVo>>(mapper);
	}

	/// <summary>
	/// 查询角色已分配的用户列表（对应 Java 的 <c>selectAllocatedList</c>）
	/// </summary>
	/// <param name="user">用户查询条件（需包含 roleId）</param>
	/// <param name="pageQuery">分页参数</param>
	/// <returns>用户分页列表（已回填部门名称）</returns>
	public async Task<PageResult<SysUserVo>> SelectAllocatedList(SysUserBo user, PageQuery2 pageQuery)
	{
		var q = BuildUserRoleJoinQuery(user, pageQuery);

		// 对应 Java 的 eq("r", SysRole::getRoleId, user.getRoleId())
		if (user.RoleId.HasValue)
		{
			var roleUserIds = await SelectUserIdsByRoleId(user.RoleId);
			q = roleUserIds.Count == 0 ? q.Where(x => false) : q.Where(x => roleUserIds.Contains(x.UserId));
		}

		var result = (await q.ToPage(pageQuery)).MapTo<SysUserVo>(mapper);
		await FillDeptName(result.Rows);
		return result;
	}

	/// <summary>
	/// 查询角色未分配的用户列表（对应 Java 的 <c>selectUnallocatedList</c>）
	/// </summary>
	/// <param name="user">用户查询条件（需包含 roleId）</param>
	/// <param name="pageQuery">分页参数</param>
	/// <returns>用户分页列表（已回填部门名称）</returns>
	public async Task<PageResult<SysUserVo>> SelectUnallocatedList(SysUserBo user, PageQuery2 pageQuery)
	{
		var roleUserIds = await SelectUserIdsByRoleId(user.RoleId);
		var q = BuildUserRoleJoinQuery(user, pageQuery);

		// 对应 Java 的 notIn(SysUser::getUserId, userIds)
		if (roleUserIds.Count > 0)
		{
			q = q.Where(x => !roleUserIds.Contains(x.UserId));
		}

		var result = (await q.ToPage(pageQuery)).MapTo<SysUserVo>(mapper);
		await FillDeptName(result.Rows);
		return result;
	}

	/// <summary>
	/// 查询角色已关联的用户ID列表（对应 Java 的 <c>SysUserMapper.selectUserIdsByRoleId</c>）
	/// </summary>
	/// <param name="roleId">角色ID</param>
	/// <returns>用户ID列表</returns>
	public async Task<List<long>> SelectUserIdsByRoleId(long? roleId)
	{
		if (!roleId.HasValue)
		{
			return [];
		}

		return await fsql.Select<TSysUserRole>()
			.Where(r => r.RoleId == roleId.Value)
			.ToListAsync(r => r.UserId);
	}

	/// <summary>
	/// 校验用户账号是否唯一（对应 Java 的 <c>checkUserNameUnique</c>）
	/// </summary>
	/// <param name="user">用户信息</param>
	/// <returns>true 唯一 false 不唯一</returns>
	public async Task<bool> CheckUserNameUnique(SysUserBo user)
	{
		var exist = await fsql.Select<TSysUser>()
			.Where(x => x.DelFlag == SystemConstants.NORMAL)
			.Where(x => x.UserName == user.UserName)
			.WhereIf(user.UserId.HasValue, x => x.UserId != user.UserId)
			.AnyAsync();

		return !exist;
	}

	/// <summary>
	/// 校验手机号码是否唯一（对应 Java 的 <c>checkPhoneUnique</c>）
	/// </summary>
	/// <param name="user">用户信息</param>
	/// <returns>true 唯一 false 不唯一</returns>
	public async Task<bool> CheckPhoneUnique(SysUserBo user)
	{
		var exist = await fsql.Select<TSysUser>()
			.Where(x => x.DelFlag == SystemConstants.NORMAL)
			.Where(x => x.PhoneNumber == user.PhoneNumber)
			.WhereIf(user.UserId.HasValue, x => x.UserId != user.UserId)
			.AnyAsync();

		return !exist;
	}

	/// <summary>
	/// 校验邮箱是否唯一（对应 Java 的 <c>checkEmailUnique</c>）
	/// </summary>
	/// <param name="user">用户信息</param>
	/// <returns>true 唯一 false 不唯一</returns>
	public async Task<bool> CheckEmailUnique(SysUserBo user)
	{
		var exist = await fsql.Select<TSysUser>()
			.Where(x => x.DelFlag == SystemConstants.NORMAL)
			.Where(x => x.Email == user.Email)
			.WhereIf(user.UserId.HasValue, x => x.UserId != user.UserId)
			.AnyAsync();

		return !exist;
	}

	/// <summary>
	/// 校验用户是否允许操作（对应 Java 的 <c>checkUserAllowed</c>）
	/// </summary>
	/// <param name="userId">用户ID</param>
	public void CheckUserAllowed(long? userId)
	{
		if (userId.HasValue && userId.Value == SystemConstants.SUPER_ADMIN_USER_ID)
		{
			throw new ServiceException("不允许操作超级管理员用户");
		}
	}

	/// <summary>
	/// 校验用户是否有数据权限（对应 Java 的 <c>checkUserDataScope</c>）
	/// </summary>
	/// <param name="userId">用户ID</param>
	public async Task CheckUserDataScope(long? userId)
	{
		if (!userId.HasValue)
		{
			return;
		}

		var loginUser = await loginService.GetLoginUser();
		if (loginUser != null && loginUser.IsSuperAdmin())
		{
			return;
		}

		// Java 通过 DataPermissionHelper 在 countUserById 上套用户数据权限；C# 端 TSysUser 已标 [DataScope]，
		// 查询会经全局数据权限过滤器自动附加当前用户的数据范围条件
		if (!await fsql.Select<TSysUser>()
			    .Where(x => x.DelFlag == SystemConstants.NORMAL)
			    .Where(x => x.UserId == userId.Value)
			    .AnyAsync())
		{
			throw new ServiceException("没有权限访问用户数据！");
		}
	}

	/// <summary>
	/// 新增用户（对应 Java 的 <c>insertUser</c>）
	/// </summary>
	/// <param name="user">用户信息</param>
	/// <returns>影响行数</returns>
	public async Task<int> InsertUser(SysUserBo user)
	{
		var sysUser = user.MapTo<TSysUser>(mapper);
		// 对应 Java 的 InjectionMetaObjectHandler 自动填充创建人
		// 事务体内不能出现 await，先把登录人查出来
		var loginUid = await loginService.GetLoginuid();
		sysUser.CreateBy ??= loginUid;

		// 用户主体、用户-岗位、用户-角色三处写库必须同事务
		return fsql.UseTransaction(() =>
		{
			var rows = fsql.Insert(sysUser).ExecuteAffrows();
			// 主键由 SnowflakeAop 生成并回写到实体，这里直接取用
			InsertUserPost(user.PostIds, sysUser.UserId);
			InsertUserRole(user.RoleIds, sysUser.UserId);
			return rows;
		});
	}

	/// <summary>
	/// 修改用户（对应 Java 的 <c>updateUser</c>）
	/// </summary>
	/// <param name="user">用户信息</param>
	/// <returns>影响行数</returns>
	public async Task<int> UpdateUser(SysUserBo user)
	{
		var userId = user.UserId ?? 0L;
		// 事务体内不能出现 await，先把登录人查出来
		var loginUid = await loginService.GetLoginuid();

		// 用户主体、用户-角色、用户-岗位三处写库必须同事务，避免中途失败留下脏关联
		var rows = fsql.UseTransaction(() =>
		{
			// 删除用户与角色的关联后重建
			fsql.Delete<TSysUserRole>().Where(x => x.UserId == userId).ExecuteAffrows();
			InsertUserRole(user.RoleIds, userId);

			// 删除用户与岗位的关联后重建
			fsql.Delete<TSysUserPost>().Where(x => x.UserId == userId).ExecuteAffrows();
			InsertUserPost(user.PostIds, userId);

			var sysUser = user.MapTo<TSysUser>(mapper);
			sysUser.UpdateBy ??= loginUid;

			// SetSourceIgnore 对应 MyBatis-Plus updateById 的「null 不更新」语义，
			// 未传的字段（创建人/创建时间/密码等）为 null 时不会被覆盖
			return fsql.Update<TSysUser>()
				.SetSourceIgnore(sysUser)
				.Where(a => a.UserId == userId)
				.ExecuteAffrows();
		});
		// 用户资料 / 角色可能变化，踢出在线会话使其重新登录获取最新权限
		if (rows > 0)
		{
			await onlineService.KickUserAsync(userId);
			await onlineService.InvalidateUserStatusCacheAsync(userId);
		}

		return rows;
	}

	/// <summary>
	/// 修改用户个人资料（对应 Java 的 <c>updateUserProfile</c>）
	/// </summary>
	/// <param name="user">个人资料（仅昵称/头像/手机号/邮箱/性别参与更新）</param>
	/// <returns>影响行数</returns>
	public async Task<int> UpdateUserProfile(SysUserBo user)
	{
		var userId = user.UserId ?? 0L;

		// 对应 Java 的 setIfPresent：字段非 null 才参与更新（空串仍会更新）
		var update = fsql.Update<TSysUser>();
		if (user.NickName != null)
		{
			update = update.Set(x => x.NickName, user.NickName);
		}

		if (user.Avatar != null)
		{
			update = update.Set(x => x.Avatar, user.Avatar);
		}

		if (user.PhoneNumber != null)
		{
			update = update.Set(x => x.PhoneNumber, user.PhoneNumber);
		}

		if (user.Email != null)
		{
			update = update.Set(x => x.Email, user.Email);
		}

		if (user.Gender != null)
		{
			update = update.Set(x => x.Gender, user.Gender);
		}

		// Java 的 updateUserProfile 未维护 updateTime / updateBy，此处保持一致
		return await update.Where(x => x.UserId == userId).ExecuteAffrowsAsync();
	}

	/// <summary>
	/// 修改用户状态（对应 Java 的 <c>updateUserStatus</c>）
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <param name="status">账号状态</param>
	/// <returns>影响行数</returns>
	public async Task<int> UpdateUserStatus(long userId, string status)
	{
		var rows = await fsql.Update<TSysUser>()
			.Set(x => x.Status, status)
			.Set(x => x.UpdateTime, DateTime.Now)
			.Set(x => x.UpdateBy, await loginService.GetLoginuid())
			.Where(x => x.UserId == userId)
			.ExecuteAffrowsAsync();
		if (rows > 0)
		{
			// 停用（或状态变更）后旧 token 不能继续使用，并清理状态缓存
			await onlineService.KickUserAsync(userId);
			await onlineService.InvalidateUserStatusCacheAsync(userId);
		}

		return rows;
	}

	/// <summary>
	/// 重置用户密码（对应 Java 的 <c>resetUserPwd</c>）
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <param name="password">加密后的密码</param>
	/// <returns>影响行数</returns>
	public async Task<int> ResetUserPwd(long userId, string password)
	{
		var rows = await fsql.Update<TSysUser>()
			.Set(x => x.Password, password)
			.Set(x => x.UpdateTime, DateTime.Now)
			.Set(x => x.UpdateBy, await loginService.GetLoginuid())
			.Where(x => x.UserId == userId)
			.ExecuteAffrowsAsync();
		if (rows > 0)
		{
			// 密码变更后旧 token 失效，强制重新登录
			await onlineService.KickUserAsync(userId);
		}

		return rows;
	}

	/// <summary>
	/// 批量删除用户（对应 Java 的 <c>deleteUserByIds</c>）
	/// </summary>
	/// <param name="userIds">用户ID数组</param>
	/// <returns>影响行数</returns>
	public async Task<int> DeleteUserByIds(long[] userIds)
	{
		if (userIds == null || userIds.Length == 0)
		{
			return 0;
		}

		foreach (var userId in userIds)
		{
			CheckUserAllowed(userId);
		}

		// 关联清理与逻辑删除必须同事务
		var rows = fsql.UseTransaction(() =>
		{
			// 删除用户与角色 / 岗位的关联
			fsql.Delete<TSysUserRole>().Where(x => userIds.Contains(x.UserId)).ExecuteAffrows();
			fsql.Delete<TSysUserPost>().Where(x => userIds.Contains(x.UserId)).ExecuteAffrows();

			// 对应 Java 的 @TableLogic 逻辑删除：deleteBatchIds 实际是 update del_flag = '1'
			return fsql.Update<TSysUser>()
				.Set(x => x.DelFlag, DEL_FLAG_DELETED)
				.Where(x => userIds.Contains(x.UserId))
				.ExecuteAffrows();
		});
		if (rows > 0)
		{
			// 删除后立即踢出在线会话并清理状态缓存，不能让旧 token 继续访问
			await onlineService.KickUsersAsync(userIds);
			foreach (var userId in userIds)
			{
				await onlineService.InvalidateUserStatusCacheAsync(userId);
			}
		}

		return rows;
	}

	/// <summary>
	/// 用户授权角色（对应 Java 的 <c>insertUserAuth</c>）
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <param name="roleIds">角色ID数组</param>
	public async Task InsertUserAuth(long userId, long[] roleIds)
	{
		// 先清空再重建用户-角色关联，两次写库同事务
		fsql.UseTransaction(() =>
		{
			fsql.Delete<TSysUserRole>().Where(x => x.UserId == userId).ExecuteAffrows();
			InsertUserRole(roleIds, userId);
		});
		// 用户角色变化后旧 token 中的权限集合失效，踢出重新登录
		await onlineService.KickUserAsync(userId);
	}

	/// <summary>
	/// 用户导入（对应 Java 的 <c>SysUserImportListener</c>）
	/// </summary>
	/// <param name="userList">Excel 解析出的用户列表</param>
	/// <param name="isUpdateSupport">是否更新已存在的用户</param>
	/// <param name="operUserId">操作人ID</param>
	/// <returns>导入结果说明；存在失败数据时抛出 <see cref="ServiceException"/></returns>
	public async Task<string> ImportUser(List<SysUserImportVo> userList, bool isUpdateSupport, long? operUserId)
	{
		var initPassword = await configService.SelectConfigByKey("sys.user.initPassword");
		var password = passwordHasher.HashPassword(initPassword ?? string.Empty);
		var successNum = 0;
		var failureNum = 0;
		var successMsg = new StringBuilder();
		var failureMsg = new StringBuilder();

		// 部门名称 → 部门ID（对应 Java 的 DeptExcelConverter 读方向转换）
		var deptPathNames = await deptService.SelectDeptPathNames();
		var deptNameToId = deptPathNames.GroupBy(x => x.Value)
			.ToDictionary(x => x.Key, x => x.First().Key);

		foreach (var userVo in userList)
		{
			var username = userVo.UserName;
			try
			{
				// Excel 中的字典标签 / 部门名称 → 字段值
				await dictFormatConverter.ToFieldValue(userVo);
				if (userVo.DeptName.IsNotNullOrWhiteSpace())
				{
					if (!deptNameToId.TryGetValue(userVo.DeptName, out var deptId))
					{
						throw new ServiceException($"部门不存在：{userVo.DeptName}");
					}

					userVo.DeptId = deptId;
				}

				var sysUser = await SelectUserByUserName(username);
				if (sysUser == null)
				{
					// 新增用户
					var user = userVo.MapTo<SysUserBo>(mapper);
					user.Password = password;
					user.CreateBy = operUserId;
					await InsertUser(user);
					successNum++;
					successMsg.Append("<br/>").Append(successNum).Append("、账号 ").Append(username).Append(" 导入成功");
				}
				else if (isUpdateSupport)
				{
					// 更新用户
					var user = userVo.MapTo<SysUserBo>(mapper);
					user.UserId = sysUser.UserId;
					user.UpdateBy = operUserId;
					await UpdateUser(user);
					successNum++;
					successMsg.Append("<br/>").Append(successNum).Append("、账号 ").Append(username).Append(" 更新成功");
				}
				else
				{
					failureNum++;
					failureMsg.Append("<br/>").Append(failureNum).Append("、账号 ").Append(username).Append(" 已存在");
				}
			}
			catch (Exception e)
			{
				failureNum++;
				failureMsg.Append("<br/>").Append(failureNum).Append("、账号 ").Append(username).Append(" 导入失败：")
					.Append(e.Message);
			}
		}

		// 对应 Java ExcelResult.getAnalysis()
		if (failureNum > 0)
		{
			var errorMsg = $"很抱歉，导入失败！共 {failureNum} 条数据格式不正确，错误如下：";
			throw new ServiceException(errorMsg + failureMsg);
		}

		successMsg.Insert(0, $"恭喜您，数据已全部导入成功！共 {successNum} 条，数据如下：");
		return successMsg.ToString();
	}
}
