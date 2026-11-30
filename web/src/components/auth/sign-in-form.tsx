"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { FormField } from "@/components/form-field";
import { Button } from "@/components/ui/button";
import { Link, useRouter } from "@/i18n/navigation";
import { ApiError } from "@/lib/api/problem";
import { safeNextPath, signInSchema, type SignInValues } from "@/lib/auth/schemas";
import { homeFor, useSignIn, useSignInTwoFactor, type Me } from "@/lib/auth/use-auth";
import { FormError } from "./form-error";

export function SignInForm({ next }: { next?: string }) {
  const t = useTranslations("signIn");
  const router = useRouter();
  const signIn = useSignIn();
  const [twoFactor, setTwoFactor] = useState(false);
  const form = useForm<SignInValues>({ resolver: zodResolver(signInSchema), defaultValues: { email: "", password: "" } });
  const { errors } = form.formState;
  // Without a target, straight to the role's start page (docs/screens.md, «Entrar»); replace, so Back does not return here.
  const enter = (me: Me) => router.replace(next ? safeNextPath(next) : homeFor(me));

  const onSubmit = form.handleSubmit((values) =>
    signIn.mutate(values, {
      onSuccess: enter,
      onError: (error) => {
        if (error instanceof ApiError && error.code === "two_factor_required") setTwoFactor(true);
      },
    }),
  );

  if (twoFactor) {
    return (
      <TwoFactorStep
        onSignedIn={enter}
        onBack={() => {
          signIn.reset();
          form.setValue("password", "");
          setTwoFactor(false);
        }}
      />
    );
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-4">
      <FormError error={signIn.error} />
      <FormField
        id="email"
        type="email"
        spellCheck={false}
        autoComplete="email"
        label={t("email")}
        error={errors.email}
        {...form.register("email")}
      />
      <FormField
        id="password"
        type="password"
        autoComplete="current-password"
        label={t("password")}
        error={errors.password}
        {...form.register("password")}
      />
      <Link href="/recuperar" className="-mt-2 self-end text-sm font-semibold text-primary underline-offset-4 hover:underline">
        {t("forgot")}
      </Link>
      <Button pending={signIn.isPending} type="submit" size="lg" disabled={signIn.isPending} className="mt-2 w-full">
        {t("submit")}
      </Button>
      <p className="text-center text-sm text-muted-foreground">
        {t("noAccount")}{" "}
        <Link href="/registro" className="font-semibold text-primary underline-offset-4 hover:underline">
          {t("createAccount")}
        </Link>
      </p>
    </form>
  );
}

/** SEC-08: the app's 6-digit code or, switching the field, a recovery code. The pending step lasts 5 minutes. */
function TwoFactorStep({ onSignedIn, onBack }: { onSignedIn: (me: Me) => void; onBack: () => void }) {
  const t = useTranslations("signIn.twoFactor");
  const verify = useSignInTwoFactor();
  const [recovery, setRecovery] = useState(false);
  const [code, setCode] = useState("");
  const expired = verify.error instanceof ApiError && verify.error.code === "unauthenticated";

  return (
    <form
      noValidate
      className="flex flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (code.trim()) verify.mutate(code.trim(), { onSuccess: onSignedIn });
      }}
    >
      <p className="text-sm text-muted-foreground">{recovery ? t("recoveryIntro") : t("intro")}</p>
      {expired ? (
        <div role="alert" className="rounded-xl border border-destructive/30 bg-destructive/5 px-3.5 py-3 text-sm text-destructive">
          {t("expired")}
        </div>
      ) : (
        <FormError error={verify.error} />
      )}
      <FormField
        key={recovery ? "recovery" : "app"}
        id="two-factor-code"
        label={recovery ? t("recoveryLabel") : t("label")}
        inputMode={recovery ? "text" : "numeric"}
        autoComplete={recovery ? "off" : "one-time-code"}
        spellCheck={false}
        autoFocus
        maxLength={recovery ? 16 : 7}
        value={code}
        onChange={(e) => setCode(e.target.value)}
        className="font-mono tracking-widest"
      />
      <button
        type="button"
        className="-mt-2 self-end text-sm font-semibold text-primary underline-offset-4 hover:underline"
        onClick={() => {
          setRecovery(!recovery);
          setCode("");
          verify.reset();
        }}
      >
        {recovery ? t("useApp") : t("useRecovery")}
      </button>
      <Button pending={verify.isPending} type="submit" size="lg" disabled={verify.isPending || !code.trim() || expired} className="mt-2 w-full">
        {t("submit")}
      </Button>
      <Button type="button" variant="ghost" onClick={onBack}>
        {t("back")}
      </Button>
    </form>
  );
}
