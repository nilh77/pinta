const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const JOB_CODE = /^PT-\d{4}-\d+$/i;

/** The segment after these is a value, not a page (the dynamic routes under web/src/app/[locale]). */
const VALUE_AFTER: Record<string, string> = {
  valorar: "[token]",
  enviado: "[code]",
  trabajos: "[id]",
  visitas: "[id]",
  "mis-trabajos": "[id]",
  pintores: "[id]",
};
/** Static pages that sit where a value could be. */
const STATIC_CHILDREN = new Set(["nuevo"]);

/**
 * The path Umami records for a page view. Query strings never reach it (reset and email links carry tokens there),
 * the rating token, job codes and IDs are replaced, so a job's pages count as one page and no visitor is identifiable.
 */
export function analyticsPath(pathname: string): string {
  const segments = pathname.split("/");
  return segments
    .map((segment, i) => {
      if (!segment) return segment;
      const placeholder = VALUE_AFTER[segments[i - 1]];
      if (placeholder && !STATIC_CHILDREN.has(segment)) return placeholder;
      if (UUID.test(segment)) return "[id]";
      if (JOB_CODE.test(segment)) return "[code]";
      return segment;
    })
    .join("/");
}
