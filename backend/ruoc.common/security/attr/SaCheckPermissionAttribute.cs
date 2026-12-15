using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using sevencat.common.entity;

namespace ruoc.common.security.attr;

[AttributeUsage(AttributeTargets.Method)]
public class SaCheckPermissionAttribute(string perm) : ActionFilterAttribute
{
	private static readonly R UnAuthRsp = R.Fail(ResultCode.DENY, "没有足够权限");
	private static readonly R NotLoginRsp = R.Fail(ResultCode.DENY, "登录状态已过期，请重新登录");

	public override async Task OnActionExecutionAsync(
		ActionExecutingContext context,
		ActionExecutionDelegate next)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(next);
		var func = filterFunc.Value;
		// 权限校验设施不可用时按无权限处理（fail-closed），不能直接放行
		if (func == null)
		{
			context.Result = Deny(UnAuthRsp);
			return;
		}

		// 区分未登录（401，前端据此清理登录态并跳转登录页）与已登录但无权限（403）
		var loginUid = await func.GetLoginuid();
		if (!loginUid.HasValue)
		{
			context.Result = Deny(NotLoginRsp, HttpStatusCode.Unauthorized);
			return;
		}

		if (!await func.CheckPermissions(perm))
		{
			context.Result = Deny(UnAuthRsp);
			return;
		}

		await next();
	}

	private static JsonResult Deny(R rsp, HttpStatusCode status = HttpStatusCode.Forbidden)
	{
		return new JsonResult(rsp)
		{
			StatusCode = (int)status
		};
	}

	private static readonly Lazy<ILoginService> filterFunc =
		IocFactory.CreateLazy<ILoginService>();
}