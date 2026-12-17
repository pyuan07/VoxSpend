import type { LocaleTable } from "./types";

export const quickAddStrings: LocaleTable = {
  description: ["Description", "描述", "描述"],
  currency: ["Currency", "货币", "貨幣"],
  remove: ["Remove", "删除", "刪除"],
  addTransactionIntro: ["Say or type what you spent. One sentence can hold several transactions.", "说出或打出你的花费，一句话可以包含多笔交易。", "說出或打出你的花費，一句話可以包含多筆交易。"],
  quickEntryPlaceholder: ["e.g. Lunch 12.50, Grab 8 yesterday", "例如：午餐 12.5，昨天打车 8 块", "例如：午餐 12.5，昨天搭車 8 塊"],
  quickEntryHintTouch: ["Hold the mic to talk, or type and tap send", "按住麦克风说话，或打字后点发送", "按住麥克風說話，或打字後點傳送"],
  quickEntryHintDesktop: ["Enter to add · Shift+Enter for a new line · click the mic to talk", "Enter 添加 · Shift+Enter 换行 · 点击麦克风说话", "Enter 新增 · Shift+Enter 換行 · 點擊麥克風說話"],
  micHint: ["Hold to talk, or click to start / stop", "按住说话，或点击开始 / 结束", "按住說話，或點擊開始 / 結束"],
  listeningHint: ["Listening… release or tap to finish", "正在听… 松开或点击结束", "正在聽… 放開或點擊結束"],
  stopAndAdd: ["Stop and add", "结束并添加", "結束並新增"],
  cancelRecording: ["Cancel recording", "取消录音", "取消錄音"],
  readingYourNote: ["Reading your note…", "正在识别…", "正在辨識…"],
  addFromText: ["Add", "添加", "新增"],
  noDraftsTitle: ["Nothing added yet", "还没有添加交易", "還沒有新增交易"],
  noDraftsExample: ["Try: \"Coffee 6 and parking 4 this morning, salary 5000 on Friday\"", "试试：「早上咖啡 6 块、停车 4 块，周五工资 5000」", "試試：「早上咖啡 6 塊、停車 4 塊，週五薪水 5000」"],
  draftsNeedReview: ["{{count}} highlighted item(s) need a quick check", "{{count}} 笔标黄的交易请确认一下", "{{count}} 筆標黃的交易請確認一下"],
  pleaseCheck: ["Please check:", "请确认：", "請確認："],
  switchToIncome: ["Switch to income", "改为收入", "改為收入"],
  switchToExpense: ["Switch to expense", "改为支出", "改為支出"],
  addManually: ["Add manually", "手动添加", "手動新增"],
  saveCount: ["Save ({{count}})", "保存（{{count}}）", "儲存（{{count}}）"],
  fixHighlightedItems: ["Fill in the amount for the highlighted items", "请填写标红交易的金额", "請填寫標紅交易的金額"],
  discardDraftsTitle: ["Discard unsaved transactions?", "放弃未保存的交易？", "放棄未儲存的交易？"],
  discard: ["Discard", "放弃", "放棄"],
  keepEditing: ["Keep editing", "继续编辑", "繼續編輯"],
  discardDraftsConfirm: ["The transactions you added here haven't been saved and will be lost.", "这里添加的交易尚未保存，放弃后将会丢失。", "這裡新增的交易尚未儲存，放棄後將會遺失。"],
};

export const dashboardStrings: LocaleTable = {
  subtitle: ["Your month at a glance", "本月收支一览", "本月收支一覽"],
  netIncome: ["Net Income", "净收入", "淨收入"],
  vsLastMonth: ["vs last month", "较上月", "較上月"],
  noChange: ["Same as last month", "与上月持平", "與上月持平"],
  // Chinese has no plural forms; i18next only uses the _other key for zh.
  lastMonths_one: ["Last month", "最近 {{count}} 个月", "最近 {{count}} 個月"],
  lastMonths_other: ["Last {{count}} months", "最近 {{count}} 个月", "最近 {{count}} 個月"],
  noTrend: [
    "Nothing recorded in these months yet.",
    "这几个月还没有记录。",
    "這幾個月還沒有記錄。",
  ],
};

export const socialStrings: LocaleTable = {
  startFailed: ["Couldn't start the sign-in. Please try again.", "无法开始登录，请重试。", "無法開始登入，請重試。"],
};

export const pwaStrings: LocaleTable = {
  updateReady: ["A new version of VoxSpend is ready.", "VoxSpend 有新版本可用。", "VoxSpend 有新版本可用。"],
  reload: ["Reload", "刷新", "重新整理"],
  dismiss: ["Not now", "稍后", "稍後"],
};

export const navStrings: LocaleTable = {
  label: ["Main navigation", "主导航", "主導覽"],
  home: ["Home", "首页", "首頁"],
  record: ["Record", "记一笔", "記一筆"],
  recordHint: ["Add a transaction by voice or text", "用语音或文字记一笔", "用語音或文字記一筆"],
  more: ["More", "更多", "更多"],
  moreTitle: ["More", "更多", "更多"],
  moreDescription: ["Everything else in VoxSpend", "VoxSpend 的其他功能", "VoxSpend 的其他功能"],
  appearance: ["Dark mode", "深色模式", "深色模式"],
  language: ["Language", "语言", "語言"],
};

export const calendarStrings: LocaleTable = {
  previousMonth: ["Previous month", "上个月", "上個月"],
  nextMonth: ["Next month", "下个月", "下個月"],
  noTransactions: ["No transactions on this day.", "这一天没有交易。", "這一天沒有交易。"],
  loadFailed: ["Couldn't load this month.", "无法加载这个月的数据。", "無法載入這個月的資料。"],
  currencyNote: [
    "Daily and monthly totals only add up {{currency}} transactions.",
    "每日和每月合计只计算 {{currency}} 的交易。",
    "每日和每月合計只計算 {{currency}} 的交易。",
  ],
  // Chinese has no plural forms; i18next only uses the _other key for zh.
  transactionCount_one: ["{{count}} transaction", "{{count}} 笔交易", "{{count}} 筆交易"],
  transactionCount_other: ["{{count}} transactions", "{{count}} 笔交易", "{{count}} 筆交易"],
};

export const missingStrings: LocaleTable = {
  selectAll: ["Select all", "全选", "全選"],
  perPage: ["Per page", "每页", "每頁"],
  signedInWithGoogle: ["You sign in with Google", "你使用 Google 登录", "你使用 Google 登入"],
  googleAccountInfo: ["Your account has no password yet. Your Google account keeps it secure.", "你的账户还没有设置密码，由 Google 账户保护安全。", "你的帳戶還沒有設定密碼，由 Google 帳戶保護安全。"],
  newPasswordRequired: ["Enter a new password", "请输入新密码", "請輸入新密碼"],
  confirmPasswordRequired: ["Confirm your new password", "请确认新密码", "請確認新密碼"],
};
