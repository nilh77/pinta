import { act, cleanup, fireEvent, render, screen } from "@testing-library/react";
import { NextIntlClientProvider } from "next-intl";
import { afterEach, describe, expect, it, vi } from "vitest";
import messages from "../../../messages/pt.json";
import { RecoveryCodesPanel } from "./recovery-codes";

afterEach(cleanup);

describe("RecoveryCodesPanel (SEC-08, docs/screens.md «Admin»)", () => {
  it("lists the codes once and continues only after they are kept", async () => {
    const onDone = vi.fn();
    render(
      <NextIntlClientProvider locale="pt" messages={messages}>
        <RecoveryCodesPanel codes={["AAAAA-11111", "BBBBB-22222"]} doneLabel="Continuar" onDone={onDone} />
      </NextIntlClientProvider>,
    );

    expect(screen.getByRole("list", { name: "Códigos de recuperação" }).textContent).toContain("AAAAA-11111");
    const next = screen.getByRole("button", { name: "Continuar" }) as HTMLButtonElement;
    expect(next.disabled).toBe(true);

    await act(async () => fireEvent.click(screen.getByRole("checkbox", { name: /Guardei os códigos/ })));
    expect(next.disabled).toBe(false);
    fireEvent.click(next);
    expect(onDone).toHaveBeenCalledOnce();
  });
});
