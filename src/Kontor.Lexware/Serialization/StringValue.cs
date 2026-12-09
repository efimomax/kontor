using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kontor.Lexware.Serialization;

/// <summary>
/// A string-backed value with a set of well-known constants. Unlike a C# enum,
/// an unknown value sent by the API (for example a newly introduced tax type)
/// is preserved instead of failing deserialization.
/// </summary>
public interface IStringValue<TSelf>
    where TSelf : struct, IStringValue<TSelf>
{
    /// <summary>Raw wire value.</summary>
    string Value { get; }

    /// <summary>Creates an instance from a raw wire value.</summary>
    static abstract TSelf From(string value);
}

/// <summary>Serializes <see cref="IStringValue{TSelf}"/> types as plain JSON strings.</summary>
public sealed class StringValueJsonConverter<T> : JsonConverter<T>
    where T : struct, IStringValue<T>
{
    /// <inheritdoc />
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Expected a string for {typeof(T).Name}, got {reader.TokenType}.");
        }

        return T.From(reader.GetString()!);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(value.Value);
    }

    /// <inheritdoc />
    public override T ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        T.From(reader.GetString()!);

    /// <inheritdoc />
    public override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WritePropertyName(value.Value);
    }
}
