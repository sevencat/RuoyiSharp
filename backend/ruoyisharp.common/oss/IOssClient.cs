namespace ruoyisharp.common.oss;

/// <summary>
/// 文件存储抽象
/// </summary>
/// <remarks>
/// 只保留业务真正需要的两个能力：保存（返回可直接访问的地址）与删除。
/// 「读回」不再由本接口承担——<see cref="OssFile.Url"/> 本身就是浏览器 / 前端可直接访问的地址，
/// 下载与预览直接走该地址即可，不必经由这里中转文件流。
/// 对象名（<c>objectName</c>）是相对存储根的路径，可含 <c>/</c> 伪目录。
/// </remarks>
public interface IOssClient
{
	/// <summary>
	/// 保存文件
	/// </summary>
	/// <param name="data">文件内容流，读到流末尾即文件结束</param>
	/// <param name="originalFileName">原始文件名，仅用于取扩展名</param>
	/// <param name="cancellationToken">取消令牌</param>
	/// <returns>对象名与可直接访问的地址</returns>
	Task<OssFile> SaveAsync(Stream data, string originalFileName, CancellationToken cancellationToken = default);

	/// <summary>
	/// 删除文件
	/// </summary>
	/// <param name="objectName">对象名（即 <see cref="OssFile.ObjectName"/>）</param>
	/// <param name="cancellationToken">取消令牌</param>
	/// <remarks>对象不存在也视为删除成功</remarks>
	Task DeleteAsync(string objectName, CancellationToken cancellationToken = default);
}

/// <summary>
/// 文件保存结果
/// </summary>
/// <param name="ObjectName">对象名，入库 <c>sys_oss.file_name</c>，删除时使用</param>
/// <param name="Url">可直接访问的地址，入库 <c>sys_oss.url</c></param>
public readonly record struct OssFile(string ObjectName, string Url);
