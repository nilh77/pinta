import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { trackSession } from "./client";

describe("session expired (docs/screens.md, global states)", () => {
  beforeEach(() => {
    trackSession("/api/auth/logout", 204);
  });

  it("a 401 after a live session opens the dialog once", () => {
    trackSession("/api/auth/me", 200);
    expect(trackSession("/api/jobs", 200)).toBe(false);
    expect(trackSession("/api/jobs", 401)).toBe(true);
    expect(trackSession("/api/auth/me", 401)).toBe(false);
  });

  it("a visitor who never signed in gets no dialog", () => {
    expect(trackSession("/api/auth/me", 401)).toBe(false);
    expect(trackSession("/api/jobs", 401)).toBe(false);
  });

  it("signing in starts a session and signing out ends it", () => {
    trackSession("/api/auth/login", 200);
    trackSession("/api/auth/logout", 204);
    expect(trackSession("/api/jobs", 401)).toBe(false);
  });
});

describe("second login step (SEC-08)", () => {
  beforeEach(() => {
    trackSession("/api/auth/logout", 204);
  });

  it("asking for the code is not an expired session, and the code starts one", () => {
    expect(trackSession("/api/auth/login", 401)).toBe(false);
    trackSession("/api/auth/login/2fa", 200);
    expect(trackSession("/api/admin/jobs", 401)).toBe(true);
  });
});

describe("confirm identity before a sensitive operation (SEC-08)", () => {
  const json = (status: number, body: unknown) => new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } });

  async function setUp() {
    const calls: { url: string; body: string; xsrf: string | null }[] = [];
    let imports = 0;
    vi.stubGlobal("fetch", async (input: RequestInfo | URL, init?: RequestInit) => {
      const request = input instanceof Request ? input : new Request(new URL(String(input), "http://localhost"), init);
      const url = new URL(request.url).pathname;
      if (url === "/api/auth/antiforgery") return json(200, { token: "xsrf" });
      calls.push({ url, body: await request.text(), xsrf: request.headers.get("X-XSRF-TOKEN") });
      imports += 1;
      return imports === 1 ? json(403, { code: "reauthentication_required" }) : json(200, { created: 1, updated: 2 });
    });
    vi.resetModules();
    const client = await import("./client");
    return { client, calls };
  }

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("sends the same request again once the dialog confirms", async () => {
    const { client, calls } = await setUp();
    const asked = vi.fn(async () => true);
    client.onReauthenticationRequired(asked);

    const result = await client.api.POST("/api/admin/catalog/import", { baseUrl: "http://localhost", body: { format: 1 } as never });

    expect(asked).toHaveBeenCalledOnce();
    expect(result.response.status).toBe(200);
    expect(calls.map((c) => c.url)).toEqual(["/api/admin/catalog/import", "/api/admin/catalog/import"]);
    expect(calls[1]).toEqual(calls[0]);
    expect(calls[1].xsrf).toBe("xsrf");
  });

  it("leaves the operation undone when the dialog is cancelled", async () => {
    const { client, calls } = await setUp();
    client.onReauthenticationRequired(async () => false);

    const result = await client.api.POST("/api/admin/catalog/import", { baseUrl: "http://localhost", body: { format: 1 } as never });

    expect(result.response.status).toBe(403);
    expect(calls).toHaveLength(1);
  });
});
