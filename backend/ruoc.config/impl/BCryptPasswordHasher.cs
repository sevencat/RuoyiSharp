using ruoc.common.security;
using SharpBoot.Attributes;
using BC = BCrypt.Net.BCrypt;

namespace ruoc.config.impl;

/// <summary>
/// 基于 BCrypt.Net-Next 的密码哈希实现（BCrypt 依赖仅存在于 ruoc.config）
/// </summary>
[Component]
public class BCryptPasswordHasher : IPasswordHasher
{
	/// <inheritdoc />
	public string HashPassword(string password)
	{
		return BC.HashPassword(password);
	}

	/// <inheritdoc />
	public bool VerifyPassword(string password, string hashedPassword)
	{
		return BC.Verify(password, hashedPassword);
	}
}
