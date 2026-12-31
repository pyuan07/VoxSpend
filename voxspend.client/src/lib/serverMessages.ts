import i18n from "./i18n";
import type { LocaleRow } from "./locales/types";

/**
 * Messages the API writes in English that users can run into, with their translations.
 * The first column must match the C# text ({{name}} stands for an interpolated value): serverMessages.test.ts
 * checks every row against the backend source. {{list}} is a ", "-joined list whose items are translated too;
 * {{reason}} is one message, translated too.
 *
 * Left out on purpose: "No speech detected…" and "…Could not understand…", which VoiceErrorHandler recognises
 * by their English text, and the daily AI limit, which has an error code (see errors.ts).
 */
export const serverMessages: Record<string, LocaleRow> = {
  // Sign-in, registration and password
  invalidCredentials: ["Invalid email or password", "邮箱或密码不正确。", "電子郵件或密碼不正確。"],
  emailOrUsernameTaken: ["Email or username is already taken", "这个邮箱或用户名已被使用。", "這個電子郵件或使用者名稱已被使用。"],
  emailRegistered: ["Email is already registered", "这个邮箱已经注册过。", "這個電子郵件已經註冊過。"],
  usernameTaken: ["Username is already taken", "这个用户名已被使用。", "這個使用者名稱已被使用。"],
  registrationInProgress: ["User registration is already in progress or user already exists", "正在注册，或这个账户已经存在。", "正在註冊，或這個帳戶已經存在。"],
  passwordsDiffer: ["Passwords do not match", "两次输入的密码不一致。", "兩次輸入的密碼不一致。"],
  invalidToken: ["Invalid or expired token", "链接无效或已过期，请重新申请。", "連結無效或已過期，請重新申請。"],
  wrongCurrentPassword: ["Invalid current password", "当前密码不正确。", "目前的密碼不正確。"],
  samePassword: ["New password must be different from current password", "新密码不能和当前密码相同。", "新密碼不能和目前的密碼相同。"],
  passwordRequirements: ["Password does not meet requirements: {{list}}", "密码不符合要求：{{list}}", "密碼不符合要求：{{list}}"],
  passwordInvalid: ["Password validation failed: {{list}}", "密码不符合要求：{{list}}", "密碼不符合要求：{{list}}"],
  passwordTooShort: ["Password must be at least {{min}} characters long", "至少 {{min}} 个字符", "至少 {{min}} 個字元"],
  passwordTooLong: ["Password must not exceed {{max}} characters", "最多 {{max}} 个字符", "最多 {{max}} 個字元"],
  passwordUppercase: ["Password must contain at least one uppercase letter", "要有大写字母", "要有大寫字母"],
  passwordLowercase: ["Password must contain at least one lowercase letter", "要有小写字母", "要有小寫字母"],
  passwordNumber: ["Password must contain at least one number", "要有数字", "要有數字"],
  passwordSpecial: ["Password must contain at least one special character", "要有特殊符号", "要有特殊符號"],
  passwordTooCommon: ["Password is too common and easily guessable", "太常见，容易被猜到", "太常見，容易被猜到"],
  notAuthenticated: ["User is not authenticated", "请重新登录。", "請重新登入。"],
  refreshTokenInvalid: ["Invalid or expired refresh token", "登录已过期，请重新登录。", "登入已過期，請重新登入。"],
  refreshTokenMissing: ["Refresh token not found", "登录已过期，请重新登录。", "登入已過期，請重新登入。"],
  userNotFound: ["User not found", "找不到你的账户，请重新登录。", "找不到你的帳戶，請重新登入。"],
  userMissing: ["User not found.", "找不到你的账户，请重新登录。", "找不到你的帳戶，請重新登入。"],

  // Google and Microsoft
  signInIncomplete: ["{{provider}} sign-in could not be completed. Please try again.", "{{provider}} 登录没有完成，请重试。", "{{provider}} 登入沒有完成，請重試。"],
  signInDown: ["{{provider}} sign-in isn't available right now.", "{{provider}} 登录暂时无法使用。", "{{provider}} 登入暫時無法使用。"],
  signInUnavailable: ["{{provider}} sign-in is not available", "{{provider}} 登录暂时无法使用。", "{{provider}} 登入暫時無法使用。"],
  emailHasAccount: [
    "An account with this email already exists. Sign in with your existing method, then link {{provider}} from your account settings.",
    "这个邮箱已经有账户了。请用原来的方式登录，再到设置里关联 {{provider}}。",
    "這個電子郵件已經有帳戶了。請用原來的方式登入，再到設定裡連結 {{provider}}。",
  ],
  providerUnreachable: ["Couldn't reach {{provider}}. Please try again.", "连接不上 {{provider}}，请重试。", "連線不到 {{provider}}，請重試。"],
  linkFailed: ["Failed to link {{provider}} account", "没能关联 {{provider}} 账户。", "沒能連結 {{provider}} 帳戶。"],
  linkedToAnotherUser: ["This {{provider}} account is already linked to another user", "这个 {{provider}} 账户已关联到其他用户。", "這個 {{provider}} 帳戶已連結到其他使用者。"],
  alreadyLinked: ["This {{provider}} account is already linked", "这个 {{provider}} 账户已经关联。", "這個 {{provider}} 帳戶已經連結。"],
  otherAccountLinked: ["A different {{provider}} account is already linked to this user", "你已经关联了另一个 {{provider}} 账户。", "你已經連結了另一個 {{provider}} 帳戶。"],
  demoCannotLink: [
    "A demo account can't be linked to {{provider}}. Sign in with {{provider}} instead to create your own account.",
    "试用账户不能关联 {{provider}}。请直接用 {{provider}} 登录，创建自己的账户。",
    "試用帳戶不能連結 {{provider}}。請直接用 {{provider}} 登入，建立自己的帳戶。",
  ],

  // Demo
  demoOff: ["The demo is not available on this server.", "试用版暂时没有开放。", "試用版暫時沒有開放。"],
  demoFull: [
    "Too many people are trying the demo right now. Please try again later, or create a free account.",
    "现在试用的人太多，请稍后再试，或免费注册一个账户。",
    "現在試用的人太多，請稍後再試，或免費註冊一個帳戶。",
  ],

  // Transactions
  transactionNotFound: ["Transaction not found", "找不到这笔交易，可能已被删除。", "找不到這筆交易，可能已被刪除。"],
  noneSelected: ["No transactions selected", "还没有选择交易。", "還沒有選擇交易。"],
  transferNotEditable: ["Transfer transactions cannot be edited. Delete the transfer and create it again.", "转账记录不能编辑。请删除后重新转账。", "轉帳紀錄不能編輯。請刪除後重新轉帳。"],
  tagsInvalid: ["One or more tags are invalid or do not exist", "有的标签已不存在，请重新选择标签。", "有的標籤已不存在，請重新選擇標籤。"],
  noExchangeRate: [
    "No exchange rate for {{from}} → {{to}}. Enter the amount charged to the account.",
    "没有 {{from}} → {{to}} 的汇率。请填写账户实际扣款的金额。",
    "沒有 {{from}} → {{to}} 的匯率。請填寫帳戶實際扣款的金額。",
  ],
  batchInvalid: ["Validation errors during batch creation: {{list}}", "没有保存成功：{{list}}", "沒有儲存成功：{{list}}"],

  // Recording and typed notes
  audioMissing: ["Audio file is missing or empty", "没有收到录音，请重新录一次。", "沒有收到錄音，請重新錄一次。"],
  audioTooLarge: ["Audio file is too large. Maximum size is {{max}} MB.", "录音太长（最大 {{max}} MB），请分段录音。", "錄音太長（最大 {{max}} MB），請分段錄音。"],
  textEmpty: ["Text is empty", "请先输入内容。", "請先輸入內容。"],
  textTooLong: ["Text is too long (max {{max}} characters).", "内容太长（最多 {{max}} 个字符）。", "內容太長（最多 {{max}} 個字元）。"],
  nothingInText: ["No transaction found in the text.", "没有从这段文字里找到交易。请写上项目和金额。", "沒有從這段文字裡找到交易。請寫上項目和金額。"],
  noAccountYet: ["Please create an account before adding transactions.", "请先添加一个账户，再记录交易。", "請先新增一個帳戶，再記錄交易。"],

  // Accounts and transfers
  accountNotFound: ["Account not found", "找不到这个账户，可能已被删除。", "找不到這個帳戶，可能已被刪除。"],
  targetAccountNotFound: ["Target account not found", "找不到要转入的账户。", "找不到要轉入的帳戶。"],
  accountDeleteFailed: ["Failed to delete account", "没能删除账户，请重试。", "沒能刪除帳戶，請重試。"],
  accountDeleteRefused: ["Failed to delete account: {{reason}}", "没能删除账户：{{reason}}", "沒能刪除帳戶：{{reason}}"],
  accountCurrencyLocked: [
    "This account already has transactions in {{from}}, so its currency can't change. Create a new account in {{to}} and transfer the balance.",
    "这个账户已经有 {{from}} 的交易，不能再改货币。请新建一个 {{to}} 账户，再把余额转过去。",
    "這個帳戶已經有 {{from}} 的交易，不能再改貨幣。請新增一個 {{to}} 帳戶，再把餘額轉過去。",
  ],
  accountMissing: ["Account with ID {{id}} does not exist or does not belong to the user", "找不到这个账户，请重新选择。", "找不到這個帳戶，請重新選擇。"],
  accountMissingRecurring: ["Account with ID {{id}} does not exist or does not belong to the user.", "找不到这个账户，请重新选择。", "找不到這個帳戶，請重新選擇。"],
  targetAccountMissing: ["Target account with ID {{id}} does not exist or does not belong to the user", "找不到要转入的账户，请重新选择。", "找不到要轉入的帳戶，請重新選擇。"],
  insufficientBalance: ["Insufficient balance in {{account}}", "{{account}} 的余额不足。", "{{account}} 的餘額不足。"],
  nothingToTransfer: ["No balance to transfer", "这个账户没有余额可转。", "這個帳戶沒有餘額可轉。"],
  sameAccount: ["Cannot transfer to the same account", "不能转到同一个账户。", "不能轉到同一個帳戶。"],
  rateNotPositive: ["Exchange rate must be greater than zero", "汇率必须大于 0。", "匯率必須大於 0。"],
  transferRateMissing: ["Exchange rate not available for {{from}} to {{to}}", "没有 {{from}} → {{to}} 的汇率，转账时可以自己填写。", "沒有 {{from}} → {{to}} 的匯率，轉帳時可以自己填寫。"],

  // Categories and tags
  categoryNotFound: ["Category not found", "找不到这个分类，可能已被删除。", "找不到這個分類，可能已被刪除。"],
  categoryNotDeletable: ["Category not found or cannot be deleted", "找不到这个分类，或它不能删除。", "找不到這個分類，或它不能刪除。"],
  categoryMissing: ["Category with ID {{id}} does not exist", "这个分类已不存在，请重新选择。", "這個分類已不存在，請重新選擇。"],
  categoryNotAccessible: ["Category with ID {{id}} does not exist or is not accessible", "这个分类已不存在，请重新选择。", "這個分類已不存在，請重新選擇。"],
  categoryMissingRecurring: ["Category with ID {{id}} does not exist or does not belong to the user.", "这个分类已不存在，请重新选择。", "這個分類已不存在，請重新選擇。"],
  categoryNameTaken: ["You already have a category named '{{name}}'", "你已经有一个叫「{{name}}」的分类。", "你已經有一個叫「{{name}}」的分類。"],
  categoryTypeLocked: [
    "Category '{{name}}' is already used by transactions, recurring rules, or budgets, so it can't switch between expense and income.",
    "分类「{{name}}」已经在使用，不能在支出和收入之间切换。",
    "分類「{{name}}」已經在使用，不能在支出和收入之間切換。",
  ],
  categoryInUse: [
    "Category '{{name}}' is still used by transactions, recurring rules, or budgets. Move them to another category before deleting it.",
    "分类「{{name}}」还在使用。请先把里面的记录移到其他分类，再删除。",
    "分類「{{name}}」還在使用。請先把裡面的紀錄移到其他分類，再刪除。",
  ],
  chooseMoveTarget: ["Choose another of your categories to move the transactions to.", "请选择另一个分类来接收这些交易。", "請選擇另一個分類來接收這些交易。"],
  moveTypeMismatch: ["Transactions can only move to a category of the same type (expense or income).", "交易只能移到同类型（支出或收入）的分类。", "交易只能移到同類型（支出或收入）的分類。"],
  tagNotFound: ["Tag not found", "找不到这个标签，可能已被删除。", "找不到這個標籤，可能已被刪除。"],
  tagMissing: ["Tag with ID {{id}} not found or not accessible", "找不到这个标签，可能已被删除。", "找不到這個標籤，可能已被刪除。"],
  tagNameTaken: ["Tag with name '{{name}}' already exists", "已经有一个叫「{{name}}」的标签。", "已經有一個叫「{{name}}」的標籤。"],

  // Budgets
  budgetNotFound: ["Budget not found", "找不到这个预算，可能已被删除。", "找不到這個預算，可能已被刪除。"],
  budgetNeedsCategory: ["A category is required", "请选择分类。", "請選擇分類。"],
  budgetExpenseOnly: ["Budgets can only be set for expense categories", "只能为支出分类设置预算。", "只能為支出分類設定預算。"],
  budgetExists: ["This category already has a budget", "这个分类已经有预算了。", "這個分類已經有預算了。"],

  // Recurring
  recurringNotFound: ["Recurring transaction not found", "找不到这个定期交易，可能已被删除。", "找不到這個定期交易，可能已被刪除。"],
  recurringMissing: ["Recurring transaction with ID {{id}} not found.", "找不到这个定期交易，可能已被删除。", "找不到這個定期交易，可能已被刪除。"],
  executionMissing: ["Execution with ID {{id}} not found.", "找不到这一次记录，请刷新页面。", "找不到這一次紀錄，請重新整理頁面。"],
  executionDone: ["This occurrence has already been processed.", "这一次已经处理过了。", "這一次已經處理過了。"],
  startTooEarly: ["Start date cannot be more than {{days}} days in the past.", "开始日期不能早于 {{days}} 天前。", "開始日期不能早於 {{days}} 天前。"],
  endBeforeStart: ["End date must be on or after the start date.", "结束日期不能早于开始日期。", "結束日期不能早於開始日期。"],
  pauseOnlyActive: ["Only active recurring transactions can be paused.", "只有进行中的定期交易可以暂停。", "只有進行中的定期交易可以暫停。"],
  resumeOnlyPaused: ["Only paused recurring transactions can be resumed.", "只有已暂停的定期交易可以恢复。", "只有已暫停的定期交易可以恢復。"],
  categoryTypeMismatch: ["The category does not match the transaction type.", "分类和交易类型（支出或收入）不一致。", "分類和交易類型（支出或收入）不一致。"],

  // Reports
  reportEndBeforeStart: ["End date must not be before start date.", "结束日期不能早于开始日期。", "結束日期不能早於開始日期。"],
  reportTooLong: ["A report can cover at most {{days}} days.", "报表最多只能涵盖 {{days}} 天。", "報表最多只能涵蓋 {{days}} 天。"],

  // Assistant and AI keys
  assistantTimeout: ["The assistant took too long to answer. Please try a simpler question.", "回答花的时间太长，请换个简单一点的问题。", "回答花的時間太長，請換個簡單一點的問題。"],
  assistantTooManySteps: ["The assistant needed too many steps. Please ask a more specific question.", "这个问题太复杂，请问得更具体一点。", "這個問題太複雜，請問得更具體一點。"],
  assistantNoAnswer: ["The AI did not return a usable answer. Please try again.", "AI 没有给出可用的回答，请重试。", "AI 沒有給出可用的回答，請重試。"],
  ownKeyNeeded: ["Add your own AI API key in Settings → AI to use this feature.", "请先在「设置 → AI」添加自己的 AI 密钥，再使用这个功能。", "請先在「設定 → AI」新增自己的 AI 金鑰，再使用這個功能。"],
  aiNotSetUp: [
    "AI isn't set up on this server yet. Add your own API key in Settings → AI.",
    "这个服务器还没有设置 AI。请在「设置 → AI」添加自己的密钥。",
    "這個伺服器還沒有設定 AI。請在「設定 → AI」新增自己的金鑰。",
  ],
  aiNotSetUpManual: [
    "AI isn't set up on this server yet. You can still add transactions manually.",
    "这个服务器还没有设置 AI。你仍然可以手动添加交易。",
    "這個伺服器還沒有設定 AI。你仍然可以手動新增交易。",
  ],
  savedKeyUnusable: [
    "Your saved {{provider}} API key can't be used any more. Please enter it again in Settings → AI.",
    "之前保存的 {{provider}} 密钥不能再用了。请在「设置 → AI」重新输入。",
    "之前儲存的 {{provider}} 金鑰不能再用了。請在「設定 → AI」重新輸入。",
  ],
  ownKeysOff: ["Saving your own API key is not enabled on this server.", "这个服务器没有开放保存自己的密钥。", "這個伺服器沒有開放儲存自己的金鑰。"],
  notAKey: ["That doesn't look like an API key.", "这看起来不像 API 密钥。", "這看起來不像 API 金鑰。"],
  invalidModel: ["'{{model}}' is not a valid model name.", "「{{model}}」不是有效的模型名称。", "「{{model}}」不是有效的模型名稱。"],
  keyRejected: [
    "Could not use this key with {{name}} (model {{model}}). Check the key, the model name and your account's credit.",
    "无法用这个密钥连接 {{name}}（模型 {{model}}）。请检查密钥、模型名称和账户余额。",
    "無法用這個金鑰連線 {{name}}（模型 {{model}}）。請檢查金鑰、模型名稱和帳戶餘額。",
  ],
  noSavedKey: ["No saved key for this provider", "没有保存过这个服务的密钥。", "沒有儲存過這個服務的金鑰。"],

  // Anywhere
  recordMissing: ["Entity of type {{type}} with id {{id}} was not found.", "找不到这条记录，可能已被删除。", "找不到這筆紀錄，可能已被刪除。"],
  rateLimited: ["Rate limit exceeded. Please try again later.", "操作太频繁，请稍后再试。", "操作太頻繁，請稍後再試。"],
  timedOut: ["The operation timed out. Please try again.", "等待时间太长，请重试。", "等待時間太長，請重試。"],
  unexpected: ["An unexpected error occurred. Please try again later.", "出了点问题，请稍后再试。", "出了點問題，請稍後再試。"],
};

const PLACEHOLDER = /\{\{(\w+)\}\}/g;

const patterns = Object.values(serverMessages).map(([en, zhCN, zhTW]) => {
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
    return translations[language].replace(PLACEHOLDER, (_, name: string) => {
      if (name === "list") return [...new Set(values.list.split(", ").map(translateServerMessage))].join("、");
      return name === "reason" ? translateServerMessage(values.reason) : values[name];
    });
  }
  return message;
}
