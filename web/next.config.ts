import type { NextConfig } from "next";
import createNextIntlPlugin from "next-intl/plugin";

// Aspire sets API_URL; the browser only talks to Next.js, which proxies /api and /hangfire (same origin, no CORS).
const apiUrl = process.env.API_URL ?? "http://localhost:5080";

/**
 * SEC-11: defensive headers on every page. The CSP is report-only for now: Stripe, Next.js and the signed storage URLs
 * are checked in the browser console before it is enforced (docs/deploy-production.md).
 */
// Visit analytics (Umami, docs/deploy-production.md): its script comes from its own Railway domain.
const umamiOrigin = process.env.UMAMI_SCRIPT_URL ? new URL(process.env.UMAMI_SCRIPT_URL).origin : "";

const securityHeaders = [
  { key: "X-Content-Type-Options", value: "nosniff" },
  { key: "X-Frame-Options", value: "DENY" },
  { key: "Referrer-Policy", value: "strict-origin-when-cross-origin" },
  { key: "Strict-Transport-Security", value: "max-age=31536000; includeSubDomains" },
  { key: "Permissions-Policy", value: "geolocation=(), microphone=(), payment=(self \"https://js.stripe.com\")" },
  {
    key: "Content-Security-Policy-Report-Only",
    value: [
      "default-src 'self'",
      `script-src 'self' 'unsafe-inline' https://js.stripe.com${umamiOrigin ? ` ${umamiOrigin}` : ""}`,
      "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com",
      "font-src 'self' https://fonts.gstatic.com",
      "img-src 'self' data: blob: https:",
      "connect-src 'self' https: wss:",
      "frame-src https://js.stripe.com https://hooks.stripe.com",
      "frame-ancestors 'none'",
      "base-uri 'self'",
      "form-action 'self'",
    ].join("; "),
  },
];

/** Pages that carry a token in the address: no referrer leaves them. */
const tokenPages = ["/:locale/valorar/:token*", "/:locale/restablecer", "/:locale/confirmar-email", "/:locale/confirmar-cambio-email"];

const nextConfig: NextConfig = {
  async headers() {
    return [
      { source: "/:path*", headers: securityHeaders },
      ...tokenPages.map((source) => ({ source, headers: [{ key: "Referrer-Policy", value: "no-referrer" }] })),
    ];
  },
  async rewrites() {
    return {
      beforeFiles: [
        { source: "/api/:path*", destination: `${apiUrl}/api/:path*` },
        { source: "/hangfire", destination: `${apiUrl}/hangfire` },
        { source: "/hangfire/:path*", destination: `${apiUrl}/hangfire/:path*` },
      ],
      afterFiles: [],
      fallback: [],
    };
  },
};

export default createNextIntlPlugin("./src/i18n/request.ts")(nextConfig);
