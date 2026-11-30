"use client";

import { Copy, Download } from "lucide-react";
import { useTranslations } from "next-intl";
import { useId, useState } from "react";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { toast } from "@/lib/toast";

/**
 * SEC-08: the 10 recovery codes, shown once (after enabling or regenerating). «Continuar» waits until the admin says they
 * are kept somewhere safe.
 */
export function RecoveryCodesPanel({ codes, onDone, doneLabel }: { codes: string[]; onDone: () => void; doneLabel: string }) {
  const t = useTranslations("security.recovery");
  const [saved, setSaved] = useState(false);
  const checkId = useId();
  const text = codes.join("\n");

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(text);
      toast.success(t("copied"));
    } catch {
      toast.error(t("copyFailed"));
    }
  };

  const download = () => {
    const url = URL.createObjectURL(new Blob([`${t("fileHeader")}\n\n${text}\n`], { type: "text/plain" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = "pinta-codigos-recuperacao.txt";
    link.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className="flex flex-col gap-4">
      <p className="text-sm text-muted-foreground">{t("body")}</p>
      <ol aria-label={t("label")} className="grid grid-cols-2 gap-2 rounded-2xl border border-border bg-muted/40 p-4 font-mono text-sm sm:grid-cols-2">
        {codes.map((code) => (
          <li key={code} className="tabular-nums">
            {code}
          </li>
        ))}
      </ol>
      <div className="flex flex-wrap gap-2">
        <Button type="button" variant="outline" size="sm" onClick={copy}>
          <Copy aria-hidden="true" />
          {t("copy")}
        </Button>
        <Button type="button" variant="outline" size="sm" onClick={download}>
          <Download aria-hidden="true" />
          {t("download")}
        </Button>
      </div>
      <label htmlFor={checkId} className="flex items-start gap-3 text-sm">
        <Checkbox id={checkId} checked={saved} onCheckedChange={(v) => setSaved(v === true)} className="mt-0.5 size-5" />
        {t("saved")}
      </label>
      <Button type="button" disabled={!saved} onClick={onDone} className="self-start">
        {doneLabel}
      </Button>
    </div>
  );
}
