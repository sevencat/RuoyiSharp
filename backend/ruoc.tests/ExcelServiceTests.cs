using System.IO.Compression;
using ruoc.common.excel.attr;
using ruoc.config.impl;
using Xunit;

namespace ruoc.tests;

/// <summary>
/// ExcelService 导出/导入往返测试（校验自定义列特性映射与 MiniExcel 实现）
/// </summary>
public class ExcelServiceTests
{
	private sealed class DemoRow
	{
		[ExcelColumn(Name = "序号")]
		public long? Id { get; set; }

		[ExcelIgnore]
		public string Hidden { get; set; }

		[ExcelColumn(Name = "名称")]
		public string Name { get; set; }

		[ExcelColumn(Name = "排序")]
		public int? OrderNum { get; set; }

		[ExcelColumn(Name = "创建时间")]
		public DateTime? CreateTime { get; set; }

		public string Remark { get; set; }
	}

	/// <summary>
	/// 导出后读取 xlsx 内所有 XML 文本，用于断言表头内容与顺序。
	/// </summary>
	private static string ReadAllXmlText(byte[] bytes)
	{
		using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
		var parts = new List<string>();
		foreach (var entry in zip.Entries.Where(e => e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
		{
			using var reader = new StreamReader(entry.Open());
			parts.Add(reader.ReadToEnd());
		}

		return string.Concat(parts);
	}

	[Fact]
	public async Task ExportThenImport_RoundTrips()
	{
		var service = new ExcelService();
		var createTime = new DateTime(2026, 12, 23, 10, 20, 30);
		var rows = new List<DemoRow>
		{
			new()
			{
				Id = 7,
				Hidden = "不应导出",
				Name = "测试名称",
				OrderNum = 3,
				CreateTime = createTime,
				Remark = "备注内容"
			}
		};

		var bytes = await service.ExportAsync(rows, "测试表");
		Assert.NotEmpty(bytes);

		var xml = ReadAllXmlText(bytes);
		Assert.Contains("序号", xml);
		Assert.Contains("名称", xml);
		Assert.Contains("排序", xml);
		Assert.Contains("创建时间", xml);
		Assert.Contains("Remark", xml);
		Assert.DoesNotContain("Hidden", xml);
		Assert.True(xml.IndexOf("序号", StringComparison.Ordinal) < xml.IndexOf("名称", StringComparison.Ordinal));
		Assert.True(xml.IndexOf("名称", StringComparison.Ordinal) < xml.IndexOf("排序", StringComparison.Ordinal));

		using var stream = new MemoryStream(bytes);
		var imported = await service.ImportAsync<DemoRow>(stream);
		var row = Assert.Single(imported);
		Assert.Equal(7, row.Id);
		Assert.Equal("测试名称", row.Name);
		Assert.Equal(3, row.OrderNum);
		Assert.Equal(createTime, row.CreateTime);
		Assert.Equal("备注内容", row.Remark);
		Assert.Null(row.Hidden);
	}

	[Fact]
	public async Task Export_NullCells_DoesNotThrowOrWriteDbNullLiteral()
	{
		var service = new ExcelService();
		var rows = new List<DemoRow>
		{
			new() { Id = null, Name = null, OrderNum = null, CreateTime = null, Remark = null }
		};

		var bytes = await service.ExportAsync(rows, "空值表");
		var xml = ReadAllXmlText(bytes);
		Assert.Contains("序号", xml);
		Assert.DoesNotContain("DBNull", xml, StringComparison.OrdinalIgnoreCase);

		using var stream = new MemoryStream(bytes);
		var imported = await service.ImportAsync<DemoRow>(stream);
		Assert.Empty(imported);
	}

	[Fact]
	public async Task ExportEmptyRows_ProducesHeaderOnlyTemplate()
	{
		var service = new ExcelService();
		var bytes = await service.ExportAsync(new List<DemoRow>(), "导入模板");

		var xml = ReadAllXmlText(bytes);
		Assert.Contains("序号", xml);
		Assert.Contains("名称", xml);

		using var stream = new MemoryStream(bytes);
		var imported = await service.ImportAsync<DemoRow>(stream);
		Assert.Empty(imported);
	}
}
