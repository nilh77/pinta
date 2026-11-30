"use client";

import { Copy, ShieldCheck } from "lucide-react";
import { useTranslations } from "next-intl";
import { useEffect, useRef, useState, type ReactNode } from "react";
import { FormError } from "@/components/auth/form-error";
import { FormField } from "@/components/form-field";
import { Button } from "@/components/ui/button";
import { DetailSkeleton } from "@/components/ui/skeleton";
import { ApiError } from "@/lib/api/problem";
import { qrImageSource, useEnableTwoFactor, useTwoFactorDone, useTwoFactorSetup } from "@/lib/auth/use-two-factor";
import { toast } from "@/lib/toast";
import { RecoveryCodesPanel } from "./recovery-codes";

/**
 * SEC-08, mandatory for admins (docs/screens.md, «Admin»): 1) QR and manual key, 2) the first code, 3) the recovery codes
 * once. `onCodesShown` lets the shell keep this screen up while the codes are on it, even after `me` says it is on.
 */
export function TwoFactorSetupScreen({ onCodesShown, onDone }: { onCodesShown: () => void; onDone: () => void }) {
  const t = useTranslations("security.setup");
  const setup = useTwoFactorSetup();
  const enable = useEnableTwoFactor();
  const done = useTwoFactorDone();
  const [code, setCode] = useState("");
  const [codes, setCodes] = useState<string[] | null>(null);
  const started = useRef(false);

  useEffect(() => {
    // A new key once per visit (React runs effects twice in development).
    if (started.current) return;
    started.current = true;
    setup.mutate();
  }, [setup]);

  if (codes) {
    return (
      <Panel title={t("codesTitle")}>
        <RecoveryCodesPanel
          codes={codes}
          doneLabel={t("continue")}
          onDone={() => {
            void done().then(onDone);
          }}
        />
      </Panel>
    );
  }

  if (setup.isIdle || setup.isPending) return <DetailSkeleton label={t("loading")} />;

  if (setup.isError) {
    return (
      <Panel title={t("title")}>
        <FormError error={setup.error} />
        <Button variant="outline" className="self-start" onClick={() => setup.mutate()}>
          {t("retry")}
        </Button>
      </Panel>
    );
  }

  const fieldError =
    enable.error instanceof ApiError && enable.error.problem?.errors?.code ? { type: "server", message: "security.setup.codeInvalid" } : undefined;
  const copyKey = async () => {
    try {
      await navigator.clipboard.writeText(setup.data.sharedKey.replaceAll(" ", ""));
      toast.success(t("keyCopied"));
    } catch {
      toast.error(t("copyFailed"));
    }
  };

  return (
    <Panel title={t("title")}>
      <p className="text-sm text-muted-foreground">{t("intro")}</p>
      <ol className="flex flex-col gap-5">
        <li className="flex flex-col gap-3">
          <h3 className="text-sm font-bold">{t("step1")}</h3>
          <div className="flex flex-col items-start gap-4 sm:flex-row sm:items-center">
            {/* eslint-disable-next-line @next/next/no-img-element -- a data: SVG from the API, not an optimisable asset */}
            <img src={qrImageSource(setup.data.qrCodeSvg)} alt={t("qrAlt")} width={176} height={176} className="size-44 rounded-xl bg-white p-2" />
            <div className="flex min-w-0 flex-col gap-2">
              <p className="text-sm text-muted-foreground">{t("manual")}</p>
              <code className="rounded-lg bg-muted px-3 py-2 font-mono text-sm break-all">{setup.data.sharedKey}</code>
              <Button type="button" variant="outline" size="sm" className="self-start" onClick={copyKey}>
                <Copy aria-hidden="true" />
                {t("copyKey")}
              </Button>
            </div>
          </div>
        </li>
        <li>
          <form
            noValidate
            className="flex flex-col gap-3"
            onSubmit={(event) => {
              event.preventDefault();
              if (!code.trim()) return;
              enable.mutate(code.trim(), {
                onSuccess: (recovery) => {
                  onCodesShown();
                  setCodes(recovery);
                },
              });
            }}
          >
            <h3 className="text-sm font-bold">{t("step2")}</h3>
            {!fieldError && <FormError error={enable.error} />}
            <FormField
              id="two-factor-code"
              label={t("code")}
              inputMode="numeric"
              autoComplete="one-time-code"
              maxLength={7}
              value={code}
              onChange={(e) => setCode(e.target.value)}
              error={fieldError}
              className="max-w-40 font-mono tracking-widest"
            />
            <Button type="submit" pending={enable.isPending} disabled={enable.isPending || code.trim().length < 6} className="self-start">
              <ShieldCheck aria-hidden="true" />
              {t("enable")}
            </Button>
          </form>
        </li>
      </ol>
    </Panel>
  );
}

function Panel({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="flex max-w-2xl flex-col gap-4 rounded-[20px] border border-border bg-card p-5">
      <h2 className="text-xl font-bold">{title}</h2>
      {children}
    </section>
  );
}
