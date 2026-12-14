import { describe, expect, it } from "vitest";
import { analyticsPath } from "./page-path";

describe("analyticsPath", () => {
  it("keeps plain pages as they are", () => {
    expect(analyticsPath("/pt/cotizar")).toBe("/pt/cotizar");
    expect(analyticsPath("/es")).toBe("/es");
    expect(analyticsPath("/pt/admin/pintores/nuevo")).toBe("/pt/admin/pintores/nuevo");
  });

  it("never records the rating token", () => {
    expect(analyticsPath("/pt/valorar/abc123-secret")).toBe("/pt/valorar/[token]");
  });

  it("replaces job codes and IDs, so pages of one job count as one page", () => {
    expect(analyticsPath("/pt/cotizar/enviado/PT-2026-0042")).toBe("/pt/cotizar/enviado/[code]");
    expect(analyticsPath("/pt/mis-trabajos/0193f1a2-7b3c-7d4e-8f90-123456789abc/pagar")).toBe("/pt/mis-trabajos/[id]/pagar");
    expect(analyticsPath("/en/pintor/visitas/42")).toBe("/en/pintor/visitas/[id]");
    expect(analyticsPath("/pt/admin/pintores/0193f1a2-7b3c-7d4e-8f90-123456789abc")).toBe("/pt/admin/pintores/[id]");
  });
});
