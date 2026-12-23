namespace ruoc.common.cache;

/// <summary>
/// 缓存客户端抽象：封装登录态、在线会话、状态缓存等使用的键值、对象与集合操作。
/// 所有读写共享同一 key 空间；宿主层统一装配具体实现，有 Redis 时使用分布式二级缓存，
/// 无 Redis 时退化为进程内内存缓存，并支持 L1/L2 容错。
/// 本抽象放在 common，避免公共库直接依赖具体缓存实现。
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
	/// 读取对象缓存（与字符串缓存共享同一 key 空间，由宿主缓存实现提供 L1/L2 与容错）
	/// </summary>
	/// <typeparam name="T">对象类型</typeparam>
	/// <param name="key">缓存 key</param>
	/// <returns>缓存对象；不存在时返回默认值</returns>
	Task<T> GetAsync<T>(string key);

	/// <summary>
	/// 写入对象缓存（与字符串缓存共享同一 key 空间，由宿主缓存实现提供 L1/L2 与容错）
	/// </summary>
	/// <typeparam name="T">对象类型</typeparam>
	/// <param name="key">缓存 key</param>
	/// <param name="value">缓存对象</param>
	/// <param name="duration">过期时长；为 null 时不过期</param>
	Task SetAsync<T>(string key, T value, TimeSpan? duration = null);

	/// <summary>
	/// 累加计数（单实例内串行，跨实例非严格原子）；指定 <paramref name="expire"/> 时在累加写入时同步设置过期时间
	/// </summary>
	/// <param name="key">缓存 key</param>
	/// <param name="expire">过期时长；为 null 或非正数时不过期</param>
	/// <returns>累加后的值</returns>
	Task<long> IncrAsync(string key, TimeSpan? expire = null);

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
