import { afterEach, describe, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { CrossCurrencyFields } from "./CrossCurrencyFields";

describe("CrossCurrencyFields", () => {
  afterEach(() => {
    cleanup();
  });

  const baseProps = {
    title: "Currency conversion",
    radioGroupName: "testRateMode",
    setRateLabel: "Set rate",
    setAmountLabel: "Set amount",
    rateMode: "rate" as const,
    onRateModeChange: vi.fn(),
    rateInputId: "rate-input",
    rateLabel: "Exchange rate",
    rateValue: "4.50",
    onRateChange: vi.fn(),
    ratePlaceholder: "Rate",
    amountInputId: "amount-input",
    amountLabel: "Account deducted",
    amountValue: "45.00",
    onAmountChange: vi.fn(),
    amountPlaceholder: "Amount",
    baseCurrency: "MYR",
    quoteCurrency: "USD",
    amountCurrency: "MYR",
  };

  it("disables amount input in rate mode and calls handlers", () => {
    const onRateModeChange = vi.fn();
    const onRateChange = vi.fn();

    render(
      <CrossCurrencyFields {...baseProps} onRateModeChange={onRateModeChange} onRateChange={onRateChange}>
        <div data-testid="preview">Preview body</div>
      </CrossCurrencyFields>
    );

    const rateInput = screen.getByLabelText(/Exchange rate/) as HTMLInputElement;
    const amountInput = screen.getByLabelText(/Account deducted/) as HTMLInputElement;

    expect(rateInput.disabled).toBe(false);
    expect(amountInput.disabled).toBe(true);
    expect(screen.getByTestId("preview").textContent).toBe("Preview body");

    fireEvent.change(rateInput, { target: { value: "4.60" } });
    expect(onRateChange).toHaveBeenCalledWith("4.60");

    fireEvent.click(screen.getByLabelText("Set amount"));
    expect(onRateModeChange).toHaveBeenCalledWith("amount");
  });

  it("disables rate input in amount mode and shows warning when provided", () => {
    const onAmountChange = vi.fn();

    render(
      <CrossCurrencyFields
        {...baseProps}
        rateMode="amount"
        onAmountChange={onAmountChange}
        amountWarning="Enter charged amount"
      />
    );

    const rateInput = screen.getByLabelText(/Exchange rate/) as HTMLInputElement;
    const amountInput = screen.getByLabelText(/Account deducted/) as HTMLInputElement;

    expect(rateInput.disabled).toBe(true);
    expect(amountInput.disabled).toBe(false);
    expect(screen.getByText("Enter charged amount")).toBeTruthy();

    fireEvent.change(amountInput, { target: { value: "50.00" } });
    expect(onAmountChange).toHaveBeenCalledWith("50.00");
  });
});
