using System.Data;
using System.Globalization;
using System.Reflection;
using MiniExcelLibs;
using ruoc.common.excel;
using ruoc.common.excel.attr;
using ruoc.common.util;
using SharpBoot.Attributes;

namespace ruoc.config.impl;

/// <summary>
/// 基于 MiniExcel 的 Excel 导入导出实现（MiniExcel 依赖仅存在于 ruoc.config）。
/// </summary>
/// <remarks>
/// <para>列映射由本类根据 <c>ruoc.common.excel.attr</c> 下的自定义特性完成：</para>
/// <list type="bullet">
///   <item><see cref="ExcelColumnAttribute"/>：指定列标题，未标注时用属性名；</item>
///   <item><see cref="ExcelIgnoreAttribute"/>：跳过该属性；</item>
///   <item><see cref="ExcelIgnoreUnannotatedAttribute"/>：类级开关，仅保留标注了 <see cref="ExcelColumnAttribute"/> 的属性。</item>
/// </list>
/// <para>
/// 导出时先把 VO 转换成按列顺序排列的 <see cref="DataTable"/>（列 Caption 即表头），
/// 再交给 MiniExcel 写出，从而不再依赖 MiniExcel 自己的字段特性。
/// 导入时用 MiniExcel 读出动态行，再按表头映射回目标类型。
/// </para>
/// </remarks>
[Component]
public class ExcelService : IExcelService
{
	/// <summary>
	/// xlsx 内容类型
	/// </summary>
	private const string ContentType =
		"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

	/// <inheritdoc />
	public async Task WriteExcelToHttpAsync<T>(IEnumerable<T> rows, string sheetName)
	{
		var bytes = await ExportAsync(rows, sheetName);
		var ctx = HttpUtil.GetCurrentHttpContext();
		var fileName = $"{sheetName}_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
		ctx.Response.ContentType = ContentType;
		ctx.Response.Headers.ContentDisposition = $"attachment;filename*=utf-8''{Uri.EscapeDataString(fileName)}";
		await ctx.Response.Body.WriteAsync(bytes);
	}

	/// <inheritdoc />
	public async Task<byte[]> ExportAsync<T>(IEnumerable<T> rows, string sheetName)
	{
		var columns = ResolveColumns(typeof(T), forExport: true);
		var table = BuildDataTable(columns, rows);

		using var stream = new MemoryStream();
		await stream.SaveAsAsync(table, printHeader: true, sheetName: sheetName, excelType: ExcelType.XLSX);
		return stream.ToArray();
	}

	/// <inheritdoc />
	public Task<List<T>> ImportAsync<T>(Stream stream) where T : class, new()
	{
		var columns = ResolveColumns(typeof(T), forExport: false);
		var propertiesByHeader = new Dictionary<string, PropertyInfo>(StringComparer.Ordinal);
		foreach (var column in columns)
		{
			propertiesByHeader.TryAdd(column.Header, column.Property);
		}

		var result = new List<T>();
		if (propertiesByHeader.Count == 0)
		{
			return Task.FromResult(result);
		}

		// MiniExcel 动态查询返回的是“表头 -> 单元格值”的行字典
		foreach (var item in MiniExcel.Query(stream, useHeaderRow: true))
		{
			if (item is not IDictionary<string, object> row)
			{
				continue;
			}

			var target = new T();
			var hasValue = false;
			foreach (var (header, value) in row)
			{
				if (header == null || !propertiesByHeader.TryGetValue(header.Trim(), out var property))
				{
					continue;
				}

				var converted = ConvertValue(value, property.PropertyType);
				if (converted != null)
				{
					hasValue = true;
				}

				property.SetValue(target, converted);
			}

			if (hasValue)
			{
				result.Add(target);
			}
		}

		return Task.FromResult(result);
	}

	/// <summary>
	/// 解析类型的 Excel 列定义（保持属性声明顺序）。
	/// </summary>
	/// <param name="type">行类型</param>
	/// <param name="forExport">true 取可读属性（导出），false 取可写属性（导入）</param>
	/// <returns>列定义列表</returns>
	private static List<ExcelColumnInfo> ResolveColumns(Type type, bool forExport)
	{
		var ignoreUnannotated = type.GetCustomAttribute<ExcelIgnoreUnannotatedAttribute>() != null;
		return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
			.Where(property => property.GetIndexParameters().Length == 0)
			.Where(property => forExport ? property.CanRead : property.CanWrite)
			.OrderBy(property => property.MetadataToken)
			.Where(property => property.GetCustomAttribute<ExcelIgnoreAttribute>() == null)
			.Select(property => new
			{
				Property = property,
				Column = property.GetCustomAttribute<ExcelColumnAttribute>()
			})
			.Where(item => !ignoreUnannotated || item.Column != null)
			.Select(item => new ExcelColumnInfo(
				item.Property,
				string.IsNullOrEmpty(item.Column?.Name) ? item.Property.Name : item.Column.Name))
			.ToList();
	}

	/// <summary>
	/// 把行数据转换为按列顺序排列的 <see cref="DataTable"/>。
	/// </summary>
	/// <typeparam name="T">行类型</typeparam>
	/// <param name="columns">列定义</param>
	/// <param name="rows">数据行</param>
	/// <returns>DataTable，列 Caption 为导出表头</returns>
	private static DataTable BuildDataTable<T>(List<ExcelColumnInfo> columns, IEnumerable<T> rows)
	{
		var table = new DataTable();
		for (var i = 0; i < columns.Count; i++)
		{
			// 内部列名用 c0/c1 避免表头重复冲突，真实表头放在 Caption（MiniExcel 读 Caption）
			table.Columns.Add(new DataColumn($"c{i}", typeof(object)) { Caption = columns[i].Header });
		}

		if (rows != null)
		{
			foreach (var row in rows)
			{
				if (row == null)
				{
					continue;
				}

				var values = new object[columns.Count];
				for (var i = 0; i < columns.Count; i++)
				{
					values[i] = columns[i].Property.GetValue(row) ?? DBNull.Value;
				}

				table.Rows.Add(values);
			}
		}

		return table;
	}

	/// <summary>
	/// 把 Excel 单元格的值转换为目标属性类型。
	/// </summary>
	/// <param name="value">单元格值</param>
	/// <param name="targetType">目标属性类型</param>
	/// <returns>转换后的值</returns>
	private static object ConvertValue(object value, Type targetType)
	{
		var underlyingType = Nullable.GetUnderlyingType(targetType);
		if (value == null || value == DBNull.Value)
		{
			return IsNonNullableValueType(targetType) ? Activator.CreateInstance(targetType) : null;
		}

		if (value is string text && string.IsNullOrWhiteSpace(text))
		{
			return IsNonNullableValueType(targetType) ? Activator.CreateInstance(targetType) : null;
		}

		var effectiveType = underlyingType ?? targetType;
		if (effectiveType == typeof(string))
		{
			return value.ToString();
		}

		if (effectiveType.IsEnum)
		{
			return value is string enumText
				? Enum.Parse(effectiveType, enumText.Trim(), ignoreCase: true)
				: Enum.ToObject(effectiveType, Convert.ChangeType(value, Enum.GetUnderlyingType(effectiveType),
					CultureInfo.InvariantCulture));
		}

		if (effectiveType == typeof(bool))
		{
			if (value is bool boolValue)
			{
				return boolValue;
			}

			var boolText = value.ToString()?.Trim();
			if (boolText is "1" || string.Equals(boolText, "true", StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}

			if (boolText is "0" || string.Equals(boolText, "false", StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
		}

		if (effectiveType == typeof(DateTime))
		{
			if (value is DateTime dateTime)
			{
				return dateTime;
			}

			if (value is DateTimeOffset dateTimeOffset)
			{
				return dateTimeOffset.LocalDateTime;
			}

			if (DateTime.TryParse(value.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
			{
				return parsed;
			}
		}

		if (value.GetType() == effectiveType)
		{
			return value;
		}

		if (value is IConvertible)
		{
			return Convert.ChangeType(value, effectiveType, CultureInfo.InvariantCulture);
		}

		return value;
	}

	/// <summary>
	/// 判断类型是否为不可空的值类型。
	/// </summary>
	/// <param name="type">类型</param>
	/// <returns>true 不可空值类型</returns>
	private static bool IsNonNullableValueType(Type type)
	{
		return type.IsValueType && Nullable.GetUnderlyingType(type) == null;
	}

	/// <summary>
	/// Excel 列定义。
	/// </summary>
	/// <param name="Property">属性</param>
	/// <param name="Header">列标题</param>
	private sealed record ExcelColumnInfo(PropertyInfo Property, string Header);
}
