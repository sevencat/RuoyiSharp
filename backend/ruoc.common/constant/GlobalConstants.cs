namespace ruoc.common.constant;

public class GlobalConstants
{
	/**
 * 全局 redis key (业务无关的key)
 */
	public const string GLOBAL_REDIS_KEY = "global:";

	/**
	 * 验证码 redis key
	 */
	public const string CAPTCHA_CODE_KEY = GLOBAL_REDIS_KEY + "captcha_codes:";

	/**
	 * 防重提交 redis key
	 */
	public const string REPEAT_SUBMIT_KEY = GLOBAL_REDIS_KEY + "repeat_submit:";

	/**
	 * 限流 redis key
	 */
	public const string RATE_LIMIT_KEY = GLOBAL_REDIS_KEY + "rate_limit:";

	/**
	 * 三方认证 redis key
	 */
	public const string SOCIAL_AUTH_CODE_KEY = GLOBAL_REDIS_KEY + "social_auth_codes:";

	/**
	 * 验证码 redis key
	 */
	public const string USER_TOKEN_KEY = GLOBAL_REDIS_KEY + "user_token:";

	/**
	 * 密码错误次数 redis key 前缀（对应 Java 的 CacheNames.PWD_ERR_CNT_KEY）
	 * 完整 key 形如 global:pwd_err_cnt:admin
	 */
	public const string PWD_ERR_CNT_KEY = GLOBAL_REDIS_KEY + "pwd_err_cnt:";

	/**
	 * SSE 连接票据 redis key 前缀：一次性/短时效票据，避免登录 token 暴露在查询串与访问日志中
	 */
	public const string SSE_TICKET_KEY = GLOBAL_REDIS_KEY + "sse_ticket:";

	/**
	 * 在线会话 token 索引（Redis Set）：登录时加入、登出/踢出时移除，替代全库 key 扫描
	 */
	public const string ONLINE_TOKEN_SET_KEY = GLOBAL_REDIS_KEY + "online_tokens";

	/**
	 * 用户状态缓存 key 前缀（值为 "1" 正常 / "0" 停用或删除），用于登录态校验账号当前状态
	 */
	public const string USER_STATUS_KEY = GLOBAL_REDIS_KEY + "user_status:";
}