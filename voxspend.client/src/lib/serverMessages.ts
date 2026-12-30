import i18n from "./i18n";
import type { LocaleRow } from "./locales/types";

/**
 * Messages the API writes in English that users can run into, with their translations.
 * The first column must match the C# text ({{name}} stands for an interpolated value): serverMessages.test.ts
 * checks every row against the backend source. {{list}} is a ", "-joined list whose items are translated too.
 *
 * Left out on purpose: "No speech detected…" and "…Could not understand…", which VoiceErrorHandler recognises
 * by their English text, and the daily AI limit, which has an error code (see errors.ts).
 */
export const serverMessages: LocaleRow[] = [
  // Sign-in, registration and password
  ["Invalid email or password", "邮箱或密码不正确。", "電子郵件或密碼不正確。"],
  ["Email or username is already taken", "这个邮箱或用户名已被使用。", "這個電子郵件或使用者名稱已被使用。"],
  ["Email is already registered", "这个邮箱已经注册过。", "這個電子郵件已經註冊過。"],
  ["Username is already taken", "这个用户名已被使用。", "這個使用者名稱已被使用。"],
  ["User registration is already in progress or user already exists", "正在注册，或这个账户已经存在。", "正在註冊，或這個帳戶已經存在。"],
  ["Passwords do not match", "两次输入的密码不一致。", "兩次輸入的密碼不一致。"],
  ["Invalid or expired token", "链接无效或已过期，请重新申请。", "連結無效或已過期，請重新申請。"],
  ["Invalid current password", "当前密码不正确。", "目前的密碼不正確。"],
  ["New password must be different from current password", "新密码不能和当前密码相同。", "新密碼不能和目前的密碼相同。"],
  ["Password does not meet requirements: {{list}}", "密码不符合要求：{{list}}", "密碼不符合要求：{{list}}"],
  ["Password validation failed: {{list}}", "密码不符合要求：{{list}}", "密碼不符合要求：{{list}}"],
  ["Password must be at least {{min}} characters long", "至少 {{min}} 个字符", "至少 {{min}} 個字元"],
  ["Password must not exceed {{max}} characters", "最多 {{max}} 个字符", "最多 {{max}} 個字元"],
  ["Password must contain at least one uppercase letter", "要有大写字母", "要有大寫字母"],
  ["Password must contain at least one lowercase letter", "要有小写字母", "要有小寫字母"],
  ["Password must contain at least one number", "要有数字", "要有數字"],
  ["Password must contain at least one special character", "要有特殊符号", "要有特殊符號"],
  ["Password is too common and easily guessable", "太常见，容易被猜到", "太常見，容易被猜到"],
  ["User is not authenticated", "请重新登录。", "請重新登入。"],
  ["Invalid or expired refresh token", "登录已过期，请重新登录。", "登入已過期，請重新登入。"],
  ["Refresh token not found", "登录已过期，请重新登录。", "登入已過期，請重新登入。"],

  // Google and Microsoft
  ["{{provider}} sign-in could not be completed. Please try again.", "{{provider}} 登录没有完成，请重试。", "{{provider}} 登入沒有完成，請重試。"],
  ["{{provider}} sign-in isn't available right now.", "{{provider}} 登录暂时无法使用。", "{{provider}} 登入暫時無法使用。"],
  ["{{provider}} sign-in is not available", "{{provider}} 登录暂时无法使用。", "{{provider}} 登入暫時無法使用。"],
  ["Couldn't reach {{provider}}. Please try again.", "连接不上 {{provider}}，请重试。", "連線不到 {{provider}}，請重試。"],
  ["Failed to link {{provider}} account", "没能关联 {{provider}} 账户。", "沒能連結 {{provider}} 帳戶。"],
  ["This {{provider}} account is already linked to another user", "这个 {{provider}} 账户已关联到其他用户。", "這個 {{provider}} 帳戶已連結到其他使用者。"],
  ["This {{provider}} account is already linked", "这个 {{provider}} 账户已经关联。", "這個 {{provider}} 帳戶已經連結。"],
  ["A different {{provider}} account is already linked to this user", "你已经关联了另一个 {{provider}} 账户。", "你已經連結了另一個 {{provider}} 帳戶。"],
  [
    "A demo account can't be linked to {{provider}}. Sign in with {{provider}} instead to create your own account.",
    "试用账户不能关联 {{provider}}。请直接用 {{provider}} 登录，创建自己的账户。",
    "試用帳戶不能連結 {{provider}}。請直接用 {{provider}} 登入，建立自己的帳戶。",
  ],

  // Demo
  ["The demo is not available on this server.", "试用版暂时没有开放。", "試用版暫時沒有開放。"],
  [
    "Too many people are trying the demo right now. Please try again later, or create a free account.",
    "现在试用的人太多，请稍后再试，或免费注册一个账户。",
    "現在試用的人太多，請稍後再試，或免費註冊一個帳戶。",
  ],

  // Transactions
  ["Transaction not found", "找不到这笔交易，可能已被删除。", "找不到這筆交易，可能已被刪除。"],
  ["No transactions selected", "还没有选择交易。", "還沒有選擇交易。"],
  ["Transfer transactions cannot be edited. Delete the transfer and create it again.", "转账记录不能编辑。请删除后重新转账。", "轉帳紀錄不能編輯。請刪除後重新轉帳。"],
  ["One or more tags are invalid or do not exist", "有的标签已不存在，请重新选择标签。", "有的標籤已不存在，請重新選擇標籤。"],
  [
    "No exchange rate for {{from}} → {{to}}. Enter the amount charged to the account.",
    "没有 {{from}} → {{to}} 的汇率。请填写账户实际扣款的金额。",
    "沒有 {{from}} → {{to}} 的匯率。請填寫帳戶實際扣款的金額。",
  ],
  ["Validation errors during batch creation: {{list}}", "没有保存成功：{{list}}", "沒有儲存成功：{{list}}"],

  // Recording and typed notes
  ["Audio file is missing or empty", "没有收到录音，请重新录一次。", "沒有收到錄音，請重新錄一次。"],
  ["Audio file is too large. Maximum size is {{max}} MB.", "录音太长（最大 {{max}} MB），请分段录音。", "錄音太長（最大 {{max}} MB），請分段錄音。"],
  ["Text is empty", "请先输入内容。", "請先輸入內容。"],
  ["Text cannot be empty", "请先输入内容。", "請先輸入內容。"],
  ["Text is too long (max {{max}} characters).", "内容太长（最多 {{max}} 个字符）。", "內容太長（最多 {{max}} 個字元）。"],
  ["No transaction found in the text.", "没有从这段文字里找到交易。请写上项目和金额。", "沒有從這段文字裡找到交易。請寫上項目和金額。"],
  ["Please create an account before adding transactions.", "请先添加一个账户，再记录交易。", "請先新增一個帳戶，再記錄交易。"],

  // Accounts and transfers
  ["Account not found", "找不到这个账户，可能已被删除。", "找不到這個帳戶，可能已被刪除。"],
  ["Target account not found", "找不到要转入的账户。", "找不到要轉入的帳戶。"],
  ["Failed to delete account", "没能删除账户，请重试。", "沒能刪除帳戶，請重試。"],
  ["Account with ID {{id}} does not exist or does not belong to the user", "找不到这个账户，请重新选择。", "找不到這個帳戶，請重新選擇。"],
  ["Account with ID {{id}} does not exist or does not belong to the user.", "找不到这个账户，请重新选择。", "找不到這個帳戶，請重新選擇。"],
  ["Target account with ID {{id}} does not exist or does not belong to the user", "找不到要转入的账户，请重新选择。", "找不到要轉入的帳戶，請重新選擇。"],
  ["Insufficient balance in {{account}}", "{{account}} 的余额不足。", "{{account}} 的餘額不足。"],
  ["No balance to transfer", "这个账户没有余额可转。", "這個帳戶沒有餘額可轉。"],
  ["Cannot transfer to the same account", "不能转到同一个账户。", "不能轉到同一個帳戶。"],
  ["Exchange rate must be greater than zero", "汇率必须大于 0。", "匯率必須大於 0。"],
  ["Exchange rate not available for {{from}} to {{to}}", "没有 {{from}} → {{to}} 的汇率，请自己填写汇率。", "沒有 {{from}} → {{to}} 的匯率，請自己填寫匯率。"],

  // Categories and tags
  ["Category not found", "找不到这个分类，可能已被删除。", "找不到這個分類，可能已被刪除。"],
  ["Category not found or cannot be deleted", "找不到这个分类，或它不能删除。", "找不到這個分類，或它不能刪除。"],
  ["Category with ID {{id}} does not exist", "这个分类已不存在，请重新选择。", "這個分類已不存在，請重新選擇。"],
  ["Category with ID {{id}} does not exist or is not accessible", "这个分类已不存在，请重新选择。", "這個分類已不存在，請重新選擇。"],
  ["Category with ID {{id}} does not exist or does not belong to the user.", "这个分类已不存在，请重新选择。", "這個分類已不存在，請重新選擇。"],
  ["You already have a category named '{{name}}'", "你已经有一个叫「{{name}}」的分类。", "你已經有一個叫「{{name}}」的分類。"],
  ["Choose another of your categories to move the transactions to.", "请选择另一个分类来接收这些交易。", "請選擇另一個分類來接收這些交易。"],
  ["Transactions can only move to a category of the same type (expense or income).", "交易只能移到同类型（支出或收入）的分类。", "交易只能移到同類型（支出或收入）的分類。"],
  ["Tag not found", "找不到这个标签，可能已被删除。", "找不到這個標籤，可能已被刪除。"],
  ["Tag with ID {{id}} not found or not accessible", "找不到这个标签，可能已被删除。", "找不到這個標籤，可能已被刪除。"],
  ["Tag with name '{{name}}' already exists", "已经有一个叫「{{name}}」的标签。", "已經有一個叫「{{name}}」的標籤。"],

  // Budgets
  ["Budget not found", "找不到这个预算，可能已被删除。", "找不到這個預算，可能已被刪除。"],
  ["A category is required", "请选择分类。", "請選擇分類。"],
  ["Budgets can only be set for expense categories", "只能为支出分类设置预算。", "只能為支出分類設定預算。"],
  ["This category already has a budget", "这个分类已经有预算了。", "這個分類已經有預算了。"],

  // Recurring
  ["Recurring transaction not found", "找不到这个定期交易，可能已被删除。", "找不到這個定期交易，可能已被刪除。"],
  ["Recurring transaction with ID {{id}} not found.", "找不到这个定期交易，可能已被删除。", "找不到這個定期交易，可能已被刪除。"],
  ["Execution with ID {{id}} not found.", "找不到这一次记录，请刷新页面。", "找不到這一次紀錄，請重新整理頁面。"],
  ["This occurrence has already been processed.", "这一次已经处理过了。", "這一次已經處理過了。"],
  ["Start date cannot be more than {{days}} days in the past.", "开始日期不能早于 {{days}} 天前。", "開始日期不能早於 {{days}} 天前。"],
  ["End date must be on or after the start date.", "结束日期不能早于开始日期。", "結束日期不能早於開始日期。"],
  ["Only active recurring transactions can be paused.", "只有进行中的定期交易可以暂停。", "只有進行中的定期交易可以暫停。"],
  ["Only paused recurring transactions can be resumed.", "只有已暂停的定期交易可以恢复。", "只有已暫停的定期交易可以恢復。"],
  ["The category does not match the transaction type.", "分类和交易类型（支出或收入）不一致。", "分類和交易類型（支出或收入）不一致。"],

  // Reports
  ["End date must not be before start date.", "结束日期不能早于开始日期。", "結束日期不能早於開始日期。"],
  ["A report can cover at most {{days}} days.", "报表最多只能涵盖 {{days}} 天。", "報表最多只能涵蓋 {{days}} 天。"],

  // Assistant and AI keys
  ["The assistant took too long to answer. Please try a simpler question.", "回答花的时间太长，请换个简单一点的问题。", "回答花的時間太長，請換個簡單一點的問題。"],
  ["The assistant needed too many steps. Please ask a more specific question.", "这个问题太复杂，请问得更具体一点。", "這個問題太複雜，請問得更具體一點。"],
  ["The AI did not return a usable answer. Please try again.", "AI 没有给出可用的回答，请重试。", "AI 沒有給出可用的回答，請重試。"],
  ["Add your own AI API key in Settings → AI to use this feature.", "请先在「设置 → AI」添加自己的 AI 密钥，再使用这个功能。", "請先在「設定 → AI」新增自己的 AI 金鑰，再使用這個功能。"],
  ["Saving your own API key is not enabled on this server.", "这个服务器没有开放保存自己的密钥。", "這個伺服器沒有開放儲存自己的金鑰。"],
  ["That doesn't look like an API key.", "这看起来不像 API 密钥。", "這看起來不像 API 金鑰。"],
  ["'{{model}}' is not a valid model name.", "「{{model}}」不是有效的模型名称。", "「{{model}}」不是有效的模型名稱。"],
  [
    "Could not use this key with {{name}} (model {{model}}). Check the key, the model name and your account's credit.",
    "无法用这个密钥连接 {{name}}（模型 {{model}}）。请检查密钥、模型名称和账户余额。",
    "無法用這個金鑰連線 {{name}}（模型 {{model}}）。請檢查金鑰、模型名稱和帳戶餘額。",
  ],
  ["No saved key for this provider", "没有保存过这个服务的密钥。", "沒有儲存過這個服務的金鑰。"],

  // Anywhere
  ["Rate limit exceeded. Please try again later.", "操作太频繁，请稍后再试。", "操作太頻繁，請稍後再試。"],
  ["The operation timed out. Please try again.", "等待时间太长，请重试。", "等待時間太長，請重試。"],
  ["An unexpected error occurred. Please try again later.", "出了点问题，请稍后再试。", "出了點問題，請稍後再試。"],
];

const PLACEHOLDER = /\{\{(\w+)\}\}/g;

const patterns = serverMessages.map(([en, zhCN, zhTW]) => {
  const names = [...en.matchAll(PLACEHOLDER)].map((match) => match[1]);
  const literals = en.split(/\{\{\w+\}\}/).map((part) => part.replace(/[.*+?^${}()|[\]\\]/g, "\\$&"));
  return { regex: new RegExp(`^${literals.join("(.+?)")}$`), names, translations: { "zh-CN": zhCN, "zh-TW": zhTW } };
});

/** The API's message in the app's language; unchanged in English or when it isn't in the table. */
export function translateServerMessage(message: string): string {
  const language = i18n.language;
  if (language !== "zh-CN" && language !== "zh-TW") return message;

  for (const { regex, names, translations } of patterns) {
    const match = regex.exec(message);
    if (!match) continue;
    const values = Object.fromEntries(names.map((name, index) => [name, match[index + 1]]));
    return translations[language].replace(PLACEHOLDER, (_, name: string) =>
      name === "list" ? [...new Set(values.list.split(", ").map(translateServerMessage))].join("、") : values[name]
    );
  }
  return message;
}
