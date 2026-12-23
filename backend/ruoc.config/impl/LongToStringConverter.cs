using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ruoc.config.impl;

/// <summary>
/// long 的 JSON 转换器：仅超出 JavaScript 安全整数范围的雪花 ID 输出为字符串，
/// 其余 long（计数、排序、时间戳、超时秒数等）保持数字类型。
/// </summary>
public class LongToStringConverter : JsonConverter<long>
{
	/// <summary>
	/// JavaScript Number 能精确表示的最大整数（2^53 - 1）
	/// </summary>
	private const long MaxSafeInteger = 9007199254740991L;

	// 序列化：超出 JS 安全整数范围才写成字符串，避免雪花 ID 在前端丢精度
	public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
	{
		if (value > MaxSafeInteger || value < -MaxSafeInteger)
		{
			writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
		}
		else
		{
			writer.WriteNumberValue(value);
		}
	}

	// 反序列化：读取字符串或数字并转回 long
	public override long Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.String)
		{
			if (long.TryParse(reader.GetString(), out long result))
			{
				return result;
			}
		}
		else if (reader.TokenType == JsonTokenType.Number)
		{
			return reader.GetInt64();
		}
        
		throw new JsonException($"无法将 {reader.TokenType} 转换为 long。");
	}
}