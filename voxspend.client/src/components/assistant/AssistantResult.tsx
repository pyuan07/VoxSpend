import { useTranslation } from "react-i18next";
import { Card, CardContent } from "@/components/ui/card";
import { categoryDisplayName } from "@/lib/categoryName";
import { formatCurrency } from "@/lib/formatters";
import { CurrencyCodeType } from "@/types";
import {
  AssistantAnswer,
  AssistantCell,
  AssistantChart,
  AssistantColumn,
  AssistantTable,
} from "@/services/api/assistantService";

const useCellFormatter = (currency: string) => {
  const { t, i18n } = useTranslation();
  const numberFormat = new Intl.NumberFormat(i18n.language);

  return (column: AssistantColumn, value: AssistantCell): string => {
    if (value === null || value === undefined) return "";
    switch (column.kind) {
      case "money":
        return formatCurrency(Number(value), currency as CurrencyCodeType);
      case "percent":
        return `${Number(value).toFixed(1)}%`;
      case "number":
        return numberFormat.format(Number(value));
      default:
        if (column.key === "type") return t(value === "income" ? "assistant.incomeType" : "assistant.expenseType");
        if (column.key === "category") return categoryDisplayName(t, String(value));
        return String(value);
    }
  };
};

const BarChart = ({ table, chart }: { table: AssistantTable; chart: AssistantChart }) => {
  const format = useCellFormatter(table.currency);
  const valueColumn = table.columns.find((c) => c.key === chart.valueKey);
  const labelColumn = table.columns.find((c) => c.key === chart.labelKey);
  if (!valueColumn || !labelColumn) return null;

  const bars = table.rows.map((row) => ({
    label: format(labelColumn, row[chart.labelKey]),
    value: Math.max(0, Number(row[chart.valueKey]) || 0),
    display: format(valueColumn, row[chart.valueKey]),
  }));
  const max = Math.max(...bars.map((b) => b.value), 1);

  return (
    <ul className="space-y-2" aria-label={valueColumn.key}>
      {bars.map((bar, index) => (
        // Two categories can share a translated name
        <li key={`${index}-${bar.label}`} className="space-y-1">
          <div className="flex items-baseline justify-between gap-3 text-sm">
            <span className="min-w-0 truncate text-foreground">{bar.label}</span>
            <span className="shrink-0 tabular-nums text-muted-foreground">{bar.display}</span>
          </div>
          <div className="h-2 rounded-full bg-muted">
            <div className="h-2 rounded-full bg-primary" style={{ width: `${(bar.value / max) * 100}%` }} />
          </div>
        </li>
      ))}
    </ul>
  );
};

const DataTable = ({ table }: { table: AssistantTable }) => {
  const { t } = useTranslation();
  const format = useCellFormatter(table.currency);
  const isNumeric = (column: AssistantColumn) => ["money", "number", "percent"].includes(column.kind);

  return (
    <div className="overflow-x-auto rounded-md border border-border">
      <table className="w-full text-sm">
        <thead className="bg-muted/50 text-muted-foreground">
          <tr>
            {table.columns.map((column) => (
              <th
                key={column.key}
                scope="col"
                className={`whitespace-nowrap px-3 py-2 font-medium ${isNumeric(column) ? "text-right" : "text-left"}`}
              >
                {t(`assistant.columns.${column.key}`, { defaultValue: column.key })}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {table.rows.map((row, position) => (
            <tr key={`${position}:${table.columns.map((c) => row[c.key]).join("|")}`} className="border-t border-border">
              {table.columns.map((column) => (
                <td
                  key={column.key}
                  className={`px-3 py-2 ${
                    isNumeric(column) ? "whitespace-nowrap text-right tabular-nums" : "max-w-[16rem] truncate"
                  }`}
                >
                  {format(column, row[column.key])}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
};

/** The answer to one question, with the chart and table it was based on when the server sent them. */
export const AssistantResult = ({ question, result }: { question: string; result: AssistantAnswer }) => {
  const { t } = useTranslation();
  const { data, chart } = result;

  return (
    <Card>
      <CardContent className="space-y-5 p-4 sm:p-6">
        <div>
          <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">{t("assistant.youAsked")}</p>
          <p className="mt-1 text-sm text-muted-foreground">{question}</p>
        </div>
        <p className="whitespace-pre-line text-base leading-relaxed text-foreground">{result.answer}</p>
        {data && chart && <BarChart table={data} chart={chart} />}
        {data && (
          <div className="space-y-2">
            <DataTable table={data} />
            <p className="text-xs text-muted-foreground">{t("assistant.basedOn", { count: data.rows.length })}</p>
          </div>
        )}
      </CardContent>
    </Card>
  );
};
