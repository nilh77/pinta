"use client";

import { useQuery } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { Logo } from "@/components/logo";
import { Link } from "@/i18n/navigation";
import { api } from "@/lib/api/client";
import { orThrow } from "@/lib/jobs/api";

export const LIVRO_RECLAMACOES_URL = "https://www.livroreclamacoes.pt";
export const LEGAL_PAGES = ["termos", "privacidade", "cookies"] as const;

/** Footer of the public pages: legal links, the company's identity and the Livro de Reclamações (docs/screens.md). */
export function SiteFooter({ tagline }: { tagline?: string }) {
  const t = useTranslations("legal");
  const company = useQuery({
    queryKey: ["company"],
    queryFn: async () => orThrow(await api.GET("/api/company")),
    staleTime: 5 * 60_000,
  });

  return (
    <footer className="border-t border-border">
      <div className="mx-auto flex w-full max-w-6xl flex-col gap-4 px-4 py-8 sm:px-6">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Logo />
          {tagline && <p className="text-[13px] text-muted-foreground">{tagline}</p>}
        </div>
        <nav aria-label={t("nav")} className="flex flex-wrap gap-x-5 gap-y-1 text-sm">
          {LEGAL_PAGES.map((page) => (
            <Link key={page} href={`/${page}`} className="inline-flex min-h-11 items-center font-medium text-muted-foreground hover:text-foreground">
              {t(`${page}.title`)}
            </Link>
          ))}
          <a
            href={LIVRO_RECLAMACOES_URL}
            target="_blank"
            rel="noopener noreferrer"
            className="inline-flex min-h-11 items-center font-medium text-muted-foreground hover:text-foreground"
          >
            {t("complaints")}
          </a>
        </nav>
        {company.data && (
          <p className="text-xs text-muted-foreground">
            {t("company", { name: company.data.name, taxId: company.data.taxId, address: company.data.address })}
          </p>
        )}
      </div>
    </footer>
  );
}
