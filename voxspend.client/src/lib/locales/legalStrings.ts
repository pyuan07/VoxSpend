import type { LocaleRow } from "./types";

/** When the text below last changed in meaning; shown at the top of both pages. */
export const LEGAL_UPDATED = "2026-12-30";

type Section = { heading: LocaleRow; body: LocaleRow[] };

// Describes what the app really does: update it when stored data or outside services change.
const privacy: Section[] = [
  {
    heading: ["In short", "简单来说", "簡單來說"],
    body: [
      [
        "VoxSpend stores what you record so it can show it back to you. It has no ads and doesn't sell your data. Your recordings are turned into text and then thrown away.",
        "VoxSpend 保存你记录的内容，只为了显示给你看。没有广告，也不出售你的数据。录音转成文字后就丢弃。",
        "VoxSpend 儲存你記錄的內容，只為了顯示給你看。沒有廣告，也不出售你的資料。錄音轉成文字後就丟棄。",
      ],
    ],
  },
  {
    heading: ["What is stored", "保存哪些内容", "儲存哪些內容"],
    body: [
      [
        "Your account: email, username, password (only as a one-way hash), language and currency settings, and when you last signed in.",
        "账户资料：邮箱、用户名、密码（只保存无法还原的哈希值）、语言和货币设置，以及上次登录时间。",
        "帳戶資料：電子郵件、使用者名稱、密碼（只儲存無法還原的雜湊值）、語言和貨幣設定，以及上次登入時間。",
      ],
      [
        "Your records: transactions, accounts, budgets, categories, tags and recurring rules. A transaction made from a recording also keeps the text of what you said.",
        "你的记录：交易、账户、预算、分类、标签和定期规则。用语音记的交易，还会保存你说的话的文字。",
        "你的紀錄：交易、帳戶、預算、分類、標籤和定期規則。用語音記的交易，還會儲存你說的話的文字。",
      ],
      [
        "If you sign in with Google or Microsoft: the account id they give us, and your name and email.",
        "用 Google 或 Microsoft 登录时：它们提供的账户编号，以及你的名字和邮箱。",
        "用 Google 或 Microsoft 登入時：它們提供的帳戶編號，以及你的名字和電子郵件。",
      ],
      [
        "If you add your own AI key: the key, encrypted. It is never shown again, only its last four characters.",
        "添加自己的 AI 密钥时：加密后的密钥。之后不会再显示，只显示最后四位。",
        "新增自己的 AI 金鑰時：加密後的金鑰。之後不會再顯示，只顯示最後四位。",
      ],
    ],
  },
  {
    heading: ["What is sent to other services", "哪些内容会发给其他服务", "哪些內容會傳給其他服務"],
    body: [
      [
        "When you record: the audio goes to a speech recognition service (Microsoft Azure, or another one set up on the server).",
        "录音时：音频会发给语音识别服务（Microsoft Azure，或服务器上设置的其他服务）。",
        "錄音時：音訊會傳給語音辨識服務（Microsoft Azure，或伺服器上設定的其他服務）。",
      ],
      [
        "To turn words into transactions: the text, with your category names and descriptions, account names and currencies, and time zone, goes to an AI provider (through OpenRouter, or the provider of your own key).",
        "把文字变成交易时：文字，连同你的分类名称和说明、账户名称和货币、时区，会发给 AI 服务（通过 OpenRouter，或你自己密钥的服务商）。",
        "把文字變成交易時：文字，連同你的分類名稱和說明、帳戶名稱和貨幣、時區，會傳給 AI 服務（透過 OpenRouter，或你自己金鑰的服務商）。",
      ],
      [
        "When you ask the assistant a question: your question and the transactions or totals needed to answer it go to the AI provider.",
        "向助手提问时：你的问题，以及回答所需的交易或合计，会发给 AI 服务。",
        "向助手提問時：你的問題，以及回答所需的交易或合計，會傳給 AI 服務。",
      ],
      [
        "These services handle the data under their own terms. If you don't want this, add transactions by filling in the form: nothing is sent to an AI then.",
        "这些服务按它们自己的条款处理数据。不想这样的话，可以手动填写表单来记账，这时不会发给任何 AI。",
        "這些服務依它們自己的條款處理資料。不想這樣的話，可以手動填寫表單來記帳，這時不會傳給任何 AI。",
      ],
      [
        "VoxSpend itself runs on Cloudflare (website), Microsoft Azure (server) and Supabase (database). Password reset emails go through SendGrid, and technical error reports, without your records, may go to Sentry.",
        "VoxSpend 本身运行在 Cloudflare（网站）、Microsoft Azure（服务器）和 Supabase（数据库）上。重置密码的邮件通过 SendGrid 发送；技术错误报告可能发给 Sentry，不包含你的记录。",
        "VoxSpend 本身執行在 Cloudflare（網站）、Microsoft Azure（伺服器）和 Supabase（資料庫）上。重設密碼的郵件透過 SendGrid 寄送；技術錯誤報告可能傳給 Sentry，不包含你的紀錄。",
      ],
    ],
  },
  {
    heading: ["Cookies and your device", "Cookie 和你的设备", "Cookie 和你的裝置"],
    body: [
      [
        "One cookie keeps you signed in, for up to 7 days after your last visit. Your browser also remembers settings such as language and theme. There are no advertising or tracking cookies.",
        "只有一个 Cookie，用来保持登录，最长到你上次使用后 7 天。浏览器还会记住语言、主题等设置。没有广告或跟踪 Cookie。",
        "只有一個 Cookie，用來保持登入，最長到你上次使用後 7 天。瀏覽器還會記住語言、主題等設定。沒有廣告或追蹤 Cookie。",
      ],
    ],
  },
  {
    heading: ["Keeping, exporting and deleting", "保留、导出和删除", "保留、匯出和刪除"],
    body: [
      [
        "Your records stay until you delete them. You can export your transactions at any time from Settings.",
        "你的记录会一直保留，直到你删除。你随时可以在「设置」里导出交易。",
        "你的紀錄會一直保留，直到你刪除。你隨時可以在「設定」裡匯出交易。",
      ],
      [
        "To delete your whole account, contact us (see below). Demo accounts last 24 hours; after that they are removed the next time someone starts a demo.",
        "想删除整个账户，请联系我们（见下方）。试用账户的有效期是 24 小时，过期后会在下一次有人开始试用时清除。",
        "想刪除整個帳戶，請聯絡我們（見下方）。試用帳戶的有效期是 24 小時，過期後會在下一次有人開始試用時清除。",
      ],
    ],
  },
];

const terms: Section[] = [
  {
    heading: ["The service", "关于这个服务", "關於這個服務"],
    body: [
      [
        "VoxSpend is a free personal project for recording your spending by voice or text. By creating an account you agree to these terms.",
        "VoxSpend 是一个免费的个人项目，让你用语音或文字记账。创建账户即表示你同意这些条款。",
        "VoxSpend 是一個免費的個人專案，讓你用語音或文字記帳。建立帳戶即表示你同意這些條款。",
      ],
    ],
  },
  {
    heading: ["Check what was recorded", "请核对记录", "請核對紀錄"],
    body: [
      [
        "Speech recognition and AI make mistakes. Check amounts, dates and categories before you save, and don't rely on the assistant's answers or the converted currencies for anything important.",
        "语音识别和 AI 会出错。保存前请核对金额、日期和分类；重要的事情不要只依赖助手的回答或换算后的金额。",
        "語音辨識和 AI 會出錯。儲存前請核對金額、日期和分類；重要的事情不要只依賴助手的回答或換算後的金額。",
      ],
      [
        "VoxSpend is not a bank and doesn't give financial, tax or accounting advice.",
        "VoxSpend 不是银行，也不提供理财、税务或会计建议。",
        "VoxSpend 不是銀行，也不提供理財、稅務或會計建議。",
      ],
    ],
  },
  {
    heading: ["Your account", "你的账户", "你的帳戶"],
    body: [
      [
        "Your records belong to you. Keep your password to yourself; what happens in your account is your responsibility.",
        "你的记录属于你。请保管好密码；你账户里的操作由你负责。",
        "你的紀錄屬於你。請保管好密碼；你帳戶裡的操作由你負責。",
      ],
      [
        "If you add your own AI key, its provider charges you directly for its use.",
        "如果添加自己的 AI 密钥，使用费用由该服务商直接向你收取。",
        "如果新增自己的 AI 金鑰，使用費用由該服務商直接向你收取。",
      ],
    ],
  },
  {
    heading: ["Fair use", "合理使用", "合理使用"],
    body: [
      [
        "Don't try to break the service, get around its limits, or reach other people's data. Accounts that do may be closed.",
        "请不要破坏服务、绕过使用限制，或试图取得别人的数据。这样做的账户可能会被关闭。",
        "請不要破壞服務、繞過使用限制，或試圖取得別人的資料。這樣做的帳戶可能會被關閉。",
      ],
    ],
  },
  {
    heading: ["No guarantee", "不作保证", "不作保證"],
    body: [
      [
        "The service is provided as it is, without any warranty. It may be unavailable, change or end, and data may be lost, so export anything you can't do without. As far as the law allows, we aren't liable for losses from using it.",
        "服务按现状提供，不作任何保证。它可能中断、改变或停止，数据也可能丢失，所以重要的内容请自行导出备份。在法律允许的范围内，我们不对使用本服务造成的损失负责。",
        "服務依現狀提供，不作任何保證。它可能中斷、改變或停止，資料也可能遺失，所以重要的內容請自行匯出備份。在法律允許的範圍內，我們不對使用本服務造成的損失負責。",
      ],
    ],
  },
];

const shared: Section = {
  heading: ["Changes and contact", "变更和联系方式", "變更和聯絡方式"],
  body: [
    [
      "If this text changes, the date at the top changes with it. For questions or requests, open an issue on our GitHub page. Issues are public, so don't include personal details.",
      "内容有变更时，上方的日期也会更新。有问题或请求，请在我们的 GitHub 页面提出。那里是公开的，请不要写个人资料。",
      "內容有變更時，上方的日期也會更新。有問題或請求，請在我們的 GitHub 頁面提出。那裡是公開的，請不要寫個人資料。",
    ],
  ],
};

export const legalSections = { privacy: [...privacy, shared], terms: [...terms, shared] };

export type LegalDocument = keyof typeof legalSections;
