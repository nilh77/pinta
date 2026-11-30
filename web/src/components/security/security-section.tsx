"use client";

import { KeyRound, ShieldCheck } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { useErrorText } from "@/lib/api/use-error-text";
import { useRegenerateRecoveryCodes, useTwoFactorStatus } from "@/lib/auth/use-two-factor";
import { toast } from "@/lib/toast";
import { RecoveryCodesPanel } from "./recovery-codes";

/** Ajustes › Segurança (SEC-08): two-step verification on, recovery codes left and new ones (shown once). */
export function SecuritySection() {
  const t = useTranslations("security.settings");
  const errorText = useErrorText();
  const status = useTwoFactorStatus();
  const regenerate = useRegenerateRecoveryCodes();
  const [confirming, setConfirming] = useState(false);
  const [codes, setCodes] = useState<string[] | null>(null);

  return (
    <section aria-labelledby="security-title" className="flex flex-col gap-3">
      <div>
        <h2 id="security-title" className="font-bold">
          {t("title")}
        </h2>
        <p className="text-sm text-muted-foreground">{t("body")}</p>
      </div>
      {codes ? (
        <RecoveryCodesPanel codes={codes} doneLabel={t("done")} onDone={() => setCodes(null)} />
      ) : status.isPending ? (
        <p role="status" className="text-sm text-muted-foreground">
          {t("loading")}
        </p>
      ) : status.isError ? (
        <div role="alert" className="flex flex-col items-start gap-3">
          <p className="text-destructive">{t("error")}</p>
          <Button variant="outline" onClick={() => status.refetch()}>
            {t("retry")}
          </Button>
        </div>
      ) : (
        <div className="flex flex-col items-start gap-3 rounded-[20px] border border-border bg-card p-4">
          <p className="flex items-center gap-2 text-sm font-semibold text-primary">
            <ShieldCheck aria-hidden="true" className="size-4" />
            {t("enabled")}
          </p>
          <p className="text-sm text-muted-foreground">{t("left", { count: status.data.recoveryCodesLeft })}</p>
          <Button variant="outline" disabled={regenerate.isPending} onClick={() => setConfirming(true)}>
            <KeyRound aria-hidden="true" />
            {t("regenerate")}
          </Button>
        </div>
      )}
      <ConfirmDialog
        open={confirming}
        onOpenChange={setConfirming}
        title={t("confirmTitle")}
        description={t("confirmBody")}
        confirmLabel={t("confirm")}
        cancelLabel={t("cancel")}
        onConfirm={() => regenerate.mutate(undefined, { onSuccess: setCodes, onError: (e) => toast.error(errorText(e)) })}
      />
    </section>
  );
}
