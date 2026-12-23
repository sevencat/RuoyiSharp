using SharpBoot.Attributes;
using FreeSql;
using Npgsql;
using sevencat.common;
using ruoc.common.db.util;

namespace ruoc.config;

[Configuration]
public class DbPgsqlConfig
{
	private static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();

	[Bean]
	[ConditionalOnProperty("db:type", HavingValue = "pgsql")]
	public IFreeSql CreatePgsql(IConfiguration cfg)
	{
		var connectionString = CreatePgsqlConnectionString(cfg);

		var fsql = new FreeSqlBuilder()
			.UseConnectionString(DataType.PostgreSQL, connectionString)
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

	/// <summary>
	/// 构造 PostgreSQL 连接串；FreeSql 与 Quartz 共用，保证两边连同一个库。
	/// </summary>
	/// <remarks>
	/// 兼容 <c>postgresql://user:pass@host:port/db?sslmode=Disable</c> URI 形式与
	/// Npgsql 关键字形式 <c>Host=...;Username=...;Password=...;Database=...</c>；
	/// 库名未指定时默认 <c>ruoc</c>。
	/// </remarks>
	/// <param name="cfg">宿主配置。</param>
	public static string CreatePgsqlConnectionString(IConfiguration cfg)
	{
		var dburl = cfg.GetValue<string>("db:url");
		if (dburl.IsNullOrWhiteSpace())
		{
			throw new Exception("db:url未设置postgresql连接参数");
		}

		NpgsqlConnectionStringBuilder builder;
		if (dburl.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
			dburl.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
		{
			var uri = new Uri(dburl);
			builder = new NpgsqlConnectionStringBuilder
			{
				Host = uri.Host,
				Port = uri.Port > 0 ? uri.Port : 5432,
				Username = Uri.UnescapeDataString(uri.UserInfo.Split(':', 2)[0]),
				Database = uri.AbsolutePath.Trim('/')
			};
			if (uri.UserInfo.Contains(':'))
			{
				builder.Password = Uri.UnescapeDataString(uri.UserInfo.Split(':', 2)[1]);
			}

			if (!string.IsNullOrEmpty(uri.Query))
			{
				foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
				{
					var kv = part.Split('=', 2);
					var key = Uri.UnescapeDataString(kv[0]);
					var value = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : "true";
					try
					{
						builder[key] = value;
					}
					catch (ArgumentException)
					{
						// 忽略 Npgsql 不认识的查询参数
					}
				}
			}
		}
		else
		{
			builder = new NpgsqlConnectionStringBuilder(dburl);
		}

		if (builder.Database.IsNullOrWhiteSpace())
		{
			builder.Database = "ruoc";
		}

		builder.Pooling = true;
		return builder.ConnectionString;
	}
}
