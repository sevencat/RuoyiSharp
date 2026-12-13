using SharpBoot.Attributes;
using FreeSql;
using MySqlConnector;
using sevencat.common;
using ruoyisharp.common.db.util;

namespace ruoyisharp.config;

[Configuration]
public class DbMysqlConfig
{
	private static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();

	[Bean]
	[ConditionalOnProperty("db:type", HavingValue = "mysql")]
	public IFreeSql CreateMysql(IConfiguration cfg)
	{
		var dburl = cfg.GetValue<string>("db:url");
		if (dburl.IsNullOrWhiteSpace())
		{
			throw new Exception("db:url未设置mysql连接参数");
		}

		var blder = new MySqlConnectionStringBuilder(dburl)
		{
			AllowZeroDateTime = true,
			OldGuids = true,
			CharacterSet = "utf8",
			Pooling = true,
			IgnoreCommandTransaction = true,
		};
		var connectionString = blder.ToString();

		var fsql = new FreeSqlBuilder()
			.UseConnectionString(DataType.MySql, connectionString)
			.UseNoneCommandParameter(true)
			.UseAutoSyncStructure(false)
			.Build();

		fsql.UseJsonMap();
		var showsql = cfg.GetValue<int>("db:showsql");
		if (showsql == 1)
			fsql.Aop.CurdBefore += (_, e) => { Log.Info(e.Sql); };
		FSqlAop.SetupFreesql(fsql);
		return fsql;
	}
}