using FreeSql;
using ruoc.common.constant;
using ruoc.common.db.util;
using ruoc.common.entity;
using ruoc.sys.entity.db;
using ruoc.sys.init;
using Xunit;

namespace ruoc.tests;

/// <summary>
/// 数据库层专项测试：与 <see cref="BackendIntegrationTests"/> 共享同一 fixture，
/// 因此同一套用例可通过 <c>RUOC_TEST_DB_TYPE=pgsql</c> 直接跑在 PostgreSQL 上。
/// 覆盖空库初始化、种子数据、跨库查询工具、事务、身份列、布尔列与长文本列等。
/// </summary>
[Collection("Database")]
public class DatabaseTests(BackendIntegrationFixture fixture)
{
	private IFreeSql Fsql => fixture.Fsql;

	// ---------------- 空库建表与种子数据 ----------------

	[Fact]
	public void Init_CreatesTablesAndSeedsCoreData()
	{
		Assert.True(Fsql.DbFirst.ExistsTable("sys_user"));
		Assert.True(Fsql.DbFirst.ExistsTable("sys_menu"));
		Assert.True(Fsql.DbFirst.ExistsTable("sys_role"));
		Assert.True(Fsql.DbFirst.ExistsTable("sys_role_menu"));
		Assert.True(Fsql.DbFirst.ExistsTable("sys_dept"));
		Assert.True(Fsql.DbFirst.ExistsTable("sys_dict_type"));
		Assert.True(Fsql.DbFirst.ExistsTable("sys_dict_data"));
		Assert.True(Fsql.DbFirst.ExistsTable("sys_config"));
		Assert.True(Fsql.DbFirst.ExistsTable("sys_client"));
		Assert.True(Fsql.DbFirst.ExistsTable("sys_message_receiver"));

		Assert.True(Fsql.Select<TSysUser>().Any());
		Assert.True(Fsql.Select<TSysMenu>().Any());
		Assert.True(Fsql.Select<TSysRole>().Any());
		Assert.True(Fsql.Select<TSysDept>().Any());

		var admin = Fsql.Select<TSysUser>()
			.Where(x => x.UserName == SysSeedData.AdminUserName)
			.First();
		Assert.NotNull(admin);
		Assert.Equal(SystemConstants.SUPER_ADMIN_USER_ID, admin!.UserId);
		Assert.Equal(SystemConstants.NORMAL, admin.Status);
		Assert.Equal(SystemConstants.NORMAL, admin.DelFlag);

		// 超级管理员角色存在；超管不走角色菜单关联表，普通角色有关联数据
		var superRole = Fsql.Select<TSysRole>()
			.Where(x => x.RoleKey == SystemConstants.SUPER_ADMIN_ROLE_KEY)
			.First();
		Assert.NotNull(superRole);
		Assert.True(Fsql.Select<TSysRoleMenu>().Any());
	}

	[Fact]
	public void Init_IsIdempotent_OnExistingDatabase()
	{
		var userCount = Fsql.Select<TSysUser>().Count();
		var menuCount = Fsql.Select<TSysMenu>().Count();

		SysDbInitializer.Init(Fsql);

		Assert.Equal(userCount, Fsql.Select<TSysUser>().Count());
		Assert.Equal(menuCount, Fsql.Select<TSysMenu>().Count());
	}

	// ---------------- 跨库查询工具 ----------------

	[Fact]
	public void WhereLike_FuzzyMatch_AndSqlInjectionSafety()
	{
		var hit = Fsql.Select<TSysUser>()
			.WhereLike(SysSeedData.AdminUserName, x => x.UserName)
			.ToList();
		Assert.Contains(hit, x => x.UserName == SysSeedData.AdminUserName);

		// 单引号应被正确转义，不会破坏 SQL 也不会放大结果集
		var injected = Fsql.Select<TSysUser>()
			.WhereLike("admin' OR '1'='1", x => x.UserName)
			.ToList();
		Assert.Empty(injected);

		// 空白值不追加条件
		var all = Fsql.Select<TSysUser>().WhereLike("   ", x => x.UserName).ToList();
		Assert.Equal(Fsql.Select<TSysUser>().Count(), all.Count);
	}

	[Fact]
	public void WhereLike_CaseBehavior_MatchesDatabaseEngine()
	{
		// PostgreSQL 的 LIKE 默认区分大小写；SQLite 对 ASCII 不区分
		var upper = Fsql.Select<TSysUser>()
			.WhereLike(SysSeedData.AdminUserName.ToUpperInvariant(), x => x.UserName)
			.ToList();

		if (fixture.DatabaseKind == DataType.PostgreSQL)
		{
			Assert.DoesNotContain(upper, x => x.UserName == SysSeedData.AdminUserName);
		}
		else
		{
			Assert.Contains(upper, x => x.UserName == SysSeedData.AdminUserName);
		}
	}

	[Fact]
	public void WhereTimeRange_FiltersByBeginAndEnd()
	{
		var now = DateTime.Now;
		// 种子数据 create_time 是固定值（2026-09-10），用覆盖它的宽区间
		var begin = now.AddYears(-10).ToString("yyyy-MM-dd HH:mm:ss");
		var end = now.AddYears(10).ToString("yyyy-MM-dd HH:mm:ss");

		var rows = Fsql.Select<TSysUser>()
			.WhereTimeRange(new Dictionary<string, object> { ["beginTime"] = begin, ["endTime"] = end },
				x => x.CreateTime)
			.ToList();
		Assert.NotEmpty(rows);
		Assert.All(rows, r => Assert.NotNull(r.CreateTime));

		// 只给起始时间 / 结束时间时也应正常工作
		var beginOnly = Fsql.Select<TSysUser>()
			.WhereTimeRange(new Dictionary<string, object> { ["beginTime"] = begin }, x => x.CreateTime)
			.ToList();
		Assert.NotEmpty(beginOnly);

		var pastOnly = Fsql.Select<TSysUser>()
			.WhereTimeRange(new Dictionary<string, object> { ["endTime"] = now.AddYears(-10).ToString("yyyy-MM-dd HH:mm:ss") },
				x => x.CreateTime)
			.ToList();
		Assert.Empty(pastOnly);
	}

	[Fact]
	public void WhereHasTextEq_And_WhereNotNullEq_Work()
	{
		var admin = Fsql.Select<TSysUser>()
			.WhereHasTextEq(SysSeedData.AdminUserName, x => x.UserName)
			.First();
		Assert.NotNull(admin);

		var byId = Fsql.Select<TSysUser>()
			.WhereNotNullEq<TSysUser, long>(SystemConstants.SUPER_ADMIN_USER_ID, x => x.UserId)
			.First();
		Assert.Equal(SystemConstants.SUPER_ADMIN_USER_ID, byId!.UserId);

		var byDept = Fsql.Select<TSysUser>()
			.WhereNotNullEq<TSysUser, long>(admin!.DeptId, x => x.DeptId)
			.ToList();
		Assert.Contains(byDept, x => x.UserId == SystemConstants.SUPER_ADMIN_USER_ID);
	}

	[Fact]
	public async Task ToPage_NormalizesPaging_AndValidatesOrderColumn()
	{
		var p1 = await Fsql.Select<TSysMenu>().ToPage(new PageQuery2 { PageNum = 0, PageSize = 99999 });
		Assert.Equal(1, p1.PageNum);
		Assert.Equal(PageQuery2.MAX_PAGE_SIZE, p1.PageSize);
		Assert.True(p1.Total >= p1.Rows.Count);

		var p2 = await Fsql.Select<TSysMenu>().ToPage(new PageQuery2(1, 3)
		{
			OrderByColumn = nameof(TSysMenu.MenuId),
			IsAsc = "desc"
		});
		Assert.Equal(3, p2.Rows.Count);
		Assert.True(p2.Rows[0].MenuId >= p2.Rows[^1].MenuId);

		// 非法排序列被忽略，不产生 SQL 错误
		var p3 = await Fsql.Select<TSysMenu>().ToPage(new PageQuery2(1, 2)
		{
			OrderByColumn = "menu_id; DROP TABLE sys_user; --",
			IsAsc = "asc"
		});
		Assert.Equal(2, p3.Rows.Count);
		Assert.True(Fsql.DbFirst.ExistsTable("sys_user"));
	}

	// ---------------- 事务、主键与列类型 ----------------

	[Fact]
	public void UseTransaction_CommitsAndRollsBack()
	{
		const string committed = "it_tx_commit";
		const string rolledBack = "it_tx_rollback";
		try
		{
			Fsql.UseTransaction(() =>
			{
				Fsql.Insert(new TSysPost { PostCode = committed, PostName = "事务提交", PostSort = 1, Status = "0" })
					.ExecuteAffrows();
			});
			Assert.True(Fsql.Select<TSysPost>().Any(x => x.PostCode == committed));

			Assert.Throws<InvalidOperationException>(() => Fsql.UseTransaction(() =>
			{
				Fsql.Insert(new TSysPost { PostCode = rolledBack, PostName = "事务回滚", PostSort = 1, Status = "0" })
					.ExecuteAffrows();
				throw new InvalidOperationException("force rollback");
			}));
			Assert.False(Fsql.Select<TSysPost>().Any(x => x.PostCode == rolledBack));
		}
		finally
		{
			Fsql.Delete<TSysPost>().Where(x => x.PostCode == committed || x.PostCode == rolledBack).ExecuteAffrows();
		}
	}

	[Fact]
	public async Task UseTransactionAsync_CommitsAndRollsBack()
	{
		const string committed = "it_atx_commit";
		const string rolledBack = "it_atx_rollback";
		try
		{
			await Fsql.UseTransactionAsync(async orm =>
			{
				await orm.Insert(new TSysPost { PostCode = committed, PostName = "异步提交", PostSort = 1, Status = "0" })
					.ExecuteAffrowsAsync();
			});
			Assert.True(await Fsql.Select<TSysPost>().AnyAsync(x => x.PostCode == committed));

			await Assert.ThrowsAsync<InvalidOperationException>(() => Fsql.UseTransactionAsync(async orm =>
			{
				await orm.Insert(new TSysPost { PostCode = rolledBack, PostName = "异步回滚", PostSort = 1, Status = "0" })
					.ExecuteAffrowsAsync();
				throw new InvalidOperationException("force rollback");
			}));
			Assert.False(await Fsql.Select<TSysPost>().AnyAsync(x => x.PostCode == rolledBack));
		}
		finally
		{
			await Fsql.Delete<TSysPost>()
				.Where(x => x.PostCode == committed || x.PostCode == rolledBack)
				.ExecuteAffrowsAsync();
		}
	}

	[Fact]
	public void SnowflakePrimaryKey_AndAuditFields_AreFilled()
	{
		const string code = "it_snowflake";
		try
		{
			var post = new TSysPost { PostCode = code, PostName = "雪花主键", PostSort = 1, Status = "0" };
			Fsql.Insert(post).ExecuteAffrows();

			Assert.True(post.PostId > 0);
			Assert.NotNull(post.CreateTime);

			var dbRow = Fsql.Select<TSysPost>().Where(x => x.PostId == post.PostId).First();
			Assert.NotNull(dbRow);
			Assert.Equal(code, dbRow!.PostCode);
			Assert.NotNull(dbRow.CreateTime);
		}
		finally
		{
			Fsql.Delete<TSysPost>().Where(x => x.PostCode == code).ExecuteAffrows();
		}
	}

	[Fact]
	public void IdentityColumn_LoginInfo_AutoIncrements()
	{
		// ExecuteIdentity 在 SQLite / PostgreSQL 下都会返回数据库生成的自增值
		var firstId = Fsql.Insert(new TSysLoginInfo { UserName = "it_identity", LoginTime = DateTime.Now })
			.ExecuteIdentity();
		var secondId = Fsql.Insert(new TSysLoginInfo { UserName = "it_identity", LoginTime = DateTime.Now })
			.ExecuteIdentity();

		Assert.True(firstId > 0);
		Assert.True(secondId > firstId);

		try
		{
			var dbRows = Fsql.Select<TSysLoginInfo>()
				.Where(x => x.UserName == "it_identity")
				.OrderBy(x => x.InfoId)
				.ToList();
			Assert.Equal(2, dbRows.Count);
			Assert.Equal(firstId, dbRows[0].InfoId);
			Assert.Equal(secondId, dbRows[1].InfoId);
		}
		finally
		{
			Fsql.Delete<TSysLoginInfo>().Where(x => x.UserName == "it_identity").ExecuteAffrows();
		}
	}

	[Fact]
	public void BooleanColumn_RoleStrictly_RoundTrips()
	{
		const string key = "it_bool_role";
		try
		{
			var role = new TSysRole
			{
				RoleName = "布尔列测试", RoleKey = key, RoleSort = 99, Status = "0",
				MenuCheckStrictly = false, DeptCheckStrictly = true
			};
			Fsql.Insert(role).ExecuteAffrows();

			var dbRow = Fsql.Select<TSysRole>().Where(x => x.RoleKey == key).First();
			Assert.NotNull(dbRow);
			Assert.False(dbRow!.MenuCheckStrictly);
			Assert.True(dbRow.DeptCheckStrictly);
		}
		finally
		{
			Fsql.Delete<TSysRole>().Where(x => x.RoleKey == key).ExecuteAffrows();
		}
	}

	[Fact]
	public void LongTextColumn_StoresOver255Chars()
	{
		const string key = "it_long_text";
		var content = new string('x', 1000) + "_tail";
		try
		{
			var notice = new TSysNotice
			{
				NoticeTitle = key, NoticeContent = content, NoticeType = "1", Status = "0"
			};
			Fsql.Insert(notice).ExecuteAffrows();

			var dbRow = Fsql.Select<TSysNotice>().Where(x => x.NoticeTitle == key).First();
			Assert.NotNull(dbRow);
			Assert.Equal(content, dbRow!.NoticeContent);
		}
		finally
		{
			Fsql.Delete<TSysNotice>().Where(x => x.NoticeTitle == key).ExecuteAffrows();
		}
	}

	// ---------------- 用户排序优先级与行锁支持 ----------------

	[Fact]
	public async Task ApplyUserSort_TakesPrecedenceOverDefaultOrder()
	{
		// 默认排序是 MenuId 升序；用户按 MenuId 降序应盖过默认排序
		var page = await Fsql.Select<TSysMenu>()
			.ApplyUserSort(new PageQuery2(1, 5)
			{
				OrderByColumn = nameof(TSysMenu.MenuId),
				IsAsc = "desc"
			})
			.OrderBy(x => x.MenuId)
			.ToPage(new PageQuery2(1, 5));

		Assert.Equal(5, page.Rows.Count);
		Assert.True(page.Rows[0].MenuId > page.Rows[^1].MenuId);

		// camelCase 列名 + 首尾空格也应识别；IsAsc 为空按升序
		var asc = await Fsql.Select<TSysMenu>()
			.ApplyUserSort(new PageQuery2(1, 5)
			{
				OrderByColumn = "  menuId  ",
				IsAsc = ""
			})
			.OrderByDescending(x => x.MenuId)
			.ToPage(new PageQuery2(1, 5));
		Assert.True(asc.Rows[0].MenuId < asc.Rows[^1].MenuId);

		// 非法列名忽略，不抛异常
		var ignored = await Fsql.Select<TSysMenu>()
			.ApplyUserSort(new PageQuery2(1, 3) { OrderByColumn = "not_a_column", IsAsc = "asc" })
			.OrderByDescending(x => x.MenuId)
			.ToPage(new PageQuery2(1, 3));
		Assert.Equal(3, ignored.Rows.Count);
	}

	[Fact]
	public void SupportsRowLock_And_ForUpdateIfSupported()
	{
		Assert.Equal(fixture.DatabaseKind != DataType.Sqlite, Fsql.SupportsRowLock());

		// FreeSql 要求 ForUpdate 必须在事务内；SQLite 不加 FOR UPDATE，PG 加 FOR UPDATE
		Fsql.UseTransaction(() =>
		{
			var sql = Fsql.Select<TSysUser>()
				.Where(x => x.UserId == SystemConstants.SUPER_ADMIN_USER_ID)
				.ForUpdateIfSupported(Fsql)
				.ToSql();
			Assert.Contains("select", sql, StringComparison.OrdinalIgnoreCase);
			if (fixture.DatabaseKind == DataType.PostgreSQL)
			{
				Assert.Contains("for update", sql, StringComparison.OrdinalIgnoreCase);
			}
			else
			{
				Assert.DoesNotContain("for update", sql, StringComparison.OrdinalIgnoreCase);
			}
		});
	}

	// ---------------- 数据库对象标识符全小写约定（Quartz 自带对象除外） ----------------

	[Fact]
	public void BusinessDatabaseIdentifiers_AreAllLowercase()
	{
		// 1. 源头：实体上的表名 / 列名 / 索引名声明必须全小写
		var entityTypes = typeof(TSysUser).Assembly.GetTypes()
			.Where(t => t.IsClass && t.Namespace == typeof(TSysUser).Namespace)
			.ToArray();
		Assert.NotEmpty(entityTypes);

		foreach (var type in entityTypes)
		{
			foreach (var table in type.GetCustomAttributes(typeof(FreeSql.DataAnnotations.TableAttribute), true)
				         .Cast<FreeSql.DataAnnotations.TableAttribute>())
			{
				Assert.Equal(table.Name.ToLowerInvariant(), table.Name);
			}

			foreach (var prop in type.GetProperties())
			{
				foreach (var col in prop.GetCustomAttributes(typeof(FreeSql.DataAnnotations.ColumnAttribute), true)
					         .Cast<FreeSql.DataAnnotations.ColumnAttribute>())
				{
					if (!string.IsNullOrEmpty(col.Name))
					{
						Assert.Equal(col.Name.ToLowerInvariant(), col.Name);
					}
				}
			}

			// IndexAttribute 第一个参数是索引名；第二个参数是 C# 属性名列表，不属于数据库标识符
			foreach (var idx in type.GetCustomAttributes(typeof(FreeSql.DataAnnotations.IndexAttribute), true)
				         .Cast<FreeSql.DataAnnotations.IndexAttribute>())
			{
				Assert.Equal(idx.Name.ToLowerInvariant(), idx.Name);
			}
		}

		// 2. 落地：实际库中的表名 / 列名 / 索引名（排除 Quartz 及其执行记录表）全小写
		var (tables, columns, indexes) = QueryActualIdentifiers();
		Assert.NotEmpty(tables);
		Assert.All(tables, name => Assert.Equal(name.ToLowerInvariant(), name));
		Assert.All(columns, name => Assert.Equal(name.ToLowerInvariant(), name));
		Assert.All(indexes, name => Assert.Equal(name.ToLowerInvariant(), name));
	}

	private (List<string> Tables, List<string> Columns, List<string> Indexes) QueryActualIdentifiers()
	{
		using var conn = Fsql.Ado.MasterPool.Get();
		var isPg = fixture.DatabaseKind == DataType.PostgreSQL;
		var tables = new List<string>();
		var columns = new List<string>();
		var indexes = new List<string>();

		using (var cmd = conn.Value.CreateCommand())
		{
			cmd.CommandText = isPg
				? "SELECT tablename FROM pg_tables WHERE schemaname='public' AND tablename NOT LIKE 'qrtz%' AND tablename NOT LIKE 'quartz_box%'"
				: "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' AND name NOT LIKE 'qrtz%' AND name NOT LIKE 'quartz_box%'";
			using var reader = cmd.ExecuteReader();
			while (reader.Read()) tables.Add(reader.GetString(0));
		}

		if (isPg)
		{
			using (var cmd = conn.Value.CreateCommand())
			{
				cmd.CommandText = "SELECT column_name FROM information_schema.columns WHERE table_schema='public' AND table_name NOT LIKE 'qrtz%' AND table_name NOT LIKE 'quartz_box%'";
				using var reader = cmd.ExecuteReader();
				while (reader.Read()) columns.Add(reader.GetString(0));
			}

			using (var idxCmd = conn.Value.CreateCommand())
			{
				idxCmd.CommandText = "SELECT indexname FROM pg_indexes WHERE schemaname='public' AND tablename NOT LIKE 'qrtz%' AND tablename NOT LIKE 'quartz_box%'";
				using var idxReader = idxCmd.ExecuteReader();
				while (idxReader.Read()) indexes.Add(idxReader.GetString(0));
			}
		}
		else
		{
			foreach (var table in tables)
			{
				using var colCmd = conn.Value.CreateCommand();
				colCmd.CommandText = $"SELECT name FROM pragma_table_info('{table.Replace("'", "''")}')";
				using var colReader = colCmd.ExecuteReader();
				while (colReader.Read()) columns.Add(colReader.GetString(0));
			}

			using var idxCmd = conn.Value.CreateCommand();
			idxCmd.CommandText = "SELECT name FROM sqlite_master WHERE type='index' AND name NOT LIKE 'sqlite_%' AND tbl_name NOT LIKE 'qrtz%' AND tbl_name NOT LIKE 'quartz_box%'";
			using var idxReader = idxCmd.ExecuteReader();
			while (idxReader.Read()) indexes.Add(idxReader.GetString(0));
		}

		return (tables, columns, indexes);
	}

	// ---------------- 逗号分隔串精确匹配（原 find_in_set 语义） ----------------

	[Fact]
	public void Ancestors_ExactMatch_DoesNotConfuseSuffixIds()
	{
		// 1761000000000000101 是 101 的后缀，拆分精确比较不应误匹配
		var dept = new TSysDept { DeptId = 1, Ancestors = "0,1761000000000000101" };
		var svc = new SysDeptServiceProbe();
		Assert.False(svc.IsInAncestors(dept.Ancestors, 101));
		Assert.True(svc.IsInAncestors(dept.Ancestors, 1761000000000000101));
		Assert.True(svc.IsInAncestors(dept.Ancestors, 0));
		Assert.False(svc.IsInAncestors(null, 0));
	}

	private sealed class SysDeptServiceProbe
	{
		public bool IsInAncestors(string ancestors, long deptId)
		{
			if (string.IsNullOrWhiteSpace(ancestors)) return false;
			return ancestors.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
				.Any(item => long.TryParse(item, out var id) && id == deptId);
		}
	}
}
