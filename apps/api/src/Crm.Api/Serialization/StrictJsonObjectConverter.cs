using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Crm.Api.Serialization;

/// <summary>
/// Deserializes <see cref="JsonObject"/> payloads while rejecting duplicate property keys
/// (including case-colliding keys when <see cref="JsonSerializerOptions.PropertyNameCaseInsensitive"/> is enabled)
/// with a <see cref="JsonException"/> so ASP.NET Core returns <c>400 Bad Request</c> instead of an unhandled <c>500</c>.
/// </summary>
public sealed class StrictJsonObjectConverter : JsonConverter<JsonObject>
{
    /// <inheritdoc />
    public override JsonObject? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Expected a JSON object.");
        }

        var nodeOptions = new JsonNodeOptions
        {
            PropertyNameCaseInsensitive = options.PropertyNameCaseInsensitive,
        };

        var comparer = options.PropertyNameCaseInsensitive
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;

        var seenKeys = new HashSet<string>(comparer);
        var result = new JsonObject(nodeOptions);

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                return result;
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                throw new JsonException("Expected a JSON property name.");
            }

            string key = reader.GetString()!;
            if (!seenKeys.Add(key))
            {
                throw new JsonException($"Duplicate JSON property key '{key}' is not allowed.");
            }

            if (!reader.Read())
            {
                throw new JsonException("Unexpected end of JSON object.");
            }

            result.Add(key, ReadNode(ref reader, options, nodeOptions));
        }

        throw new JsonException("Unexpected end of JSON object.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, JsonObject value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);

        value.WriteTo(writer, options);
    }

    private JsonNode? ReadNode(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNodeOptions nodeOptions)
        => reader.TokenType == JsonTokenType.StartObject
            ? Read(ref reader, typeof(JsonObject), options)
            : reader.TokenType == JsonTokenType.StartArray
                ? ReadArray(ref reader, options, nodeOptions)
                : JsonNode.Parse(ref reader, nodeOptions);

    private JsonArray ReadArray(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNodeOptions nodeOptions)
    {
        var array = new JsonArray(nodeOptions);

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndArray)
            {
                return array;
            }

            array.Add(ReadNode(ref reader, options, nodeOptions));
        }

        throw new JsonException("Unexpected end of JSON array.");
    }
}
