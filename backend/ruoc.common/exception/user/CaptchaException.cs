namespace ruoc.common.exception.user;

public class CaptchaException : UserException
{
	public CaptchaException()
		: base("user.jcaptcha.error")
	{
	}
}