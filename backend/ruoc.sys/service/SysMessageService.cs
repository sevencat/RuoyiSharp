using System.Text.Json;
using SharpBoot.Attributes;
using ruoc.common.mapping;
using sevencat.common;
using ruoc.common.db;
using ruoc.common.db.util;
using ruoc.common.enums;
using ruoc.common.security;
using ruoc.sys.dto;
using ruoc.sys.entity.db;
using ruoc.sys.vo;

namespace ruoc.sys.service;

[Component]
public class SysMessageService(
	IFreeSql fsql,
	IObjectMapper mapper,
	IIdGen idgen,
	SseManager sseManager)
{
	/// <summary>
	/// 全局广播接收人标识（所有用户可见）
	/// </summary>
	private const long GLOBAL_USER_ID = 0L;

	/// <summary>
	/// 旧字段 <c>send_user_ids</c> 的全局广播标记
	/// </summary>
	private const string GLOBAL_USER_IDS = "0";

	/// <summary>
	/// <c>sys_message.send_user_ids</c> 列长度上限
	/// </summary>
	private const int SEND_USER_IDS_MAX_LENGTH = 2000;

	/// <summary>
	/// 消息分类：系统消息
	/// </summary>
	public const string CATEGORY_SYSTEM = "system";

	/// <summary>
	/// 消息分类：通知公告
	/// </summary>
	public const string CATEGORY_NOTICE = "notice";

	/// <summary>
	/// 消息分类：工作流
	/// </summary>
	public const string CATEGORY_WORKFLOW = "workflow";

	/// <summary>
	/// 消息盒子每页展示最大条数
	/// </summary>
	private const int BOX_LIMIT = 100;

	/// <summary>
	/// 消息盒子展示消息天数（仅展示30天内）
	/// </summary>
	private const int BOX_DAYS = 30;

	/// <summary>
	/// 根据分类和用户ID查询消息列表
	/// 仅查询30天内、最多100条、按时间倒序
	/// </summary>
	/// <param name="category">消息分类</param>
	/// <param name="userId">用户ID</param>
	/// <returns>消息VO列表</returns>
	public async Task<List<SysMessageVo>> SelectMessageList(string category, long userId)
	{
		// 通过 sys_message_receiver 关联表按 (user_id, message_id) 索引匹配：
		// user_id = 0 表示全局广播，定向消息只写入目标接收人，不再对 send_user_ids 做 LIKE 全扫描。
		var cutoff = DateTime.Now.AddDays(-BOX_DAYS);
		var list = await fsql.Select<TSysMessage, TSysMessageReceiver>()
			.InnerJoin(x => x.t1.MessageId == x.t2.MessageId)
			.Where(x => x.t1.Category == category)
			// 仅查询30天内消息
			.Where(x => x.t1.CreateTime >= cutoff)
			// 全局消息，或当前用户是接收人
			.Where(x => x.t2.UserId == GLOBAL_USER_ID || x.t2.UserId == userId)
			.OrderByDescending(x => x.t1.CreateTime)
			.OrderByDescending(x => x.t1.MessageId)
			// 分页查询（只查第一页，最多100条）
			.Page(1, BOX_LIMIT)
			.ToListAsync(x => x.t1);
		return list.Select(BuildVo).ToList();
	}

	/// <summary>
	/// 查询消息盒子数据：系统消息、通知公告、工作流消息三类并行查询
	/// </summary>
	/// <param name="userId">用户ID</param>
	/// <returns>消息盒子视图对象</returns>
	public async Task<SysMessageBoxVo> SelectMessageBox(long userId)
	{
		var systemTask = SelectMessageList(CATEGORY_SYSTEM, userId);
		var noticeTask = SelectMessageList(CATEGORY_NOTICE, userId);
		var workflowTask = SelectMessageList(CATEGORY_WORKFLOW, userId);
		await Task.WhenAll(systemTask, noticeTask, workflowTask);
		return new SysMessageBoxVo
		{
			SystemList = await systemTask,
			NoticeList = await noticeTask,
			WorkflowList = await workflowTask
		};
	}

	/// <summary>
	/// 存储全局广播消息到数据库并推送给所有在线用户（对应 Java 的 <c>storeAll</c> / <c>publishAll</c>）
	/// </summary>
	/// <param name="payload">消息推送体</param>
	/// <returns>回填消息ID后的消息推送体</returns>
	public async Task<PushPayloadDTO> PublishAll(PushPayloadDTO payload)
	{
		if (payload == null || !SupportsMessageBox(payload))
		{
			return payload;
		}

		var targetUserIds = payload.TargetUserIds?
			.Where(x => x > 0)
			.Distinct()
			.ToList() ?? [];
		// TargetUserIds 显式传入空列表时按全局广播处理
		if (payload.TargetUserIds is { Count: 0 })
		{
			targetUserIds.Clear();
		}

		var message = BuildMessage(payload, targetUserIds);
		// 对应 Java 的 InjectionMetaObjectHandler 自动填充创建人/创建时间
		// 消息盒子按创建时间（近30天）过滤，创建时间必须写入
		message.CreateBy ??= await LoginHelper.GetLoginUid();
		message.CreateTime ??= DateTime.Now;
		message.MessageId = idgen.NextId();

		var receivers = BuildReceivers(message.MessageId, targetUserIds);
		await fsql.UseTransactionAsync(async orm =>
		{
			await orm.Insert(message).ExecuteAffrowsAsync();
			for (var i = 0; i < receivers.Count; i += 300)
			{
				await orm.Insert(receivers.Skip(i).Take(300).ToList()).ExecuteAffrowsAsync();
			}
		});

		payload.MessageId = message.MessageId;
		if (targetUserIds.Count == 0)
		{
			await sseManager.BroadcastAsync(payload);
		}
		else
		{
			await sseManager.SendToUsersAsync(targetUserIds, payload);
		}

		return payload;
	}

	/// <summary>
	/// 存储定向消息到数据库并只推送给指定接收人；接收人为空时不做任何处理（避免退化为全局广播）
	/// </summary>
	/// <param name="payload">消息推送体</param>
	/// <param name="userIds">接收人ID集合</param>
	/// <returns>回填消息ID后的消息推送体</returns>
	public Task<PushPayloadDTO> PublishToUsers(PushPayloadDTO payload, IEnumerable<long> userIds)
	{
		var targetUserIds = userIds?
			.Where(x => x > 0)
			.Distinct()
			.ToList() ?? [];
		if (payload == null || targetUserIds.Count == 0)
		{
			// 空接收人不能落入 PublishAll 的全局广播分支
			return Task.FromResult(payload);
		}

		payload.TargetUserIds = targetUserIds;
		return PublishAll(payload);
	}

	/// <summary>
	/// 消息实体转换为展示VO
	/// </summary>
	/// <param name="entity">消息实体</param>
	/// <returns>消息展示VO</returns>
	private SysMessageVo BuildVo(TSysMessage entity)
	{
		var vo = mapper.Map<SysMessageVo>(entity);
		vo.Data = ParseData(entity.DataJson);
		return vo;
	}

	/// <summary>
	/// 解析JSON数据字符串为对象
	/// </summary>
	/// <param name="dataJson">JSON字符串</param>
	/// <returns>解析后对象</returns>
	private static object ParseData(string dataJson)
	{
		if (string.IsNullOrWhiteSpace(dataJson))
		{
			return null;
		}

		return JsonSerializer.Deserialize<object>(dataJson);
	}

	/// <summary>
	/// 判断消息是否需要存入消息盒子（对应 Java 的 <c>supportsMessageBox</c>）
	/// 仅系统消息、通知消息需要存入
	/// </summary>
	/// <param name="payload">消息推送体</param>
	/// <returns>true 需要存入 false 不需要</returns>
	private static bool SupportsMessageBox(PushPayloadDTO payload)
	{
		// 仅消息/通知类型需要存入，排除LLM大模型消息
		var type = payload.Type;
		if (type != PushTypeEnum.Message.GetTypeValue() && type != PushTypeEnum.Notice.GetTypeValue())
		{
			return false;
		}

		return type != PushTypeEnum.Llm.GetTypeValue()
		       && payload.Source != PushSourceEnum.Llm.GetSourceValue();
	}

	/// <summary>
	/// 根据消息类型/来源自动解析消息分类（对应 Java 的 <c>resolveCategory</c>）
	/// </summary>
	/// <param name="payload">消息推送体</param>
	/// <returns>消息分类（system/notice/workflow）</returns>
	private static string ResolveCategory(PushPayloadDTO payload)
	{
		if (payload.Type == PushTypeEnum.Notice.GetTypeValue()
		    || payload.Source == PushSourceEnum.Notice.GetSourceValue())
		{
			return CATEGORY_NOTICE;
		}

		if (payload.Source == PushSourceEnum.Workflow.GetSourceValue())
		{
			return CATEGORY_WORKFLOW;
		}

		return CATEGORY_SYSTEM;
	}

	/// <summary>
	/// 根据消息分类自动生成消息标题（对应 Java 的 <c>resolveTitle</c>）
	/// </summary>
	/// <param name="payload">消息推送体</param>
	/// <returns>消息标题</returns>
	private static string ResolveTitle(PushPayloadDTO payload)
	{
		return ResolveCategory(payload) switch
		{
			CATEGORY_NOTICE => "通知公告消息",
			CATEGORY_WORKFLOW => "工作流消息",
			_ => "系统消息"
		};
	}

	/// <summary>
	/// 解析消息内容（对应 Java 的 <c>resolveContent</c>，从 data 中提取 noticeContent）
	/// </summary>
	/// <param name="payload">消息推送体</param>
	/// <returns>消息内容</returns>
	private static string ResolveContent(PushPayloadDTO payload)
	{
		if (payload.Data is IDictionary<string, object> map && map.TryGetValue("noticeContent", out var content))
		{
			return Convert.ToString(content);
		}

		return null;
	}

	/// <summary>
	/// 构建消息实体（对应 Java 的 <c>buildMessage</c>，用于数据库存储）
	/// </summary>
	/// <param name="payload">消息推送体</param>
	/// <param name="targetUserIds">目标用户ID集合；为空表示全局广播</param>
	/// <returns>系统消息实体</returns>
	private static TSysMessage BuildMessage(PushPayloadDTO payload, List<long> targetUserIds)
	{
		return new TSysMessage
		{
			// messageId 由 [Snowflake] 在插入时自动填充（对应 Java 的 IdGeneratorUtil.nextLongId()）
			Category = ResolveCategory(payload),
			Type = payload.Type,
			Source = payload.Source,
			Title = ResolveTitle(payload),
			Message = payload.Message,
			Content = ResolveContent(payload),
			DataJson = payload.Data == null ? null : JsonSerializer.Serialize(payload.Data),
			Path = payload.Path,
			// 兼容旧字段：全局广播为 "0"，定向消息保存逗号分隔的接收人（超长时截断，查询以关联表为准）
			SendUserIds = BuildSendUserIds(targetUserIds),
			// 业务主键：业务数据删除/修改时据此反向同步消息
			RefId = payload.RefId
		};
	}

	/// <summary>
	/// 构造旧字段 <c>send_user_ids</c> 的兼容值
	/// </summary>
	private static string BuildSendUserIds(List<long> targetUserIds)
	{
		if (targetUserIds.Count == 0)
		{
			return GLOBAL_USER_IDS;
		}

		var joined = string.Join(",", targetUserIds);
		if (joined.Length <= SEND_USER_IDS_MAX_LENGTH)
		{
			return joined;
		}

		// 超过列宽时按完整 ID 截断，避免把 ID 截成半个
		var sb = new System.Text.StringBuilder();
		foreach (var id in targetUserIds)
		{
			var part = (sb.Length == 0 ? string.Empty : ",") + id;
			if (sb.Length + part.Length > SEND_USER_IDS_MAX_LENGTH)
			{
				break;
			}

			sb.Append(part);
		}

		return sb.ToString();
	}

	/// <summary>
	/// 构造消息接收人关联行：全局广播写一条 user_id=0，定向消息按接收人逐行写入
	/// </summary>
	private static List<TSysMessageReceiver> BuildReceivers(long messageId, List<long> targetUserIds)
	{
		if (targetUserIds.Count == 0)
		{
			return [new TSysMessageReceiver { MessageId = messageId, UserId = GLOBAL_USER_ID }];
		}

		return targetUserIds
			.Select(userId => new TSysMessageReceiver { MessageId = messageId, UserId = userId })
			.ToList();
	}

	/// <summary>
	/// 按业务主键批量删除消息（业务数据被删除时调用）
	/// </summary>
	/// <param name="category">消息分类</param>
	/// <param name="refIds">业务主键集合</param>
	/// <returns>影响行数</returns>
	/// <remarks>
	/// 对应「删除公告时同步清理消息盒子里的对应消息」。仅删除绑定到这些业务主键的消息，
	/// 手工补录或其他来源的消息不受影响。
	/// </remarks>
	public async Task<int> DeleteByRefIds(string category, List<long> refIds)
	{
		if (refIds == null || refIds.Count == 0)
		{
			return 0;
		}

		var messageIds = await fsql.Select<TSysMessage>()
			.Where(m => m.Category == category && m.RefId != null && refIds.Contains(m.RefId.Value))
			.ToListAsync(m => m.MessageId);
		if (messageIds.Count == 0)
		{
			return 0;
		}

		// 消息主体与接收人关联同事务删除，避免留下孤儿关联行
		return fsql.UseTransaction(() =>
		{
			fsql.Delete<TSysMessageReceiver>()
				.Where(r => messageIds.Contains(r.MessageId))
				.ExecuteAffrows();
			return fsql.Delete<TSysMessage>()
				.Where(m => messageIds.Contains(m.MessageId))
				.ExecuteAffrows();
		});
	}

	/// <summary>
	/// 按业务主键同步更新消息内容（业务数据被修改时调用）
	/// </summary>
	/// <param name="category">消息分类</param>
	/// <param name="refId">业务主键</param>
	/// <param name="title">新标题（为空则不修改）</param>
	/// <param name="message">新摘要（为空则不修改）</param>
	/// <param name="content">新正文（为空则不修改）</param>
	/// <param name="dataJson">新的扩展数据 JSON（为空则不修改）</param>
	/// <returns>影响行数</returns>
	/// <remarks>
	/// 只更新仍存在的消息；若该公告当初未产生消息（例如修改的是历史数据），不会新增消息。
	/// </remarks>
	public async Task<int> UpdateByRefId(string category, long refId, string title, string message, string content,
		string dataJson)
	{
		var update = fsql.Update<TSysMessage>()
			.Where(m => m.Category == category && m.RefId == refId);

		update = update
			.SetIf(title.IsNotNullOrWhiteSpace(), m => m.Title, title)
			.SetIf(message.IsNotNullOrWhiteSpace(), m => m.Message, message)
			.SetIf(content != null, m => m.Content, content)
			.SetIf(dataJson.IsNotNullOrWhiteSpace(), m => m.DataJson, dataJson);

		return await update.ExecuteAffrowsAsync();
	}
}