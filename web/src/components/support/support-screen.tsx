"use client";

import { ArrowLeft, CircleCheck, LifeBuoy } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useSearchParams } from "next/navigation";
import { useEffect, useState } from "react";
import { SiteHeader } from "@/components/site-header";
import { Button } from "@/components/ui/button";
import { CardListSkeleton, DetailSkeleton } from "@/components/ui/skeleton";
import { usePathname, useRouter } from "@/i18n/navigation";
import { useErrorText } from "@/lib/api/use-error-text";
import { signedOut, useMe } from "@/lib/auth/use-auth";
import { formatDateTime } from "@/lib/format";
import { useMyTicket, useMyTickets, useReplyTicket, type TicketStatus } from "@/lib/support/use-support";
import { cn } from "@/lib/utils";
import { Conversation, ReplyBox } from "./conversation";
import { ReportProblemDialog } from "./report-problem-dialog";

export function StatusChip({ status }: { status: TicketStatus }) {
  const t = useTranslations("support.status");
  return (
    <span className={cn("rounded-full px-2.5 py-1 text-xs font-semibold", status === "open" ? "bg-accent-soft text-accent-ink" : "bg-primary-soft text-primary")}>
      {t(status)}
    </span>
  );
}

/** Mis tickets (T1.2): clients and painters; the admins have their own screen. */
export function SupportScreen() {
  const t = useTranslations("support");
  const me = useMe();
  const router = useRouter();
  const pathname = usePathname();
  const params = useSearchParams();
  const [selected, setSelected] = useState<string | null>(params.get("id"));
  const [reporting, setReporting] = useState(false);

  useEffect(() => {
    if (me.data === null) router.replace(signedOut() ? "/" : `/entrar?next=${encodeURIComponent(pathname)}`);
    if (me.data?.role === "admin") router.replace("/admin/tickets");
  }, [me.data, pathname, router]);

  return (
    <div className="flex min-h-dvh flex-col">
      <SiteHeader />
      <main id="main" className="mx-auto flex w-full max-w-3xl flex-1 flex-col gap-5 px-4 pt-2 pb-16 sm:px-6">
        {me.isPending || !me.data || me.data.role === "admin" ? (
          <DetailSkeleton label={t("loading")} className="py-2" />
        ) : (
          <>
            <header className="flex flex-wrap items-center justify-between gap-3">
              <h1 className="text-[28px] font-extrabold tracking-tight">{t("title")}</h1>
              <Button onClick={() => setReporting(true)}>
                <LifeBuoy aria-hidden="true" />
                {t("report.open")}
              </Button>
            </header>
            {selected ? <TicketView id={selected} onBack={() => setSelected(null)} /> : <TicketList onOpen={setSelected} />}
            <ReportProblemDialog open={reporting} onOpenChange={setReporting} />
          </>
        )}
      </main>
    </div>
  );
}

function TicketList({ onOpen }: { onOpen: (id: string) => void }) {
  const t = useTranslations("support");
  const locale = useLocale();
  const errorText = useErrorText();
  const tickets = useMyTickets();

  if (tickets.isPending) return <CardListSkeleton label={t("loading")} count={2} />;
  if (tickets.isError) {
    return (
      <div role="alert" className="flex flex-col items-start gap-3">
        <p className="text-destructive">{errorText(tickets.error)}</p>
        <Button variant="outline" onClick={() => tickets.refetch()}>{t("retry")}</Button>
      </div>
    );
  }
  if (tickets.data.length === 0) {
    return (
      <p className="flex items-center gap-2 text-muted-foreground">
        <CircleCheck aria-hidden="true" className="size-5 text-primary" />
        {t("empty")}
      </p>
    );
  }
  return (
    <ul className="flex flex-col gap-2">
      {tickets.data.map((ticket) => (
        <li key={ticket.id}>
          <button
            type="button"
            onClick={() => onOpen(ticket.id)}
            className="flex w-full flex-col gap-1.5 rounded-[20px] border border-border bg-card p-4 text-left hover:border-primary"
          >
            <span className="flex flex-wrap items-center justify-between gap-2">
              <span className="text-xs text-muted-foreground">{formatDateTime(locale, ticket.createdAt)}</span>
              <StatusChip status={ticket.status} />
            </span>
            <span className="font-semibold">{ticket.firstLine}</span>
          </button>
        </li>
      ))}
    </ul>
  );
}

function TicketView({ id, onBack }: { id: string; onBack: () => void }) {
  const t = useTranslations("support");
  const errorText = useErrorText();
  const ticket = useMyTicket(id);
  const reply = useReplyTicket(id);

  return (
    <section className="flex flex-col gap-4">
      <button type="button" onClick={onBack} className="inline-flex min-h-11 items-center gap-1.5 self-start text-sm font-semibold text-primary">
        <ArrowLeft aria-hidden="true" className="size-4" />
        {t("back")}
      </button>
      {ticket.isPending ? (
        <DetailSkeleton label={t("loading")} />
      ) : ticket.isError ? (
        <p role="alert" className="text-destructive">{errorText(ticket.error)}</p>
      ) : (
        <div className="flex flex-col gap-4 rounded-[20px] border border-border bg-card p-4">
          <StatusChip status={ticket.data.status} />
          <Conversation messages={ticket.data.messages} screenshot={ticket.data.screenshot} staffSide={false} otherName={t("pinta")} />
          {ticket.data.status === "open" ? (
            <ReplyBox
              label={t("reply")}
              pending={reply.isPending}
              onSend={(text, done) => reply.mutate(text, { onSuccess: done })}
            />
          ) : (
            <p className="text-sm text-muted-foreground">{t("closedNote")}</p>
          )}
          {reply.isError && <p role="alert" className="text-sm text-destructive">{errorText(reply.error)}</p>}
        </div>
      )}
    </section>
  );
}
