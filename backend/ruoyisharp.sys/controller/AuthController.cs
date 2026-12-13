using CaptchaSharp;
using Microsoft.AspNetCore.Mvc;
using sevencat.common.entity;
using ruoyisharp.common.captcha.config;
using ruoyisharp.common.constant;
using ruoyisharp.sys.service;
using ruoyisharp.sys.vo;
using ZiggyCreatures.Caching.Fusion;

namespace ruoyisharp.sys.controller;

[ApiController]
[Route("/api/auth")]
public class AuthController(
	LoginService loginService,
	CaptchaProperties captchaProperties,
	CaptchaRenderer captchaRenderer,
	IFusionCache cache)
{
	public record CaptchaVo(bool CaptchaEnabled, string Uuid, string Img);

	[HttpGet("code")]
	public async Task<R<CaptchaVo>> Code()
	{
		if (!captchaProperties.Enabled)
		{
			return R.Success(new CaptchaVo(false, null, null));
		}

		var uuid = Guid.NewGuid().ToString("N");
		var verifyKey = GlobalConstants.CAPTCHA_CODE_KEY + uuid;
		// 用 CaptchaSharp 的免混淆字母表（去掉 0/O、1/I/L、2/Z、5/S 等），答案只有大写字母和数字
		var code = CaptchaSharp.Extensions.GetUniqueKey(6, CaptchaAlphabets.ConfusableFree);
		await cache.SetAsync(verifyKey, code,
			options => options.SetDuration(TimeSpan.FromMinutes(2)));
		var result = captchaRenderer.Generate(code);
		//这里要加进cache
		return R.Success(new CaptchaVo(true, uuid, Convert.ToBase64String(result)));
	}


	[HttpPost("login")]
	public async Task<R<LoginVo>> Login([FromBody] LoginBody req)
	{
		var rsp = await loginService.login(req);
		return rsp.ToR();
	}

	/**
     * 退出登录
     */
	[HttpPost("logout")]
	public async Task<R> logout()
	{
		await loginService.Logout();
		return R.Ok();
	}
}