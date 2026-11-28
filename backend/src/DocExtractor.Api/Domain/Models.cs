namespace DocExtractor.Api.Domain;

/// <summary>A field the caller wants pulled out of the document.</summary>
public record FieldSpec(string Name, string? Description = null);

public record ExtractRequest
{
    /// <summary>Raw document text (an OCR step would feed this for scanned PDFs/images).</summary>
    public string Text { get; init; } = "";

    /// <summary>Fields to extract. If empty, a default invoice schema is used.</summary>
    public List<FieldSpec> Fields { get; init; } = new();
}

public record ExtractedField(string Name, string? Value, double Confidence);

public record ExtractResult
{
    public List<ExtractedField> Fields { get; init; } = new();

    /// <summary>"ai" when an LLM produced the result, "mock" for the deterministic fallback.</summary>
    public string Source { get; init; } = "mock";

    public string? Model { get; init; }
}
