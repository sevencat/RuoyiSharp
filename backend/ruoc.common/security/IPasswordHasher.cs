namespace ruoc.common.security;

/// <summary>
/// 密码哈希抽象（具体哈希算法由宿主实现，避免向公共层与业务层传递 NuGet 依赖）
/// </summary>
public interface IPasswordHasher
{
	/// <summary>
	/// 对明文密码进行哈希
	/// </summary>
	/// <param name="password">明文密码</param>
	/// <returns>密码哈希值</returns>
	string HashPassword(string password);

	/// <summary>
	/// 校验明文密码与密码哈希是否匹配
	/// </summary>
	/// <param name="password">明文密码</param>
	/// <param name="hashedPassword">已存储的密码哈希</param>
	/// <returns>匹配返回 true</returns>
	bool VerifyPassword(string password, string hashedPassword);
}
