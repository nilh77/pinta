"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Check, Download, FileText, Paperclip, TriangleAlert } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useId, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { api } from "@/lib/api/client";
import { useErrorText } from "@/lib/api/use-error-text";
import { formatDateTime } from "@/lib/format";
import { orThrow, type Schemas } from "@/lib/jobs/api";
import { MAX_IMAGE_BYTES, postToStorage } from "@/lib/quote/uploads";
import { cn } from "@/lib/utils";

const TYPES = ["application/pdf", "image/jpeg", "image/png", "image/webp"];
const MAX_FILES = 4;

export type ProtocolStage = "start" | "delivery";
type Audience = "admin" | "painter";
type Signature = Schemas["ProtocolSignature"];
type StoredFile = Signature["files"][number];

function fileType(file: File) {
  if (file.type) return file.type.toLowerCase();
  const extension = file.name.split(".").at(-1)?.toLowerCase();
  switch (extension) {
    case "pdf": return "application/pdf";
    case "jpg":
    case "jpeg": return "image/jpeg";
    case "png": return "image/png";
    case "webp": return "image/webp";
    default: return "";
  }
}

function validSelection(files: File[]) {
  if (!files.length || files.length > MAX_FILES) return false;
  return files.every((file) => {
    const type = fileType(file);
    return TYPES.includes(type) && (type !== "application/pdf" || files.length === 1)
      && file.size > 0 && file.size <= MAX_IMAGE_BYTES;
  });
}

const protocolKey = (audience: Audience, id: string) => ["jobProtocol", audience, id] as const;

/**
 * The protocol of a job for the painter or the admin (P2.3); `status` is in the key so a start or finish refetches
 * which signatures are due. `null` when the job has no protocol (scheduled by hand).
 */
export function useJobProtocol(id: string, audience: Audience, status: string) {
  const statusPath = audience === "admin" ? "/api/admin/jobs/{id}/protocol" : "/api/painter/jobs/{id}/protocol";
  return useQuery({
    queryKey: [...protocolKey(audience, id), status],
    queryFn: async () => {
      const result = await api.GET(statusPath, { params: { path: { id } } });
      return result.response.status === 404 ? null : orThrow(result);
    },
    refetchOnMount: "always",
  });
}

/** The two signatures as one list: start first, then delivery (kept at the top level of the API for P1.2 compatibility). */
function signatures(data: Schemas["JobProtocolReceipt"]): [ProtocolStage, Signature][] {
  return [
    ["start", data.start],
    ["delivery", { status: data.status, receivedAt: data.receivedAt, receivedBy: data.receivedBy, canReceive: data.canReceive, missing: data.missing, files: data.files }],
  ];
}

export function JobProtocol({ id, audience, status }: { id: string; audience: Audience; status: string }) {
  const t = useTranslations("jobProtocol");
  const errorText = useErrorText();
  const headingId = useId();
  const protocol = useJobProtocol(id, audience, status);

  if (protocol.data === null) return null;

  const data = protocol.data;
  const missing = data ? signatures(data).filter(([, s]) => s.missing).map(([stage]) => stage) : [];
  return (
    <section aria-labelledby={headingId} className={cn("flex min-w-0 flex-col gap-3 rounded-[20px] border bg-card p-4",
      missing.length > 0 ? "border-2 border-accent" : "border-border")}>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 id={headingId} className="flex items-center gap-2 font-bold">
          <FileText aria-hidden="true" className="size-4 shrink-0 text-primary" />
          {t("title")}
        </h3>
        <Button asChild variant="outline" size="sm">
          <a href={`/api/${audience}/jobs/${encodeURIComponent(id)}/protocol/pdf`} download>
            <Download aria-hidden="true" />
            {t("download")}
          </a>
        </Button>
      </div>
      {protocol.isPending && <p role="status" className="text-sm text-muted-foreground">{t("loading")}</p>}
      {protocol.isError && (
        <div className="flex flex-wrap items-center gap-2">
          <p role="alert" className="text-sm text-destructive">{errorText(protocol.error)}</p>
          <Button type="button" variant="outline" size="sm" onClick={() => protocol.refetch()}>{t("retry")}</Button>
        </div>
      )}
      {missing.length > 0 && (
        <p role="alert" className="flex items-start gap-2 rounded-xl bg-accent-soft p-3 text-sm font-semibold text-accent-ink">
          <TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
          {t(`missing.${audience}`, { stages: missing.map((stage) => t(`stages.${stage}`)).join(" · ") })}
        </p>
      )}
      {data && audience === "painter" && <p className="text-sm text-muted-foreground">{t("signing")}</p>}
      {data && signatures(data).map(([stage, signature]) => (
        <SignatureBlock key={stage} id={id} audience={audience} stage={stage} signature={signature} />
      ))}
    </section>
  );
}

function SignatureBlock({ id, audience, stage, signature }: { id: string; audience: Audience; stage: ProtocolStage; signature: Signature }) {
  const t = useTranslations("jobProtocol");
  const common = useTranslations("common");
  const errorText = useErrorText();
  const locale = useLocale();
  const fileHelpId = useId();
  const fileInput = useRef<HTMLInputElement>(null);
  const [selection, setSelection] = useState<File[]>([]);
  const [confirming, setConfirming] = useState(false);
  const queryClient = useQueryClient();
  const params = { path: { id }, query: { stage } };
  const canUpload = validSelection(selection);

  const receipt = useMutation({
    mutationFn: async () => {
      if (audience === "admin") {
        return orThrow(await api.POST("/api/admin/jobs/{id}/protocol/receive-in-person", { params }));
      }

      const fileIds: string[] = [];
      for (const file of selection) {
        const upload = orThrow(await api.POST("/api/painter/jobs/{id}/protocol/upload-url", {
          params,
          body: { contentType: fileType(file), sizeBytes: file.size },
        }));
        await postToStorage(upload, file, () => {});
        fileIds.push(upload.fileId);
      }
      return orThrow(await api.POST("/api/painter/jobs/{id}/protocol/submit", { params, body: { fileIds } }));
    },
    onSuccess: () => setSelection([]),
    onSettled: () => queryClient.invalidateQueries({ queryKey: protocolKey(audience, id) }),
  });

  return (
    <div className="flex flex-col gap-2 border-t border-border pt-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="font-semibold">{t(`stages.${stage}`)}</p>
        <span role="status" className={cn("rounded-full px-2.5 py-1 text-xs font-semibold",
          signature.status === "pending" ? "bg-accent-soft text-accent-ink" : "bg-primary-soft text-primary")}>
          {t(`status.${signature.status}`)}
        </span>
      </div>
      {signature.receivedAt && signature.receivedBy && (
        <p className="text-sm text-muted-foreground">{t("recorded", {
          name: signature.receivedBy,
          date: formatDateTime(locale, signature.receivedAt),
        })}</p>
      )}
      <SignedFiles files={signature.files} />
      {signature.canReceive && (audience === "painter" ? (
        <form className="flex flex-col gap-2" onSubmit={(event) => {
          event.preventDefault();
          if (canUpload && !receipt.isPending) receipt.mutate();
        }}>
          <p id={fileHelpId} className="text-sm text-muted-foreground">{t(`help.${stage}`)} {t("fileHelp")}</p>
          <Button type="button" variant="outline" size="sm" className="self-start" disabled={receipt.isPending}
            aria-describedby={fileHelpId} onClick={() => fileInput.current?.click()}>
            <Paperclip aria-hidden="true" />
            {common("chooseFiles")}
          </Button>
          <input ref={fileInput} type="file" multiple accept={TYPES.join(",")} hidden
            onChange={(event) => {
              receipt.reset();
              setSelection(Array.from(event.currentTarget.files ?? []));
              event.currentTarget.value = "";
            }}
          />
          {selection.length > 0 && (
            <ul className="list-inside list-disc break-all text-sm text-muted-foreground">
              {selection.map((file, index) => <li key={index}>{file.name}</li>)}
            </ul>
          )}
          {selection.length > 0 && !canUpload && <p role="alert" className="text-sm text-destructive">{t("invalidFiles")}</p>}
          <Button type="submit" size="sm" className="self-start" disabled={!canUpload} pending={receipt.isPending}>{t(`upload.${stage}`)}</Button>
        </form>
      ) : (
        <>
          <Button type="button" variant="outline" size="sm" className="self-start" pending={receipt.isPending} onClick={() => {
            receipt.reset();
            setConfirming(true);
          }}>
            <Check aria-hidden="true" />
            {t("markReceived")}
          </Button>
          <ConfirmDialog
            open={confirming}
            onOpenChange={setConfirming}
            title={`${t("markReceived")} · ${t(`stages.${stage}`)}`}
            description={t("confirmReceipt")}
            confirmLabel={t("confirm")}
            cancelLabel={t("cancel")}
            onConfirm={() => receipt.mutate()}
          />
        </>
      ))}
      {receipt.isError && <p role="alert" className="text-sm text-destructive">{errorText(receipt.error)}</p>}
    </div>
  );
}

function SignedFiles({ files }: { files: StoredFile[] }) {
  const t = useTranslations("jobProtocol");
  if (files.length === 0) return null;
  return (
    <div className="flex flex-wrap gap-2">
      {files.map((file, index) => (
        <Button key={file.id} asChild variant="outline" size="sm">
          <a href={file.url} target="_blank" rel="noreferrer">
            {file.kind === "document" ? t("signedPdf") : t("signedPhoto", { number: index + 1 })}
          </a>
        </Button>
      ))}
    </div>
  );
}

/** The client's view (P2.3): what was signed at the start and at delivery, with the files. Hidden without a protocol. */
export function ClientJobProtocol({ id }: { id: string }) {
  const t = useTranslations("jobProtocol");
  const locale = useLocale();
  const headingId = useId();
  const protocol = useQuery({
    queryKey: ["jobProtocol", "client", id],
    queryFn: async () => {
      const result = await api.GET("/api/jobs/{id}/protocol", { params: { path: { id } } });
      return result.response.status === 404 ? null : orThrow(result);
    },
  });

  // Loading and errors stay quiet: the card is a record, not a step the client has to take.
  if (!protocol.data) return null;
  const stages: [ProtocolStage, Schemas["ClientProtocolSignature"]][] = [["start", protocol.data.start], ["delivery", protocol.data.delivery]];
  return (
    <section aria-labelledby={headingId} className="flex flex-col gap-3 rounded-[20px] border border-border bg-card p-4">
      <h2 id={headingId} className="flex items-center gap-2 font-bold">
        <FileText aria-hidden="true" className="size-4 shrink-0 text-primary" />
        {t("clientTitle")}
      </h2>
      {stages.map(([stage, signature]) => (
        <div key={stage} className="flex flex-col gap-2 border-t border-border pt-3">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <p className="font-semibold">{t(`stages.${stage}`)}</p>
            <span className="text-sm text-muted-foreground">
              {signature.receivedAt ? t("signedOn", { date: formatDateTime(locale, signature.receivedAt) }) : t("notYet")}
            </span>
          </div>
          <SignedFiles files={signature.files} />
        </div>
      ))}
    </section>
  );
}
