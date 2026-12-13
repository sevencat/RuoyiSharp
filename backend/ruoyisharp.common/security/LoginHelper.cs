using ruoyisharp.common.entity;

namespace ruoyisharp.common.security;

public class LoginHelper
{
	public static readonly Lazy<ILoginService> loginService = IocFactory.CreateLazy<ILoginService>();

	public static async Task<long?> GetLoginUid()
	{
		return await loginService.Value.GetLoginuid();
	}

	public static LoginUser FastGetLoginUser()
	{
		return loginService.Value.FastgetLoginUser();
	}
}