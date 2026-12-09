import { cleanup, render, screen } from "@testing-library/react";
import { NextIntlClientProvider } from "next-intl";
import { afterEach, describe, expect, it, vi } from "vitest";
import messages from "../../../../messages/pt.json";
import { ApiError } from "@/lib/api/problem";
import { PainterForm } from "./painter-form";

vi.mock("@/lib/painter/use-admin-painters", () => ({
  SPECIALTIES: ["interior"],
  useCoveredMunicipalities: () => ({ data: [], isPending: false, isError: false }),
}));

afterEach(cleanup);

describe("PainterForm (A4.1)", () => {
  it("explains under the email that an email with an account cannot be invited", () => {
    render(
      <NextIntlClientProvider locale="pt" messages={messages}>
        <PainterForm
          pending={false}
          error={new ApiError({ status: 409, code: "email_taken" } as never)}
          submitLabel="Convidar"
          onSubmit={() => {}}
        />
      </NextIntlClientProvider>,
    );

    expect(screen.getByText(messages.admin.painters.form.emailTaken)).toBeTruthy();
    expect(screen.queryByText(messages.errors.email_taken)).toBeNull();
  });
});
