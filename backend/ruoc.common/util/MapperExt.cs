using ruoc.common.mapping;

namespace ruoc.common.util;

public static class MapperExt
{
	private static readonly Lazy<IObjectMapper> _mapper = IocFactory.CreateLazy<IObjectMapper>();

	public static TDestination MapTo<TDestination>(this object source, IObjectMapper mapper)
	{
		return mapper.Map<TDestination>(source);
	}

	public static TDestination MapTo<TDestination>(this object source)
	{
		return _mapper.Value.Map<TDestination>(source);
	}
	
	
}