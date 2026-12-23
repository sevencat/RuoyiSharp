using SharpBoot.Attributes;
using FreeSql;
using ruoc.common.mapping;
using ruoc.common.constant;
using ruoc.common.db.util;
using ruoc.common.entity;
using ruoc.common.exception;
using ruoc.common.util;
using ruoc.sys.bo;
using ruoc.sys.entity.db;
using ruoc.sys.vo;

namespace ruoc.sys.service;

/// <summary>
/// 角色业务层 —— 查询条件构造与关联表写入等私有辅助实现
/// </summary>
/// <remarks>
/// 对外接口与主流程见 <c>SysRoleService.cs</c>，本文件只承载不对外暴露的辅助逻辑。
/// </remarks>
public partial class SysRoleService
{
	/// <summary>
	/// 构造角色列表查询条件（对应 Java 的 <c>buildQueryWrapper</c>）
	/// </summary>
	/// <param name="role">角色筛选条件</param>
	/// <returns>角色列表查询对象</returns>
	private ISelect<TSysRole> BuildRoleQuery(SysRoleBo role, PageQuery2 pageQuery = null)
	{
		return fsql.Select<TSysRole>()
			// 对应 Java 的 @TableLogic：只查询未删除的角色
			.Where(x => x.DelFlag == SystemConstants.NORMAL)
			.WhereNotNullEq(role.RoleId, x => x.RoleId)
			.WhereLike(role.RoleName, x => x.RoleName)
			.WhereHasTextEq(role.Status, x => x.Status)
			.WhereLike(role.RoleKey, x => x.RoleKey)
			// 创建时间区间检索（对应 Java 的 params.beginTime / params.endTime）
			.WhereTimeRange(role.Params, x => x.CreateTime)
			.ApplyUserSort(pageQuery)
			.OrderBy(x => x.RoleSort)
			.OrderBy(x => x.CreateTime);
	}

	/// <summary>
	/// 新增角色和菜单关联（对应 Java 的 <c>insertRoleMenu</c>）
	/// </summary>
	/// <param name="role">角色信息（含菜单ID集合）</param>
	/// <returns>影响行数</returns>
	private int InsertRoleMenu(SysRoleBo role)
	{
		var rows = 1;
		if (role.MenuIds is { Length: > 0 } && role.RoleId.HasValue)
		{
			var list = role.MenuIds
				.Select(menuId => new TSysRoleMenu { RoleId = role.RoleId.Value, MenuId = menuId })
				.ToList();

			var affrows = fsql.Insert(list).ExecuteAffrows();
			rows = affrows > 0 ? list.Count : 0;
		}

		return rows;
	}

	/// <summary>
	/// 新增角色和部门关联（对应 Java 的 <c>insertRoleDept</c>）
	/// </summary>
	/// <param name="role">角色信息（含部门ID集合）</param>
	/// <returns>影响行数</returns>
	private int InsertRoleDept(SysRoleBo role)
	{
		var rows = 1;
		if (role.DeptIds is { Length: > 0 } && role.RoleId.HasValue)
		{
			var list = role.DeptIds
				.Select(deptId => new TSysRoleDept { RoleId = role.RoleId.Value, DeptId = deptId })
				.ToList();

			var affrows = fsql.Insert(list).ExecuteAffrows();
			rows = affrows > 0 ? list.Count : 0;
		}

		return rows;
	}

	/// <summary>
	/// 踢出持有指定角色的全部用户的在线会话（角色/权限变更后调用）。
	/// </summary>
	/// <param name="roleId">角色ID</param>
	private async Task KickRoleUsersAsync(long? roleId)
	{
		if (!roleId.HasValue)
		{
			return;
		}

		var userIds = await fsql.Select<TSysUserRole>()
			.Where(x => x.RoleId == roleId.Value)
			.ToListAsync(x => x.UserId);
		if (userIds.Count > 0)
		{
			await onlineService.KickUsersAsync(userIds);
		}
	}
}
