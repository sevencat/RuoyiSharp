using ruoc.common.excel;
using Xunit;

namespace ruoc.tests;

public class ExcelDictConvertTests
{
	[Fact]
	public void ParseConverterExp_BuildsValueToLabelMap()
	{
		var map = ExcelDictConvert.ParseConverterExp("0=男,1=女,2=未知");

		Assert.Equal(3, map.Count);
		Assert.Equal("男", map["0"]);
		Assert.Equal("未知", map["2"]);
	}

	[Fact]
	public void ParseConverterExp_IgnoresBlankAndMalformedEntries()
	{
		var map = ExcelDictConvert.ParseConverterExp("0=男,,bad,=x,2=");

		Assert.Single(map);
		Assert.Equal("男", map["0"]);
	}

	[Fact]
	public void ConvertByMap_HandlesSingleAndMultipleValues()
	{
		var map = ExcelDictConvert.ParseConverterExp("0=正常,1=停用");

		Assert.Equal("正常", ExcelDictConvert.ConvertByMap("0", map));
		Assert.Equal("正常,停用", ExcelDictConvert.ConvertByMap("0,1", map));
		Assert.Equal(string.Empty, ExcelDictConvert.ConvertByMap("9", map));
		Assert.Equal(string.Empty, ExcelDictConvert.ConvertByMap("", map));
	}

	[Fact]
	public void ReverseByMap_HandlesSingleAndMultipleLabels()
	{
		var map = ExcelDictConvert.ParseConverterExp("0=正常,1=停用");

		Assert.Equal("0", ExcelDictConvert.ReverseByMap("正常", map));
		Assert.Equal("0,1", ExcelDictConvert.ReverseByMap("正常,停用", map));
		Assert.Equal(string.Empty, ExcelDictConvert.ReverseByMap("不存在", map));
	}

	[Fact]
	public void ConvertByExp_AndReverseByExp_RoundTrip()
	{
		const string exp = "0=男,1=女";

		Assert.Equal("男,女", ExcelDictConvert.ConvertByExp("0,1", exp));
		Assert.Equal("0,1", ExcelDictConvert.ReverseByExp("男,女", exp));
	}
}
