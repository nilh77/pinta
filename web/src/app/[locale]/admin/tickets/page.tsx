import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { TicketsScreen } from "@/components/admin/tickets/tickets-screen";
import { pageLocale } from "@/i18n/page-locale";

type Props = { params: Promise<{ locale: string }> };

export async function generateMetadata({ params }: Props): Promise<Metadata> {
  const t = await getTranslations({ locale: await pageLocale(params), namespace: "admin.tickets" });
  return { title: t("title"), robots: { index: false } };
}

/** Admin › Tickets (A6.1). */
export default async function Page({ params }: Props) {
  await pageLocale(params);
  return (
    <Suspense>
      <TicketsScreen />
    </Suspense>
  );
}
