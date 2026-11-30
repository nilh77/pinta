"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api/client";
import { meQueryKey } from "@/lib/auth/use-auth";
import { orThrow, type Schemas } from "@/lib/jobs/api";

export type AccountProfile = Schemas["AccountProfile"];
export type UpdateAccountRequest = Schemas["UpdateAccountRequest"];

const accountKey = ["account"] as const;

/** Screen 12 (C5.8): GET /api/me. */
export function useAccount() {
  return useQuery({ queryKey: accountKey, queryFn: async () => orThrow(await api.GET("/api/me")) });
}

/** PUT /api/me; the session's name, email and language change with it. */
export function useUpdateAccount() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (body: UpdateAccountRequest) => orThrow(await api.PUT("/api/me", { body })),
    onSuccess: (profile) => {
      queryClient.setQueryData(accountKey, profile);
      return queryClient.invalidateQueries({ queryKey: meQueryKey });
    },
  });
}

/** A new password also voids a pending email change (SEC-08): the account is read again. */
export function useChangePassword() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (body: Schemas["ChangePasswordRequest"]) => orThrow(await api.POST("/api/me/password", { body })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: accountKey }),
  });
}

/** SEC-08: the link sent to the new email. */
export function useConfirmEmailChange() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (body: Schemas["ConfirmEmailChangeRequest"]) => orThrow(await api.POST("/api/auth/confirm-email-change", { body })),
    onSuccess: () => Promise.all([queryClient.invalidateQueries({ queryKey: accountKey }), queryClient.invalidateQueries({ queryKey: meQueryKey })]),
  });
}

export function useRequestDeletion() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async () => orThrow(await api.POST("/api/me/delete-request")),
    onSettled: () => queryClient.invalidateQueries({ queryKey: accountKey }),
  });
}
