using System.Text.RegularExpressions;
using DocExtractor.Api.Domain;

namespace DocExtractor.Api.Extraction;

/// <summary>
/// Deterministic, rule-based extractor. Used for tests and as the local/no-API-key
/// fallback so the project runs and is verifiable without network calls.
/// It is intentionally simple: label/value scan plus a few targeted patterns for the
/// default invoice fields.
/// </summary>
public class MockExtractor : IDocumentExtractor
{
    public Task<ExtractResult> ExtractAsync(ExtractRequest request, CancellationToken ct = default)
    {
        var fields = request.Fields.Count > 0 ? request.Fields : DefaultSchema.Invoice;
        var text = request.Text ?? "";

        var results = fields
            .Select(f => ExtractOne(f, text))
            .ToList();

        return Task.FromResult(new ExtractResult
        {
            Fields = results,
            Source = "mock",
            Model = null,
        });
    }

    private static ExtractedField ExtractOne(FieldSpec field, string text)
    {
        var value = field.Name switch
        {
            "invoice_number" => FirstMatch(text, @"(?:invoice|fatura)\s*(?:no|number|#)?\s*[:#]?\s*([A-Z0-9][A-Z0-9\-/]{2,})"),
            "date" => FirstMatch(text, @"(\d{4}-\d{2}-\d{2}|\d{1,2}[./]\d{1,2}[./]\d{2,4})"),
            "total" => FirstMatch(text, @"(?:grand\s*total|total|toplam)\s*[:=]?\s*([$€₺]?\s?\d[\d.,]*\s?(?:USD|EUR|TRY|TL)?)"),
            "vendor" => LabelValue(text, "vendor") ?? LabelValue(text, "from") ?? FirstNonEmptyLine(text),
            _ => LabelValue(text, field.Name),
        };

        return new ExtractedField(field.Name, value, value is null ? 0.0 : 1.0);
    }

    // CultureInvariant is required: on a Turkish-culture host, IgnoreCase otherwise maps
    // "I" to "ı" (dotless i) and ASCII patterns like "invoice" stop matching "Invoice".
    private const RegexOptions Opts = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    private static string? FirstMatch(string text, string pattern)
    {
        var m = Regex.Match(text, pattern, Opts);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    /// <summary>Finds a "Label: value" line; the label may use spaces or underscores interchangeably.</summary>
    private static string? LabelValue(string text, string label)
    {
        var escaped = Regex.Escape(label).Replace("_", "[ _]");
        var m = Regex.Match(text, $@"^\s*{escaped}\s*[:=]\s*(.+)$", Opts | RegexOptions.Multiline);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    private static string? FirstNonEmptyLine(string text)
    {
        foreach (var line in text.Split('\n'))
        {
            var t = line.Trim();
            if (t.Length > 0) return t;
        }
        return null;
    }
}
