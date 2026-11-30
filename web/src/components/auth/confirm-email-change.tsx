"use client";

import { CircleAlert, CircleCheck, Loader2 } from "lucide-react";
import { useTranslations } from "next-intl";
import { useEffect, useRef } from "react";
import { Button } from "@/components/ui/button";
import { Link } from "@/i18n/navigation";
import { useConfirmEmailChange } from "@/lib/account/use-account";
import { ApiError } from "@/lib/api/problem";

/** Landing page of the link sent to a new email: confirms once on open (C5.8, SEC-08). */
export function ConfirmEmailChange({ userId, token }: { userId?: string; token?: string }) {
  const t = useTranslations("confirmEmailChange");
  const confirm = useConfirmEmailChange();
  const started = useRef(false);
  const hasParams = Boolean(userId && token);

  useEffect(() => {
    // React runs effects twice in development; the link must be used once.
    if (!hasParams || started.current) return;
    started.current = true;
    confirm.mutate({ userId: userId!, token: token! });
  }, [confirm, hasParams, token, userId]);

  if (hasParams && (confirm.isIdle || confirm.isPending)) {
    return (
      <p role="status" className="flex items-center gap-2 text-muted-foreground">
        <Loader2 aria-hidden="true" className="size-5 animate-spin motion-reduce:animate-none" />
        {t("loading")}
      </p>
    );
  }

  if (confirm.isSuccess) {
    return (
      <div role="status" className="flex flex-col gap-4">
        <p className="flex items-center gap-2 text-lg font-semibold text-primary">
          <CircleCheck aria-hidden="true" className="size-6" />
          {t("success")}
        </p>
        <p className="text-muted-foreground">{t("successBody")}</p>
        <Button asChild size="lg" className="w-full">
          <Link href="/cuenta">{t("toAccount")}</Link>
        </Button>
      </div>
    );
  }

  const taken = confirm.error instanceof ApiError && confirm.error.code === "email_taken";
  return (
    <div role="alert" className="flex flex-col gap-4">
      <p className="flex items-center gap-2 text-lg font-semibold text-destructive">
        <CircleAlert aria-hidden="true" className="size-6" />
        {taken ? t("taken") : t("error")}
      </p>
      <p className="text-muted-foreground">{taken ? t("takenBody") : t("errorBody")}</p>
      <Button asChild variant="outline" size="lg" className="w-full">
        <Link href="/cuenta">{t("toAccount")}</Link>
      </Button>
    </div>
  );
}
