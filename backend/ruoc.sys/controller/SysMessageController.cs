using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using sevencat.common.entity;
using ruoc.common.security;
using ruoc.common.util;
using ruoc.sys.service;
using ruoc.sys.vo;

namespace ruoc.sys.controller;

[ApiController]
[Route("/api/resource/message")]
public class SysMessageController(
	SseManager sseManager,
	LoginService loginService,
	SysMessageService messageService)
{
	/// <summary>
	/// 查询当前用户消息盒子数据
	/// 按系统消息、通知公告、工作流消息分类返回
	/// </summary>
	/// <returns>消息盒子数据</returns>
	[HttpGet("box")]
	public async Task<R<SysMessageBoxVo>> GetBox()
	{
		var loginUid = await LoginHelper.GetLoginUid();
		if (loginUid is not long userId)
		{
			return R.Fail("用户未登录");
		}

		var box = await messageService.SelectMessageBox(userId);
		return box.ToR();
	}

	/// <summary>
	/// 获取 SSE 连接票据（需正常登录态，前端用 Authorization 头调用）
	/// </summary>
	/// <returns>一次性/短时效票据</returns>
	[HttpPost("ticket")]
	public async Task<R<string>> CreateSseTicket()
	{
		var ticket = await loginService.CreateSseTicket();
		if (ticket == null)
		{
			return R.Fail("用户未登录");
		}

		return ticket.ToR();
	}

	[HttpGet]
	public async Task SseConnect([FromQuery] string ticket, CancellationToken cancellationToken)
	{
		var httpcontext = HttpUtil.GetCurrentHttpContext();
		// === 认证逻辑开始 ===
		// EventSource 无法自定义请求头，因此改用短期票据（ticket）认证，避免登录 token 出现在 URL 中
		var session = await loginService.ResolveSseTicket(ticket);
		if (session is not { } s)
		{
			httpcontext.Response.StatusCode = StatusCodes.Status401Unauthorized;
			return;
		}
		// === 认证逻辑结束 ===

		// 交给管理器接管，保持长连接；连接标识使用登录 token，便于强退时精确关闭
		await sseManager.RegisterClientAsync(s.UserId, s.Token, httpcontext, cancellationToken);
	}
}