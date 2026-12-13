using System.Data.SQLite;
using SharpBoot.Attributes;
using sevencat.common;
using ruoyisharp.common.db.util;

namespace ruoyisharp.config;

[Configuration]
public class DbSqliteConfig
{
	// db:shortfn 没配时用的默认库文件名（不带扩展名）
	public const string DefaultDbShortName = "ruoyisharp";

	private static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();

	//一个是长名字，一个是短名字
	[Bean]
	[ConditionalOnProperty("db:type", HavingValue = "sqlite")]
	public IFreeSql CreateSqliteDb(IConfiguration cfg)
	{
		var dbconnbuilder = CreateSqliteConnectionStringBuilder(cfg);

		var fsql = new FreeSql.FreeSqlBuilder()
			.UseConnectionString(FreeSql.DataType.Sqlite, dbconnbuilder.ToString())
			.UseAutoSyncStructure(false)
			.Build();
		fsql.UseJsonMap();
		var showsql = cfg.GetValue<int>("db:showsql");
		if (showsql == 1)
			fsql.Aop.CurdBefore += (_, e) => { Log.Info(e.Sql); };
		FSqlAop.SetupFreesql(fsql);
		return fsql;
	}

	/// <summary>
	/// 按 <c>db:fullfn</c> / <c>db:shortfn</c> 解析出 SQLite 库文件路径，文件不存在时创建。
	/// </summary>
	/// <remarks>
	/// 全名优先；只给了短名就用可执行目录下的 <c>&lt;shortfn&gt;.db</c>；两个都没配则用 <see cref="DefaultDbShortName"/>。
	/// <b>所有需要 SQLite 库路径的地方都必须调这个方法</b>：Quartz 的 AdoJobStore 早先自己拼了一份，
	/// 漏了短名的默认值，算出来是空库 <c>.db</c>，而 QRTZ_* 表建在业务库，启动后就报 no such table: QRTZ_TRIGGERS。
	/// </remarks>
	/// <param name="cfg">宿主配置。</param>
	public static string ResolveSqliteDbFile(IConfiguration cfg)
	{
		var dbfn = cfg.GetValue<string>("db:fullfn");
		if (!dbfn.IsNullOrWhiteSpace())
			return dbfn;

		//如果长名字没有设置
		var shortfn = cfg.GetValue<string>("db:shortfn");
		if (shortfn.IsNullOrWhiteSpace())
			shortfn = DefaultDbShortName;

		var exedir = AppDomain.CurrentDomain.BaseDirectory;
		dbfn = Path.Combine(exedir, shortfn + ".db");
		Log.Info("数据库文件为:{0}", dbfn);
		if (!File.Exists(dbfn))
			SQLiteConnection.CreateFile(dbfn);

		return dbfn;
	}

	/// <summary>
	/// 构造 SQLite 连接参数；FreeSql 和 Quartz 共用，保证两边连的是同一个文件、同一套锁与日志参数。
	/// </summary>
	/// <remarks>
	/// 同一个文件被两个组件同时写（Quartz 写 QRTZ_* 表、业务写 sys_* 表），
	/// WAL 与 BusyTimeout 必须一致，否则容易出现 database is locked 或者一边看不到另一边的提交。
	/// </remarks>
	/// <param name="cfg">宿主配置。</param>
	public static SQLiteConnectionStringBuilder CreateSqliteConnectionStringBuilder(IConfiguration cfg)
	{
		var busytimeout = cfg.GetValue<int>("db:busytimeout");
		if (busytimeout <= 0)
			busytimeout = 8000;

		var dbconnbuilder = new SQLiteConnectionStringBuilder
		{
			DataSource = ResolveSqliteDbFile(cfg),
			JournalMode = SQLiteJournalModeEnum.Wal,
			BusyTimeout = busytimeout, //8秒
			SyncMode = SynchronizationModes.Normal,
			CacheSize = -32000,
			Pooling = true,
		};

		return dbconnbuilder;
	}
}