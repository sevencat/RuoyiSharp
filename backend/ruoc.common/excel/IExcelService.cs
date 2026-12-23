namespace ruoc.common.excel;

/// <summary>
/// Excel 导入导出服务抽象：具体读写引擎与列映射实现由宿主项目提供，
/// 业务模块只依赖本接口与 <c>ruoc.common.excel.attr</c> 下的特性。
/// </summary>
public interface IExcelService
{
	/// <summary>
	/// 把数据以 xlsx 形式写进当前 HTTP 响应流，下载文件名形如 <c>{sheetName}_yyyyMMddHHmmss.xlsx</c>。
	/// </summary>
	/// <typeparam name="T">Excel 行类型</typeparam>
	/// <param name="rows">数据行</param>
	/// <param name="sheetName">工作表名，同时作为下载文件名前缀</param>
	Task WriteExcelToHttpAsync<T>(IEnumerable<T> rows, string sheetName);

	/// <summary>
	/// 把数据写入内存并返回 xlsx 字节内容。
	/// </summary>
	/// <typeparam name="T">Excel 行类型</typeparam>
	/// <param name="rows">数据行</param>
	/// <param name="sheetName">工作表名</param>
	/// <returns>xlsx 文件字节</returns>
	Task<byte[]> ExportAsync<T>(IEnumerable<T> rows, string sheetName);

	/// <summary>
	/// 从 xlsx 流读取数据（首行为表头），按列特性映射为 <typeparamref name="T"/> 列表。
	/// </summary>
	/// <typeparam name="T">目标行类型，需有无参构造函数</typeparam>
	/// <param name="stream">xlsx 文件流（需可随机访问）</param>
	/// <returns>映射后的数据列表</returns>
	Task<List<T>> ImportAsync<T>(Stream stream) where T : class, new();
}
