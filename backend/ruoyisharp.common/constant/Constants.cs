namespace ruoyisharp.common.constant;

/// <summary>
/// 通用基础常量定义。
/// </summary>
public static class Constants
{
	/// <summary>
	/// UTF-8 字符集
	/// </summary>
	public const string UTF8 = "UTF-8";

	/// <summary>
	/// GBK 字符集
	/// </summary>
	public const string GBK = "GBK";

	/// <summary>
	/// www主域
	/// </summary>
	public const string WWW = "www.";

	/// <summary>
	/// http请求
	/// </summary>
	public const string HTTP = "http://";

	/// <summary>
	/// https请求
	/// </summary>
	public const string HTTPS = "https://";

	/// <summary>
	/// 通用成功标识
	/// </summary>
	public const string SUCCESS = "0";

	/// <summary>
	/// 通用失败标识
	/// </summary>
	public const string FAIL = "1";

	/// <summary>
	/// 登录成功
	/// </summary>
	public const string LOGIN_SUCCESS = "Success";

	/// <summary>
	/// 注销
	/// </summary>
	public const string LOGOUT = "Logout";

	/// <summary>
	/// 注册
	/// </summary>
	public const string REGISTER = "Register";

	/// <summary>
	/// 登录失败
	/// </summary>
	public const string LOGIN_FAIL = "Error";

	/// <summary>
	/// 验证码有效期（分钟）
	/// </summary>
	public const int CAPTCHA_EXPIRATION = 2;

	/// <summary>
	/// 顶级父级id
	/// </summary>
	public const long TOP_PARENT_ID = 0L;

	/// <summary>
	/// 加密头
	/// </summary>
	public const string ENCRYPT_HEADER = "ENC_";
}
