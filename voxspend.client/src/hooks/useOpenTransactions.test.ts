import { beforeEach, describe, expect, it, vi } from "vitest";
import { renderHook } from "@testing-library/react";
import { useTransactionStore } from "@/stores/transactionStore";
import { useOpenTransactions } from "./useOpenTransactions";

const navigate = vi.fn();
vi.mock("react-router-dom", () => ({ useNavigate: () => navigate }));

describe("useOpenTransactions", () => {
  beforeEach(() => navigate.mockReset());

  it("filters the list, dropping earlier filters, and goes to it", () => {
    useTransactionStore.getState().showOnly({ accountId: 5 });

    const { result } = renderHook(() => useOpenTransactions());
    result.current({ categoryIds: [3], startDate: "2026-02-01", endDate: "2026-02-28" });

    const { filter } = useTransactionStore.getState();
    expect(filter).toMatchObject({ categoryIds: [3], startDate: "2026-02-01", endDate: "2026-02-28" });
    expect(filter.accountId).toBeUndefined();
    expect(navigate).toHaveBeenCalledWith("/transactions");
  });
});
