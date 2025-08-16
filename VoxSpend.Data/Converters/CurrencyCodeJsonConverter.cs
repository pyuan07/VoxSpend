using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Converters;

/// <summary>
/// Custom JSON converter for CurrencyCode enum to handle string-to-enum conversion
/// This enables frontend to send currency codes as strings (e.g., "MYR") 
/// while backend uses numeric enum values
/// </summary>
public class CurrencyCodeJsonConverter : JsonConverter<CurrencyCode>
{
    public override CurrencyCode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var stringValue = reader.GetString();
            if (string.IsNullOrEmpty(stringValue))
            {
                throw new JsonException("Currency code cannot be null or empty");
            }
            
            // Try to parse the string as an enum
            if (Enum.TryParse<CurrencyCode>(stringValue, ignoreCase: true, out var enumValue))
            {
                return enumValue;
            }
            
            throw new JsonException($"Invalid currency code: {stringValue}");
        }
        
        if (reader.TokenType == JsonTokenType.Number)
        {
            var numericValue = reader.GetInt32();
            if (Enum.IsDefined(typeof(CurrencyCode), numericValue))
            {
                return (CurrencyCode)numericValue;
            }
            
            throw new JsonException($"Invalid currency code numeric value: {numericValue}");
        }
        
        throw new JsonException($"Unexpected token type {reader.TokenType} for CurrencyCode");
    }

    public override void Write(Utf8JsonWriter writer, CurrencyCode value, JsonSerializerOptions options)
    {
        // Write as string to match frontend expectations
        writer.WriteStringValue(value.ToString());
    }
}