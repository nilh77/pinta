/**
 * The legal texts (docs/screens.md, «Pie y páginas legales»), one string per language in simple Markdown: `#` and `##`
 * headings, paragraphs separated by a blank line and `- ` lists. The partners and their adviser provide them; an empty
 * string shows «Texto en preparación» on the page. Edit the strings below and deploy the web.
 */
export type LegalPage = "termos" | "privacidade" | "cookies";
export type LegalTexts = Record<"pt" | "es" | "en", string>;

const EMPTY: LegalTexts = { pt: "", es: "", en: "" };

export const LEGAL_TEXTS: Record<LegalPage, LegalTexts> = {
  // Termos e condições de utilização e de contratação do serviço.
  termos: { ...EMPTY },
  // Política de privacidade (RGPD): responsável, finalidades, bases legais, prazos, direitos e contacto.
  privacidade: { ...EMPTY },
  // Política de cookies: as que usa o site (sessão, antiforgery, idioma, tema) e para que servem.
  cookies: { ...EMPTY },
};
