namespace ruoyisharp.common;

/// <summary>
/// 全局静态解析入口，替代原先 Autofac.Annotation 提供的 <c>IocFactory</c>。
/// </summary>
/// <remarks>
/// SharpBoot 不暴露静态容器入口，因此由宿主在容器构建完成后调用 <see cref="Init"/> 注入根服务提供者。
/// SharpBoot 的根容器本身就是作用域，这里只用于解析单例；
/// 需要请求级作用域时请走 <c>IHttpContextAccessor</c> 取得 <c>RequestServices</c>。
/// </remarks>
public static class IocFactory
{
	private static IServiceProvider provider;

	/// <summary>由宿主注入根服务提供者。</summary>
	/// <param name="serviceProvider">根服务提供者。</param>
	public static void Init(IServiceProvider serviceProvider)
	{
		provider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
	}

	/// <summary>是否已初始化。</summary>
	public static bool IsReady => provider != null;

	/// <summary>解析服务；未注册时抛出异常。</summary>
	/// <typeparam name="T">服务类型。</typeparam>
	/// <returns>服务实例。</returns>
	public static T GetService<T>()
	{
		var sp = provider
		         ?? throw new InvalidOperationException("IocFactory 尚未初始化，请确认宿主已调用 IocFactory.Init");
		return (T)sp.GetService(typeof(T));
	}

	/// <summary>创建延迟解析的包装，避免静态字段初始化早于容器构建。</summary>
	/// <typeparam name="T">服务类型。</typeparam>
	/// <returns>延迟解析器。</returns>
	public static Lazy<T> CreateLazy<T>()
	{
		return new Lazy<T>(GetService<T>);
	}
}
