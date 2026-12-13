using SharpBoot.Attributes;

namespace ruoyisharp.common.captcha.config;

[Component]
public class CaptchaProperties
{
	[Value("${captcha.enabled}")]
	public bool Enabled { get; set; }
}