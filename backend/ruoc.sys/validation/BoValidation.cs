using System.Text.RegularExpressions;
using sevencat.common;
using ruoc.sys.bo;

namespace ruoc.sys.validation;

/// <summary>
/// 业务对象统一校验（对应 Java 端的 <c>@Validated</c> + JSR-303 注解规则）。
/// </summary>
/// <remarks>
/// 同一个 BO 既用于新增/修改也用于查询（[FromQuery]），因此不直接在 BO 属性上挂 DataAnnotations，
/// 避免查询接口被必填注解误伤；统一在写入类接口入口显式调用本类方法，校验失败返回第一条错误信息。
/// </remarks>
public static class BoValidation
{
	private static readonly Regex EmailRegex = new(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$", RegexOptions.Compiled);
	private static readonly Regex MobileRegex = new(@"^1[3-9]\d{9}$", RegexOptions.Compiled);
	private static readonly Regex DictTypeRegex = new(@"^[a-z][a-z0-9_]*$", RegexOptions.Compiled);
	private static readonly Regex PermissionRegex = new(@"^[a-zA-Z0-9_:*]+$", RegexOptions.Compiled);

	private static string Required(string value, string message)
	{
		return string.IsNullOrWhiteSpace(value) ? message : null;
	}

	private static string MaxLength(string value, int max, string label)
	{
		return value != null && value.Length > max ? $"{label}长度不能超过{max}个字符" : null;
	}

	private static string CheckEmail(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}

		if (value.Length > 50)
		{
			return "邮箱长度不能超过50个字符";
		}

		return EmailRegex.IsMatch(value) ? null : "邮箱格式不正确";
	}

	private static string CheckMobile(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}

		if (value.Length > 11)
		{
			return "手机号长度不能超过11个字符";
		}

		return MobileRegex.IsMatch(value) ? null : "手机号格式不正确";
	}

	/// <summary>校验用户新增 / 修改参数</summary>
	/// <param name="user">用户参数</param>
	/// <param name="isEdit">是否修改场景</param>
	public static string ValidateUser(SysUserBo user, bool isEdit)
	{
		if (user == null)
		{
			return "用户信息不能为空";
		}

		if (!isEdit)
		{
			if (user.RoleIds is not { Length: > 0 })
			{
				return "用户角色不能为空";
			}
		}

		return Required(user.UserName, "用户账号不能为空")
		       ?? (user.UserName.Length is < 2 or > 30 ? "用户账号长度必须在2到30个字符之间" : null)
		       ?? Required(user.NickName, "用户昵称不能为空")
		       ?? MaxLength(user.NickName, 30, "用户昵称")
		       ?? CheckEmail(user.Email)
		       ?? CheckMobile(user.PhoneNumber)
		       ?? (isEdit ? null : Required(user.Password, "用户密码不能为空"));
	}

	/// <summary>校验部门新增 / 修改参数</summary>
	/// <param name="dept">部门参数</param>
	/// <param name="isEdit">是否修改场景</param>
	public static string ValidateDept(SysDeptBo dept, bool isEdit)
	{
		if (dept == null)
		{
			return "部门信息不能为空";
		}

		return Required(dept.DeptName, "部门名称不能为空")
		       ?? MaxLength(dept.DeptName, 30, "部门名称")
		       ?? (dept.OrderNum.HasValue ? null : "显示顺序不能为空")
		       ?? (isEdit ? null : (dept.ParentId.HasValue ? null : "上级部门不能为空"))
		       ?? MaxLength(dept.DeptCategory, 100, "部门类别编码")
		       ?? MaxLength(dept.Phone, 11, "联系电话")
		       ?? CheckEmail(dept.Email);
	}

	/// <summary>校验角色新增 / 修改参数</summary>
	/// <param name="role">角色参数</param>
	public static string ValidateRole(SysRoleBo role)
	{
		if (role == null)
		{
			return "角色信息不能为空";
		}

		return Required(role.RoleName, "角色名称不能为空")
		       ?? MaxLength(role.RoleName, 30, "角色名称")
		       ?? Required(role.RoleKey, "角色权限字符串不能为空")
		       ?? MaxLength(role.RoleKey, 100, "权限字符")
		       ?? (role.RoleSort.HasValue ? null : "显示顺序不能为空");
	}

	/// <summary>校验岗位新增 / 修改参数</summary>
	/// <param name="post">岗位参数</param>
	public static string ValidatePost(SysPostBo post)
	{
		if (post == null)
		{
			return "岗位信息不能为空";
		}

		return Required(post.PostCode, "岗位编码不能为空")
		       ?? MaxLength(post.PostCode, 64, "岗位编码")
		       ?? Required(post.PostName, "岗位名称不能为空")
		       ?? MaxLength(post.PostName, 50, "岗位名称")
		       ?? MaxLength(post.PostCategory, 100, "类别编码")
		       ?? (post.PostSort.HasValue ? null : "显示顺序不能为空");
	}

	/// <summary>校验菜单新增 / 修改参数</summary>
	/// <param name="menu">菜单参数</param>
	public static string ValidateMenu(SysMenuBo menu)
	{
		if (menu == null)
		{
			return "菜单信息不能为空";
		}

		var error = Required(menu.MenuName, "菜单名称不能为空")
		            ?? MaxLength(menu.MenuName, 50, "菜单名称")
		            ?? Required(menu.MenuType, "菜单类型不能为空")
		            ?? (menu.OrderNum.HasValue ? null : "显示顺序不能为空")
		            ?? MaxLength(menu.Path, 200, "路由地址")
		            ?? MaxLength(menu.Component, 200, "组件路径")
		            ?? MaxLength(menu.ActiveMenu, 255, "激活菜单路径")
		            ?? MaxLength(menu.Ext, 2000, "扩展字段");
		if (error != null)
		{
			return error;
		}

		if (menu.Perms.IsNotNullOrWhiteSpace())
		{
			if (menu.Perms.Length > 100)
			{
				return "权限标识长度不能超过100个字符";
			}

			if (!PermissionRegex.IsMatch(menu.Perms))
			{
				return "权限标识必须符合 tool:build:list 格式";
			}
		}

		return null;
	}

	/// <summary>校验通知公告新增 / 修改参数</summary>
	/// <param name="notice">公告参数</param>
	public static string ValidateNotice(SysNoticeBo notice)
	{
		if (notice == null)
		{
			return "公告信息不能为空";
		}

		return Required(notice.NoticeTitle, "公告标题不能为空")
		       ?? MaxLength(notice.NoticeTitle, 50, "公告标题");
	}

	/// <summary>校验参数配置新增 / 修改参数</summary>
	/// <param name="config">参数配置</param>
	/// <param name="isEdit">是否修改场景</param>
	public static string ValidateConfig(SysConfigBo config, bool isEdit)
	{
		if (config == null)
		{
			return "参数配置不能为空";
		}

		return (isEdit ? null : Required(config.ConfigName, "参数名称不能为空"))
		       ?? MaxLength(config.ConfigName, 100, "参数名称")
		       ?? Required(config.ConfigKey, "参数键名不能为空")
		       ?? MaxLength(config.ConfigKey, 100, "参数键名")
		       ?? Required(config.ConfigValue, "参数键值不能为空")
		       ?? MaxLength(config.ConfigValue, 500, "参数键值");
	}

	/// <summary>校验字典数据新增 / 修改参数</summary>
	/// <param name="dict">字典数据</param>
	public static string ValidateDictData(SysDictDataBo dict)
	{
		if (dict == null)
		{
			return "字典数据不能为空";
		}

		return Required(dict.DictLabel, "字典标签不能为空")
		       ?? MaxLength(dict.DictLabel, 100, "字典标签")
		       ?? Required(dict.DictValue, "字典键值不能为空")
		       ?? MaxLength(dict.DictValue, 100, "字典键值")
		       ?? Required(dict.DictType, "字典类型不能为空")
		       ?? MaxLength(dict.DictType, 100, "字典类型")
		       ?? MaxLength(dict.CssClass, 100, "样式属性");
	}

	/// <summary>校验字典类型新增 / 修改参数</summary>
	/// <param name="dict">字典类型</param>
	public static string ValidateDictType(SysDictTypeBo dict)
	{
		if (dict == null)
		{
			return "字典类型不能为空";
		}

		var error = Required(dict.DictName, "字典名称不能为空")
		            ?? MaxLength(dict.DictName, 100, "字典类型名称")
		            ?? Required(dict.DictType, "字典类型不能为空")
		            ?? MaxLength(dict.DictType, 100, "字典类型");
		if (error != null)
		{
			return error;
		}

		return DictTypeRegex.IsMatch(dict.DictType)
			? null
			: "字典类型必须以字母开头，且只能为（小写字母，数字，下滑线）";
	}

	/// <summary>校验客户端新增 / 修改参数</summary>
	/// <param name="client">客户端信息</param>
	public static string ValidateClient(SysClientBo client)
	{
		if (client == null)
		{
			return "客户端信息不能为空";
		}

		return Required(client.ClientKey, "客户端key不能为空")
		       ?? Required(client.ClientSecret, "客户端秘钥不能为空")
		       ?? (client.GrantTypeList is { Count: > 0 } ? null : "授权类型不能为空");
	}

	/// <summary>校验个人资料修改参数</summary>
	/// <param name="profile">个人资料</param>
	public static string ValidateProfile(SysUserProfileBo profile)
	{
		if (profile == null)
		{
			return "个人资料不能为空";
		}

		return MaxLength(profile.NickName, 30, "用户昵称")
		       ?? CheckEmail(profile.Email)
		       ?? CheckMobile(profile.PhoneNumber);
	}

	/// <summary>校验修改密码参数</summary>
	/// <param name="bo">新旧密码</param>
	public static string ValidatePassword(SysUserPasswordBo bo)
	{
		if (bo == null)
		{
			return "密码参数不能为空";
		}

		return Required(bo.OldPassword, "旧密码不能为空")
		       ?? Required(bo.NewPassword, "新密码不能为空");
	}
}
