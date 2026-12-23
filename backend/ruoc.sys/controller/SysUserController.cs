using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using sevencat.common;
using sevencat.common.entity;
using ruoc.common.constant;
using ruoc.common.db.datapermission;
using ruoc.common.entity;
using ruoc.common.enums;
using ruoc.common.excel;
using ruoc.common.lang;
using ruoc.common.log.attr;
using ruoc.common.security;
using ruoc.common.security.attr;
using ruoc.common.util;
using ruoc.sys.bo;
using ruoc.sys.entity;
using ruoc.sys.entity.db;
using ruoc.sys.service;
using ruoc.sys.validation;
using ruoc.sys.vo;

namespace ruoc.sys.controller;

/// <summary>
/// 用户信息（对应 Java 的 <c>SysUserController</c>）
/// </summary>
// Java 原注解 @Validated：C# 端无等价校验管线，需自行校验
[ApiController]
[Route("/api/system/user")]
public class SysUserController(
	LoginService loginService,
	SysDeptService deptService,
	SysUserService userService,
	SysRoleService roleService,
	SysPostService postService,
	IExcelService excelService,
	IPasswordHasher passwordHasher)
{
	/// <summary>
	/// 用户数据导入模板/导出使用的 sheet 名
	/// </summary>
	private const string ExcelSheetName = "用户数据";

	/// <summary>
	/// 获取当前登录用户信息
	/// </summary>
	/// <returns>当前登录用户信息、角色与权限集合</returns>
	// Java 原注解 @GetMapping("/getInfo")：Java 此处无 @SaCheckPermission，登录即可访问
	[HttpGet("getInfo")]
	public async Task<R<UserInfoVo>> GetInfo()
	{
		var loginUser = await loginService.GetLoginUser();
		if (loginUser?.UserId is not long userId)
		{
			return R.Fail("没有权限访问用户数据!");
		}

		// Java 用 DataPermissionHelper.ignore 忽略数据权限，获取当前登录人自身信息不应受数据范围限制
		var user = await DataPermissionHelper.IgnoreAsync(() => userService.SelectUserById(userId));
		if (user == null)
		{
			return R.Fail("没有权限访问用户数据!");
		}

		var userInfoVo = new UserInfoVo
		{
			User = user,
			Permissions = loginUser.MenuPermission,
			Roles = loginUser.RolePermission
		};
		return userInfoVo.ToR();
	}

	/// <summary>
	/// 根据用户编号获取详细信息
	/// </summary>
	/// <param name="userId">用户ID，为空时只返回角色下拉列表</param>
	/// <returns>用户详情、角色与岗位信息</returns>
	// Java 原注解 @GetMapping(value = {"/", "/{userId}"})
	[SaCheckPermission("system:user:query")]
	[HttpGet]
	[HttpGet("{userId:long}")]
	public async Task<R<SysUserInfoVo>> GetInfoByUserId([FromRoute] long? userId)
	{
		var userInfoVo = new SysUserInfoVo();
		if (userId.HasValue)
		{
			await userService.CheckUserDataScope(userId);
			var sysUser = await userService.SelectUserById(userId.Value);
			userInfoVo.User = sysUser;
			userInfoVo.RoleIds = (await roleService.SelectRoleListByUserId(userId.Value))
				.Select(x => (long?)x).ToList();
			var deptId = sysUser?.DeptId;
			if (deptId.HasValue)
			{
				var postBo = new SysPostBo { DeptId = deptId };
				userInfoVo.Posts = await postService.SelectPostList(postBo);
				userInfoVo.PostIds = (await postService.SelectPostListByUserId(userId.Value))
					.Select(x => (long?)x).ToList();
			}
		}

		var roleBo = new SysRoleBo { Status = SystemConstants.NORMAL };
		var roles = await roleService.SelectRoleList(roleBo);
		// 非超管查询时过滤掉超管角色（对应 Java 的 StreamUtils.filter）
		userInfoVo.Roles = IsSuperAdmin(userId) ? roles : roles.Where(r => !r.IsSuperAdmin()).ToList();
		return userInfoVo.ToR();
	}

	/// <summary>
	/// 分页查询用户列表。
	/// </summary>
	/// <param name="user">用户查询条件</param>
	/// <param name="pageQuery">分页参数</param>
	/// <returns>用户分页列表</returns>
	[SaCheckPermission("system:user:list")]
	[HttpGet("list")]
	public async Task<R<PageResult<SysUserVo>>> List([FromQuery] SysUserBo user,
		[FromQuery] PageQuery2 pageQuery)
	{
		var itemlst = await userService.SelectPageUserList(user, pageQuery);
		return itemlst.ToR();
	}

	/// <summary>
	/// 获取指定部门下的全部用户信息。
	/// </summary>
	/// <param name="deptId">部门ID</param>
	/// <returns>用户列表</returns>
	[SaCheckPermission("system:user:list")]
	[HttpGet("list/dept/{deptId:long}")]
	public async Task<R<List<SysUserVo>>> ListByDept([FromRoute] long deptId)
	{
		return (await userService.SelectUserListByDept(deptId)).ToR();
	}

	/// <summary>
	/// 根据用户ID串批量获取用户基础信息
	/// </summary>
	/// <param name="userIds">用户ID串，形如 1,2,3</param>
	/// <param name="deptId">部门ID</param>
	/// <returns>用户基础信息列表</returns>
	// Java 原注解 @RequestParam(required = false) Long[] userIds：Spring 支持 1,2,3 形式，
	// ASP.NET 的 long[] 只认可重复键，这里按字符串接收后自行切分
	[SaCheckPermission("system:user:query")]
	[HttpGet("optionselect")]
	public async Task<R<List<SysUserVo>>> Optionselect([FromQuery] string userIds,
		[FromQuery] long? deptId)
	{
		// Java 原注解 @DataPermission：C# 端 TSysUser 已标 [DataScope]，查询会经全局数据权限过滤器自动附加条件
		return (await userService.SelectUserByIds(ParseLongList(userIds), deptId)).ToR();
	}

	/// <summary>
	/// 新增用户。
	/// </summary>
	/// <param name="user">用户新增参数</param>
	/// <returns>操作结果</returns>
	[Log("用户管理", BusinessTypeEnum.Insert)]
	// Java 原注解 @RepeatSubmit：C# 端无重复提交拦截，未实现
	[SaCheckPermission("system:user:add")]
	[HttpPost]
	public async Task<R> Add([FromBody] SysUserBo user)
	{
		var error = BoValidation.ValidateUser(user, false);
		if (error != null)
		{
			return R.Fail(error);
		}

		await deptService.CheckDeptDataScope(user.DeptId);
		if (!await userService.CheckUserNameUnique(user))
		{
			return R.Fail($"新增用户'{user.UserName}'失败，登录账号已存在");
		}

		if (user.PhoneNumber.IsNotNullOrWhiteSpace() && !await userService.CheckPhoneUnique(user))
		{
			return R.Fail($"新增用户'{user.UserName}'失败，手机号码已存在");
		}

		if (user.Email.IsNotNullOrWhiteSpace() && !await userService.CheckEmailUnique(user))
		{
			return R.Fail($"新增用户'{user.UserName}'失败，邮箱账号已存在");
		}

		user.Password = passwordHasher.HashPassword(user.Password);
		return ToAjax(await userService.InsertUser(user));
	}

	/// <summary>
	/// 修改用户。
	/// </summary>
	/// <param name="user">用户编辑参数</param>
	/// <returns>操作结果</returns>
	[Log("用户管理", BusinessTypeEnum.Update)]
	// Java 原注解 @RepeatSubmit：C# 端无重复提交拦截，未实现
	[SaCheckPermission("system:user:edit")]
	[HttpPut]
	public async Task<R> Edit([FromBody] SysUserBo user)
	{
		var error = BoValidation.ValidateUser(user, true);
		if (error != null)
		{
			return R.Fail(error);
		}

		userService.CheckUserAllowed(user.UserId);
		await userService.CheckUserDataScope(user.UserId);
		await deptService.CheckDeptDataScope(user.DeptId);
		if (!await userService.CheckUserNameUnique(user))
		{
			return R.Fail($"修改用户'{user.UserName}'失败，登录账号已存在");
		}

		if (user.PhoneNumber.IsNotNullOrWhiteSpace() && !await userService.CheckPhoneUnique(user))
		{
			return R.Fail($"修改用户'{user.UserName}'失败，手机号码已存在");
		}

		if (user.Email.IsNotNullOrWhiteSpace() && !await userService.CheckEmailUnique(user))
		{
			return R.Fail($"修改用户'{user.UserName}'失败，邮箱账号已存在");
		}

		return ToAjax(await userService.UpdateUser(user));
	}

	/// <summary>
	/// 删除用户
	/// </summary>
	/// <param name="userIds">用户ID串，形如 1,2,3</param>
	/// <returns>操作结果</returns>
	[Log("用户管理", BusinessTypeEnum.Delete)]
	// Java 原注解 @DeleteMapping("/{userIds}") Long[] userIds：Spring 支持 1,2,3 形式，
	// ASP.NET 的 long[] 只认可重复键，这里按字符串接收后自行切分
	[SaCheckPermission("system:user:remove")]
	[HttpDelete("{userIds}")]
	public async Task<R> Remove([FromRoute] string userIds)
	{
		var ids = ParseLongList(userIds).ToArray();
		var loginUser = await loginService.GetLoginUser();
		if (loginUser?.UserId is { } loginUserId && ids.Contains(loginUserId))
		{
			return R.Fail("当前用户不能删除");
		}

		return ToAjax(await userService.DeleteUserByIds(ids));
	}

	/// <summary>
	/// 重置指定用户密码。
	/// </summary>
	/// <param name="user">用户参数</param>
	/// <returns>操作结果</returns>
	[Log("用户管理", BusinessTypeEnum.Update)]
	// Java 原注解 @ApiEncrypt：C# 端无接口加密实现
	// Java 原注解 @RepeatSubmit：C# 端无重复提交拦截，未实现
	[SaCheckPermission("system:user:resetPwd")]
	[HttpPut("resetPwd")]
	public async Task<R> ResetPwd([FromBody] SysUserBo user)
	{
		if (user == null || user.Password.IsNullOrWhiteSpace())
		{
			return R.Fail("密码不能为空");
		}

		userService.CheckUserAllowed(user.UserId);
		await userService.CheckUserDataScope(user.UserId);
		user.Password = passwordHasher.HashPassword(user.Password);
		return ToAjax(await userService.ResetUserPwd(user.UserId ?? 0L, user.Password));
	}

	/// <summary>
	/// 修改用户状态。
	/// </summary>
	/// <param name="user">用户参数</param>
	/// <returns>操作结果</returns>
	[Log("用户管理", BusinessTypeEnum.Update)]
	// Java 原注解 @RepeatSubmit：C# 端无重复提交拦截，未实现
	[SaCheckPermission("system:user:edit")]
	[HttpPut("changeStatus")]
	public async Task<R> ChangeStatus([FromBody] SysUserBo user)
	{
		userService.CheckUserAllowed(user.UserId);
		await userService.CheckUserDataScope(user.UserId);
		return ToAjax(await userService.UpdateUserStatus(user.UserId ?? 0L, user.Status));
	}

	/// <summary>
	/// 解锁用户
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <returns>操作结果</returns>
	[Log("用户管理", BusinessTypeEnum.Update)]
	// Java 原注解 @RepeatSubmit：C# 端无重复提交拦截，未实现
	[SaCheckPermission("system:user:edit")]
	[HttpGet("unlock/{userId:long}")]
	public async Task<R> Unlock([FromRoute] long userId)
	{
		var user = await userService.SelectUserById(userId);
		if (user == null)
		{
			return R.Fail("用户不存在");
		}

		// 清除该账号的密码错误计数（对应 Java 的 RedisUtils.deleteObject(CacheNames.PWD_ERR_CNT_KEY + userName)）
		// 计数由 LoginService 在密码校验失败时累加、登录成功时清零。
		await loginService.ClearPasswordErrorCount(user.UserName);
		return R.Ok();
	}

	/// <summary>
	/// 根据用户编号获取授权角色
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <returns>用户及其可授权角色信息</returns>
	[SaCheckPermission("system:user:query")]
	[HttpGet("authRole/{userId:long}")]
	public async Task<R<SysUserInfoVo>> AuthRole([FromRoute] long userId)
	{
		await userService.CheckUserDataScope(userId);
		var user = await userService.SelectUserById(userId);
		var roles = await roleService.SelectRolesAuthByUserId(userId);
		// 非超管查询时过滤掉超管角色（对应 Java 的 StreamUtils.filter）
		var userInfoVo = new SysUserInfoVo
		{
			User = user,
			Roles = IsSuperAdmin(userId) ? roles : roles.Where(r => !r.IsSuperAdmin()).ToList()
		};
		return userInfoVo.ToR();
	}

	/// <summary>
	/// 用户授权角色
	/// </summary>
	/// <param name="userId">用户Id</param>
	/// <param name="roleIds">角色ID串，形如 1,2,3</param>
	/// <returns>操作结果</returns>
	[Log("用户管理", BusinessTypeEnum.Grant)]
	// Java 原注解 @RepeatSubmit：C# 端无重复提交拦截，未实现
	[SaCheckPermission("system:user:edit")]
	[HttpPut("authRole")]
	public async Task<R> InsertAuthRole([FromQuery] long userId, [FromQuery] string roleIds)
	{
		await userService.CheckUserDataScope(userId);
		await userService.InsertUserAuth(userId, ParseLongList(roleIds).ToArray());
		return R.Ok();
	}

	/// <summary>
	/// 导出符合条件的用户列表。
	/// </summary>
	/// <param name="user">用户查询条件</param>
	[Log("用户管理", BusinessTypeEnum.Export)]
	// Java 原注解 @PostMapping("/export") + ExcelBuilder.toResponse：C# 端改用 MiniExcel 写响应流
	[SaCheckPermission("system:user:export")]
	[HttpPost("export")]
	public async Task Export([FromQuery] SysUserBo user)
	{
		var list = await userService.SelectUserExportList(user);
		await WriteExcelAsync(list);
	}

	/// <summary>
	/// 导出用户导入模板。
	/// </summary>
	// Java 原注解 @PostMapping("/importTemplate") + ExcelBuilder.toResponse：C# 端改用 MiniExcel 写响应流
	[SaCheckPermission("system:user:import")]
	[HttpPost("importTemplate")]
	public async Task ImportTemplate()
	{
		await WriteExcelAsync(new List<SysUserImportVo>());
	}

	/// <summary>
	/// 导入数据
	/// </summary>
	/// <param name="file">导入文件</param>
	/// <param name="updateSupport">是否更新已存在数据</param>
	/// <returns>导入结果说明</returns>
	[Log("用户管理", BusinessTypeEnum.Import)]
	// Java 原注解 @PostMapping(value = "/importData", consumes = MULTIPART_FORM_DATA_VALUE)
	// Java 通过 ExcelBuilder.read(...).listener(new SysUserImportListener(updateSupport)).doRead() 读取，
	// C# 端先用 MiniExcel 解析出列表，再把监听器逻辑交给 SysUserService.ImportUser
	[SaCheckPermission("system:user:import")]
	[HttpPost("importData")]
	public async Task<R> ImportData([FromForm] IFormFile file, [FromForm] bool updateSupport = false)
	{
		if (file == null)
		{
			return R.Fail("导入文件不能为空");
		}

		// Excel 读取需要可随机访问的流，先整体拷进内存
		using var stream = new MemoryStream();
		await file.CopyToAsync(stream);
		stream.Position = 0;
		var userList = await excelService.ImportAsync<SysUserImportVo>(stream);

		var analysis = await userService.ImportUser(userList, updateSupport, await loginService.GetLoginuid());
		return R.Ok(analysis);
	}

	/// <summary>
	/// 获取用户筛选用的部门树。
	/// </summary>
	/// <param name="dept">部门查询条件</param>
	/// <returns>部门树列表</returns>
	// Java 原注解 @GetMapping("/deptTree")
	[SaCheckPermission("system:user:list")]
	[HttpGet("deptTree")]
	public async Task<R<List<TreeSelectNode<TSysDept>>>> DeptTree([FromQuery] SysDeptBo dept)
	{
		return (await deptService.SelectDeptTreeList(dept)).ToR();
	}

	/// <summary>
	/// 判断是否为超级管理员用户ID
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <returns>true 是超级管理员 false 不是</returns>
	private static bool IsSuperAdmin(long? userId)
	{
		return userId.HasValue && userId.Value == SystemConstants.SUPER_ADMIN_USER_ID;
	}

	/// <summary>
	/// 响应结果处理（对应 Java BaseController 的 <c>toAjax</c>）
	/// </summary>
	/// <param name="rows">影响行数</param>
	/// <returns>操作结果</returns>
	private static R ToAjax(int rows)
	{
		return R.CreateDbUpdate(rows);
	}

	/// <summary>
	/// 解析逗号分隔的ID串（对应 Java 的 <c>StringUtils.splitTo(value, Convert::toLong)</c>）
	/// </summary>
	/// <param name="value">逗号分隔的ID串</param>
	/// <returns>ID列表</returns>
	private static List<long> ParseLongList(string value)
	{
		if (value.IsNullOrWhiteSpace())
		{
			return [];
		}

		return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Select(item => long.TryParse(item, out var id) ? id : (long?)null)
			.Where(id => id.HasValue)
			.Select(id => id.Value)
			.ToList();
	}

	/// <summary>
	/// 按照给定的数据类型把数据写进当前响应流（对应 Java 的 <c>ExcelBuilder.toResponse</c>）
	/// </summary>
	/// <typeparam name="T">Excel 行类型</typeparam>
	/// <param name="rows">数据行</param>
	private async Task WriteExcelAsync<T>(IEnumerable<T> rows)
	{
		await excelService.WriteExcelToHttpAsync(rows, ExcelSheetName);
	}
}
