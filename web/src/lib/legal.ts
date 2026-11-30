export type LegalBlock = { kind: "h1" | "h2" | "p"; text: string } | { kind: "ul"; items: string[] };

/** The small Markdown of the legal texts: `#`, `##`, paragraphs and `- ` lists. Text only, never HTML. */
export function parseLegal(markdown: string): LegalBlock[] {
  const blocks: LegalBlock[] = [];
  for (const chunk of markdown.trim().split(/\n\s*\n/)) {
    const lines = chunk.split("\n").map((l) => l.trim()).filter(Boolean);
    if (lines.length === 0) continue;
    if (lines.every((l) => l.startsWith("- "))) {
      blocks.push({ kind: "ul", items: lines.map((l) => l.slice(2)) });
    } else if (lines[0].startsWith("## ")) {
      blocks.push({ kind: "h2", text: lines[0].slice(3) });
      if (lines.length > 1) blocks.push({ kind: "p", text: lines.slice(1).join(" ") });
    } else if (lines[0].startsWith("# ")) {
      blocks.push({ kind: "h1", text: lines[0].slice(2) });
      if (lines.length > 1) blocks.push({ kind: "p", text: lines.slice(1).join(" ") });
    } else {
      blocks.push({ kind: "p", text: lines.join(" ") });
    }
  }
  return blocks;
}
