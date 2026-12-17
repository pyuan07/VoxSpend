import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import "@/lib/i18n";
import TransactionForm from "./TransactionForm";
import { CurrencyCode, TransactionType, type Account, type Category, type Transaction } from "@/types";

const getTags = vi.fn().mockResolvedValue(undefined);

const categories: Category[] = [
  {
    id: 101,
    name: "Food & Dining",
    description: "",
    icon: "utensils",
    color: "#f59e0b",
    symbol: "",
    type: TransactionType.Expense,
    isSystem: true,
    transactionCount: 0,
  },
];

const accounts: Account[] = [
  {
    id: 1,
    name: "Main Wallet",
    type: 0,
    balance: 1000,
    currency: CurrencyCode.USD,
    icon: "wallet",
    color: "#6366f1",
    isActive: true,
    isDefault: true,
    createdAt: "2026-01-01T00:00:00Z",
    updatedAt: "2026-01-01T00:00:00Z",
  },
  {
    id: 2,
    name: "MYR Card",
    type: 2,
    balance: 500,
    currency: CurrencyCode.MYR,
    icon: "credit-card",
    color: "#10b981",
    isActive: true,
    isDefault: false,
    createdAt: "2026-01-01T00:00:00Z",
    updatedAt: "2026-01-01T00:00:00Z",
  },
];

vi.mock("../../../stores/categoryStore", () => ({
  useCategoryStore: () => ({ categories }),
}));

vi.mock("../../../stores/tagStore", () => ({
  useTagStore: () => ({ getTags }),
}));

vi.mock("../../../stores/accountStore", () => ({
  useAccountStore: () => ({ accounts }),
}));

vi.mock("@/hooks/useExchangeRateConversion", () => ({
  useExchangeRateConversion: () => ({
    exchangeRate: "4.5",
    targetAmount: "45.00",
    rateMode: "rate" as const,
    setRateMode: vi.fn(),
    handleRateChange: vi.fn(),
    handleTargetAmountChange: vi.fn(),
    syncWithPrimaryAmount: vi.fn(),
  }),
}));

vi.mock("../../accounts/AccountSelect", () => ({
  AccountSelect: ({ value, onValueChange, id }: { value: string; onValueChange: (val: string) => void; id?: string }) => (
    <select id={id} aria-label="Account" value={value} onChange={(e) => onValueChange(e.target.value)}>
      {accounts.map((acc) => (
        <option key={acc.id} value={acc.id.toString()}>
          {acc.name}
        </option>
      ))}
    </select>
  ),
}));

vi.mock("@/components/ui/date-picker", () => ({
  DatePicker: ({ id }: { id?: string }) => <div data-testid={id ?? "date-picker"} />,
}));

vi.mock("@/components/ui/tag-input", () => ({
  TagInput: ({ id }: { id?: string }) => <div data-testid={id ?? "tag-input"} />,
}));

vi.mock("../../categories/CategorySelectModal", () => ({
  default: () => null,
}));

const sampleTransaction: Transaction = {
  id: 42,
  description: "Team lunch",
  amount: 10,
  currency: CurrencyCode.USD,
  transactionDate: "2026-03-15T12:00:00Z",
  type: TransactionType.Expense,
  categoryId: 101,
  categoryName: "Food & Dining",
  categoryIcon: "utensils",
  categoryColor: "#f59e0b",
  categorySymbol: "",
  accountId: 1,
  accountName: "Main Wallet",
  notes: "With team",
  tags: [{ id: 7, name: "Work", color: "#3B82F6", createdAt: "", updatedAt: "" }],
  createdAt: "2026-03-15T12:00:00Z",
  updatedAt: "2026-03-15T12:00:00Z",
};

describe("TransactionForm", () => {
  beforeEach(() => {
    getTags.mockClear();
  });

  afterEach(() => {
    cleanup();
  });

  it("loads pre-populated transaction values, invokes onCancel, and omits conversion for matching currency", () => {
    const onCancel = vi.fn();

    render(
      <TransactionForm
        transaction={sampleTransaction}
        onSubmitTransaction={vi.fn()}
        onCancel={onCancel}
        defaultCurrency={CurrencyCode.USD}
        isSubmitting={false}
      />
    );

    expect((screen.getByLabelText("Description") as HTMLInputElement).value).toBe("Team lunch");
    expect((screen.getByLabelText("Amount") as HTMLInputElement).value).toBe("10");
    expect(screen.queryByLabelText(/Exchange Rate/)).toBeNull();

    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));
    expect(onCancel).toHaveBeenCalledTimes(1);
    expect(getTags).toHaveBeenCalledTimes(1);
  });

  it("shows cross-currency conversion fields when transaction currency differs from account currency", () => {
    const crossCurrencyTx: Transaction = {
      ...sampleTransaction,
      accountId: 2,
      accountName: "MYR Card",
      currency: CurrencyCode.USD,
    };

    render(
      <TransactionForm
        transaction={crossCurrencyTx}
        onSubmitTransaction={vi.fn()}
        onCancel={vi.fn()}
        defaultCurrency={CurrencyCode.USD}
        isSubmitting={false}
      />
    );

    expect(screen.getByLabelText(/Exchange Rate/)).toBeTruthy();
    expect(screen.getByLabelText(/Account Deducted/)).toBeTruthy();
  });

  it("submits normalized transaction fields including account conversion values", async () => {
    const onSubmit = vi.fn();
    const crossCurrencyTx: Transaction = {
      ...sampleTransaction,
      accountId: 2,
      accountName: "MYR Card",
      currency: CurrencyCode.USD,
    };

    render(
      <TransactionForm
        transaction={crossCurrencyTx}
        onSubmitTransaction={onSubmit}
        onCancel={vi.fn()}
        defaultCurrency={CurrencyCode.USD}
        isSubmitting={false}
      />
    );

    fireEvent.change(screen.getByLabelText("Description"), { target: { value: "Airport taxi" } });
    const submitBtn = screen.getByRole("button", { name: "Update Transaction" }) as HTMLButtonElement;
    await waitFor(() => expect(submitBtn.disabled).toBe(false));
    fireEvent.click(submitBtn);

    expect(onSubmit).toHaveBeenCalledWith(
      expect.objectContaining({
        description: "Airport taxi",
        amount: 10,
        categoryId: 101,
        accountId: 2,
        tagIds: [7],
        originalCurrency: CurrencyCode.MYR,
        originalAmount: 45,
        exchangeRate: 4.5,
      })
    );
  });
});
