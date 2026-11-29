# AI Document Extractor (.NET 10 + React + Claude)

![CI](https://github.com/erdemertop55/ai-document-extractor/actions/workflows/ci.yml/badge.svg)
![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![React](https://img.shields.io/badge/React-18-61DAFB)
![License](https://img.shields.io/badge/license-MIT-green)

Turns unstructured document text into structured JSON. You give it some text (an invoice, an order, an email) and a list of fields; it returns each field's value. The extraction is **pluggable**: with an Anthropic API key it uses Claude, and without one it falls back to a deterministic rule-based extractor so the app always runs and the tests need no network.

Backend is ASP.NET Core (minimal API) + the official Anthropic C# SDK; frontend is React + Vite + TypeScript. One `docker compose up`.

## Why this design

- **One interface, two implementations.** `IDocumentExtractor` has an `AnthropicExtractor` (LLM) and a `MockExtractor` (rules). Program.cs picks one at startup based on whether an API key is present. This keeps the app runnable, demoable, and testable without a key or network.
- **Prompt that returns clean JSON.** The LLM extractor asks Claude for a single JSON object keyed by the requested field names, tolerant-parses it (strips code fences), and maps it to typed results.
- **Deterministic tests.** The test suite exercises the mock extractor, so CI is fast and free.

## Run it

### With Docker

```bash
# Mock mode (no key needed):
docker compose up --build

# AI mode:
ANTHROPIC_API_KEY=sk-ant-... docker compose up --build
```

- Web: http://localhost:5173
- API: http://localhost:8080 (`/health` reports `mode: ai | mock`)

Paste text, list fields (e.g. `invoice_number, date, vendor, total`), press Extract.

### Locally

```bash
cd backend/src/DocExtractor.Api && dotnet run     # set ANTHROPIC_API_KEY for AI mode
cd frontend && npm install && npm run dev
```

## API

`POST /api/extract`

```json
{
  "text": "Invoice No: INV-2026-0042\nTotal: $1200.00 USD",
  "fields": [{ "name": "invoice_number" }, { "name": "total" }]
}
```

Response:

```json
{
  "fields": [
    { "name": "invoice_number", "value": "INV-2026-0042", "confidence": 1.0 },
    { "name": "total", "value": "$1200.00 USD", "confidence": 1.0 }
  ],
  "source": "mock",
  "model": null
}
```

If `fields` is omitted, a default invoice schema is used.

## Tests

```bash
cd backend && dotnet test
```

Covers the default invoice fields, arbitrary labelled fields, and the missing-field (null, zero-confidence) case.

## Model

Default `claude-opus-5-5`, configurable via `Anthropic__Model`. For high-volume extraction a cheaper model (e.g. `claude-haiku-5-5`) is a reasonable swap.

## Project layout

```
backend/src/DocExtractor.Api/
  Domain/Models.cs              request/result records
  Extraction/IDocumentExtractor.cs   interface + default schema
  Extraction/MockExtractor.cs        deterministic rule-based extractor
  Extraction/AnthropicExtractor.cs   Claude-backed extractor (official SDK)
  Program.cs                    minimal API, startup extractor selection
backend/tests/DocExtractor.Tests/    mock extractor tests
frontend/src/                   React app (paste text → JSON result)
.github/workflows/ci.yml        build + test
docker-compose.yml              api + web
```

## Tech

.NET 10, ASP.NET Core minimal API, Anthropic C# SDK, React 18, Vite, TypeScript, Docker, GitHub Actions.

## Notes

- Scanned PDFs/images would get an OCR step in front of this; the extractor works on text.
- `MockExtractor` uses `RegexOptions.CultureInvariant` so case-insensitive matching is correct on any host culture.

## License

MIT — see [LICENSE](LICENSE).
