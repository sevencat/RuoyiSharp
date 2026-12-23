using dotenv.net;

namespace ruoc.config;

/// <summary>
/// 宿主环境变量配置。
/// </summary>
public static class EnvConfig
{
	/// <summary>
	/// 加载 .env 文件到当前进程环境变量。
	/// </summary>
	public static void Load()
	{
		DotEnv.Load();
	}
}
