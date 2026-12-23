using System.Reflection;
using FreeSql;
using FreeSql.DataAnnotations;
using ruoc.common;
using ruoc.common.db.util;
using ruoc.sys.entity.db;

namespace ruoc.sys.init;

/// <summary>
/// 空库初始化：CodeFirst 建表 + 实体插入 RuoYi 基础数据。
/// </summary>
/// <remarks>
/// <para>
/// 与原来的做法（手工执行 <c>sql/mysql_*.sql</c>）的差别：这里不执行任何 SQL 文本，
/// 表结构由实体上的 FreeSql 特性经 <c>CodeFirst.SyncStructure</c> 生成，
/// 数据由 <see cref="SysSeedData"/> 提供的实体在同一个事务中插入，
/// 因此 sqlite / mysql 两种 provider 都适用。
/// </para>
/// <para>
/// 判定「空库」的依据是 <c>sys_user</c> 表不存在或没有数据；已有数据的库不做任何改动
/// （日常跑起来后 <c>UseAutoSyncStructure(false)</c> 依旧生效，不会在启动时改表结构）。
/// </para>
/// </remarks>
public static class SysDbInitializer
{
	private static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();

	/// <summary>用于判定数据库是否为空的探针表</summary>
	private const string ProbeTable = "sys_user";

	/// <summary>
	/// 从容器解析 <see cref="IFreeSql"/> 后执行空库初始化。
	/// </summary>
	/// <remarks>供宿主在容器构建完成后调用（Program 里不直接引用 FreeSql）。</remarks>
	public static void Init()
	{
		var fsql = IocFactory.GetService<IFreeSql>()
		           ?? throw new InvalidOperationException("未能从容器解析 IFreeSql，请检查 db:type 配置（mysql / sqlite / pgsql）");
		Init(fsql);
	}

	/// <summary>
	/// 检测到空库时建表并写入基础数据。
	/// </summary>
	/// <param name="fsql">FreeSql 实例（由宿主从容器解析后传入）。</param>
	/// <remarks>建表与写入是两个阶段：写入整体包在一个事务里，任一步失败都会整体回滚，下次启动会重新初始化。</remarks>
	public static void Init(IFreeSql fsql)
	{
		ArgumentNullException.ThrowIfNull(fsql);

		Log.Info("开始检查数据库初始化状态，数据库类型：{0}", fsql.Ado.DataType);

		if (HasData(fsql))
		{
			Log.Info("数据库已有数据，跳过初始化");
			// 已有库不会走下面的全量建表，但后续版本新增的列仍需补齐（见 EnsureMessageSchema）
			EnsureSchemaForExistingDb(fsql);
			return;
		}

		Log.Info("检测到数据库为空，开始 CodeFirst 建表并写入 RuoYi 基础数据");

		var entityTypes = DiscoverEntityTypes();
		if (entityTypes.Length == 0)
		{
			Log.Warn("未扫描到任何实体，跳过初始化");
			return;
		}

		fsql.CodeFirst.SyncStructure(entityTypes);
		Log.Info("CodeFirst 建表完成，实体表共 {0} 张", entityTypes.Length);

		// 本次调用是否真的写入了数据（多实例并发启动时只有一个会写）
		var seeded = false;

		// 事务内复核：多实例同时启动时只让第一个写成功
		fsql.UseTransaction(() =>
		{
			if (fsql.Select<TSysUser>().Any())
			{
				Log.Info("其它实例已完成初始化，跳过本次写入");
				return;
			}

			// 种子数据里的 create_by / create_dept / create_time 是脚本中的固定值，
			// 抑制审计回填，避免被覆盖成「当前时间 / 当前登录人」
			FSqlAop.SuppressAudit = true;
			try
			{
				InsertAll(fsql);
			}
			finally
			{
				FSqlAop.SuppressAudit = false;
			}

			seeded = true;
		});

		if (!seeded)
		{
			return;
		}

		Log.Info("RuoYi 基础数据初始化完成");
		Log.Info("======================================================");
		Log.Info(" 超级管理员账号：{0}", SysSeedData.AdminUserName);
		Log.Info(" 管理员初始密码：{0}（请首次登录后立即修改）", SysSeedData.AdminPlainPassword);
		Log.Info("======================================================");
	}

	/// <summary>
	/// 数据库中是否已有业务数据（表不存在视为空库）。
	/// </summary>
	/// <param name="fsql">FreeSql 实例</param>
	/// <returns>已有数据返回 true</returns>
	private static bool HasData(IFreeSql fsql)
	{
		return fsql.DbFirst.ExistsTable(ProbeTable) && fsql.Select<TSysUser>().Any();
	}

	/// <summary>
	/// 对已有数据的库补齐后续版本新增的列/索引。
	/// </summary>
	/// <param name="fsql">FreeSql 实例</param>
	/// <remarks>
	/// <para>
	/// 只处理 <see cref="TSysMessage"/> 这张纯日志表：消息可随时丢弃，即使同步过程出问题
	/// 也不会影响业务数据。其余业务表仍遵循「已有数据不碰结构」的既有约定。
	/// </para>
	/// <para>
	/// FreeSql 的 SyncStructure 是幂等的：已存在的列/索引不会重复创建，只会补缺失项。
	/// </para>
	/// </remarks>
	private static void EnsureSchemaForExistingDb(IFreeSql fsql)
	{
		try
		{
			// 无论旧库是否已有 sys_message，都补建/同步消息表与接收人关联表（SyncStructure 幂等）
			fsql.CodeFirst.SyncStructure<TSysMessage>();
			fsql.CodeFirst.SyncStructure<TSysMessageReceiver>();
			BackfillMessageReceivers(fsql);
			Log.Info("sys_message / sys_message_receiver 表结构同步完成（补齐 ref_id 等新增列并回填接收人）");
		}
		catch (Exception ex)
		{
			// 同步失败不应阻断启动：消息表只影响消息盒子，不阻塞登录与业务功能
			Log.Warn(ex, "sys_message 表结构同步失败，消息盒子的业务关联清理功能将不可用");
		}
	}

	/// <summary>
	/// 为已有 <c>sys_message</c> 数据补齐 <c>sys_message_receiver</c> 关联行（旧数据从 send_user_ids 迁移）
	/// </summary>
	/// <param name="fsql">FreeSql 实例</param>
	private static void BackfillMessageReceivers(IFreeSql fsql)
	{
		var existingIds = fsql.Select<TSysMessageReceiver>()
			.Distinct()
			.ToList(r => r.MessageId)
			.ToHashSet();
		var messages = fsql.Select<TSysMessage>()
			.ToList(m => new { m.MessageId, m.SendUserIds });
		if (messages.Count == 0)
		{
			return;
		}

		var rows = new List<TSysMessageReceiver>();
		foreach (var message in messages)
		{
			if (existingIds.Contains(message.MessageId))
			{
				continue;
			}

			var userIds = ParseUserIds(message.SendUserIds);
			rows.AddRange(userIds.Select(userId => new TSysMessageReceiver
			{
				MessageId = message.MessageId,
				UserId = userId
			}));
		}

		if (rows.Count == 0)
		{
			return;
		}

		for (var i = 0; i < rows.Count; i += 300)
		{
			fsql.Insert(rows.Skip(i).Take(300).ToList()).ExecuteAffrows();
		}

		Log.Info("已为 {0} 条历史消息回填 {1} 条接收人记录", rows.Select(x => x.MessageId).Distinct().Count(), rows.Count);
	}

	/// <summary>
	/// 解析旧字段 <c>send_user_ids</c> 为接收人ID集合；空值或全部非法时回退为全局广播 0
	/// </summary>
	private static List<long> ParseUserIds(string sendUserIds)
	{
		var ids = new List<long>();
		if (!string.IsNullOrWhiteSpace(sendUserIds))
		{
			foreach (var item in sendUserIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
			{
				if (long.TryParse(item, out var id))
				{
					ids.Add(id);
				}
			}
		}

		if (ids.Count == 0)
		{
			ids.Add(0L);
		}

		return ids.Distinct().ToList();
	}

	/// <summary>
	/// 扫描本解决方案中带 <c>[Table]</c> 特性的实体（命名空间限定在 <c>ruoc.*</c>，
	/// 但排除 <c>ruoc.demo.*</c> 示例模块：demo 的 TTestDemo / TTestTree 不应进入生产库表结构）。
	/// 避免把第三方库里可能存在的映射类型一起同步。
	/// </summary>
	/// <returns>实体类型数组</returns>
	private static Type[] DiscoverEntityTypes()
	{
		return AppDomain.CurrentDomain.GetAssemblies()
			.Where(a => !a.IsDynamic)
			.SelectMany(GetLoadableTypes)
			.Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition)
			.Where(t => t.Namespace?.StartsWith("ruoc", StringComparison.Ordinal) == true)
			// 排除示例模块（ruoc.demo.*）的实体表
			.Where(t => t.Namespace?.StartsWith("ruoc.demo", StringComparison.Ordinal) != true)
			.Where(t => t.GetCustomAttribute<TableAttribute>(inherit: false) != null)
			.Distinct()
			.ToArray();
	}

	/// <summary>
	/// 安全地取程序集内类型（部分程序集可能因依赖缺失抛 <see cref="ReflectionTypeLoadException"/>）。
	/// </summary>
	/// <param name="assembly">程序集</param>
	/// <returns>可加载的类型</returns>
	private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
	{
		try
		{
			return assembly.GetTypes();
		}
		catch (ReflectionTypeLoadException ex)
		{
			return ex.Types.Where(t => t != null);
		}
		catch
		{
			return [];
		}
	}

	/// <summary>
	/// 按依赖顺序写入种子数据（先被引用的表，后关联表）。
	/// </summary>
	/// <param name="fsql">FreeSql 实例</param>
	private static void InsertAll(IFreeSql fsql)
	{
		Insert(fsql, SysSeedData.Depts());
		Insert(fsql, SysSeedData.Posts());
		Insert(fsql, SysSeedData.Roles());
		Insert(fsql, SysSeedData.Users());
		Insert(fsql, SysSeedData.Menus());
		Insert(fsql, SysSeedData.RoleMenus());
		Insert(fsql, SysSeedData.UserRoles());
		Insert(fsql, SysSeedData.UserPosts());
		Insert(fsql, SysSeedData.DictTypes());
		Insert(fsql, SysSeedData.DictData());
		Insert(fsql, SysSeedData.Configs());
		Insert(fsql, SysSeedData.Clients());
	}

	/// <summary>
	/// 逐条插入一个实体集合。
	/// </summary>
	/// <typeparam name="T">实体类型</typeparam>
	/// <param name="fsql">FreeSql 实例</param>
	/// <param name="rows">实体集合</param>
	/// <remarks>
	/// 不用 <c>fsql.Insert(集合)</c> 的批量插入：SQLite 默认的参数上限是 999，
	/// 菜单（99 行 × 20 列）这种宽表一次拼进去会超限；初始化只跑一次，逐条插入的耗时可忽略。
	/// </remarks>
	private static void Insert<T>(IFreeSql fsql, IEnumerable<T> rows) where T : class
	{
		var list = rows as IList<T> ?? rows.ToList();
		foreach (var row in list)
		{
			fsql.Insert(row).ExecuteAffrows();
		}

		Log.Info("已写入 {0}：{1} 条", typeof(T).Name, list.Count);
	}
}
