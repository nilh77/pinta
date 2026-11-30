import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { LegalPage } from "@/components/legal/legal-page";
import { pageLocale } from "@/i18n/page-locale";

type Props = { params: Promise<{ locale: string }> };

export async function generateMetadata({ params }: Props): Promise<Metadata> {
  const t = await getTranslations({ locale: await pageLocale(params), namespace: "legal" });
  return { title: t("privacidade.title") };
}

/** Pie y páginas legales (docs/screens.md). */
export default async function Page({ params }: Props) {
  await pageLocale(params);
  return <LegalPage page="privacidade" />;
}
