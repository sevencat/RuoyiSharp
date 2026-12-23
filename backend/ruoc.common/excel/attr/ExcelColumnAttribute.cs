namespace ruoc.common.excel.attr;

/// <summary>
/// Excel 列特性：指定属性导出到 Excel 时的列标题（对应 Java 的 <c>@ExcelProperty</c>）。
/// <para>未标注该特性且未标注 <see cref="ExcelIgnoreAttribute"/> 的公开属性，默认以属性名作为列标题导出。</para>
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public class ExcelColumnAttribute : Attribute
{
	/// <summary>
	/// 列标题；为空时使用属性名。
	/// </summary>
	public string Name { get; set; } = string.Empty;
}
