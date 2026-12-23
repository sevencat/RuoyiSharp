namespace ruoc.common.captcha;

/// <summary>
/// 验证码生成服务抽象：随机码与图片渲染由宿主实现（具体验证码库依赖集中在宿主项目）。
/// </summary>
public interface ICaptchaService
{
	/// <summary>
	/// 生成指定长度的随机验证码及对应的 PNG 图片字节。
	/// </summary>
	/// <param name="length">验证码字符长度，默认 6 位</param>
	/// <returns>验证码答案与图片</returns>
	CaptchaResult Generate(int length = 6);
}

/// <summary>
/// 验证码生成结果。
/// </summary>
/// <param name="Code">验证码答案（用于写入缓存校验）</param>
/// <param name="ImageBytes">验证码图片字节（PNG）</param>
public record CaptchaResult(string Code, byte[] ImageBytes);
