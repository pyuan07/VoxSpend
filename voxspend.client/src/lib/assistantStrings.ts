/**
 * Strings for the "Ask" assistant page, one row per key: [en, zh-CN, zh-TW].
 * Kept as one table (instead of a block per locale) so a new string is added once, next to its translations.
 */
type Row = readonly [en: string, zhCN: string, zhTW: string];

const strings = {
  nav: ["Ask", "问一问", "問一問"],
  title: ["Ask your data", "问问你的账", "問問你的帳"],
  description: [
    "Ask a question about your spending in plain words. Answers use only your own records.",
    "用一句话问你的收支情况。答案只来自你自己的记录。",
    "用一句話問你的收支情況。答案只來自你自己的紀錄。",
  ],
  placeholder: [
    "e.g. How much did I spend on food this month?",
    "例如：这个月吃饭花了多少钱？",
    "例如：這個月吃飯花了多少錢？",
  ],
  ask: ["Ask", "提问", "提問"],
  thinking: ["Looking through your records…", "正在查看你的记录…", "正在查看你的紀錄…"],
  examplesTitle: ["Try asking", "试试这样问", "試試這樣問"],
  example1: ["How much did I spend this month?", "这个月一共花了多少钱？", "這個月一共花了多少錢？"],
  example2: ["What were my top 5 expenses last month?", "上个月最大的 5 笔支出是什么？", "上個月最大的 5 筆支出是什麼？"],
  example3: ["Spending by category this month", "这个月各类别的支出", "這個月各類別的支出"],
  example4: ["Did I spend more this month than last month?", "这个月比上个月花得多吗？", "這個月比上個月花得多嗎？"],
  youAsked: ["You asked", "你的问题", "你的問題"],
  basedOn: ["Based on {{count}} rows", "基于 {{count}} 行数据", "根據 {{count}} 列資料"],
  errorTitle: ["Couldn't answer that", "暂时无法回答", "暫時無法回答"],
  errorFallback: [
    "Something went wrong. Please try again.",
    "出了点问题，请再试一次。",
    "出了點問題，請再試一次。",
  ],
  tooLong: ["Keep it under {{max}} characters.", "请少于 {{max}} 个字。", "請少於 {{max}} 個字。"],
  incomeType: ["Income", "收入", "收入"],
  expenseType: ["Expense", "支出", "支出"],
  columns: {
    expenses: ["Expenses", "支出", "支出"],
    income: ["Income", "收入", "收入"],
    net: ["Net", "结余", "結餘"],
    count: ["Count", "笔数", "筆數"],
    category: ["Category", "类别", "類別"],
    account: ["Account", "账户", "帳戶"],
    amount: ["Amount", "金额", "金額"],
    share: ["Share", "占比", "佔比"],
    period: ["Period", "时间段", "時間段"],
    date: ["Date", "日期", "日期"],
    description: ["Description", "描述", "描述"],
    type: ["Type", "类型", "類型"],
  },
} satisfies Record<string, Row | Record<string, Row>>;

type Tree = { [key: string]: Row | Tree };
type Strings = { [key: string]: string | Strings };

const pick = (tree: Tree, locale: 0 | 1 | 2): Strings =>
  Object.fromEntries(
    Object.entries(tree).map(([key, value]) => [key, Array.isArray(value) ? value[locale] : pick(value as Tree, locale)])
  );

/** i18next resources for the `assistant.*` keys, per language code used in `i18n.ts`. */
export const assistantResources: Record<string, Strings> = {
  en: pick(strings, 0),
  "zh-CN": pick(strings, 1),
  "zh-TW": pick(strings, 2),
};
