using SharpBoot.Attributes;

namespace ruoc.common.captcha.config;

[Component]
public class CaptchaProperties
{
	[Value("${captcha.enabled}")]
	public bool Enabled { get; set; }
}