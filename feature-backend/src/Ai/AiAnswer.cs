using System.Text.Json;

namespace EnvDoctor.Api.Ai;

/// <summary>
/// Formato de la respuesta del asistente, común a cualquier proveedor: el esquema JSON que se pide al modelo
/// (answer y citations) y su lectura.
/// </summary>
public static class AiAnswer
{
    /// <summary>Esquema de la respuesta: { answer: string, citations: [{ findingId: string, file: string }] }.</summary>
    public const string Schema = """
        {
          "type": "object",
          "properties": {
            "answer": { "type": "string" },
            "citations": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "findingId": { "type": "string" },
                  "file": { "type": "string" }
                },
                "required": ["findingId", "file"],
                "additionalProperties": false
              }
            }
          },
          "required": ["answer", "citations"],
          "additionalProperties": false
        }
        """;

    /// <summary>Interpreta el JSON del modelo. Si no es JSON válido, devuelve el texto sin citas.</summary>
    public static AiCompletion Parse(string text)
    {
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return new AiCompletion(text, []);
            }

            var answer = root.TryGetProperty("answer", out var a) && a.ValueKind == JsonValueKind.String
                ? a.GetString() ?? string.Empty
                : string.Empty;

            var citations = new List<AiCitation>();
            if (root.TryGetProperty("citations", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in list.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object
                        || !item.TryGetProperty("findingId", out var id)
                        || id.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }

                    string? file = item.TryGetProperty("file", out var f) && f.ValueKind == JsonValueKind.String
                        ? f.GetString()
                        : null;
                    citations.Add(new AiCitation(id.GetString()!, string.IsNullOrWhiteSpace(file) ? null : file));
                }
            }

            return new AiCompletion(answer, citations);
        }
        catch (JsonException)
        {
            return new AiCompletion(text, []);
        }
    }
}
