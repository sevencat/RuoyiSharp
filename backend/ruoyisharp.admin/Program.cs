using System.Text;
using dotenv.net;
using NLog.Extensions.Logging;
using ruoyisharp.common;
using ruoyisharp.sys;
using ruoyisharp.sys.init;
using SharpBoot.Configuration.Microsoft;
using SharpBoot.DryIoc;
using SharpBoot.Host;

namespace ruoyisharp;

public class Program
{
	private static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();

	public static void Main(string[] args)
	{
		DotEnv.Load();
		var builder = WebApplication.CreateBuilder(args);
		builder.Logging.ClearProviders().AddNLog();
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		var config = builder.Configuration;

		// IoC 容器：SharpBoot 引擎 + DryIoc 后端。
		//!!!缺省使用单例，能用单例就用单例，单例中要使用请求作用域的请用 IocFactory 或 Func<T> 注入
		builder.Host.UseServiceProviderFactory(new SharpBootContainerBuilder()
			.UseBackend(activator => new DryIocContainerBackend(activator))
			.Configure(engine => engine
				.ScanAssemblies(
					typeof(Program).Assembly,
					typeof(CommonModule).Assembly,
					typeof(SysModule).Assembly)
				// [Value("${...}")] 的取值来源就是这里注入的 Microsoft 配置
				.UseConfiguration(config.AsSharpBootView())));

		builder.WebHost.ConfigureKestrel(options =>
		{
			options.Limits.MaxRequestBodySize = 50 * 1024 * 1024; // 50MB
		});

		// MVC / QuartzBox / HostedService 等仍走 Microsoft.Extensions.DependencyInjection，
		// 由 SharpBoot 宿主桥接并入同一个容器
		AppModule.ConfigServices(builder.Services, builder.Environment, config);

		var app = builder.Build();

		// 静态定位入口（替代 Autofac.Annotation 的 IocFactory），必须在容器构建之后注入
		IocFactory.Init(app.Services);

		// 空库自举：CodeFirst 建表 + 实体写入 RuoYi 基础数据（不再执行 sql 脚本）
		SysDbInitializer.Init();

		AppModule.SetupPipeline(app);
		app.Run();
	}
}
