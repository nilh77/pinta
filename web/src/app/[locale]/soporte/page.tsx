import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { SupportScreen } from "@/components/support/support-screen";
import { pageLocale } from "@/i18n/page-locale";

type Props = { params: Promise<{ locale: string }> };

export async function generateMetadata({ params }: Props): Promise<Metadata> {
  const t = await getTranslations({ locale: await pageLocale(params), namespace: "support" });
  return { title: t("title"), robots: { index: false } };
}

/** Mis tickets (T1.2). */
export default async function SupportPage({ params }: Props) {
  await pageLocale(params);
  return (
    <Suspense>
      <SupportScreen />
    </Suspense>
  );
}
