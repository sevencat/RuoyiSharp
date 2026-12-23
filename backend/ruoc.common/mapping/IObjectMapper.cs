namespace ruoc.common.mapping;

/// <summary>
/// 对象映射抽象（具体映射框架由宿主实现，避免向公共层与业务层传递 NuGet 依赖）
/// </summary>
public interface IObjectMapper
{
	/// <summary>
	/// 将源对象映射为目标类型
	/// </summary>
	/// <typeparam name="TDestination">目标类型</typeparam>
	/// <param name="source">源对象</param>
	/// <returns>映射后的目标对象</returns>
	TDestination Map<TDestination>(object source);
}
