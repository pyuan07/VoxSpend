import type { LocaleTable } from "./i18n";

/** Strings for first-run onboarding and the voice / AI settings it shares with the Profile page. One row per key: [en, zh-CN, zh-TW]. */
export const onboardingStrings: LocaleTable = {
  stepOf: ["Step {{current}} of {{total}}", "第 {{current}} 步，共 {{total}} 步", "第 {{current}} 步，共 {{total}} 步"],
  next: ["Continue", "继续", "繼續"],
  back: ["Back", "上一步", "上一步"],
  skip: ["Skip for now", "暂时跳过", "暫時跳過"],
  skipAll: ["Skip setup", "跳过设置", "跳過設定"],
  finish: ["Go to my dashboard", "进入我的首页", "進入我的首頁"],
  saving: ["Saving…", "正在保存…", "正在儲存…"],
  loading: ["Loading…", "正在加载…", "正在載入…"],
  errorFallback: ["Something went wrong. Please try again.", "出了点问题，请再试一次。", "出了點問題，請再試一次。"],

  welcome: {
    title: ["Welcome to VoxSpend", "欢迎使用 VoxSpend", "歡迎使用 VoxSpend"],
    description: [
      "A few quick choices so your records start out right. You can change all of them later in Settings.",
      "先做几个简单的设置，让记账一开始就正确。之后都可以在设置里修改。",
      "先做幾個簡單的設定，讓記帳一開始就正確。之後都可以在設定裡修改。",
    ],
    currency: ["Report currency", "报表币种", "報表幣種"],
    currencyHint: [
      "Totals and reports are shown in this currency. You can add accounts in other currencies later.",
      "汇总和报表用这个币种显示。之后可以添加其他币种的账户。",
      "彙總和報表用這個幣種顯示。之後可以新增其他幣種的帳戶。",
    ],
    appLanguage: ["App language", "界面语言", "介面語言"],
  },

  account: {
    title: ["Your first account", "你的第一个账户", "你的第一個帳戶"],
    description: [
      "Where your money is: a bank account, cash, or a credit card. Add more any time under Accounts.",
      "钱放在哪里：银行账户、现金或信用卡。之后可以在“账户”里随时添加更多。",
      "錢放在哪裡：銀行帳戶、現金或信用卡。之後可以在「帳戶」裡隨時新增更多。",
    ],
    name: ["Account name", "账户名称", "帳戶名稱"],
    namePlaceholder: ["e.g. Maybank savings", "例如：招商银行储蓄卡", "例如：國泰世華存款"],
    type: ["Type", "类型", "類型"],
    currency: ["Account currency", "账户货币", "帳戶貨幣"],
    balance: ["Current balance", "当前余额", "目前餘額"],
    balanceHint: [
      "What the account holds today. For a credit card, enter what you owe as a negative number.",
      "账户今天的余额。信用卡请把欠款填成负数。",
      "帳戶今天的餘額。信用卡請把欠款填成負數。",
    ],
    nameRequired: ["Please give the account a name.", "请给账户取个名字。", "請替帳戶取個名字。"],
    types: {
      "0": ["Bank account", "银行账户", "銀行帳戶"],
      "1": ["Savings", "储蓄", "儲蓄"],
      "2": ["Credit card", "信用卡", "信用卡"],
      "3": ["Cash", "现金", "現金"],
      "4": ["Investment", "投资", "投資"],
      "5": ["Loan", "贷款", "貸款"],
      "6": ["Other", "其他", "其他"],
    },
  },

  voice: {
    title: ["How will you speak?", "你会用什么语言说话？", "你會用什麼語言說話？"],
    description: [
      "VoxSpend listens for this language when you record a transaction. Common English words in Chinese sentences usually work.",
      "录音记账时，VoxSpend 会按这个语言识别。中文句子里夹常见英文词一般没问题。",
      "錄音記帳時，VoxSpend 會依這個語言辨識。中文句子裡夾常見英文詞一般沒問題。",
    ],
    languages: {
      cn: ["中文（简体）", "中文（简体）", "中文（简体）"],
      tw: ["中文（繁體）", "中文（繁體）", "中文（繁體）"],
      en: ["English", "English", "English"],
    },
    examples: {
      cn: ["“午餐 15 块”", "“午餐 15 块”", "“午餐 15 块”"],
      tw: ["「午餐 150 元」", "「午餐 150 元」", "「午餐 150 元」"],
      en: ["“Lunch 12 dollars”", "“Lunch 12 dollars”", "“Lunch 12 dollars”"],
    },
    micTitle: ["Microphone", "麦克风", "麥克風"],
    micTest: ["Allow microphone", "允许使用麦克风", "允許使用麥克風"],
    micOk: ["Microphone is ready.", "麦克风已就绪。", "麥克風已就緒。"],
    micDenied: [
      "Microphone access was blocked. Allow it in your browser or phone settings to record transactions.",
      "麦克风权限被拒绝了。请在浏览器或手机设置里允许，才能录音记账。",
      "麥克風權限被拒絕了。請在瀏覽器或手機設定裡允許，才能錄音記帳。",
    ],
    micUnsupported: [
      "This browser can't record audio. You can still type transactions.",
      "这个浏览器无法录音。你仍然可以用文字记账。",
      "這個瀏覽器無法錄音。你仍然可以用文字記帳。",
    ],
    settingsLabel: ["Voice recognition language", "语音识别语言", "語音辨識語言"],
    serverDefault: ["Not set (app default)", "未设置（使用应用默认）", "未設定（使用應用程式預設）"],
  },

  ai: {
    title: ["AI for reading your notes", "用来理解你记账内容的 AI", "用來理解你記帳內容的 AI"],
    description: [
      "An AI model turns what you say or type into transactions. Use the built-in one, or connect your own API key.",
      "AI 模型会把你说的话或打的字变成交易记录。可以用内建的 AI，也可以接上你自己的 API key。",
      "AI 模型會把你說的話或打的字變成交易紀錄。可以用內建的 AI，也可以接上你自己的 API key。",
    ],
    builtIn: ["Use the built-in AI", "使用内建 AI", "使用內建 AI"],
    builtInHint: ["Nothing to set up.", "不用做任何设置。", "不用做任何設定。"],
    builtInLimitHint: [
      "Nothing to set up. Free for {{limit}} requests a day; add your own key for more.",
      "不用做任何设置。每天可免费使用 {{limit}} 次；想用更多次，可以添加自己的 key。",
      "不用做任何設定。每天可免費使用 {{limit}} 次；想用更多次，可以新增自己的 key。",
    ],
    builtInLeft: [
      "Built-in AI: {{left}} of {{limit}} free requests left today (resets at 00:00 UTC). Your own key has no daily limit.",
      "内建 AI：今天还剩 {{left}} / {{limit}} 次免费使用（UTC 00:00 重置）。用自己的 key 没有每日次数限制。",
      "內建 AI：今天還剩 {{left}} / {{limit}} 次免費使用（UTC 00:00 重置）。用自己的 key 沒有每日次數限制。",
    ],
    builtInUnavailable: [
      "This server has no built-in AI. Add your own key to use AI features.",
      "这个服务器没有内建 AI。要使用 AI 功能，请添加你自己的 key。",
      "這個伺服器沒有內建 AI。要使用 AI 功能，請新增你自己的 key。",
    ],
    ownKey: ["Use my own API key", "使用我自己的 API key", "使用我自己的 API key"],
    ownKeyHint: [
      "Requests are billed to your account with that provider. The key is stored encrypted and never shown again.",
      "费用会记在你在该服务商的账户上。key 会加密保存，之后不会再显示。",
      "費用會記在你在該服務商的帳戶上。key 會加密儲存，之後不會再顯示。",
    ],
    userKeysDisabled: [
      "Saving your own key isn't enabled on this server.",
      "这个服务器没有开放保存自己的 key。",
      "這個伺服器沒有開放儲存自己的 key。",
    ],
    provider: ["Provider", "服务商", "服務商"],
    apiKey: ["API key", "API key", "API key"],
    apiKeyPlaceholder: ["Paste your key", "粘贴你的 key", "貼上你的 key"],
    model: ["Model (optional)", "模型（可选）", "模型（選填）"],
    modelPlaceholder: ["Default: {{model}}", "默认：{{model}}", "預設：{{model}}"],
    save: ["Check and save key", "检查并保存", "檢查並儲存"],
    checking: ["Checking the key…", "正在检查 key…", "正在檢查 key…"],
    saved: ["Key saved. Your requests now use {{provider}}.", "已保存。之后会使用 {{provider}}。", "已儲存。之後會使用 {{provider}}。"],
    savedKeys: ["Your keys", "你的 key", "你的 key"],
    noKeys: ["No keys saved.", "还没有保存 key。", "還沒有儲存 key。"],
    default: ["In use", "使用中", "使用中"],
    makeDefault: ["Use this one", "改用这个", "改用這個"],
    remove: ["Remove", "删除", "刪除"],
    removeConfirm: ["Remove the {{provider}} key?", "删除 {{provider}} 的 key？", "刪除 {{provider}} 的 key？"],
    keyRequired: ["Paste an API key first.", "请先粘贴 API key。", "請先貼上 API key。"],
    settingsTab: ["AI", "AI", "AI"],
  },

  tryIt: {
    title: ["Try your first transaction", "试记第一笔", "試記第一筆"],
    description: [
      "Type a sentence the way you'd say it. Nothing is saved here; this only shows what VoxSpend understands.",
      "照你平常说话的方式打一句话。这里不会保存，只是看看 VoxSpend 理解成什么。",
      "照你平常說話的方式打一句話。這裡不會儲存，只是看看 VoxSpend 理解成什麼。",
    ],
    placeholder: ["e.g. Lunch 15 dollars, coffee 4", "例如：午餐 15 块，咖啡 4 块", "例如：午餐 150 元，咖啡 60 元"],
    run: ["Try it", "试试看", "試試看"],
    running: ["Reading…", "正在理解…", "正在理解…"],
    result: ["VoxSpend understood:", "VoxSpend 理解为：", "VoxSpend 理解為："],
    noResult: ["No transaction found in that text.", "没有从这句话里找到交易。", "沒有從這句話裡找到交易。"],
    voiceTip: [
      "On the dashboard, press the microphone and just say it.",
      "在首页按下麦克风，直接说出来就可以了。",
      "在首頁按下麥克風，直接說出來就可以了。",
    ],
  },

  dashboardEmpty: {
    title: ["Record your first transaction", "记下第一笔交易", "記下第一筆交易"],
    description: [
      "Press the microphone and say something like “lunch 15”, or ask a question about your spending.",
      "按下麦克风，说一句像“午餐 15 块”这样的话，或者问问你的收支情况。",
      "按下麥克風，說一句像「午餐 150 元」這樣的話，或者問問你的收支情況。",
    ],
    ask: ["Ask your data", "问问你的账", "問問你的帳"],
  },
};
