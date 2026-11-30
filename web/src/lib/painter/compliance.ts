import type { Schemas } from "@/lib/jobs/api";

type PainterDocumentKind = Schemas["PainterDocumentKind"];
type PainterDocument = Pick<Schemas["PainterDocumentDto"], "kind" | "expiresOn">;

export type ComplianceItem = "tax_id" | "iban" | "identification" | "insurance" | "activity" | "tax_clearance" | "social_security_clearance";
export type ComplianceState = "ok" | "expiring" | "expired" | "missing";

/** «Para estar en regla» (A4.3), in the order the ficha shows it. */
export const COMPLIANCE_ITEMS: ComplianceItem[] = [
  "tax_id", "iban", "identification", "insurance", "activity", "tax_clearance", "social_security_clearance",
];

const EXPIRING_DAYS = 30;

function daysBetween(fromIso: string, toIso: string) {
  return Math.round((Date.parse(`${toIso}T00:00:00Z`) - Date.parse(`${fromIso}T00:00:00Z`)) / 86_400_000);
}

/** The best state among the documents of one kind: a valid one wins over an expired one. No expiry counts as valid. */
function documentState(documents: PainterDocument[], kind: PainterDocumentKind, today: string): ComplianceState {
  const states = documents.filter((d) => d.kind === kind).map((d): ComplianceState => {
    if (!d.expiresOn) return "ok";
    const days = daysBetween(today, d.expiresOn.slice(0, 10));
    return days < 0 ? "expired" : days <= EXPIRING_DAYS ? "expiring" : "ok";
  });
  for (const best of ["ok", "expiring", "expired"] as const) if (states.includes(best)) return best;
  return "missing";
}

/**
 * Informative checklist of A4.3: never blocks activation or offers. `today` is the Lisbon date (YYYY-MM-DD).
 */
export function compliance(
  painter: { taxId?: string | null; ibanMasked?: string | null; documents: PainterDocument[] },
  today: string,
): { item: ComplianceItem; state: ComplianceState }[] {
  return COMPLIANCE_ITEMS.map((item) => ({
    item,
    state:
      item === "tax_id" ? (painter.taxId ? "ok" : "missing")
      : item === "iban" ? (painter.ibanMasked ? "ok" : "missing")
      : documentState(painter.documents, item, today),
  }));
}
