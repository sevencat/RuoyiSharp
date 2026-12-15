using ruoc.common.constant;
using ruoc.common.entity.db;
using ruoc.sys.entity.db;

namespace ruoc.sys.init;

/// <summary>
/// RuoYi 基础数据（对应官方脚本 <c>sql/mysql_*.sql</c> 里的初始化 INSERT）。
/// </summary>
/// <remarks>
/// <para>全部以实体形式给出，由 <see cref="SysDbInitializer"/> 在空库时插入，不执行任何 SQL 文本。</para>
/// <para>
/// 主键沿用官方脚本中的固定值：菜单 / 角色菜单 / 用户角色 / 建单人之间存在引用关系，
/// 用随机雪花 ID 会断掉这些引用。
/// </para>
/// <para>
/// 只包含系统跑起来必需的数据（部门、岗位、角色、用户、菜单、字典、参数、客户端），
/// 不含运行期数据（登录日志、操作日志、通知公告、消息、OSS 记录、demo/test 业务数据）。
/// </para>
/// </remarks>
internal static class SysSeedData
{
	/// <summary>研发部门（脚本里默认的 create_dept）</summary>
	private const long RndDeptId = 1761000000000000103;

	/// <summary>深圳总公司</summary>
	private const long ShenzhenDeptId = 1761000000000000101;

	/// <summary>长沙分公司</summary>
	private const long ChangshaDeptId = 1761000000000000102;

	/// <summary>长沙分公司-市场部门</summary>
	private const long ChangshaMarketDeptId = 1761000000000000108;

	/// <summary>测试用户 test</summary>
	private const long TestUserId = 1761100000000000003;

	/// <summary>测试用户 test1</summary>
	private const long Test1UserId = 1761100000000000004;

	/// <summary>角色：本部门及以下（test1）</summary>
	private const long Test1RoleId = 1761300000000000003;

	/// <summary>角色：仅本人（test2）</summary>
	private const long Test2RoleId = 1761300000000000004;

	/// <summary>菜单：系统管理</summary>
	private const long SystemMenuId = 1761400000000000001;

	/// <summary>菜单：系统监控</summary>
	private const long MonitorMenuId = 1761400000000000002;

	/// <summary>菜单：测试菜单</summary>
	private const long DemoMenuId = 1761400000000000005;

	/// <summary>菜单：日志管理</summary>
	private const long LogMenuId = 1761400000000000108;

	/// <summary>菜单：文件管理</summary>
	private const long OssMenuId = 1761400000000000118;

	/// <summary>菜单：客户端管理</summary>
	private const long ClientMenuId = 1761400000000000123;

	/// <summary>菜单：操作日志</summary>
	private const long OperLogMenuId = 1761400000000000500;

	/// <summary>菜单：登录日志</summary>
	private const long LoginInfoMenuId = 1761400000000000501;

	/// <summary>菜单：测试单表</summary>
	private const long DemoTableMenuId = 1761400000000001500;

	/// <summary>菜单：测试树表</summary>
	private const long TreeTableMenuId = 1761400000000001506;


	/// <summary>初始化后的超级管理员登录名</summary>
	public const string AdminUserName = "admin";

	/// <summary>初始化后的超级管理员初始密码（明文，仅用于初始化完成后的控制台提示）</summary>
	public const string AdminPlainPassword = "admin123";

	/// <summary>admin 的密码散列（明文 admin123）</summary>
	private const string AdminPassword = "$2a$10$7JB720yubVSZvUI0rEqK/.VqGOZTH.ulu33dHOiBE8ByOhJIrdAu2";

	/// <summary>test / test1 的密码散列（明文 666666）</summary>
	private const string TestPassword = "$2a$10$b8yUzN0C71sbz.PhNOCgJe.Tu1yWC3RNrTyjSQ8p1W0.aaUXUJ.Ne";

	/// <summary>脚本中种子数据的创建时间</summary>
	private static readonly DateTime SeedTime = new(2026, 9, 10, 8, 18, 58);

	/// <summary>
	/// 补上脚本里显式给出的审计字段（空库初始化时审计回填是关闭的）。
	/// </summary>
	/// <typeparam name="T">继承 <see cref="TBaseEntity"/> 的实体</typeparam>
	/// <param name="entity">实体</param>
	/// <returns>同一个实体</returns>
	private static T Audit<T>(T entity) where T : TBaseEntity
	{
		entity.CreateDept = RndDeptId;
		entity.CreateBy = SystemConstants.SUPER_ADMIN_USER_ID;
		entity.CreateTime = SeedTime;
		return entity;
	}

	/// <summary>部门（对应脚本 sys_dept 的 10 行）</summary>
	public static List<TSysDept> Depts() =>
	[
		Audit(new TSysDept
		{
			DeptId = SystemConstants.DEFAULT_DEPT_ID,
			ParentId = 0,
			Ancestors = SystemConstants.ROOT_DEPT_ANCESTORS,
			DeptName = "XXX科技",
			OrderNum = 0,
			Phone = "15888888888",
			Email = "xxx@qq.com",
		}),
		Audit(new TSysDept
		{
			DeptId = ShenzhenDeptId,
			ParentId = SystemConstants.DEFAULT_DEPT_ID,
			Ancestors = $"0,{SystemConstants.DEFAULT_DEPT_ID}",
			DeptName = "深圳总公司",
			OrderNum = 1,
			Phone = "15888888888",
			Email = "xxx@qq.com",
		}),
		Audit(new TSysDept
		{
			DeptId = ChangshaDeptId,
			ParentId = SystemConstants.DEFAULT_DEPT_ID,
			Ancestors = $"0,{SystemConstants.DEFAULT_DEPT_ID}",
			DeptName = "长沙分公司",
			OrderNum = 2,
			Phone = "15888888888",
			Email = "xxx@qq.com",
		}),
		Audit(new TSysDept
		{
			DeptId = RndDeptId,
			ParentId = ShenzhenDeptId,
			Ancestors = $"0,{SystemConstants.DEFAULT_DEPT_ID},{ShenzhenDeptId}",
			DeptName = "研发部门",
			OrderNum = 1,
			Leader = SystemConstants.SUPER_ADMIN_USER_ID,
			Phone = "15888888888",
			Email = "xxx@qq.com",
		}),
		Audit(new TSysDept
		{
			DeptId = 1761000000000000104,
			ParentId = ShenzhenDeptId,
			Ancestors = $"0,{SystemConstants.DEFAULT_DEPT_ID},{ShenzhenDeptId}",
			DeptName = "市场部门",
			OrderNum = 2,
			Phone = "15888888888",
			Email = "xxx@qq.com",
		}),
		Audit(new TSysDept
		{
			DeptId = 1761000000000000105,
			ParentId = ShenzhenDeptId,
			Ancestors = $"0,{SystemConstants.DEFAULT_DEPT_ID},{ShenzhenDeptId}",
			DeptName = "测试部门",
			OrderNum = 3,
			Phone = "15888888888",
			Email = "xxx@qq.com",
		}),
		Audit(new TSysDept
		{
			DeptId = 1761000000000000106,
			ParentId = ShenzhenDeptId,
			Ancestors = $"0,{SystemConstants.DEFAULT_DEPT_ID},{ShenzhenDeptId}",
			DeptName = "财务部门",
			OrderNum = 4,
			Phone = "15888888888",
			Email = "xxx@qq.com",
		}),
		Audit(new TSysDept
		{
			DeptId = 1761000000000000107,
			ParentId = ShenzhenDeptId,
			Ancestors = $"0,{SystemConstants.DEFAULT_DEPT_ID},{ShenzhenDeptId}",
			DeptName = "运维部门",
			OrderNum = 5,
			Phone = "15888888888",
			Email = "xxx@qq.com",
		}),
		Audit(new TSysDept
		{
			DeptId = ChangshaMarketDeptId,
			ParentId = ChangshaDeptId,
			Ancestors = $"0,{SystemConstants.DEFAULT_DEPT_ID},{ChangshaDeptId}",
			DeptName = "市场部门",
			OrderNum = 1,
			Phone = "15888888888",
			Email = "xxx@qq.com",
		}),
		Audit(new TSysDept
		{
			DeptId = 1761000000000000109,
			ParentId = ChangshaDeptId,
			Ancestors = $"0,{SystemConstants.DEFAULT_DEPT_ID},{ChangshaDeptId}",
			DeptName = "财务部门",
			OrderNum = 2,
			Phone = "15888888888",
			Email = "xxx@qq.com",
		}),
	];

	/// <summary>岗位（对应脚本 sys_post 的 4 行）</summary>
	public static List<TSysPost> Posts() =>
	[
		Audit(new TSysPost { PostId = 1761200000000000001, DeptId = RndDeptId, PostCode = "ceo", PostName = "董事长", PostSort = 1, Status = SystemConstants.NORMAL }),
		Audit(new TSysPost { PostId = 1761200000000000002, DeptId = SystemConstants.DEFAULT_DEPT_ID, PostCode = "se", PostName = "项目经理", PostSort = 2, Status = SystemConstants.NORMAL }),
		Audit(new TSysPost { PostId = 1761200000000000003, DeptId = SystemConstants.DEFAULT_DEPT_ID, PostCode = "hr", PostName = "人力资源", PostSort = 3, Status = SystemConstants.NORMAL }),
		Audit(new TSysPost { PostId = 1761200000000000004, DeptId = SystemConstants.DEFAULT_DEPT_ID, PostCode = "user", PostName = "普通员工", PostSort = 4, Status = SystemConstants.NORMAL }),
	];

	/// <summary>角色（对应脚本 sys_role 的 3 行）</summary>
	public static List<TSysRole> Roles() =>
	[
		Audit(new TSysRole
		{
			RoleId = SystemConstants.SUPER_ADMIN_ROLE_ID,
			RoleName = "超级管理员",
			RoleKey = SystemConstants.SUPER_ADMIN_ROLE_KEY,
			RoleSort = 1,
			DataScope = "1",
			Status = SystemConstants.NORMAL,
		}),
		Audit(new TSysRole
		{
			RoleId = Test1RoleId,
			RoleName = "本部门及以下",
			RoleKey = "test1",
			RoleSort = 3,
			DataScope = "4",
			Status = SystemConstants.NORMAL,
		}),
		Audit(new TSysRole
		{
			RoleId = Test2RoleId,
			RoleName = "仅本人",
			RoleKey = "test2",
			RoleSort = 4,
			DataScope = "5",
			Status = SystemConstants.NORMAL,
		}),
	];

	/// <summary>用户（对应脚本 sys_user 的 3 行，密码分别是 admin123 / 666666 / 666666）</summary>
	public static List<TSysUser> Users() =>
	[
		Audit(new TSysUser
		{
			UserId = SystemConstants.SUPER_ADMIN_USER_ID,
			DeptId = RndDeptId,
			UserName = AdminUserName,
			NickName = "管理员",
			Email = "bastet.wang@aliyun.com",
			PhoneNumber = "15888888888",
			Gender = "0",
			Password = AdminPassword,
			Status = SystemConstants.NORMAL,
		}),
		Audit(new TSysUser
		{
			UserId = TestUserId,
			DeptId = ChangshaMarketDeptId,
			UserName = "test",
			NickName = "本部门及以下 密码666666",
			Gender = "0",
			Password = TestPassword,
			Status = SystemConstants.NORMAL,
		}),
		Audit(new TSysUser
		{
			UserId = Test1UserId,
			DeptId = ChangshaDeptId,
			UserName = "test1",
			NickName = "仅本人 密码666666",
			Gender = "0",
			Password = TestPassword,
			Status = SystemConstants.NORMAL,
		}),
	];

	/// <summary>用户与角色关联</summary>
	public static List<TSysUserRole> UserRoles() =>
	[
		new() { UserId = SystemConstants.SUPER_ADMIN_USER_ID, RoleId = SystemConstants.SUPER_ADMIN_ROLE_ID },
		new() { UserId = TestUserId, RoleId = Test1RoleId },
		new() { UserId = Test1UserId, RoleId = Test2RoleId },
	];

	/// <summary>用户与岗位关联</summary>
	public static List<TSysUserPost> UserPosts() =>
	[
		new() { UserId = SystemConstants.SUPER_ADMIN_USER_ID, PostId = 1761200000000000001 },
	];

	/// <summary>角色与菜单关联（超级管理员不走关联表，由后端按超管放行）</summary>
	public static List<TSysRoleMenu> RoleMenus()
	{
		var rows = new List<TSysRoleMenu>();

		// test1：系统管理 + 测试菜单 + 文件/客户端 + 日志（脚本里没有授予系统监控与官网）
		Add(rows, Test1RoleId,
			SystemMenuId, DemoMenuId, OssMenuId, ClientMenuId,
			1761400000000000130, 1761400000000000131, 1761400000000000133,
			OperLogMenuId, LoginInfoMenuId);
		AddRange(rows, Test1RoleId, 1761400000000000100, 1761400000000000108);
		AddRange(rows, Test1RoleId, 1761400000000001001, 1761400000000001045);
		Add(rows, Test1RoleId, 1761400000000001050);
		AddRange(rows, Test1RoleId, 1761400000000001061, 1761400000000001065);
		AddRange(rows, Test1RoleId, DemoTableMenuId, DemoTableMenuId + 5);
		AddRange(rows, Test1RoleId, TreeTableMenuId, TreeTableMenuId + 5);
		AddRange(rows, Test1RoleId, 1761400000000001600, 1761400000000001603);
		AddRange(rows, Test1RoleId, 1761400000000001620, 1761400000000001623);

		// test2：测试菜单 + 测试单表/树表
		Add(rows, Test2RoleId, DemoMenuId);
		AddRange(rows, Test2RoleId, DemoTableMenuId, DemoTableMenuId + 5);
		AddRange(rows, Test2RoleId, TreeTableMenuId, TreeTableMenuId + 5);

		return rows;
	}

	/// <summary>字典类型（对应脚本 sys_dict_type 的 10 行）</summary>
	public static List<TSysDictType> DictTypes() =>
	[
		Audit(new TSysDictType { DictId = 1761500000000000001, DictName = "用户性别", DictType = "sys_user_gender", Remark = "用户性别列表" }),
		Audit(new TSysDictType { DictId = 1761500000000000002, DictName = "菜单状态", DictType = "sys_show_hide", Remark = "菜单状态列表" }),
		Audit(new TSysDictType { DictId = 1761500000000000003, DictName = "系统开关", DictType = "sys_normal_disable", Remark = "系统开关列表" }),
		Audit(new TSysDictType { DictId = 1761500000000000006, DictName = "系统是否", DictType = "sys_yes_no", Remark = "系统是否列表" }),
		Audit(new TSysDictType { DictId = 1761500000000000007, DictName = "通知类型", DictType = "sys_notice_type", Remark = "通知类型列表" }),
		Audit(new TSysDictType { DictId = 1761500000000000008, DictName = "通知状态", DictType = "sys_notice_status", Remark = "通知状态列表" }),
		Audit(new TSysDictType { DictId = 1761500000000000009, DictName = "操作类型", DictType = "sys_oper_type", Remark = "操作类型列表" }),
		Audit(new TSysDictType { DictId = 1761500000000000010, DictName = "系统状态", DictType = "sys_common_status", Remark = "登录状态列表" }),
		Audit(new TSysDictType { DictId = 1761500000000000011, DictName = "授权类型", DictType = "sys_grant_type", Remark = "认证授权类型" }),
		Audit(new TSysDictType { DictId = 1761500000000000012, DictName = "设备类型", DictType = "sys_device_type", Remark = "客户端设备类型" }),
	];

	/// <summary>字典数据（对应脚本 sys_dict_data 的 34 行）</summary>
	public static List<TSysDictData> DictData() =>
	[
		Dict(1761600000000000001, 1, "男", "0", "sys_user_gender", remark: "性别男", isDefault: true),
		Dict(1761600000000000002, 2, "女", "1", "sys_user_gender", remark: "性别女"),
		Dict(1761600000000000003, 3, "未知", "2", "sys_user_gender", remark: "性别未知"),
		Dict(1761600000000000004, 1, "显示", "0", "sys_show_hide", listClass: "primary", remark: "显示菜单", isDefault: true),
		Dict(1761600000000000005, 2, "隐藏", "1", "sys_show_hide", listClass: "danger", remark: "隐藏菜单"),
		Dict(1761600000000000006, 1, "正常", "0", "sys_normal_disable", listClass: "primary", remark: "正常状态", isDefault: true),
		Dict(1761600000000000007, 2, "停用", "1", "sys_normal_disable", listClass: "danger", remark: "停用状态"),
		Dict(1761600000000000012, 1, "是", "Y", "sys_yes_no", listClass: "primary", remark: "系统默认是", isDefault: true),
		Dict(1761600000000000013, 2, "否", "N", "sys_yes_no", listClass: "danger", remark: "系统默认否"),
		Dict(1761600000000000014, 1, "通知", "1", "sys_notice_type", listClass: "warning", remark: "通知", isDefault: true),
		Dict(1761600000000000015, 2, "公告", "2", "sys_notice_type", listClass: "success", remark: "公告"),
		Dict(1761600000000000016, 1, "正常", "0", "sys_notice_status", listClass: "primary", remark: "正常状态", isDefault: true),
		Dict(1761600000000000017, 2, "关闭", "1", "sys_notice_status", listClass: "danger", remark: "关闭状态"),
		Dict(1761600000000000018, 1, "新增", "1", "sys_oper_type", listClass: "info", remark: "新增操作"),
		Dict(1761600000000000019, 2, "修改", "2", "sys_oper_type", listClass: "info", remark: "修改操作"),
		Dict(1761600000000000020, 3, "删除", "3", "sys_oper_type", listClass: "danger", remark: "删除操作"),
		Dict(1761600000000000021, 4, "授权", "4", "sys_oper_type", listClass: "primary", remark: "授权操作"),
		Dict(1761600000000000022, 5, "导出", "5", "sys_oper_type", listClass: "warning", remark: "导出操作"),
		Dict(1761600000000000023, 6, "导入", "6", "sys_oper_type", listClass: "warning", remark: "导入操作"),
		Dict(1761600000000000024, 7, "强退", "7", "sys_oper_type", listClass: "danger", remark: "强退操作"),
		Dict(1761600000000000025, 8, "生成代码", "8", "sys_oper_type", listClass: "warning", remark: "生成操作"),
		Dict(1761600000000000026, 9, "清空数据", "9", "sys_oper_type", listClass: "danger", remark: "清空操作"),
		Dict(1761600000000000027, 1, "成功", "0", "sys_common_status", listClass: "primary", remark: "正常状态"),
		Dict(1761600000000000028, 2, "失败", "1", "sys_common_status", listClass: "danger", remark: "停用状态"),
		Dict(1761600000000000029, 99, "其他", "0", "sys_oper_type", listClass: "info", remark: "其他操作"),
		Dict(1761600000000000030, 0, "密码认证", "password", "sys_grant_type", cssClass: "el-check-tag", listClass: "default", remark: "密码认证"),
		Dict(1761600000000000031, 0, "短信认证", "sms", "sys_grant_type", cssClass: "el-check-tag", listClass: "default", remark: "短信认证"),
		Dict(1761600000000000032, 0, "邮件认证", "email", "sys_grant_type", cssClass: "el-check-tag", listClass: "default", remark: "邮件认证"),
		Dict(1761600000000000033, 0, "小程序认证", "xcx", "sys_grant_type", cssClass: "el-check-tag", listClass: "default", remark: "小程序认证"),
		Dict(1761600000000000034, 0, "三方登录认证", "social", "sys_grant_type", cssClass: "el-check-tag", listClass: "default", remark: "三方登录认证"),
		Dict(1761600000000000035, 0, "PC", "pc", "sys_device_type", listClass: "default", remark: "PC"),
		Dict(1761600000000000036, 0, "安卓", "android", "sys_device_type", listClass: "default", remark: "安卓"),
		Dict(1761600000000000037, 0, "iOS", "ios", "sys_device_type", listClass: "default", remark: "iOS"),
		Dict(1761600000000000038, 0, "小程序", "xcx", "sys_device_type", listClass: "default", remark: "小程序"),
	];

	/// <summary>参数配置（对应脚本 sys_config 的 3 行）</summary>
	public static List<TSysConfig> Configs() =>
	[
		Audit(new TSysConfig
		{
			ConfigId = 1761700000000000001,
			ConfigName = "用户管理-账号初始密码",
			ConfigKey = "sys.user.initPassword",
			ConfigValue = "123456",
			ConfigType = SystemConstants.YES,
			Remark = "初始化密码 123456",
		}),
		Audit(new TSysConfig
		{
			ConfigId = 1761700000000000002,
			ConfigName = "账号自助-是否开启用户注册功能",
			ConfigKey = "sys.account.registerUser",
			ConfigValue = "false",
			ConfigType = SystemConstants.YES,
			Remark = "是否开启注册用户功能（true开启，false关闭）",
		}),
		Audit(new TSysConfig
		{
			ConfigId = 1761700000000000003,
			ConfigName = "OSS预览列表资源开关",
			ConfigKey = "sys.oss.previewListResource",
			ConfigValue = "true",
			ConfigType = SystemConstants.YES,
			Remark = "true:开启, false:关闭",
		}),
	];

	/// <summary>
	/// 客户端（对应脚本 sys_client 的 2 行）。
	/// 密钥使用非弱口令；ClientId 仍为 md5(ClientKey + ClientSecret)，
	/// 修改密钥时必须同步更新前端 .env 中的 VITE_APP_CLIENT_ID。
	/// </summary>
	public static List<TSysClient> Clients() =>
	[
		Audit(new TSysClient
		{
			Id = 1762000000000000001,
			ClientId = "e522b6605e2f4c67c99e4911aba9dd5c",
			ClientKey = "pc",
			ClientSecret = "Pc#2026!aB9xQm2s",
			GrantType = "password,social",
			DeviceType = "pc",
			ActiveTimeout = 1800,
			Timeout = 604800,
			Status = SystemConstants.NORMAL,
		}),
		Audit(new TSysClient
		{
			Id = 1762000000000000002,
			ClientId = "ef0121927276756ca5008f81c0843544",
			ClientKey = "app",
			ClientSecret = "App#2026!zR7kTn4w",
			GrantType = "password,sms,social",
			DeviceType = "android",
			AccessPath = "/app/**",
			ActiveTimeout = 1800,
			Timeout = 604800,
			Status = SystemConstants.NORMAL,
		}),
	];

	/// <summary>菜单（对应脚本 sys_menu 的 99 行：目录 / 菜单 / 按钮）</summary>
	public static List<TSysMenu> Menus() =>
	[
		// 一级目录
		Menu(SystemMenuId, "系统管理", 0, 1, "system", SystemConstants.TYPE_DIR, icon: "system", remark: "系统管理目录"),
		Menu(MonitorMenuId, "系统监控", 0, 3, "monitor", SystemConstants.TYPE_DIR, icon: "monitor", remark: "系统监控目录"),
		Menu(1761400000000000004, "官网", 0, 100, "https://www.tianyancha.com/company/2346125636", SystemConstants.TYPE_DIR, icon: "guide", isFrame: true, remark: "官网地址"),
		Menu(DemoMenuId, "测试菜单", 0, 50, "demo", SystemConstants.TYPE_DIR, icon: "star", visible: "1", remark: "测试菜单"),

		// 系统管理子菜单
		Menu(1761400000000000100, "用户管理", SystemMenuId, 1, "user", SystemConstants.TYPE_MENU, "system/user/index", "system:user:list", "user", remark: "用户管理菜单"),
		Menu(1761400000000000101, "角色管理", SystemMenuId, 2, "role", SystemConstants.TYPE_MENU, "system/role/index", "system:role:list", "peoples", remark: "角色管理菜单"),
		Menu(1761400000000000102, "菜单管理", SystemMenuId, 3, "menu", SystemConstants.TYPE_MENU, "system/menu/index", "system:menu:list", "tree-table", remark: "菜单管理菜单"),
		Menu(1761400000000000103, "部门管理", SystemMenuId, 4, "dept", SystemConstants.TYPE_MENU, "system/dept/index", "system:dept:list", "tree", remark: "部门管理菜单"),
		Menu(1761400000000000104, "岗位管理", SystemMenuId, 5, "post", SystemConstants.TYPE_MENU, "system/post/index", "system:post:list", "post", remark: "岗位管理菜单"),
		Menu(1761400000000000105, "字典管理", SystemMenuId, 6, "dict", SystemConstants.TYPE_MENU, "system/dict/index", "system:dict:list", "dict", remark: "字典管理菜单"),
		Menu(1761400000000000106, "参数设置", SystemMenuId, 7, "config", SystemConstants.TYPE_MENU, "system/config/index", "system:config:list", "edit", remark: "参数设置菜单"),
		Menu(1761400000000000107, "通知公告", SystemMenuId, 8, "notice", SystemConstants.TYPE_MENU, "system/notice/index", "system:notice:list", "message", remark: "通知公告菜单"),
		Menu(LogMenuId, "日志管理", SystemMenuId, 9, "log", SystemConstants.TYPE_DIR, icon: "log", remark: "日志管理菜单"),
		Menu(OssMenuId, "文件管理", SystemMenuId, 10, "oss", SystemConstants.TYPE_MENU, "system/oss/index", "system:oss:list", "upload", remark: "文件管理菜单"),
		Menu(ClientMenuId, "客户端管理", SystemMenuId, 11, "client", SystemConstants.TYPE_MENU, "system/client/index", "system:client:list", "international", remark: "客户端管理菜单"),
		Menu(1761400000000000130, "分配用户", SystemMenuId, 2, "role-auth/user/:roleId", SystemConstants.TYPE_MENU, "system/role/authUser", "system:role:edit", "#", visible: "1", isCache: false, activeMenu: "/system/role", remark: "角色管理-分配用户"),
		Menu(1761400000000000131, "分配角色", SystemMenuId, 1, "user-auth/role/:userId", SystemConstants.TYPE_MENU, "system/user/authRole", "system:user:edit", "#", visible: "1", isCache: false, activeMenu: "/system/user", remark: "用户管理-分配角色"),

		// 系统监控子菜单
		Menu(1761400000000000109, "在线用户", MonitorMenuId, 1, "online", SystemConstants.TYPE_MENU, "monitor/online/index", "monitor:online:list", "online", remark: "在线用户菜单"),
		Menu(1761400000000000113, "缓存监控", MonitorMenuId, 5, "cache", SystemConstants.TYPE_MENU, "monitor/cache/index", "monitor:cache:list", "redis", remark: "缓存监控菜单"),

		// 日志管理子菜单
		Menu(OperLogMenuId, "操作日志", LogMenuId, 1, "operlog", SystemConstants.TYPE_MENU, "monitor/operlog/index", "monitor:operlog:list", "form", remark: "操作日志菜单"),
		Menu(LoginInfoMenuId, "登录日志", LogMenuId, 2, "logininfo", SystemConstants.TYPE_MENU, "monitor/logininfo/index", "monitor:logininfo:list", "logininfo", remark: "登录日志菜单"),

		// 测试菜单子菜单
		Menu(DemoTableMenuId, "测试单表", DemoMenuId, 1, "demo", SystemConstants.TYPE_MENU, "demo/demo/index", "demo:demo:list", "#", remark: "测试单表菜单"),
		Menu(TreeTableMenuId, "测试树表", DemoMenuId, 1, "tree", SystemConstants.TYPE_MENU, "demo/tree/index", "demo:tree:list", "#", remark: "测试树表菜单"),

		// 用户管理按钮
		Button(1761400000000001001, "用户查询", 1761400000000000100, 1, "system:user:query"),
		Button(1761400000000001002, "用户新增", 1761400000000000100, 2, "system:user:add"),
		Button(1761400000000001003, "用户修改", 1761400000000000100, 3, "system:user:edit"),
		Button(1761400000000001004, "用户删除", 1761400000000000100, 4, "system:user:remove"),
		Button(1761400000000001005, "用户导出", 1761400000000000100, 5, "system:user:export"),
		Button(1761400000000001006, "用户导入", 1761400000000000100, 6, "system:user:import"),
		Button(1761400000000001007, "重置密码", 1761400000000000100, 7, "system:user:resetPwd"),

		// 角色管理按钮
		Button(1761400000000001008, "角色查询", 1761400000000000101, 1, "system:role:query"),
		Button(1761400000000001009, "角色新增", 1761400000000000101, 2, "system:role:add"),
		Button(1761400000000001010, "角色修改", 1761400000000000101, 3, "system:role:edit"),
		Button(1761400000000001011, "角色删除", 1761400000000000101, 4, "system:role:remove"),
		Button(1761400000000001012, "角色导出", 1761400000000000101, 5, "system:role:export"),

		// 菜单管理按钮
		Button(1761400000000001013, "菜单查询", 1761400000000000102, 1, "system:menu:query"),
		Button(1761400000000001014, "菜单新增", 1761400000000000102, 2, "system:menu:add"),
		Button(1761400000000001015, "菜单修改", 1761400000000000102, 3, "system:menu:edit"),
		Button(1761400000000001016, "菜单删除", 1761400000000000102, 4, "system:menu:remove"),

		// 部门管理按钮
		Button(1761400000000001017, "部门查询", 1761400000000000103, 1, "system:dept:query"),
		Button(1761400000000001018, "部门新增", 1761400000000000103, 2, "system:dept:add"),
		Button(1761400000000001019, "部门修改", 1761400000000000103, 3, "system:dept:edit"),
		Button(1761400000000001020, "部门删除", 1761400000000000103, 4, "system:dept:remove"),

		// 岗位管理按钮
		Button(1761400000000001021, "岗位查询", 1761400000000000104, 1, "system:post:query"),
		Button(1761400000000001022, "岗位新增", 1761400000000000104, 2, "system:post:add"),
		Button(1761400000000001023, "岗位修改", 1761400000000000104, 3, "system:post:edit"),
		Button(1761400000000001024, "岗位删除", 1761400000000000104, 4, "system:post:remove"),
		Button(1761400000000001025, "岗位导出", 1761400000000000104, 5, "system:post:export"),

		// 字典管理按钮
		Button(1761400000000001026, "字典查询", 1761400000000000105, 1, "system:dict:query", "#"),
		Button(1761400000000001027, "字典新增", 1761400000000000105, 2, "system:dict:add", "#"),
		Button(1761400000000001028, "字典修改", 1761400000000000105, 3, "system:dict:edit", "#"),
		Button(1761400000000001029, "字典删除", 1761400000000000105, 4, "system:dict:remove", "#"),
		Button(1761400000000001030, "字典导出", 1761400000000000105, 5, "system:dict:export", "#"),

		// 参数设置按钮
		Button(1761400000000001031, "参数查询", 1761400000000000106, 1, "system:config:query", "#"),
		Button(1761400000000001032, "参数新增", 1761400000000000106, 2, "system:config:add", "#"),
		Button(1761400000000001033, "参数修改", 1761400000000000106, 3, "system:config:edit", "#"),
		Button(1761400000000001034, "参数删除", 1761400000000000106, 4, "system:config:remove", "#"),
		Button(1761400000000001035, "参数导出", 1761400000000000106, 5, "system:config:export", "#"),

		// 通知公告按钮
		Button(1761400000000001036, "公告查询", 1761400000000000107, 1, "system:notice:query", "#"),
		Button(1761400000000001037, "公告新增", 1761400000000000107, 2, "system:notice:add", "#"),
		Button(1761400000000001038, "公告修改", 1761400000000000107, 3, "system:notice:edit", "#"),
		Button(1761400000000001039, "公告删除", 1761400000000000107, 4, "system:notice:remove", "#"),

		// 操作日志按钮
		Button(1761400000000001040, "操作查询", OperLogMenuId, 1, "monitor:operlog:query"),
		Button(1761400000000001041, "操作删除", OperLogMenuId, 2, "monitor:operlog:remove"),
		Button(1761400000000001042, "日志导出", OperLogMenuId, 4, "monitor:operlog:export"),

		// 登录日志按钮
		Button(1761400000000001043, "登录查询", LoginInfoMenuId, 1, "monitor:logininfo:query"),
		Button(1761400000000001044, "登录删除", LoginInfoMenuId, 2, "monitor:logininfo:remove"),
		Button(1761400000000001045, "日志导出", LoginInfoMenuId, 3, "monitor:logininfo:export"),
		Button(1761400000000001050, "账户解锁", LoginInfoMenuId, 4, "monitor:logininfo:unlock"),

		// 在线用户按钮
		Button(1761400000000001046, "在线查询", 1761400000000000109, 1, "monitor:online:query"),
		Button(1761400000000001047, "批量强退", 1761400000000000109, 2, "monitor:online:batchLogout"),
		Button(1761400000000001048, "单条强退", 1761400000000000109, 3, "monitor:online:forceLogout"),

		// 客户端管理按钮
		Button(1761400000000001061, "客户端管理查询", ClientMenuId, 1, "system:client:query"),
		Button(1761400000000001062, "客户端管理新增", ClientMenuId, 2, "system:client:add"),
		Button(1761400000000001063, "客户端管理修改", ClientMenuId, 3, "system:client:edit"),
		Button(1761400000000001064, "客户端管理删除", ClientMenuId, 4, "system:client:remove"),
		Button(1761400000000001065, "客户端管理导出", ClientMenuId, 5, "system:client:export"),

		// 测试单表按钮
		Button(1761400000000001501, "测试单表查询", DemoTableMenuId, 1, "demo:demo:query"),
		Button(1761400000000001502, "测试单表新增", DemoTableMenuId, 2, "demo:demo:add"),
		Button(1761400000000001503, "测试单表修改", DemoTableMenuId, 3, "demo:demo:edit"),
		Button(1761400000000001504, "测试单表删除", DemoTableMenuId, 4, "demo:demo:remove"),
		Button(1761400000000001505, "测试单表导出", DemoTableMenuId, 5, "demo:demo:export"),

		// 测试树表按钮
		Button(1761400000000001507, "测试树表查询", TreeTableMenuId, 1, "demo:tree:query"),
		Button(1761400000000001508, "测试树表新增", TreeTableMenuId, 2, "demo:tree:add"),
		Button(1761400000000001509, "测试树表修改", TreeTableMenuId, 3, "demo:tree:edit"),
		Button(1761400000000001510, "测试树表删除", TreeTableMenuId, 4, "demo:tree:remove"),
		Button(1761400000000001511, "测试树表导出", TreeTableMenuId, 5, "demo:tree:export"),

		// 文件管理按钮
		Button(1761400000000001600, "文件查询", OssMenuId, 1, "system:oss:query"),
		Button(1761400000000001601, "文件上传", OssMenuId, 2, "system:oss:upload"),
		Button(1761400000000001602, "文件下载", OssMenuId, 3, "system:oss:download"),
		Button(1761400000000001603, "文件删除", OssMenuId, 4, "system:oss:remove"),
	];

	/// <summary>构造一个目录或菜单节点。</summary>
	private static TSysMenu Menu(
		long id,
		string name,
		long parentId,
		int order,
		string path,
		string menuType,
		string component = null,
		string perms = null,
		string icon = "#",
		string visible = "0",
		bool isFrame = false,
		bool isCache = true,
		string activeMenu = "",
		string remark = "") => Audit(new TSysMenu
		{
			MenuId = id,
			MenuName = name,
			ParentId = parentId,
			OrderNum = order,
			Path = path,
			Component = component,
			MenuType = menuType,
			Perms = perms,
			Icon = icon,
			Visible = visible,
			IsFrame = isFrame ? SystemConstants.YES : SystemConstants.NO,
			IsCache = isCache ? SystemConstants.YES : SystemConstants.NO,
			ActiveMenu = activeMenu,
			Remark = remark,
		});

	/// <summary>构造一个按钮节点。</summary>
	private static TSysMenu Button(long id, string name, long parentId, int order, string perms, string path = "") =>
		Menu(id, name, parentId, order, path, SystemConstants.TYPE_BUTTON, perms: perms);

	/// <summary>构造一条字典数据。</summary>
	private static TSysDictData Dict(
		long code,
		int sort,
		string label,
		string value,
		string dictType,
		string cssClass = "",
		string listClass = "",
		bool isDefault = false,
		string remark = "") => Audit(new TSysDictData
		{
			DictCode = code,
			DictSort = sort,
			DictLabel = label,
			DictValue = value,
			DictType = dictType,
			CssClass = cssClass,
			ListClass = listClass,
			IsDefault = isDefault ? SystemConstants.YES : SystemConstants.NO,
			Remark = remark,
		});

	/// <summary>追加若干条角色菜单关联。</summary>
	private static void Add(List<TSysRoleMenu> rows, long roleId, params long[] menuIds)
	{
		foreach (var menuId in menuIds)
		{
			rows.Add(new TSysRoleMenu { RoleId = roleId, MenuId = menuId });
		}
	}

	/// <summary>追加一段连续编号的角色菜单关联。</summary>
	private static void AddRange(List<TSysRoleMenu> rows, long roleId, long from, long to)
	{
		for (var menuId = from; menuId <= to; menuId++)
		{
			rows.Add(new TSysRoleMenu { RoleId = roleId, MenuId = menuId });
		}
	}
}
