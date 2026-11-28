import { useEffect, useState } from "react";
import * as api from "./api";
import type { ExtractResult } from "./api";

const SAMPLE = `ACME Steel Co.
Invoice No: INV-2026-0042
Date: 2026-11-28
Bill to: Globex LLC

Item            Qty   Price
Steel sheet     10    $120.00

Total: $1200.00 USD`;

export function App() {
  const [text, setText] = useState(SAMPLE);
  const [fields, setFields] = useState("invoice_number, date, vendor, total");
  const [result, setResult] = useState<ExtractResult | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [mode, setMode] = useState<string>("");

  useEffect(() => {
    api.health().then((h) => setMode(h.mode)).catch(() => {});
  }, []);

  async function run() {
    setLoading(true);
    setError("");
    setResult(null);
    try {
      const r = await api.extract(text, fields.split(","));
      setResult(r);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unknown error");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div style={s.page}>
      <div style={s.card}>
        <div style={s.header}>
          <h1 style={s.h1}>AI Document Extractor</h1>
          {mode && (
            <span style={{ ...s.badge, background: mode === "ai" ? "#16a34a" : "#64748b" }}>
              {mode === "ai" ? "AI mode" : "mock mode (no API key)"}
            </span>
          )}
        </div>
        <p style={s.muted}>
          Paste document text, list the fields to pull out, and the backend returns structured JSON.
          Without an API key it runs a deterministic rule-based extractor so the demo always works.
        </p>

        <label style={s.label}>Document text</label>
        <textarea style={s.textarea} value={text} onChange={(e) => setText(e.target.value)} rows={10} />

        <label style={s.label}>Fields (comma-separated)</label>
        <input style={s.input} value={fields} onChange={(e) => setFields(e.target.value)} />

        <button style={s.button} onClick={run} disabled={loading}>
          {loading ? "Extracting…" : "Extract"}
        </button>

        {error && <p style={s.error}>{error}</p>}

        {result && (
          <div style={s.resultBox}>
            <div style={s.resultHead}>
              <strong>Result</strong>
              <span style={s.resultMeta}>
                source: {result.source}
                {result.model ? ` · ${result.model}` : ""}
              </span>
            </div>
            <table style={s.table}>
              <thead>
                <tr>
                  <th style={s.th}>Field</th>
                  <th style={s.th}>Value</th>
                  <th style={s.th}>Conf.</th>
                </tr>
              </thead>
              <tbody>
                {result.fields.map((f) => (
                  <tr key={f.name}>
                    <td style={s.td}>{f.name}</td>
                    <td style={{ ...s.td, color: f.value ? "#0f172a" : "#94a3b8" }}>
                      {f.value ?? "—"}
                    </td>
                    <td style={s.td}>{(f.confidence * 100).toFixed(0)}%</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

const s: Record<string, React.CSSProperties> = {
  page: { minHeight: "100vh", display: "grid", placeItems: "start center", background: "#0f172a", padding: "32px 16px", fontFamily: "system-ui, sans-serif" },
  card: { background: "#fff", padding: 28, borderRadius: 14, width: "100%", maxWidth: 640, boxShadow: "0 10px 40px rgba(0,0,0,.3)" },
  header: { display: "flex", alignItems: "center", justifyContent: "space-between", gap: 10 },
  h1: { fontSize: 20, margin: 0 },
  badge: { color: "#fff", fontSize: 11, padding: "3px 9px", borderRadius: 20 },
  muted: { color: "#64748b", fontSize: 13, margin: "8px 0 16px" },
  label: { display: "block", fontSize: 12, color: "#475569", margin: "12px 0 4px", fontWeight: 600 },
  textarea: { width: "100%", padding: 10, border: "1px solid #cbd5e1", borderRadius: 8, fontSize: 13, fontFamily: "ui-monospace, monospace", resize: "vertical" },
  input: { width: "100%", padding: "8px 10px", border: "1px solid #cbd5e1", borderRadius: 8, fontSize: 14 },
  button: { marginTop: 16, padding: "10px 18px", background: "#2563eb", color: "#fff", border: 0, borderRadius: 8, cursor: "pointer", fontSize: 14, fontWeight: 600 },
  error: { color: "#dc2626", fontSize: 13, marginTop: 12 },
  resultBox: { marginTop: 20, border: "1px solid #e2e8f0", borderRadius: 10, overflow: "hidden" },
  resultHead: { display: "flex", justifyContent: "space-between", alignItems: "center", padding: "10px 14px", background: "#f8fafc", borderBottom: "1px solid #e2e8f0" },
  resultMeta: { fontSize: 12, color: "#64748b" },
  table: { width: "100%", borderCollapse: "collapse", fontSize: 14 },
  th: { textAlign: "left", padding: "8px 14px", color: "#475569", fontSize: 12, borderBottom: "1px solid #e2e8f0" },
  td: { padding: "8px 14px", borderBottom: "1px solid #f1f5f9" },
};
