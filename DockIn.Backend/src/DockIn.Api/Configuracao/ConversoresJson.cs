using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DockIn.Api.Configuracao;

// O WriteAsString aplica-se a todos os números, mas o contrato só quer strings em IDs, versões e quantidades.
public sealed class InteiroComoNumero : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.Number)
        {
            throw new JsonException("O valor deve ser um número inteiro.");
        }

        return reader.GetInt32();
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }
}

// O contrato usa instantes ISO 8601 em UTC, sempre terminados em Z.
public sealed class InstanteUtc : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String || reader.GetString() is not { } texto ||
            !texto.EndsWith('Z') || !DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal, out var instante))
        {
            throw new JsonException("O instante deve estar em UTC e terminar em Z.");
        }

        return instante;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
            CultureInfo.InvariantCulture));
    }
}