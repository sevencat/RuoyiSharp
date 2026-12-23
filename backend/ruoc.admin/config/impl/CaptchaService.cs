using CaptchaSharp;
using ruoc.common.captcha;
using SharpBoot.Attributes;
using ICaptchaService = ruoc.common.captcha.ICaptchaService;

namespace ruoc.config.impl;

/// <summary>
/// 基于 CaptchaSharp 的验证码生成实现（CaptchaSharp / ImageFacade 依赖仅存在于宿主 admin）。
/// </summary>
[Component]
public class CaptchaService(CaptchaRenderer renderer) : ICaptchaService
{
	/// <inheritdoc />
	public CaptchaResult Generate(int length = 6)
	{
		// 用 CaptchaSharp 的免混淆字母表（去掉 0/O、1/I/L、2/Z、5/S 等），答案只有大写字母和数字
		var code = Extensions.GetUniqueKey(length, CaptchaAlphabets.ConfusableFree);
		var imageBytes = renderer.Generate(code);
		return new CaptchaResult(code, imageBytes);
	}
}
