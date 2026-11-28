using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using DocExtractor.Api.Domain;

namespace DocExtractor.Api.Extraction;

/// <summary>
/// LLM-backed extractor using the official Anthropic C# SDK. Asks Claude to return a single
/// JSON object keyed by the requested field names, then maps it to the result.
/// Model is configurable (default claude-opus-5-5).
/// </summary>
public class AnthropicExtractor : IDocumentExtractor
{
    private readonly AnthropicClient _client;
    private readonly string _model;

    public AnthropicExtractor(AnthropicClient client, string model)
    {
        _client = client;
        _model = model;
    }

    public async Task<ExtractResult> ExtractAsync(ExtractRequest request, CancellationToken ct = default)
    {
        var fields = request.Fields.Count > 0 ? request.Fields : DefaultSchema.Invoice;

        var fieldLines = string.Join("\n", fields.Select(f =>
            $"- {f.Name}{(string.IsNullOrWhiteSpace(f.Description) ? "" : $": {f.Description}")}"));

        const string system =
            "You extract structured data from documents. " +
            "Return ONLY a single JSON object, no prose, no markdown fences. " +
            "Keys are exactly the requested field names. " +
            "If a field is not present in the document, use null for its value.";

        var user =
            $"Extract these fields:\n{fieldLines}\n\n" +
            $"Document:\n\"\"\"\n{request.Text}\n\"\"\"";

        var response = await _client.Messages.Create(new MessageCreateParams
        {
            Model = _model,
            MaxTokens = 2000,
            System = system,
            Messages = [new UserMessageParam { Content = user }],
        });

        var raw = string.Concat(
            response.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text));

        var parsed = ParseJsonObject(raw);

        var results = fields.Select(f =>
        {
            string? value = null;
            if (parsed is not null && parsed.TryGetValue(f.Name, out var el))
                value = el.ValueKind == JsonValueKind.Null ? null : el.ToString();
            return new ExtractedField(f.Name, value, value is null ? 0.0 : 0.9);
        }).ToList();

        return new ExtractResult { Fields = results, Source = "ai", Model = _model };
    }

    /// <summary>Tolerant parse: strips optional ```json fences, then reads the object.</summary>
    private static Dictionary<string, JsonElement>? ParseJsonObject(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.StartsWith("```"))
        {
            var firstNewline = trimmed.IndexOf('\n');
            if (firstNewline >= 0) trimmed = trimmed[(firstNewline + 1)..];
            if (trimmed.EndsWith("```")) trimmed = trimmed[..^3];
            trimmed = trimmed.Trim();
        }
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(trimmed);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
