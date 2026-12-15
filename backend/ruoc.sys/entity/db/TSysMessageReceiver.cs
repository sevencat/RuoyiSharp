using FreeSql.DataAnnotations;

namespace ruoc.sys.entity.db;

/// <summary>
/// 消息接收人关联表 sys_message_receiver
/// </summary>
/// <remarks>
/// 取代 <c>sys_message.send_user_ids</c> 上的 LIKE 扫描：全局消息写一条 <c>user_id = 0</c> 的接收记录，
/// 定向消息按接收人写入多行；查询时按 (UserId, MessageId) 索引做 JOIN，避免字符串匹配导致的全表扫描。
/// </remarks>
[Table(Name = "sys_message_receiver")]
[Index("idx_sys_message_receiver_user", "UserId,MessageId")]
[Index("idx_sys_message_receiver_message", "MessageId")]
public class TSysMessageReceiver
{
	/// <summary>
	/// 消息ID
	/// </summary>
	[Column(Name = "message_id", IsPrimary = true)]
	public long MessageId { get; set; }

	/// <summary>
	/// 接收人ID（0 表示全局广播）
	/// </summary>
	[Column(Name = "user_id", IsPrimary = true)]
	public long UserId { get; set; }
}
