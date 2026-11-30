import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { SiteFooter } from "@/components/site-footer";
import { SiteHeader } from "@/components/site-header";
import { LEGAL_TEXTS, type LegalPage as LegalPageKey } from "@/content/legal";
import { parseLegal, type LegalBlock as Block } from "@/lib/legal";

function render(block: Block, index: number): ReactNode {
  switch (block.kind) {
    case "h1":
    case "h2":
      return (
        <h2 key={index} className="mt-6 text-xl font-bold tracking-tight">
          {block.text}
        </h2>
      );
    case "ul":
      return (
        <ul key={index} className="mt-3 list-disc space-y-1 pl-5">
          {block.items.map((item, i) => (
            <li key={i}>{item}</li>
          ))}
        </ul>
      );
    default:
      return (
        <p key={index} className="mt-3">
          {block.text}
        </p>
      );
  }
}

/** Termos, Privacidade and Cookies (docs/screens.md): the text in the page's language, or «en preparación». */
export async function LegalPage({ page }: { page: LegalPageKey }) {
  const t = await getTranslations("legal");
  const locale = (await getLocale()) as "pt" | "es" | "en";
  const text = LEGAL_TEXTS[page][locale] || LEGAL_TEXTS[page].pt;
  const blocks = parseLegal(text);

  return (
    <>
      <SiteHeader />
      <main id="main" className="mx-auto w-full max-w-3xl px-4 pt-2 pb-16 text-[15px] leading-relaxed sm:px-6">
        <h1 className="text-[28px] font-extrabold tracking-tight">{t(`${page}.title`)}</h1>
        {blocks.length > 0 ? (
          blocks.map(render)
        ) : (
          <p className="mt-4 text-muted-foreground">{t("pending")}</p>
        )}
      </main>
      <SiteFooter />
    </>
  );
}
