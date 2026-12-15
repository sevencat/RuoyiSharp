using System.Globalization;
using SharpBoot.Attributes;
using sevencat.common;
using ruoc.common.oss;
using ruoc.config.properties;

namespace ruoc.config.impl;

/// <summary>
/// 本地文件系统存储（唯一实现）
/// </summary>
/// <remarks>
/// 文件直接写进 <see cref="MyOssConfig.EffectiveRoot"/> 下的 <c>yyyyMMdd/{uuid}{后缀}</c>，
/// 由宿主把该目录挂成静态文件（<see cref="MyOssConfig.RequestPath"/>），
/// 因此返回的 url 可被浏览器 / 前端直接访问，无需任何中转端点。
/// </remarks>
[Component]
public class LocalOssClient(MyOssConfig config) : IOssClient
{
	/// <inheritdoc />
	public async Task<OssFile> SaveAsync(Stream data, string originalFileName,
		CancellationToken cancellationToken = default)
	{
		var objectName = BuildObjectName(originalFileName);
		var filePath = ResolveObjectPath(objectName);
		var dir = Path.GetDirectoryName(filePath);
		if (dir.IsNotNullOrWhiteSpace())
		{
			Directory.CreateDirectory(dir);
		}

		await using (var fileStream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write,
			             FileShare.None, 81920, useAsync: true))
		{
			await data.CopyToAsync(fileStream, cancellationToken);
		}

		return new OssFile(objectName, $"{config.EffectiveUrl}/{objectName}");
	}

	/// <inheritdoc />
	public Task DeleteAsync(string objectName, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var filePath = ResolveObjectPath(objectName);
		// 与 S3 语义一致：对象不存在也视为删除成功
		if (File.Exists(filePath))
		{
			File.Delete(filePath);
		}

		return Task.CompletedTask;
	}

	/// <summary>
	/// 生成对象名：<c>{yyyyMMdd}/{uuid}{后缀}</c>
	/// </summary>
	/// <param name="originalFileName">原始文件名，仅取扩展名</param>
	/// <returns>对象名</returns>
	private static string BuildObjectName(string originalFileName)
	{
		var suffix = Path.GetExtension(originalFileName);
		// 按天分目录，如 20261213/；固定用公历数字，不受区域设置的日期分隔符影响
		var datePath = DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
		return $"{datePath}/{Guid.NewGuid():N}{suffix}";
	}

	/// <summary>
	/// 校验对象名并解析为物理文件绝对路径
	/// </summary>
	/// <param name="objectName">对象名，可含 / 表示多级目录</param>
	/// <returns>对象文件绝对路径</returns>
	/// <exception cref="ArgumentException">对象名为空或越界（含 <c>../</c>）时抛出</exception>
	private string ResolveObjectPath(string objectName)
	{
		if (objectName.IsNullOrWhiteSpace())
		{
			throw new ArgumentException("对象名不能为空", nameof(objectName));
		}

		var root = Path.TrimEndingDirectorySeparator(config.EffectiveRoot);
		string fullPath;
		try
		{
			fullPath = Path.GetFullPath(Path.Combine(root, objectName));
		}
		catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
		{
			// 对象名中出现 Windows 文件名非法字符（如 : * ?）等场景
			throw new ArgumentException($"对象名不合法：{objectName}", nameof(objectName), ex);
		}

		// 归一化后仍须位于存储根目录内，避免对象名中的 ../ 越权访问其他目录；
		// 根目录先去掉尾部分隔符，否则根路径自带尾斜杠时拼接会得到双分隔符，StartsWith 恒为 false。
		// Windows 文件系统不区分大小写，比较时忽略大小写。
		var rootPrefix = root + Path.DirectorySeparatorChar;
		var comparison = OperatingSystem.IsWindows()
			? StringComparison.OrdinalIgnoreCase
			: StringComparison.Ordinal;
		if (!fullPath.StartsWith(rootPrefix, comparison))
		{
			throw new ArgumentException($"对象名越界：{objectName}", nameof(objectName));
		}

		return fullPath;
	}
}
