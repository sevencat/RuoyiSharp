namespace ruoc.common.excel.attr;

/// <summary>
/// 导出/导入时忽略该属性（对应 Java 的 <c>@ExcelIgnore</c>）。
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public class ExcelIgnoreAttribute : Attribute
{
}
