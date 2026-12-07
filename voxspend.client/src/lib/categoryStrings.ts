import type { LocaleTable } from "./i18n";

/** Strings for the Categories page (`categoriesPage.*` keys), one row per key: [en, zh-CN, zh-TW]. */
export const categoryStrings: LocaleTable = {
  title: ["Categories", "分类", "分類"],
  description: [
    "Add your own categories next to the built-in ones. The AI files voice and text entries into them too.",
    "在内置分类之外添加你自己的分类。语音和文字记账时，AI 也会用它们来分类。",
    "在內建分類之外新增你自己的分類。語音和文字記帳時，AI 也會用它們來分類。",
  ],
  expense: ["Expense", "支出", "支出"],
  income: ["Income", "收入", "收入"],
  search: ["Search categories", "搜索分类", "搜尋分類"],
  add: ["Add category", "添加分类", "新增分類"],
  yours: ["Your categories", "我的分类", "我的分類"],
  builtIn: ["Built-in", "内置", "內建"],
  builtInHint: [
    "Built-in categories are shared and can't be changed. Add your own for anything they don't cover.",
    "内置分类为所有人共用，无法修改。没有合适的，就添加你自己的分类。",
    "內建分類為所有人共用，無法修改。沒有合適的，就新增你自己的分類。",
  ],
  loading: ["Loading categories…", "正在加载分类…", "正在載入分類…"],
  emptyTitle: ["No categories of your own yet", "还没有自己的分类", "還沒有自己的分類"],
  emptyHint: [
    "Add one for spending the built-in categories don't cover, like coffee or pets.",
    "为内置分类没有覆盖的开销添加一个，比如咖啡或宠物。",
    "為內建分類沒有涵蓋的開銷新增一個，例如咖啡或寵物。",
  ],
  noMatchTitle: ["No matching categories", "没有符合的分类", "沒有符合的分類"],
  noMatchHint: ["Try another word.", "换个关键词试试。", "換個關鍵字試試。"],
  usage_zero: ["Not used yet", "尚未使用", "尚未使用"],
  usage_one: ["{{count}} transaction", "{{count}} 笔交易", "{{count}} 筆交易"],
  usage_other: ["{{count}} transactions", "{{count}} 笔交易", "{{count}} 筆交易"],
  recurringUsage_one: ["{{count}} recurring", "{{count}} 个定期", "{{count}} 個定期"],
  recurringUsage_other: ["{{count}} recurring", "{{count}} 个定期", "{{count}} 個定期"],
  budgetUsage_one: ["{{count}} budget", "{{count}} 个预算", "{{count}} 個預算"],
  budgetUsage_other: ["{{count}} budgets", "{{count}} 个预算", "{{count}} 個預算"],
  refreshFailed: ["Couldn't refresh categories", "无法刷新分类", "無法重新整理分類"],
  editLabel: ["Edit {{name}}", "编辑 {{name}}", "編輯 {{name}}"],
  removeLabel: ["Delete {{name}}", "删除 {{name}}", "刪除 {{name}}"],

  form: {
    createTitle: ["New category", "新建分类", "新增分類"],
    editTitle: ["Edit category", "编辑分类", "編輯分類"],
    name: ["Name", "名称", "名稱"],
    namePlaceholder: ["e.g. Coffee", "例如：咖啡", "例如：咖啡"],
    nameRequired: ["Enter a name.", "请输入名称。", "請輸入名稱。"],
    nameTaken: [
      "You already have a category with this name.",
      "你已经有同名的分类了。",
      "你已經有同名的分類了。",
    ],
    descriptionLabel: ["Description (optional)", "描述（可选）", "描述（選填）"],
    descriptionPlaceholder: ["e.g. Cafés, bubble tea, coffee beans", "例如：咖啡馆、奶茶、咖啡豆", "例如：咖啡廳、手搖飲、咖啡豆"],
    descriptionHint: [
      "The AI reads this to decide when to use the category, so list what belongs in it.",
      "AI 会根据这段描述决定何时使用该分类，写下属于它的内容即可。",
      "AI 會根據這段描述決定何時使用該分類，寫下屬於它的內容即可。",
    ],
    type: ["Type", "类型", "類型"],
    typeLocked: [
      "This category is in use, so it can't switch between expense and income.",
      "该分类已在使用中，无法在支出和收入之间切换。",
      "此分類已在使用中，無法在支出和收入之間切換。",
    ],
    icon: ["Icon", "图标", "圖示"],
    color: ["Colour", "颜色", "顏色"],
    preview: ["Preview", "预览", "預覽"],
    create: ["Add category", "添加分类", "新增分類"],
    save: ["Save", "保存", "儲存"],
    saving: ["Saving…", "正在保存…", "正在儲存…"],
  },

  deleteDialog: {
    title: ["Delete category", "删除分类", "刪除分類"],
    unused: [
      "Delete “{{name}}”? This can't be undone.",
      "删除「{{name}}」？此操作无法撤销。",
      "刪除「{{name}}」？此操作無法復原。",
    ],
    inUse: [
      "“{{name}}” is used by {{usage}}. Choose where they go; budgets for it move too.",
      "「{{name}}」正被 {{usage}} 使用。请选择要把它们移到哪个分类，相关预算也会一起移动。",
      "「{{name}}」正被 {{usage}} 使用。請選擇要把它們移到哪個分類，相關預算也會一起移動。",
    ],
    moveTo: ["Move them to", "移到", "移到"],
    confirm: ["Move and delete", "移动并删除", "移動並刪除"],
  },

  toast: {
    created: ["Added “{{name}}”", "已添加「{{name}}」", "已新增「{{name}}」"],
    updated: ["Saved “{{name}}”", "已保存「{{name}}」", "已儲存「{{name}}」"],
    deleted: ["Deleted “{{name}}”", "已删除「{{name}}」", "已刪除「{{name}}」"],
    movedAndDeleted: [
      "Deleted “{{name}}” and moved its records to “{{target}}”",
      "已删除「{{name}}」，记录已移到「{{target}}」",
      "已刪除「{{name}}」，紀錄已移到「{{target}}」",
    ],
    createFailed: ["Couldn't add the category", "无法添加分类", "無法新增分類"],
    updateFailed: ["Couldn't save the category", "无法保存分类", "無法儲存分類"],
    deleteFailed: ["Couldn't delete the category", "无法删除分类", "無法刪除分類"],
  },
};
