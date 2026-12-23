namespace ruoc.common.cache;

/// <summary>
/// 缓存客户端抽象：封装登录态、在线会话、状态缓存等使用的键值、对象与集合操作。
/// 由宿主层（ruoc.admin）根据 Redis 是否可用选择 Redis 实现或内存实现；
/// 对象缓存（<see cref="GetAsync{T}"/> / <see cref="SetAsync{T}"/>）由宿主组合 FusionCache 提供
/// L1 内存 + 可选 L2 分布式缓存与 FailSafe 容错，命令级操作（计数、集合、监控）走 Redis 或内存实现。
/// 本抽象放在 common，避免底层公共库直接依赖具体缓存实现（FreeRedis / FusionCache）。
/// </summary>
public interface ICacheClient
{
	/// <summary>
	/// 读取字符串值
	/// </summary>
	/// <param name="key">缓存 key</param>
	/// <returns>缓存值；不存在时返回 null</returns>
	Task<string> GetAsync(string key);

	/// <summary>
	/// 写入字符串值
	/// </summary>
	/// <param name="key">缓存 key</param>
	/// <param name="value">缓存值</param>
	/// <param name="expireSeconds">过期时间（秒）；小于等于 0 表示不过期</param>
	Task SetAsync(string key, string value, int expireSeconds = -1);

	/// <summary>
	/// 读取对象缓存（由宿主 FusionCache 提供 L1/L2 与 FailSafe）
	/// </summary>
	/// <typeparam name="T">对象类型</typeparam>
	/// <param name="key">缓存 key</param>
	/// <returns>缓存对象；不存在时返回默认值</returns>
	Task<T> GetAsync<T>(string key);

	/// <summary>
	/// 写入对象缓存（由宿主 FusionCache 提供 L1/L2 与 FailSafe）
	/// </summary>
	/// <typeparam name="T">对象类型</typeparam>
	/// <param name="key">缓存 key</param>
	/// <param name="value">缓存对象</param>
	/// <param name="duration">过期时长；为 null 时不过期</param>
	Task SetAsync<T>(string key, T value, TimeSpan? duration = null);

	/// <summary>
	/// 原子累加计数
	/// </summary>
	/// <param name="key">缓存 key</param>
	/// <returns>累加后的值</returns>
	Task<long> IncrAsync(string key);

	/// <summary>
	/// 设置 key 过期时间
	/// </summary>
	/// <param name="key">缓存 key</param>
	/// <param name="expire">过期时长</param>
	/// <returns>是否设置成功</returns>
	Task<bool> ExpireAsync(string key, TimeSpan expire);

	/// <summary>
	/// 删除一个或多个 key
	/// </summary>
	/// <param name="keys">缓存 key 集合</param>
	/// <returns>删除的 key 数量</returns>
	Task<long> DelAsync(params string[] keys);

	/// <summary>
	/// 判断集合中是否存在指定成员
	/// </summary>
	/// <param name="key">集合 key</param>
	/// <param name="member">成员</param>
	/// <returns>存在返回 true</returns>
	Task<bool> SIsMemberAsync(string key, string member);

	/// <summary>
	/// 向集合添加成员
	/// </summary>
	/// <param name="key">集合 key</param>
	/// <param name="members">成员集合</param>
	/// <returns>新增成员数量</returns>
	Task<long> SAddAsync(string key, params string[] members);

	/// <summary>
	/// 从集合移除成员
	/// </summary>
	/// <param name="key">集合 key</param>
	/// <param name="members">成员集合</param>
	/// <returns>移除成员数量</returns>
	Task<long> SRemAsync(string key, params string[] members);

	/// <summary>
	/// 获取集合全部成员
	/// </summary>
	/// <param name="key">集合 key</param>
	/// <returns>成员数组；不存在时返回空数组</returns>
	Task<string[]> SMembersAsync(string key);

	/// <summary>
	/// 获取缓存后端信息（对应 Redis INFO，用于缓存监控）
	/// </summary>
	/// <param name="section">可选信息分节，如 commandstats</param>
	/// <returns>INFO 原始文本</returns>
	string Info(string section = null);

	/// <summary>
	/// 当前缓存中的 key 数量
	/// </summary>
	/// <returns>key 数量</returns>
	long DbSize();

	/// <summary>
	/// 清空当前缓存（测试与维护用）
	/// </summary>
	/// <returns>清理的 key 数量</returns>
	Task<long> ClearAsync();
}
