"use client";

import { usePathname } from "next/navigation";
import Script from "next/script";
import { useCallback, useEffect, useRef } from "react";
import { analyticsPath } from "@/lib/analytics/page-path";

type Umami = { track: (props: (p: Record<string, unknown>) => Record<string, unknown>) => void };

/**
 * Visit counts with Umami (self-hosted, no cookies, so no consent banner: see the cookie policy).
 * Automatic tracking is off: each page view is sent by hand with a cleaned path (no query, no tokens, IDs grouped).
 */
export function Analytics({ scriptUrl, websiteId }: { scriptUrl: string; websiteId: string }) {
  const pathname = usePathname();
  const lastTracked = useRef<string | null>(null);

  const track = useCallback(() => {
    const umami = (window as unknown as { umami?: Umami }).umami;
    if (!umami || lastTracked.current === pathname) return;
    lastTracked.current = pathname;
    const url = analyticsPath(pathname);
    // Same-site referrers would carry the previous path unredacted; only external ones are useful.
    const referrer = document.referrer && !document.referrer.startsWith(window.location.origin) ? document.referrer : "";
    umami.track((props) => ({ ...props, url, referrer }));
  }, [pathname]);

  // The script may load before or after the first render: whichever comes second sends the first view.
  useEffect(track, [track]);

  return <Script src={scriptUrl} data-website-id={websiteId} data-auto-track="false" strategy="afterInteractive" onLoad={track} />;
}
