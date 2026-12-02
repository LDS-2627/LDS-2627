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
