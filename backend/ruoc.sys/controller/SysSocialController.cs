using Microsoft.AspNetCore.Mvc;
using sevencat.common.entity;
using ruoc.common.security;
using ruoc.sys.service;
using ruoc.sys.vo;

namespace ruoc.sys.controller;

/// <summary>
/// 社会化关系（对应 Java 的 <c>SysSocialController</c>）
/// </summary>
// Java 原注解 @Validated：C# 端无等价校验管线，需自行校验
[ApiController]
[Route("/api/system/social")]
public class SysSocialController(SysSocialService socialService)
{
	/// <summary>
	/// 查询当前登录用户的社会化账号绑定列表。
	/// </summary>
	/// <returns>绑定关系列表</returns>
	[HttpGet("list")]
	public async Task<R<List<SysSocialVo>>> List()
	{
		// 对应 Java 的 LoginHelper.getUserId()
		var loginUid = await LoginHelper.GetLoginUid();
		if (loginUid is not long userId)
		{
			return R.Fail("用户未登录");
		}

		return (await socialService.QueryListByUserId(userId)).ToR();
	}
}
