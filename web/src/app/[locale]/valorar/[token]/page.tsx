import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { AuthCard } from "@/components/auth/auth-card";
import { ReviewForm } from "@/components/reviews/review-form";
import { pageLocale } from "@/i18n/page-locale";

type Props = { params: Promise<{ locale: string; token: string }> };

export async function generateMetadata({ params }: Props): Promise<Metadata> {
  const t = await getTranslations({ locale: await pageLocale(params), namespace: "review" });
  return { title: t("title"), robots: { index: false } };
}

/** Valorar (C5.9): public, from the link of the email, the notice or the painter. */
export default async function ReviewPage({ params }: Props) {
  await pageLocale(params);
  const { token } = await params;
  const t = await getTranslations("review");
  return (
    <AuthCard title={t("title")}>
      <ReviewForm token={token} />
    </AuthCard>
  );
}
