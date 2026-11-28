export interface ExtractedField {
  name: string;
  value: string | null;
  confidence: number;
}

export interface ExtractResult {
  fields: ExtractedField[];
  source: "ai" | "mock";
  model: string | null;
}

export async function extract(text: string, fields: string[]): Promise<ExtractResult> {
  const body = {
    text,
    fields: fields.filter((f) => f.trim()).map((name) => ({ name: name.trim() })),
  };
  const res = await fetch("/api/extract", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  if (!res.ok) {
    const msg = await res.text().catch(() => "");
    throw new Error(`Extraction failed (${res.status}) ${msg}`);
  }
  return res.json();
}

export async function health(): Promise<{ status: string; mode: string }> {
  const res = await fetch("/health");
  return res.json();
}
