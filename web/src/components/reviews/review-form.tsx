"use client";

import { useMutation, useQuery } from "@tanstack/react-query";
import { CircleCheck, Star } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { TextAreaField } from "@/components/ui/form-dialog";
import { Link } from "@/i18n/navigation";
import { api } from "@/lib/api/client";
import { useErrorText } from "@/lib/api/use-error-text";
import { orThrow } from "@/lib/jobs/api";
import { cn } from "@/lib/utils";

const MAX_COMMENT = 500;

/** C5.9: one to five stars and an optional comment, once per job, without signing in. */
export function ReviewForm({ token }: { token: string }) {
  const t = useTranslations("review");
  const errorText = useErrorText();
  const [rating, setRating] = useState(0);
  const [comment, setComment] = useState("");
  const review = useQuery({
    queryKey: ["review", token],
    queryFn: async () => {
      const result = await api.GET("/api/reviews/{token}", { params: { path: { token } } });
      return result.response.status === 404 ? null : orThrow(result);
    },
    retry: false,
  });
  const submit = useMutation({
    mutationFn: async () =>
      orThrow(await api.POST("/api/reviews/{token}", { params: { path: { token } }, body: { rating, comment: comment.trim() || null } })),
  });

  if (review.isPending) return <p role="status" className="text-sm text-muted-foreground">{t("loading")}</p>;
  if (review.isError) {
    return (
      <div role="alert" className="flex flex-col items-start gap-3">
        <p className="text-destructive">{errorText(review.error)}</p>
        <Button variant="outline" onClick={() => review.refetch()}>{t("retry")}</Button>
      </div>
    );
  }
  if (review.data === null) return <p role="alert" className="text-sm">{t("invalid")}</p>;
  if (review.data.submitted || submit.isSuccess) {
    return (
      <div role="status" className="flex flex-col items-start gap-3">
        <p className="flex items-center gap-2 font-semibold">
          <CircleCheck aria-hidden="true" className="size-5 text-primary" />
          {t(submit.isSuccess ? "thanks" : "already")}
        </p>
        <Link href="/mis-trabajos" className="text-sm font-semibold text-primary underline-offset-4 hover:underline">
          {t("myJobs")}
        </Link>
      </div>
    );
  }

  return (
    <form
      className="flex flex-col gap-5"
      onSubmit={(event) => {
        event.preventDefault();
        if (rating > 0 && !submit.isPending) submit.mutate();
      }}
    >
      <p>{t("question", { name: review.data.painterFirstName })}</p>
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-[13px] font-semibold">{t("stars")}</legend>
        <div className="flex gap-1">
          {[1, 2, 3, 4, 5].map((value) => (
            <button
              key={value}
              type="button"
              aria-pressed={rating === value}
              aria-label={t("starLabel", { count: value })}
              onClick={() => setRating(value)}
              className="grid size-11 place-items-center rounded-xl outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50"
            >
              <Star aria-hidden="true" className={cn("size-8 transition-colors", value <= rating ? "fill-accent text-accent" : "text-muted-foreground")} />
            </button>
          ))}
        </div>
      </fieldset>
      <TextAreaField id="review-comment" label={t("comment")} value={comment} onChange={setComment} max={MAX_COMMENT} hint={t("commentHint")} />
      {submit.isError && <p role="alert" className="text-sm text-destructive">{errorText(submit.error)}</p>}
      <Button type="submit" size="lg" disabled={rating === 0} pending={submit.isPending}>
        {t("submit")}
      </Button>
    </form>
  );
}
