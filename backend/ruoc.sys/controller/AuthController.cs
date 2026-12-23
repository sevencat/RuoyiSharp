using Microsoft.AspNetCore.Mvc;
using sevencat.common.entity;
using ruoc.common.cache;
using ruoc.common.captcha;
using ruoc.common.captcha.config;
using ruoc.common.constant;
using ruoc.sys.service;
using ruoc.sys.vo;

namespace ruoc.sys.controller;

[ApiController]
[Route("/api/auth")]
public class AuthController(
	LoginService loginService,
	CaptchaProperties captchaProperties,
	ICaptchaService captchaService,
	ICacheClient cacheClient)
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
		// 随机码生成与图片渲染由宿主的 ICaptchaService 实现提供（免混淆字母表）
		var captcha = captchaService.Generate(6);
		await cacheClient.SetAsync(verifyKey, captcha.Code, TimeSpan.FromMinutes(2));
		//这里要加进cache
		return R.Success(new CaptchaVo(true, uuid, Convert.ToBase64String(captcha.ImageBytes)));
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