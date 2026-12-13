using SharpBoot.Attributes;
using sevencat.common;

namespace ruoyisharp.config.properties;

/// <summary>
/// 本地文件存储配置（appsettings.json 的 oss 节）
/// </summary>
[Component]
public class MyOssConfig
{
	/// <summary>
	/// 存储目录对外暴露的请求路径，需与宿主里的静态文件挂载点一致
	/// </summary>
	public const string RequestPath = "/upload";

	/// <summary>
	/// 存储根目录（绝对路径或相对当前工作目录），未配置时为 <c>{程序目录}/oss-data</c>
	/// </summary>
	[Value("${oss.root}")]
	public string Root { get; set; }

	/// <summary>
	/// 访问地址前缀（如 <c>http://127.0.0.1:7050/upload</c>），未配置时为相对路径 <see cref="RequestPath"/>
	/// </summary>
	[Value("${oss.url}")]
	public string Url { get; set; }

	/// <summary>
	/// 实际使用的存储根目录（绝对路径）
	/// </summary>
	public string EffectiveRoot => Root.IsNotNullOrWhiteSpace()
		? Path.GetFullPath(Root)
		: Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "oss-data");

	/// <summary>
	/// 实际使用的访问地址前缀（去掉尾部斜杠）
	/// </summary>
	public string EffectiveUrl => Url.IsNotNullOrWhiteSpace() ? Url.TrimEnd('/') : RequestPath;
}
