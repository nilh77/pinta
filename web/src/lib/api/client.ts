import createClient, { type Middleware } from "openapi-fetch";
import type { paths } from "./schema";

const XSRF_HEADER = "X-XSRF-TOKEN";
const SAFE_METHODS = new Set(["GET", "HEAD", "OPTIONS"]);

let xsrfToken: Promise<string> | null = null;
let language = "pt";

/** Same-origin client: Next.js proxies /api to the API and the session cookie travels with every call. */
export const api = createClient<paths>({ baseUrl: "", credentials: "same-origin" });

/** API errors and catalog texts follow the page language, not the browser's. */
export function setApiLanguage(locale: string) {
  language = locale;
}

/** The antiforgery token is tied to the signed-in user: drop it after login, logout or registration. */
export function resetAntiforgeryToken() {
  xsrfToken = null;
}

function antiforgeryToken(): Promise<string> {
  xsrfToken ??= fetch("/api/auth/antiforgery", { credentials: "same-origin" })
    .then((response) => response.json() as Promise<{ token: string }>)
    .then((body) => body.token)
    .catch((error: unknown) => {
      xsrfToken = null;
      throw error;
    });
  return xsrfToken;
}

let sessionSeen = false;
const expiredListeners = new Set<() => void>();

/**
 * Global state «Sesión caducada» (docs/screens.md): a 401 only means the session expired when this page had one. A
 * visitor who was never signed in, or who signed out, gets no dialog. Returns true when the dialog should open.
 */
export function trackSession(path: string, status: number) {
  if (path === "/api/auth/logout") {
    sessionSeen = false;
    return false;
  }
  if (status === 401) {
    const expired = sessionSeen;
    sessionSeen = false;
    return expired;
  }
  if (path === "/api/auth/me" || path === "/api/auth/login" || path === "/api/auth/login/2fa" || path === "/api/auth/register") {
    sessionSeen = status >= 200 && status < 300;
  }
  return false;
}

export function onSessionExpired(listener: () => void) {
  expiredListeners.add(listener);
  return () => {
    expiredListeners.delete(listener);
  };
}

type Reauthenticate = () => Promise<boolean>;
let reauthenticate: Reauthenticate | null = null;

/**
 * Global state «Confirmar identidad» (SEC-08, docs/screens.md): a sensitive operation answered with 403
 * `reauthentication_required` asks the handler (the dialog) for the password or a code, and when it resolves true the
 * same request is sent again, so the caller sees the operation's own answer.
 */
export function onReauthenticationRequired(handler: Reauthenticate) {
  reauthenticate = handler;
  return () => {
    if (reauthenticate === handler) reauthenticate = null;
  };
}

/** A copy of each request that changes data, taken before its body is sent, to replay it after a confirmation. */
const replays = new Map<string, Request>();

const headers: Middleware = {
  async onRequest({ request, id }) {
    request.headers.set("Accept-Language", language);
    if (!SAFE_METHODS.has(request.method)) {
      request.headers.set(XSRF_HEADER, await antiforgeryToken());
      replays.set(id, request.clone());
    }
    return request;
  },
  async onResponse({ request, response, id }) {
    const replay = replays.get(id);
    replays.delete(id);
    if (trackSession(new URL(request.url, "http://localhost").pathname, response.status)) {
      expiredListeners.forEach((listener) => listener());
    }
    if (response.status === 403) {
      const body = await response.clone().json().catch(() => null);
      // A stale token (e.g. the session expired) is replaced on the next attempt.
      if (body?.code === "antiforgery_failed") resetAntiforgeryToken();
      if (body?.code === "reauthentication_required" && replay && reauthenticate && (await reauthenticate())) {
        return fetch(replay);
      }
    }
    return response;
  },
  onError({ id }) {
    replays.delete(id);
  },
};

api.use(headers);
