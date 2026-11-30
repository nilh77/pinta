"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api/client";
import { orThrow, type Schemas } from "@/lib/jobs/api";
import { postToStorage } from "@/lib/quote/uploads";

export type TicketSummary = Schemas["TicketSummary"];
export type TicketDetail = Schemas["TicketDetail"];
export type AdminTicketSummary = Schemas["AdminTicketSummary"];
export type AdminTicketDetail = Schemas["AdminTicketDetail"];
export type TicketStatus = Schemas["TicketStatus"];

export const SCREENSHOT_TYPES = ["image/jpeg", "image/png", "image/webp"];
export const MAX_SCREENSHOT_BYTES = 10 * 1024 * 1024;
export const MIN_DESCRIPTION = 10;
export const MAX_TEXT = 2000;

const mineKey = ["support", "mine"] as const;
const adminKey = ["admin", "tickets"] as const;

/** T1.1: the screenshot straight to storage, then the ticket with the page and browser it came from. */
export function useReportProblem() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ message, screenshot }: { message: string; screenshot: File | null }) => {
      let screenshotFileId: string | null = null;
      if (screenshot) {
        const upload = orThrow(await api.POST("/api/support/screenshot-url", { body: { contentType: screenshot.type, sizeBytes: screenshot.size } }));
        await postToStorage(upload, screenshot, () => {});
        screenshotFileId = upload.fileId;
      }
      return orThrow(
        await api.POST("/api/support/tickets", {
          // SEC-07: the path only; a query string may carry tokens.
          body: { message: message.trim(), page: `${window.location.origin}${window.location.pathname}`.slice(0, 500), userAgent: navigator.userAgent.slice(0, 500), screenshotFileId },
        }),
      );
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: mineKey }),
  });
}

/** T1.2: the user's own tickets, open first. */
export function useMyTickets() {
  return useQuery({ queryKey: mineKey, queryFn: async () => orThrow(await api.GET("/api/support/tickets")) });
}

export function useMyTicket(id: string | null) {
  return useQuery({
    queryKey: [...mineKey, id],
    queryFn: async () => orThrow(await api.GET("/api/support/tickets/{id}", { params: { path: { id: id! } } })),
    enabled: id !== null,
  });
}

export function useReplyTicket(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (text: string) =>
      orThrow(await api.POST("/api/support/tickets/{id}/messages", { params: { path: { id } }, body: { text: text.trim() } })),
    onSettled: () => queryClient.invalidateQueries({ queryKey: mineKey }),
  });
}

/** A6.1: the admins' list per tab, oldest first. */
export function useAdminTickets(status: TicketStatus) {
  return useQuery({
    queryKey: [...adminKey, status],
    queryFn: async () => orThrow(await api.GET("/api/admin/tickets", { params: { query: { status } } })),
  });
}

export function useAdminTicket(id: string | null) {
  return useQuery({
    queryKey: [...adminKey, "detail", id],
    queryFn: async () => orThrow(await api.GET("/api/admin/tickets/{id}", { params: { path: { id: id! } } })),
    enabled: id !== null,
  });
}

/** Answer, close or reopen (A6.1); every list and detail refreshes afterwards. */
export function useTicketAction(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (action: { kind: "answer"; text: string } | { kind: "close" } | { kind: "reopen" }) => {
      const params = { params: { path: { id } } };
      if (action.kind === "answer") return orThrow(await api.POST("/api/admin/tickets/{id}/messages", { ...params, body: { text: action.text.trim() } }));
      if (action.kind === "close") return orThrow(await api.POST("/api/admin/tickets/{id}/close", params));
      return orThrow(await api.POST("/api/admin/tickets/{id}/reopen", params));
    },
    onSettled: () => queryClient.invalidateQueries({ queryKey: adminKey }),
  });
}
