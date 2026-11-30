"use client";

import { CircleCheck, RotateCcw, X } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useSearchParams } from "next/navigation";
import { useState } from "react";
import { Conversation, ReplyBox } from "@/components/support/conversation";
import { StatusChip } from "@/components/support/support-screen";
import { Button } from "@/components/ui/button";
import { CardListSkeleton, DetailSkeleton } from "@/components/ui/skeleton";
import { useErrorText } from "@/lib/api/use-error-text";
import { formatDateTime } from "@/lib/format";
import { toast } from "@/lib/toast";
import {
  useAdminTicket,
  useAdminTickets,
  useTicketAction,
  type TicketStatus,
} from "@/lib/support/use-support";
import { cn } from "@/lib/utils";

/** Admin › Tickets (A6.1): open and closed tabs, oldest first; the detail answers, closes and reopens. */
export function TicketsScreen() {
  const t = useTranslations("admin.tickets");
  const params = useSearchParams();
  const [tab, setTab] = useState<TicketStatus>("open");
  const [selected, setSelected] = useState<string | null>(params.get("id"));

  return (
    <div className="flex flex-col gap-5">
      <h1 className="text-[28px] font-extrabold tracking-tight">
        {t("title")}
      </h1>
      <div role="tablist" aria-label={t("title")} className="flex gap-2">
        {(["open", "closed"] as const).map((status) => (
          <button
            key={status}
            type="button"
            role="tab"
            aria-selected={tab === status}
            onClick={() => setTab(status)}
            className={cn(
              "min-h-11 rounded-full px-4 text-sm font-semibold",
              tab === status
                ? "bg-primary text-primary-foreground"
                : "bg-primary-soft text-primary",
            )}
          >
            {t(`tabs.${status}`)}
          </button>
        ))}
      </div>
      <div className="grid gap-5 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)]">
        <TicketList status={tab} selected={selected} onOpen={setSelected} />
        {selected ? (
          <TicketDetail id={selected} onClose={() => setSelected(null)} />
        ) : (
          <p className="hidden text-sm text-muted-foreground lg:block">
            {t("pick")}
          </p>
        )}
      </div>
    </div>
  );
}

function TicketList({
  status,
  selected,
  onOpen,
}: {
  status: TicketStatus;
  selected: string | null;
  onOpen: (id: string) => void;
}) {
  const t = useTranslations("admin.tickets");
  const tRole = useTranslations("admin.tickets.roles");
  const locale = useLocale();
  const errorText = useErrorText();
  const tickets = useAdminTickets(status);

  if (tickets.isPending)
    return <CardListSkeleton label={t("loading")} count={3} />;
  if (tickets.isError) {
    return (
      <div role="alert" className="flex flex-col items-start gap-3">
        <p className="text-destructive">{errorText(tickets.error)}</p>
        <Button variant="outline" onClick={() => tickets.refetch()}>
          {t("retry")}
        </Button>
      </div>
    );
  }
  if (tickets.data.length === 0) {
    return (
      <p className="flex items-center gap-2 text-sm text-muted-foreground">
        <CircleCheck aria-hidden="true" className="size-4 text-primary" />
        {t(`empty.${status}`)}
      </p>
    );
  }
  return (
    <ul className="flex flex-col gap-2">
      {tickets.data.map((ticket) => (
        <li key={ticket.id}>
          <button
            type="button"
            aria-current={selected === ticket.id ? "true" : undefined}
            onClick={() => onOpen(ticket.id)}
            className={cn(
              "flex w-full flex-col gap-1 rounded-2xl border bg-card p-3 text-left text-sm hover:border-primary",
              selected === ticket.id ? "border-primary" : "border-border",
            )}
          >
            <span className="flex flex-wrap justify-between gap-2 text-xs text-muted-foreground">
              <span>
                {ticket.userName} · {tRole(ticket.role)}
              </span>
              <span>{formatDateTime(locale, ticket.createdAt)}</span>
            </span>
            <span className="font-semibold">{ticket.firstLine}</span>
            <span className="text-xs text-muted-foreground">
              {t("messages", { count: ticket.messages })}
            </span>
          </button>
        </li>
      ))}
    </ul>
  );
}

function TicketDetail({ id, onClose }: { id: string; onClose: () => void }) {
  const t = useTranslations("admin.tickets");
  const tRole = useTranslations("admin.tickets.roles");
  const errorText = useErrorText();
  const ticket = useAdminTicket(id);
  const action = useTicketAction(id);

  if (ticket.isPending) return <DetailSkeleton label={t("loading")} />;
  if (ticket.isError)
    return (
      <p role="alert" className="text-destructive">
        {errorText(ticket.error)}
      </p>
    );
  const data = ticket.data;
  return (
    <section
      aria-labelledby="ticket-title"
      className="flex flex-col gap-4 rounded-[20px] border border-border bg-card p-4"
    >
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div>
          <h2 id="ticket-title" className="font-bold">
            {data.userName} · {tRole(data.role)}
          </h2>
          <p className="text-sm break-all text-muted-foreground">
            {data.userEmail}
          </p>
        </div>
        <div className="flex items-center gap-2">
          <StatusChip status={data.status} />
          <button
            type="button"
            aria-label={t("closeDetail")}
            onClick={onClose}
            className="grid size-9 place-items-center rounded-lg text-muted-foreground lg:hidden"
          >
            <X aria-hidden="true" className="size-4" />
          </button>
        </div>
      </div>
      <dl className="grid gap-1 text-xs text-muted-foreground">
        {data.page && (
          <div>
            <dt className="inline font-semibold">{t("page")}: </dt>
            <dd className="inline break-all">{data.page}</dd>
          </div>
        )}
        {data.userAgent && (
          <div>
            <dt className="inline font-semibold">{t("browser")}: </dt>
            <dd className="inline break-all">{data.userAgent}</dd>
          </div>
        )}
      </dl>
      <Conversation
        messages={data.messages}
        screenshot={data.screenshot}
        staffSide
        otherName={data.userName}
      />
      <ReplyBox
        label={t("answer")}
        pending={action.isPending && action.variables?.kind === "answer"}
        onSend={(text, done) =>
          action.mutate(
            { kind: "answer", text },
            {
              onSuccess: () => {
                done();
                toast.success(t("answered"));
              },
              onError: (e) => toast.error(errorText(e)),
            },
          )
        }
      />
      <Button
        variant="outline"
        className="self-start"
        pending={action.isPending && action.variables?.kind !== "answer"}
        onClick={() =>
          action.mutate(
            { kind: data.status === "open" ? "close" : "reopen" },
            { onError: (e) => toast.error(errorText(e)) },
          )
        }
      >
        {data.status === "open" ? (
          <CircleCheck aria-hidden="true" />
        ) : (
          <RotateCcw aria-hidden="true" />
        )}
        {t(data.status === "open" ? "close" : "reopen")}
      </Button>
    </section>
  );
}
