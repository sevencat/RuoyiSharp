using System.Text.Json;
using ruoc.config.impl;
using Xunit;

namespace ruoc.tests;

public class LongToStringConverterTests
{
	private static readonly JsonSerializerOptions Options = new()
	{
		Converters = { new LongToStringConverter() }
	};

	[Fact]
	public void Serialize_WritesSnowflakeIdAsString()
	{
		var json = JsonSerializer.Serialize(1761100000000000001L, Options);

		Assert.Equal("\"1761100000000000001\"", json);
	}

	[Theory]
	[InlineData(0L)]
	[InlineData(123L)]
	[InlineData(9007199254740991L)]
	[InlineData(-9007199254740991L)]
	public void Serialize_KeepsSafeIntegerAsNumber(long value)
	{
		var json = JsonSerializer.Serialize(value, Options);

		Assert.Equal(value.ToString(), json);
		Assert.DoesNotContain("\"", json);
	}

	[Fact]
	public void Serialize_WritesNegativeSnowflakeAsString()
	{
		var json = JsonSerializer.Serialize(-1761100000000000001L, Options);

		Assert.Equal("\"-1761100000000000001\"", json);
	}

	[Theory]
	[InlineData("\"1761100000000000001\"")]
	[InlineData("1761100000000000001")]
	public void Deserialize_ReadsStringOrNumber(string json)
	{
		var value = JsonSerializer.Deserialize<long>(json, Options);

		Assert.Equal(1761100000000000001L, value);
	}

	[Fact]
	public void Deserialize_ThrowsForInvalidValue()
	{
		Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<long>("\"abc\"", Options));
	}
}
