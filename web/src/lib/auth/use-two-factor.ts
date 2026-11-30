"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api/client";
import { ApiError, type Problem } from "@/lib/api/problem";
import type { components } from "@/lib/api/schema";
import { meQueryKey } from "./use-auth";

export type TwoFactorSetup = components["schemas"]["TwoFactorSetup"];

const statusKey = ["two-factor"] as const;

function orThrow<T>(result: { data?: T; error?: unknown }): T {
  if (result.error !== undefined) throw new ApiError(result.error as Problem);
  return result.data as T;
}

/** SEC-08: whether the admin has two-step verification and how many recovery codes are left. */
export function useTwoFactorStatus() {
  return useQuery({ queryKey: statusKey, queryFn: async () => orThrow(await api.GET("/api/auth/2fa")) });
}

/** A new key for the authenticator app: QR, manual key and URI. */
export function useTwoFactorSetup() {
  return useMutation({ mutationFn: async () => orThrow(await api.POST("/api/auth/2fa/setup")) });
}

/** Turns it on with the first code and returns the recovery codes, shown once. The session's `me` is refreshed later. */
export function useEnableTwoFactor() {
  return useMutation({
    mutationFn: async (code: string) => orThrow(await api.POST("/api/auth/2fa/enable", { body: { code } })).codes,
  });
}

export function useRegenerateRecoveryCodes() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async () => orThrow(await api.POST("/api/auth/2fa/recovery-codes")).codes,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: statusKey }),
  });
}

/** After the codes were saved: the admin area opens. */
export function useTwoFactorDone() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([queryClient.invalidateQueries({ queryKey: meQueryKey }), queryClient.invalidateQueries({ queryKey: statusKey })]);
}

/** The SVG from the API as an image source (the CSP allows data: images); never injected as markup. */
export function qrImageSource(svg: string) {
  return `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`;
}
