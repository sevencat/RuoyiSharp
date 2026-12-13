using CaptchaSharp;
using ImageFacade;
using SharpBoot.Attributes;

namespace ruoyisharp.common.captcha.config;

[Configuration]
public class CaptchConfig
{
	/// <summary>
	/// 验证码渲染器（CaptchaSharp）。<see cref="CaptchaRenderer"/> 线程安全，注册成单例进程内共享。
	/// </summary>
	/// <param name="engine">共享图像引擎（全局单例，注册在宿主的 <c>ImageConfig</c> 里）。</param>
	/// <remarks>
	/// 引擎走容器注入（全局单例），所以这里 <c>ownsEngine: false</c>——渲染器不能把共享引擎释放掉。
	/// 观感保持与换库前的 SixLaborsCaptcha 一致：灰字、5 条灰/黑干扰线、少量噪点。
	/// 画布宽度由实际文字宽度算出，6 位答案不会被裁掉。
	/// </remarks>
	[Bean]
	public CaptchaRenderer Create(ImageEngine engine)
	{
		var options = new CaptchaOptions
		{
			EncoderType = EncoderTypes.Png,
			TextColor = [Rgba32.Gray],
			DrawLinesColor = [Rgba32.Gray, Rgba32.Black],
			DrawLines = 5,
			NoiseRate = 300,
		};
		return new CaptchaRenderer(options, engine, ownsEngine: false);
	}
}
