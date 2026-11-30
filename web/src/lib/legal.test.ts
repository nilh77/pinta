import { describe, expect, it } from "vitest";
import { parseLegal } from "./legal";

describe("legal texts (docs/screens.md, «Pie y páginas legales»)", () => {
  it("reads headings, paragraphs and lists, and nothing else", () => {
    const blocks = parseLegal("# Termos\n\n## 1. Objeto\nA Pinta liga clientes\na pintores.\n\n- Primeiro\n- Segundo\n\n<script>x</script>");
    expect(blocks).toEqual([
      { kind: "h1", text: "Termos" },
      { kind: "h2", text: "1. Objeto" },
      { kind: "p", text: "A Pinta liga clientes a pintores." },
      { kind: "ul", items: ["Primeiro", "Segundo"] },
      { kind: "p", text: "<script>x</script>" },
    ]);
  });

  it("is empty for a text not provided yet", () => {
    expect(parseLegal("")).toEqual([]);
  });
});
