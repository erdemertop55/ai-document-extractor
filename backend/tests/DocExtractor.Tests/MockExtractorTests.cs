using DocExtractor.Api.Domain;
using DocExtractor.Api.Extraction;
using Xunit;

namespace DocExtractor.Tests;

public class MockExtractorTests
{
    private readonly MockExtractor _extractor = new();

    private const string SampleInvoice = """
        ACME Steel Co.
        Invoice No: INV-2026-0042
        Date: 2026-11-28
        Bill to: Globex LLC

        Item            Qty   Price
        Steel sheet     10    $120.00

        Total: $1200.00 USD
        """;

    [Fact]
    public async Task Extracts_default_invoice_fields()
    {
        var result = await _extractor.ExtractAsync(new ExtractRequest { Text = SampleInvoice });

        Assert.Equal("mock", result.Source);
        var byName = result.Fields.ToDictionary(f => f.Name, f => f.Value);

        Assert.Equal("INV-2026-0042", byName["invoice_number"]);
        Assert.Equal("2026-11-28", byName["date"]);
        Assert.Contains("1200", byName["total"]);
        Assert.Equal("ACME Steel Co.", byName["vendor"]);
    }

    [Fact]
    public async Task Missing_field_has_null_value_and_zero_confidence()
    {
        var result = await _extractor.ExtractAsync(new ExtractRequest
        {
            Text = "Just some text with no structured data.",
            Fields = new() { new FieldSpec("purchase_order") },
        });

        var field = Assert.Single(result.Fields);
        Assert.Equal("purchase_order", field.Name);
        Assert.Null(field.Value);
        Assert.Equal(0.0, field.Confidence);
    }

    [Fact]
    public async Task Extracts_arbitrary_labelled_field()
    {
        var result = await _extractor.ExtractAsync(new ExtractRequest
        {
            Text = "Customer: Wayne Enterprises\nPO Number: PO-77",
            Fields = new() { new FieldSpec("customer"), new FieldSpec("po_number") },
        });

        var byName = result.Fields.ToDictionary(f => f.Name, f => f.Value);
        Assert.Equal("Wayne Enterprises", byName["customer"]);
        Assert.Equal("PO-77", byName["po_number"]);
    }
}
