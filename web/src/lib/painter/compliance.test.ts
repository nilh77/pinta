import { describe, expect, it } from "vitest";
import { compliance } from "./compliance";

const today = "2026-11-30";
const state = (result: ReturnType<typeof compliance>, item: string) => result.find((r) => r.item === item)?.state;

describe("A4.3 · Para estar en regla", () => {
  it("marks everything missing for a painter with nothing on file", () => {
    const result = compliance({ taxId: null, ibanMasked: null, documents: [] }, today);
    expect(result.map((r) => r.state)).toEqual(Array(7).fill("missing"));
  });

  it("reads NIF and IBAN from the ficha and documents by kind and expiry", () => {
    const result = compliance(
      {
        taxId: "123456789",
        ibanMasked: "PT50 •••• 4321",
        documents: [
          { kind: "identification", expiresOn: null },
          { kind: "insurance", expiresOn: "2026-12-20" },
          { kind: "activity", expiresOn: "2026-11-29" },
          { kind: "tax_clearance", expiresOn: "2027-05-01" },
        ],
      },
      today,
    );
    expect(state(result, "tax_id")).toBe("ok");
    expect(state(result, "iban")).toBe("ok");
    expect(state(result, "identification")).toBe("ok");
    expect(state(result, "insurance")).toBe("expiring");
    expect(state(result, "activity")).toBe("expired");
    expect(state(result, "tax_clearance")).toBe("ok");
    expect(state(result, "social_security_clearance")).toBe("missing");
  });

  it("lets a renewed document win over the expired one", () => {
    const result = compliance(
      { documents: [{ kind: "insurance", expiresOn: "2026-01-01" }, { kind: "insurance", expiresOn: "2027-11-30" }] },
      today,
    );
    expect(state(result, "insurance")).toBe("ok");
  });

  it("counts the 30th day as expiring and today as still valid", () => {
    expect(state(compliance({ documents: [{ kind: "insurance", expiresOn: "2026-12-30" }] }, today), "insurance")).toBe("expiring");
    expect(state(compliance({ documents: [{ kind: "insurance", expiresOn: "2026-12-31" }] }, today), "insurance")).toBe("ok");
    expect(state(compliance({ documents: [{ kind: "insurance", expiresOn: today }] }, today), "insurance")).toBe("expiring");
  });
});
