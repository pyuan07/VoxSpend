import { beforeEach, describe, expect, it, vi } from "vitest";
import { Account, AccountType, CurrencyCode } from "@/types";

const getAccounts = vi.fn();
const getDefaultAccount = vi.fn();
const setDefaultAccount = vi.fn();
const deleteAccountWithTransfer = vi.fn();
vi.mock("../services/api/accountService", () => ({
  default: {
    getAccounts: (...args: unknown[]) => getAccounts(...args),
    getDefaultAccount: (...args: unknown[]) => getDefaultAccount(...args),
    setDefaultAccount: (...args: unknown[]) => setDefaultAccount(...args),
    deleteAccountWithTransfer: (...args: unknown[]) => deleteAccountWithTransfer(...args),
  },
}));

const { useAccountStore } = await import("./accountStore");

const account = (id: number, isDefault = false, balance = 100): Account =>
  ({
    id,
    name: `Account ${id}`,
    type: AccountType.Checking,
    balance,
    currency: CurrencyCode.USD,
    isDefault,
    isActive: true,
  }) as Account;

const state = () => useAccountStore.getState();

describe("account store", () => {
  beforeEach(() => {
    for (const mock of [getAccounts, getDefaultAccount, setDefaultAccount, deleteAccountWithTransfer]) mock.mockReset();
    useAccountStore.setState({ accounts: [], defaultAccount: null, isLoading: false, error: null });
  });

  it("loads the accounts", async () => {
    getAccounts.mockResolvedValue([account(1, true), account(2)]);
    await state().fetchAccounts();
    expect(state().accounts.map((a) => a.id)).toEqual([1, 2]);
    expect(state().isLoading).toBe(false);
  });

  it("records the error when the accounts can't be loaded", async () => {
    getAccounts.mockRejectedValue(new Error("offline"));
    await state().fetchAccounts();
    expect(state().error).toBe("offline");
    expect(state().isLoading).toBe(false);
  });

  it("loads the default account", async () => {
    getDefaultAccount.mockResolvedValueOnce(account(3, true)).mockRejectedValueOnce(new Error("offline"));
    await state().fetchDefaultAccount();
    expect(state().defaultAccount?.id).toBe(3);

    await state().fetchDefaultAccount();
    expect(state().error).toBe("offline");
  });

  it("moves the default flag to the chosen account", async () => {
    useAccountStore.setState({ accounts: [account(1, true), account(2)] });
    setDefaultAccount.mockResolvedValue(undefined);

    await state().setDefaultAccount(2);

    expect(setDefaultAccount).toHaveBeenCalledWith(2);
    expect(state().accounts.map((a) => a.isDefault)).toEqual([false, true]);
    expect(state().defaultAccount?.id).toBe(2);
  });

  it("leaves the default unchanged when the server refuses", async () => {
    useAccountStore.setState({ accounts: [account(1, true), account(2)] });
    setDefaultAccount.mockRejectedValue(new Error("Account is inactive"));

    await expect(state().setDefaultAccount(2)).rejects.toThrow("Account is inactive");
    expect(state().accounts.map((a) => a.isDefault)).toEqual([true, false]);
    expect(state().error).toBe("Account is inactive");
  });

  it("removes a deleted account and reloads the balances it was settled into", async () => {
    useAccountStore.setState({ accounts: [account(1, true), account(2)], defaultAccount: account(1, true) });
    deleteAccountWithTransfer.mockResolvedValue(undefined);
    getAccounts.mockResolvedValue([account(2, false, 250)]);

    await state().deleteAccountWithTransfer(1, 2);

    expect(deleteAccountWithTransfer).toHaveBeenCalledWith(1, 2);
    expect(state().defaultAccount).toBeNull();
    expect(state().accounts).toEqual([account(2, false, 250)]);
  });

  it("keeps the account when the delete fails", async () => {
    useAccountStore.setState({ accounts: [account(1), account(2)] });
    deleteAccountWithTransfer.mockRejectedValue(new Error("Choose another account"));

    await expect(state().deleteAccountWithTransfer(1, 1)).rejects.toThrow("Choose another account");
    expect(state().accounts).toHaveLength(2);
    expect(getAccounts).not.toHaveBeenCalled();
  });
});
