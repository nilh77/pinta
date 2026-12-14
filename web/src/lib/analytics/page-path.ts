const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

/**
 * The path Umami records for a page view. Query strings never reach it (reset and email links carry tokens there),
 * the rating token in /valorar/{token} is replaced, and IDs are grouped so a job's pages count as one page.
 */
export function analyticsPath(pathname: string): string {
  const segments = pathname.split("/");
  return segments
    .map((segment, i) => {
      if (segments[i - 1] === "valorar" && segment) return "[token]";
      return UUID.test(segment) ? "[id]" : segment;
    })
    .join("/");
}
