import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { pageLocale } from "@/i18n/page-locale";
import { AuthCard } from "@/components/auth/auth-card";
import { ConfirmEmailChange } from "@/components/auth/confirm-email-change";

type Props = {
  params: Promise<{ locale: string }>;
  searchParams: Promise<{ userId?: string; token?: string }>;
};

export async function generateMetadata({ params }: Props): Promise<Metadata> {
  const t = await getTranslations({ locale: await pageLocale(params), namespace: "confirmEmailChange" });
  return { title: t("title"), robots: { index: false } };
}

/** Target of the link sent to a new email (C5.8, SEC-08); the address is not in the link. */
export default async function ConfirmEmailChangePage({ params, searchParams }: Props) {
  await pageLocale(params);
  const t = await getTranslations("confirmEmailChange");
  const { userId, token } = await searchParams;

  return (
    <AuthCard title={t("title")}>
      <ConfirmEmailChange userId={userId} token={token} />
    </AuthCard>
  );
}
