using SharpBoot.Attributes;

namespace ruoyisharp.common.security.config;

/// <summary>
/// 账号安全配置（appsettings.json 的 user.password 节）
/// </summary>
/// <remarks>
/// 对应 Java 版 <c>UserPasswordProperties</c>，用于控制密码重试锁定阈值。
/// 未配置时 <see cref="MaxRetryCount"/> 取 5，与 RuoYi 默认值一致。
/// </remarks>
[Component]
public class PasswordProperties
{
	/// <summary>
	/// 密码最大错误次数，连续错误达到该次数后账号被锁定
	/// </summary>
	[Value("${user.password.maxRetryCount}")]
	public int MaxRetryCount { get; set; } = 5;
}
