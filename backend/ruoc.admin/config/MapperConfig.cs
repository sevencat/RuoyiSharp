using System.Reflection;
using SharpBoot.Attributes;
using Mapster;
using MapsterMapper;
using ruoc.common.mapping;
using ruoc.config.impl;

namespace ruoc.config;

[Configuration]
public class MapperConfig
{
	[Bean]
	public IObjectMapper CreateMapper()
	{
		var config = TypeAdapterConfig.GlobalSettings;
		// 扫描当前程序集中的所有实现 IRegister 的配置类（选填，用于解耦配置）
		config.Scan(Assembly.GetExecutingAssembly());
		return new MapsterObjectMapper(new Mapper());
	}
}