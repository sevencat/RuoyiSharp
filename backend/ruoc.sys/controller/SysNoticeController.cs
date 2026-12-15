using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using sevencat.common;
using sevencat.common.entity;
using ruoc.common.entity;
using ruoc.common.enums;
using ruoc.common.log.attr;
using ruoc.common.security.attr;
using ruoc.sys.bo;
using ruoc.sys.dto;
using ruoc.sys.service;
using ruoc.sys.validation;
using ruoc.sys.vo;

namespace ruoc.sys.controller;

/// <summary>
/// 公告 信息操作处理（对应 Java 的 <c>SysNoticeController</c>）
/// </summary>
// Java 原注解 @Validated：C# 端无等价校验管线，需自行校验
[ApiController]
[Route("/api/system/notice")]
public class SysNoticeController(
	SysNoticeService noticeService,
	SysDictDataApi dictService,
	SysMessageService messageService)
{
	/// <summary>
	/// 分页查询通知公告列表。
	/// </summary>
	/// <param name="notice">查询条件</param>
	/// <param name="pageQuery">分页参数</param>
	/// <returns>公告分页结果</returns>
	[SaCheckPermission("system:notice:list")]
	[HttpGet("list")]
	public async Task<R<PageResult<SysNoticeVo>>> List([FromQuery] SysNoticeBo notice,
		[FromQuery] PageQuery2 pageQuery)
	{
		return (await noticeService.SelectPageNoticeList(notice, pageQuery)).ToR();
	}

	/// <summary>
	/// 根据通知公告编号获取详细信息
	/// </summary>
	/// <param name="noticeId">公告ID</param>
	/// <returns>公告详情</returns>
	[SaCheckPermission("system:notice:query")]
	[HttpGet("{noticeId:long}")]
	public async Task<R<SysNoticeVo>> GetInfo([FromRoute] long noticeId)
	{
		return (await noticeService.SelectNoticeById(noticeId)).ToR();
	}

	/// <summary>
	/// 新增通知公告，并向消息盒子写入公告摘要。
	/// </summary>
	/// <param name="notice">公告参数</param>
	/// <returns>操作结果</returns>
	[Log("通知公告", BusinessTypeEnum.Insert)]
	// Java 原注解 @RepeatSubmit：C# 端无重复提交拦截，未实现
	[SaCheckPermission("system:notice:add")]
	[HttpPost]
	public async Task<R> Add([FromBody] SysNoticeBo notice)
	{
		var error = BoValidation.ValidateNotice(notice);
		if (error != null)
		{
			return R.Fail(error);
		}

		var rows = await noticeService.InsertNotice(notice);
		if (rows <= 0)
		{
			// 对应 Java 的 R.fail()，其默认提示为「操作失败」
			return R.Fail("操作失败");
		}

		var type = await dictService.SelectDictLabel("sys_notice_type", notice.NoticeType);
		var data = new Dictionary<string, object>(6)
		{
			["noticeType"] = notice.NoticeType,
			["noticeTypeLabel"] = type,
			["noticeTitle"] = notice.NoticeTitle,
			["noticeId"] = notice.NoticeId,
			["noticeContent"] = notice.NoticeContent,
			["status"] = notice.Status
		};

		// Java 为 messageService.publishAll(...)，即「写入 sys_message + PushHelper 推送在线用户」；
		// C# 端由 SysMessageService.PublishAll 落库并通过 SseManager 广播在线用户，前端也可经消息盒子接口读取。
		// 传入 noticeId 作为 RefId：公告后续被删除/修改时据此反向清理或同步消息，避免出现孤儿消息。
		await messageService.PublishAll(PushPayloadDTO.Of(
			PushTypeEnum.Notice,
			PushSourceEnum.Notice,
			$"[{type}] {notice.NoticeTitle}",
			data,
			$"/system/notice?noticeId={notice.NoticeId}",
			notice.NoticeId));

		return R.Ok();
	}

	/// <summary>
	/// 修改通知公告。
	/// </summary>
	/// <param name="notice">公告参数</param>
	/// <returns>操作结果</returns>
	[Log("通知公告", BusinessTypeEnum.Update)]
	// Java 原注解 @RepeatSubmit：C# 端无重复提交拦截，未实现
	[SaCheckPermission("system:notice:edit")]
	[HttpPut]
	public async Task<R> Edit([FromBody] SysNoticeBo notice)
	{
		var error = BoValidation.ValidateNotice(notice);
		if (error != null)
		{
			return R.Fail(error);
		}

		var rows = await noticeService.UpdateNotice(notice);
		if (rows <= 0)
		{
			return ToAjax(rows);
		}

		// 公告改完同步刷新消息盒子里的对应消息，否则标题/正文会停留在旧值
		await SyncMessageOfNotice(notice);
		return ToAjax(rows);
	}

	/// <summary>
	/// 删除通知公告
	/// </summary>
	/// <param name="noticeIds">公告ID串，形如 1,2,3</param>
	/// <returns>操作结果</returns>
	[Log("通知公告", BusinessTypeEnum.Delete)]
	// Java 原注解 @PathVariable Long[] noticeIds：Spring 支持 1,2,3 形式，
	// ASP.NET 的 long[] 只认可重复键，这里按字符串接收后自行切分
	[SaCheckPermission("system:notice:remove")]
	[HttpDelete("{noticeIds}")]
	public async Task<R> Remove([FromRoute] string noticeIds)
	{
		var ids = ParseLongList(noticeIds);
		var rows = await noticeService.DeleteNoticeByIds(ids);
		if (rows <= 0)
		{
			return ToAjax(rows);
		}

		// 公告删除后清理消息盒子里对应消息，避免点开跳到已不存在的详情页
		await messageService.DeleteByRefIds(SysMessageService.CATEGORY_NOTICE, ids);
		return ToAjax(rows);
	}

	/// <summary>
	/// 按公告当前内容刷新消息盒子中的对应消息
	/// </summary>
	/// <param name="notice">公告数据</param>
	private async Task SyncMessageOfNotice(SysNoticeBo notice)
	{
		// 修改场景下 NoticeId 必然有值，这里仅作防御
		if (notice.NoticeId is not { } noticeId)
		{
			return;
		}

		var type = await dictService.SelectDictLabel("sys_notice_type", notice.NoticeType);
		var data = new Dictionary<string, object>(6)
		{
			["noticeType"] = notice.NoticeType,
			["noticeTypeLabel"] = type,
			["noticeTitle"] = notice.NoticeTitle,
			["noticeId"] = noticeId,
			["noticeContent"] = notice.NoticeContent,
			["status"] = notice.Status
		};

		await messageService.UpdateByRefId(
			SysMessageService.CATEGORY_NOTICE,
			noticeId,
			"通知公告消息",
			$"[{type}] {notice.NoticeTitle}",
			notice.NoticeContent,
			JsonSerializer.Serialize(data));
	}

	/// <summary>
	/// 响应结果处理（对应 Java BaseController 的 <c>toAjax</c>）
	/// </summary>
	/// <param name="rows">影响行数</param>
	/// <returns>操作结果</returns>
	private static R ToAjax(int rows)
	{
		return R.CreateDbUpdate(rows);
	}

	/// <summary>
	/// 解析逗号分隔的ID串（对应 Java 的 <c>Arrays.asList(noticeIds)</c>）
	/// </summary>
	/// <param name="value">逗号分隔的ID串</param>
	/// <returns>ID列表</returns>
	private static List<long> ParseLongList(string value)
	{
		if (value.IsNullOrWhiteSpace())
		{
			return [];
		}

		return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Select(item => long.TryParse(item, out var id) ? id : (long?)null)
			.Where(id => id.HasValue)
			.Select(id => id.Value)
			.ToList();
	}
}
