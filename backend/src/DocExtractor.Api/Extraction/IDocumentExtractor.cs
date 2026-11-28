using DocExtractor.Api.Domain;

namespace DocExtractor.Api.Extraction;

public interface IDocumentExtractor
{
    Task<ExtractResult> ExtractAsync(ExtractRequest request, CancellationToken ct = default);
}

/// <summary>Default schema used when the caller does not specify fields (an invoice).</summary>
public static class DefaultSchema
{
    public static readonly List<FieldSpec> Invoice = new()
    {
        new("invoice_number", "The invoice or document number"),
        new("date", "The invoice date (ISO 8601 if possible)"),
        new("vendor", "The issuing company / vendor name"),
        new("total", "The grand total amount, with currency"),
    };
}
