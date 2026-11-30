"use client";

import { ImagePlus, X } from "lucide-react";
import { useTranslations } from "next-intl";
import { useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { FormDialog, TextAreaField } from "@/components/ui/form-dialog";
import { ApiError } from "@/lib/api/problem";
import { useErrorText } from "@/lib/api/use-error-text";
import { toast } from "@/lib/toast";
import { MAX_SCREENSHOT_BYTES, MAX_TEXT, MIN_DESCRIPTION, SCREENSHOT_TYPES, useReportProblem } from "@/lib/support/use-support";

/** T1.1: «Reportar un problema» with an optional screenshot; the page and browser go along unseen. */
export function ReportProblemDialog({ open, onOpenChange }: { open: boolean; onOpenChange: (open: boolean) => void }) {
  const t = useTranslations("support.report");
  const errorText = useErrorText();
  const report = useReportProblem();
  const input = useRef<HTMLInputElement>(null);
  const [message, setMessage] = useState("");
  const [screenshot, setScreenshot] = useState<File | null>(null);
  const [fileError, setFileError] = useState<string | null>(null);
  const tooShort = message.trim().length < MIN_DESCRIPTION;

  const close = (next: boolean) => {
    onOpenChange(next);
    if (!next) {
      setMessage("");
      setScreenshot(null);
      setFileError(null);
      report.reset();
    }
  };

  return (
    <FormDialog
      open={open}
      onOpenChange={close}
      title={t("title")}
      description={t("body")}
      submitLabel={t("submit")}
      cancelLabel={t("cancel")}
      pending={report.isPending}
      submitDisabled={tooShort}
      onSubmit={() =>
        report.mutate(
          { message, screenshot },
          {
            onSuccess: () => {
              toast.success(t("sent"));
              close(false);
            },
          },
        )
      }
    >
      <TextAreaField id="report-message" label={t("message")} value={message} onChange={setMessage} max={MAX_TEXT} hint={t("hint", { min: MIN_DESCRIPTION })} />
      <div className="flex flex-col gap-1.5">
        {screenshot ? (
          <p className="flex items-center justify-between gap-2 rounded-xl border border-border px-3 py-2 text-sm">
            <span className="truncate">{screenshot.name}</span>
            <button type="button" aria-label={t("removeScreenshot")} className="grid size-9 shrink-0 place-items-center rounded-lg" onClick={() => setScreenshot(null)}>
              <X aria-hidden="true" className="size-4" />
            </button>
          </p>
        ) : (
          <Button type="button" variant="outline" className="self-start" onClick={() => input.current?.click()}>
            <ImagePlus aria-hidden="true" />
            {t("addScreenshot")}
          </Button>
        )}
        <input
          ref={input}
          type="file"
          accept={SCREENSHOT_TYPES.join(",")}
          hidden
          onChange={(event) => {
            const file = event.currentTarget.files?.[0] ?? null;
            event.currentTarget.value = "";
            if (!file) return;
            if (!SCREENSHOT_TYPES.includes(file.type) || file.size > MAX_SCREENSHOT_BYTES) {
              setFileError(t("invalidScreenshot"));
              return;
            }
            setFileError(null);
            setScreenshot(file);
          }}
        />
        {fileError && <p role="alert" className="text-xs font-medium text-destructive">{fileError}</p>}
      </div>
      {report.isError && (
        <p role="alert" className="text-sm text-destructive">
          {report.error instanceof ApiError && report.error.code === "rate_limited" ? t("limit") : errorText(report.error)}
        </p>
      )}
    </FormDialog>
  );
}
