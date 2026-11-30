"use client";

import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { TextAreaField } from "@/components/ui/form-dialog";
import { formatDateTime } from "@/lib/format";
import type { Schemas } from "@/lib/jobs/api";
import { MAX_TEXT } from "@/lib/support/use-support";
import { cn } from "@/lib/utils";

type Message = Schemas["TicketMessageDto"];
type StoredFile = Schemas["StoredFile"];

/**
 * A ticket's messages (T1.2, A6.1): the side that is reading on the right, the other on the left. `staffSide` is true
 * for the admins, so their own answers sit on the right.
 */
export function Conversation({
  messages,
  screenshot,
  staffSide,
  otherName,
}: {
  messages: Message[];
  screenshot?: StoredFile | null;
  staffSide: boolean;
  otherName: string;
}) {
  const t = useTranslations("support");
  const locale = useLocale();
  return (
    <div className="flex flex-col gap-3">
      <ol className="flex flex-col gap-2">
        {messages.map((m) => {
          const own = m.fromStaff === staffSide;
          return (
            <li key={m.id} className={cn("flex flex-col gap-1", own ? "items-end" : "items-start")}>
              <p
                className={cn(
                  "max-w-[85%] rounded-2xl px-3.5 py-2.5 text-sm whitespace-pre-wrap break-words",
                  own ? "bg-primary text-primary-foreground" : "bg-primary-soft",
                )}
              >
                {m.text}
              </p>
              <span className="text-xs text-muted-foreground">
                {own ? t("you") : m.fromStaff ? t("pinta") : otherName} · {formatDateTime(locale, m.createdAt)}
              </span>
            </li>
          );
        })}
      </ol>
      {screenshot && (
        <a href={screenshot.url} target="_blank" rel="noreferrer" className="self-start">
          {/* eslint-disable-next-line @next/next/no-img-element -- a short-lived signed URL, not a static asset */}
          <img src={screenshot.url} alt={t("screenshot")} className="max-h-60 rounded-xl border border-border object-contain" />
        </a>
      )}
    </div>
  );
}

/** Reply box shared by the user and the admins. */
export function ReplyBox({ onSend, pending, label }: { onSend: (text: string, done: () => void) => void; pending: boolean; label: string }) {
  const t = useTranslations("support");
  const [text, setText] = useState("");
  return (
    <form
      className="flex flex-col gap-2"
      onSubmit={(event) => {
        event.preventDefault();
        if (text.trim() && !pending) onSend(text, () => setText(""));
      }}
    >
      <TextAreaField id="ticket-reply" label={label} value={text} onChange={setText} max={MAX_TEXT} />
      <Button type="submit" className="self-end" disabled={!text.trim()} pending={pending}>
        {t("send")}
      </Button>
    </form>
  );
}
