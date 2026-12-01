import { useCallback, useEffect, useMemo, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import { PieChart } from "lucide-react";
import { PageWrapper, LoadingState, ErrorState } from "@/components/common";
import { PageHeader } from "@/components/ui/page-header";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { ReportTotals } from "@/components/reports/ReportTotals";
import { ExpenseCategoryChart, MonthlyBarChart } from "@/components/reports/ReportCharts";
import { TopCategoryList } from "@/components/reports/TopCategoryList";
import { analyticsService, Report } from "@/services/api/analyticsService";
import { useAccountStore } from "@/stores/accountStore";
import { useTransactionStore } from "@/stores/transactionStore";
import { DateRangeStrings, getPresetRange, REPORT_PERIODS, ReportPeriod } from "@/lib/reportPeriods";
import { cn } from "@/lib/utils";
import { CurrencyCodeType } from "@/types";

const ALL_ACCOUNTS = "all";

const ReportsPage = () => {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { accounts, fetchAccounts } = useAccountStore();

  const [period, setPeriod] = useState<ReportPeriod>("thisMonth");
  const [customRange, setCustomRange] = useState<DateRangeStrings>(() => getPresetRange("thisMonth"));
  const [accountId, setAccountId] = useState(ALL_ACCOUNTS);
  const [report, setReport] = useState<Report | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [reloadToken, setReloadToken] = useState(0);

  const range = useMemo(
    () => (period === "custom" ? customRange : getPresetRange(period)),
    [period, customRange]
  );
  const rangeInvalid = !range.startDate || !range.endDate || range.endDate < range.startDate;

  useEffect(() => {
    if (accounts.length === 0) void fetchAccounts();
  }, [accounts.length, fetchAccounts]);

  useEffect(() => {
    if (rangeInvalid) return;
    let cancelled = false;
    setLoading(true);
    setError(null);
    analyticsService
      .getReport({
        startDate: range.startDate,
        endDate: range.endDate,
        accountId: accountId === ALL_ACCOUNTS ? undefined : Number(accountId),
      })
      .then((result) => {
        if (!cancelled) setReport(result);
      })
      .catch((err: unknown) => {
        if (!cancelled) setError(err instanceof Error ? err.message : t("reports.errorGeneric"));
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [range.startDate, range.endDate, accountId, rangeInvalid, reloadToken, t]);

  /** Open the transaction list filtered to one category over the same period. */
  const openCategory = useCallback(
    (categoryId: number) => {
      useTransactionStore.setState((state) => ({
        filter: {
          ...state.filter,
          categoryIds: [categoryId],
          categoryId: undefined,
          type: undefined,
          currency: undefined,
          minAmount: undefined,
          maxAmount: undefined,
          searchTerm: "",
          startDate: range.startDate,
          endDate: range.endDate,
          pageNumber: 1,
        },
        loadedPages: 1,
      }));
      navigate("/transactions");
    },
    [navigate, range.startDate, range.endDate]
  );

  const currency = (report?.currency || "USD") as CurrencyCodeType;
  const activeAccounts = accounts.filter((account) => account.isActive);

  const renderContent = () => {
    if (rangeInvalid) {
      return <p className="py-12 text-center text-sm text-muted-foreground">{t("reports.invalidRange")}</p>;
    }
    if (error) {
      return (
        <ErrorState
          title={t("reports.errorTitle")}
          message={error}
          onRetry={() => setReloadToken((token) => token + 1)}
        />
      );
    }
    if (!report) {
      return <LoadingState message={t("reports.loading")} />;
    }
    if (report.transactionCount === 0) {
      return (
        <Card>
          <CardContent className="flex flex-col items-center gap-2 px-6 py-14 text-center">
            <PieChart className="h-10 w-10 text-muted-foreground" aria-hidden="true" />
            <p className="font-medium text-foreground">{t("reports.emptyTitle")}</p>
            <p className="max-w-sm text-sm text-muted-foreground">{t("reports.emptyHint")}</p>
          </CardContent>
        </Card>
      );
    }

    return (
      <div className="space-y-4 sm:space-y-6">
        <ReportTotals
          income={report.totalIncome}
          expenses={report.totalExpenses}
          net={report.netIncome}
          transactionCount={report.transactionCount}
          currency={currency}
        />

        {/* A month-by-month chart says nothing for a single month: show it only for longer periods */}
        {report.months.length > 1 && (
          <Card>
            <CardHeader className="p-4 pb-2 sm:p-6 sm:pb-2">
              <CardTitle className="text-base">{t("reports.monthlyIncomeVsExpense")}</CardTitle>
            </CardHeader>
            <CardContent className="p-4 pt-0 sm:p-6 sm:pt-0">
              <MonthlyBarChart months={report.months} currency={currency} />
            </CardContent>
          </Card>
        )}

        <Card>
          <CardHeader className="p-4 pb-2 sm:p-6 sm:pb-2">
            <CardTitle className="text-base">{t("reports.expenseByCategory")}</CardTitle>
          </CardHeader>
          <CardContent className="p-4 pt-0 sm:p-6 sm:pt-0">
            {report.expenseCategories.length === 0 ? (
              <p className="py-8 text-center text-sm text-muted-foreground">{t("reports.noExpenses")}</p>
            ) : (
              <div className="grid gap-4 lg:grid-cols-[minmax(0,2fr)_minmax(0,3fr)] lg:items-center lg:gap-8">
                <ExpenseCategoryChart
                  categories={report.expenseCategories}
                  totalExpenses={report.totalExpenses}
                  currency={currency}
                />
                <div>
                  <h3 className="mb-1 px-2 text-sm font-medium text-muted-foreground">{t("reports.topCategories")}</h3>
                  <TopCategoryList categories={report.expenseCategories} currency={currency} onSelect={openCategory} />
                </div>
              </div>
            )}
          </CardContent>
        </Card>

        <p className="text-center text-xs text-muted-foreground">{t("reports.footnote", { currency })}</p>
      </div>
    );
  };

  return (
    <PageWrapper>
      <PageHeader title={t("reports.title")} description={t("reports.description")} />

      {/* Phones: period and account side by side (two columns) instead of two full-width rows */}
      <div className="mb-4 grid grid-cols-2 gap-3 sm:mb-6 sm:flex sm:flex-row sm:flex-wrap sm:items-end">
        <div className="grid gap-1.5 sm:w-48">
          <Label htmlFor="report-period">{t("reports.period")}</Label>
          <Select value={period} onValueChange={(value) => setPeriod(value as ReportPeriod)}>
            <SelectTrigger id="report-period">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {REPORT_PERIODS.map((key) => (
                <SelectItem key={key} value={key}>
                  {t(`reports.periods.${key}`)}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {period === "custom" && (
          <div className="order-last col-span-2 grid grid-cols-2 gap-3 sm:order-none sm:flex">
            <div className="grid gap-1.5">
              <Label htmlFor="report-from">{t("reports.from")}</Label>
              <Input
                id="report-from"
                type="date"
                value={customRange.startDate}
                max={customRange.endDate || undefined}
                onChange={(e) => setCustomRange((r) => ({ ...r, startDate: e.target.value }))}
              />
            </div>
            <div className="grid gap-1.5">
              <Label htmlFor="report-to">{t("reports.to")}</Label>
              <Input
                id="report-to"
                type="date"
                value={customRange.endDate}
                min={customRange.startDate || undefined}
                onChange={(e) => setCustomRange((r) => ({ ...r, endDate: e.target.value }))}
              />
            </div>
          </div>
        )}

        <div className="grid gap-1.5 sm:w-56">
          <Label htmlFor="report-account">{t("reports.account")}</Label>
          <Select value={accountId} onValueChange={setAccountId}>
            <SelectTrigger id="report-account">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={ALL_ACCOUNTS}>{t("reports.allAccounts")}</SelectItem>
              {activeAccounts.map((account) => (
                <SelectItem key={account.id} value={account.id.toString()}>
                  {account.name}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
      </div>

      <div
        className={cn("transition-opacity", loading && report && "pointer-events-none opacity-60")}
        aria-busy={loading}
      >
        {renderContent()}
      </div>
    </PageWrapper>
  );
};

export default ReportsPage;
