using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using sevencat.common.entity;

namespace ruoc.common.security.attr;

/// <summary>
/// 角色校验特性（对应 Java 的 <c>cn.dev33.satoken.annotation.SaCheckRole</c>）
/// </summary>
/// <remarks>
/// Java 端由 Sa-Token 拦截器读取该注解并校验当前登录用户角色；
/// C# 端由本特性读取并校验 <c>LoginUser.RolePermission</c>，多个角色时满足其一即可。
/// </remarks>
[AttributeUsage(AttributeTargets.Method)]
public class SaCheckRoleAttribute : ActionFilterAttribute
{
	private readonly string[] _roles;

	/// <summary>
	/// 构造角色校验特性。
	/// </summary>
	/// <param name="roles">允许访问的角色标识</param>
	public SaCheckRoleAttribute(params string[] roles)
	{
		_roles = roles;
	}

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

		// 区分未登录（401，前端据此清理登录态并跳转登录页）与已登录但无角色（403）
		var loginUid = await func.GetLoginuid();
		if (!loginUid.HasValue)
		{
			context.Result = Deny(NotLoginRsp, HttpStatusCode.Unauthorized);
			return;
		}

		if (!await func.CheckRoles(_roles))
		{
			context.Result = Deny(UnAuthRsp);
			return;
		}

		await next();
	}

	private static readonly R UnAuthRsp = R.Fail(ResultCode.DENY, "没有足够权限");
	private static readonly R NotLoginRsp = R.Fail(ResultCode.DENY, "登录状态已过期，请重新登录");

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
