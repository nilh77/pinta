import { describe, expect, it } from "vitest";
import { analyticsPath } from "./page-path";

describe("analyticsPath", () => {
  it("keeps plain pages as they are", () => {
    expect(analyticsPath("/pt/cotizar")).toBe("/pt/cotizar");
    expect(analyticsPath("/es")).toBe("/es");
  });

  it("never records the rating token", () => {
    expect(analyticsPath("/pt/valorar/abc123-secret")).toBe("/pt/valorar/[token]");
  });

  it("groups pages of one job or ticket under one path", () => {
    expect(analyticsPath("/pt/mis-trabajos/0193f1a2-7b3c-7d4e-8f90-123456789abc")).toBe("/pt/mis-trabajos/[id]");
  });
});
