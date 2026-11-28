using Anthropic;
using DocExtractor.Api.Domain;
using DocExtractor.Api.Extraction;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));

// Pick the extractor at startup: real Anthropic client when an API key is present,
// otherwise the deterministic mock so the app always runs.
var apiKey = builder.Configuration["Anthropic:ApiKey"]
             ?? Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
var model = builder.Configuration["Anthropic:Model"] ?? "claude-opus-5-5";

if (!string.IsNullOrWhiteSpace(apiKey))
{
    builder.Services.AddSingleton(new AnthropicClient { ApiKey = apiKey });
    builder.Services.AddSingleton<IDocumentExtractor>(sp =>
        new AnthropicExtractor(sp.GetRequiredService<AnthropicClient>(), model));
}
else
{
    builder.Services.AddSingleton<IDocumentExtractor, MockExtractor>();
}

var app = builder.Build();

app.MapOpenApi();
app.UseCors();

app.MapGet("/health", (IDocumentExtractor ex) =>
    Results.Ok(new { status = "ok", mode = ex is AnthropicExtractor ? "ai" : "mock" }));

app.MapPost("/api/extract", async (ExtractRequest req, IDocumentExtractor extractor, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Text))
        return Results.BadRequest(new { error = "text is required" });
    var result = await extractor.ExtractAsync(req, ct);
    return Results.Ok(result);
});

app.Run();

public partial class Program { }
