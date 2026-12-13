using Microsoft.AspNetCore.Mvc;
using sevencat.common;
using sevencat.common.entity;
using ruoyisharp.common.entity;
using ruoyisharp.common.enums;
using ruoyisharp.common.excel;
using ruoyisharp.common.log.attr;
using ruoyisharp.common.security.attr;
using ruoyisharp.sys.bo;
using ruoyisharp.sys.service;
using ruoyisharp.sys.vo;

namespace ruoyisharp.sys.controller;

/// <summary>
/// 系统访问记录（对应 Java 的 <c>SysLoginInfoController</c>）
/// </summary>
[ApiController]
[Route("/api/monitor/logininfo")]
public class SysLoginInfoController(
	SysLoginInfoService loginInfoService,
	LoginService loginService,
	ExcelDictFormatConverter dictFormatConverter)
{
	/// <summary>
	/// 登录日志导出使用的 sheet 名
	/// </summary>
	private const string ExcelSheetName = "登录日志";

	/// <summary>
	/// 分页查询系统访问记录列表。
	/// </summary>
	/// <param name="bo">查询条件</param>
	/// <param name="pageQuery">分页参数</param>
	/// <returns>访问记录分页结果</returns>
	[SaCheckPermission("monitor:logininfor:list")]
	[HttpGet("list")]
	public async Task<R<PageResult<SysLoginInfoVo>>> List([FromQuery] SysLoginInfoBo bo,
		[FromQuery] PageQuery2 pageQuery)
	{
		return (await loginInfoService.SelectPageLoginInfoList(bo, pageQuery)).ToR();
	}

	/// <summary>
	/// 导出系统访问记录列表。
	/// </summary>
	/// <param name="bo">查询条件</param>
	[Log("登录日志", BusinessTypeEnum.Export)]
	[SaCheckPermission("monitor:logininfor:export")]
	[HttpPost("export")]
	public async Task Export([FromQuery] SysLoginInfoBo bo)
	{
		var list = await loginInfoService.SelectLoginInfoList(bo);
		// 字典转换：对应 Java VO 上 @ExcelDictFormat 的转换器（deviceType 的 sys_device_type、status 的 sys_common_status）
		await dictFormatConverter.ToExcelData(list);
		await list.WriteExcelToHttpAsync(ExcelSheetName);
	}

	/// <summary>
	/// 删除系统访问记录。
	/// </summary>
	/// <param name="infoIds">访问ID串，形如 1,2,3</param>
	/// <returns>操作结果</returns>
	// Java 原注解 @PathVariable Long[] infoIds：Spring 支持 1,2,3 形式，
	// ASP.NET 的 long[] 只认可重复键，这里按字符串接收后自行切分
	[Log("登录日志", BusinessTypeEnum.Delete)]
	[SaCheckPermission("monitor:logininfor:remove")]
	[HttpDelete("{infoIds}")]
	public async Task<R> Remove([FromRoute] string infoIds)
	{
		return ToAjax(await loginInfoService.DeleteLoginInfoByIds(ParseLongList(infoIds)));
	}

	/// <summary>
	/// 清空系统访问记录。
	/// </summary>
	/// <returns>操作结果</returns>
	[Log("登录日志", BusinessTypeEnum.Clean)]
	[SaCheckPermission("monitor:logininfor:remove")]
	[HttpDelete("clean")]
	public async Task<R> Clean()
	{
		return ToAjax(await loginInfoService.CleanLoginInfo());
	}

	/// <summary>
	/// 账号解锁：清除指定账号的密码错误计数。
	/// </summary>
	/// <param name="userName">登录账号</param>
	/// <returns>操作结果</returns>
	/// <remarks>
	/// 对应 Java 的 <c>GET /monitor/logininfor/unlock/{userName}</c>。
	/// 支持逗号分隔的多个账号，与前端批量解锁保持一致。
	/// </remarks>
	[Log("账户解锁", BusinessTypeEnum.Other)]
	[SaCheckPermission("monitor:logininfor:unlock")]
	[HttpGet("unlock/{userName}")]
	public async Task<R> Unlock([FromRoute] string userName)
	{
		if (userName.IsNullOrWhiteSpace())
		{
			return R.Fail("账号不能为空");
		}

		var userNames = userName
			.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		if (userNames.Length == 0)
		{
			return R.Fail("账号不能为空");
		}

		foreach (var name in userNames)
		{
			// 与 Java 版一致：超级管理员账号不允许通过该入口解锁
			if (name == "admin")
			{
				return R.Fail("不允许解锁超级管理员账户");
			}

			await loginService.ClearPasswordErrorCount(name);
		}

		return R.Ok();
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
	/// 解析逗号分隔的ID串（对应 Java 的 <c>Arrays.asList(infoIds)</c>）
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
