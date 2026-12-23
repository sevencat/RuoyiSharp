using MapsterMapper;
using ruoc.common.mapping;

namespace ruoc.config.impl;

/// <summary>
/// 基于 Mapster 的对象映射实现（Mapster 依赖仅存在于宿主 admin）
/// </summary>
/// <param name="mapper">Mapster 映射器</param>
public class MapsterObjectMapper(IMapper mapper) : IObjectMapper
{
	/// <inheritdoc />
	public TDestination Map<TDestination>(object source)
	{
		return mapper.Map<TDestination>(source);
	}
}
