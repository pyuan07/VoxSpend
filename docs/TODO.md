# VoxSpend TODO

更新日期：2026-11-20

状态说明：`[ ]` 未开始 · `[~]` 进行中 · `[x]` 完成

---

## 0. 紧急（先做）

- [ ] **轮换 FixerIO API Key** — `VoxSpend.WebApi/appsettings.Production.json` 里写死了真实 key，已进 git。
      去 FixerIO 后台换新 key，改成 `${FIXERIO_API_KEY}` 环境变量。旧 key 在 git 历史里仍然可见。
- [ ] commit 当前分支的 UI / Logo 改动，避免和后面的大改动冲突。

## 1. 优化 Prompt + JSON 结构 + 评估集  ← **大部分完成（未 commit）**

新代码在 `VoxSpend.Core/Services/TransactionExtraction/`，旧的 `AiTransactionPrompts.cs` 已删除。

- [x] 类别从数据库读取，按请求动态生成 prompt。
- [x] 用户的账户列表放进 prompt，AI 可以识别"用信用卡 / 现金付的"。
- [x] 没有账户时直接报错，不再 fallback 到 `AccountId = 1`。
- [x] 前端传用户时区（`timeZone`），后端按用户的"今天"算日期；旧版 App 没传时仍用 UTC+8。
- [x] 让 AI 识别外币（"20 USD"），没提到就用用户默认货币。
- [x] 单笔 / 多笔 prompt 合并成一个；多语言日期例子改为后端算好的参考日期，prompt 短很多。
- [x] AI 输出加 `sourceText`、`confidence`；AI 返回的类别 / 账户不合法时自动纠正；JSON 无效时重试一次。
- [x] 新接口 `POST /voice/text-to-transaction`（打字记账）。
- [x] **评估集**：`VoxSpend.Tests/AiEval/eval-cases.json`（21 个 case：中 / 英 / 混合语言、一句多笔、日期、账户、外币、无交易、转账）。
      执行：`$env:OPENROUTER_API_KEY="..."; dotnet test VoxSpend.Tests --filter "Category=AiEval"`，可用 `AI_EVAL_MODEL` 换模型。
      输出：通过率、笔数准确率、各字段准确率（金额 / 类型 / 类别 / 日期 / 账户 / 货币）、平均延迟，并存 JSON 报告。
- [ ] 用真实模型跑第一次评估，记下基准分数，根据失败的 case 调整 prompt。
- [ ] 前端显示 `confidence`（不确定的项目高亮），并入第 3 项一起做。
- [ ] 评估报告加上 token 用量 / 成本。

## 2. 多 AI 来源  ← **代码完成（PR 待合并）**

- [x] `IAiServiceProvider`（`VoxSpend.Core/Services/Ai/AiServiceProvider.cs`）：`AiSettings:DefaultProvider` 选默认，
      `voice-to-transaction`（query `aiProvider`）和 `text-to-transaction`（body `aiProvider`）可按请求切换；
      `GET /voice/ai-providers` 列出已配置的来源。没配 key 的来源不能选（返回 400，启动时不会崩）。
- [x] 正式 API：OpenAI（`AiSettings:OpenAI`）、Anthropic（`AiSettings:Anthropic`）、Gemini（`AiSettings:Gemini`），
      加上 OpenRouter（任何模型名）。key 只从配置 / 环境变量读（如 `AiSettings__Anthropic__ApiKey`）。
      prompt、JSON 解析和重试共用一套（`BaseAiService` + `TransactionExtractor`）。
- [x] 按请求换模型（`aiModel`）默认关闭，`AiSettings:AllowRequestModelOverride=true` 才开（避免用户自选贵模型）。
- [x] 评估集可选来源：`$env:AI_EVAL_PROVIDER="anthropic"; $env:ANTHROPIC_API_KEY="..."; $env:AI_EVAL_MODEL="..."`。
- [x] 删除没用的 DeepSeek / GitHubDeepSeek 服务、`IOpenRouterService` 和 OpenRouter 里没用的串流 / 工具 / 图片代码，
      以及 `Azure.AI.Inference` 套件。
- 不做：用 Google Antigravity / Codex / Claude Code 个人开发订阅给 App 用户提供服务（违反条款，有封号风险）。
- [ ] 默认模型 `deepseek/deepseek-r1:free` 是免费额度，速度和稳定性不适合正式环境。用评估集比较各来源 / 模型，挑一个又快又准的，
      再改 `AiSettings:DefaultProvider` 和 `ModelName`（代码里的默认模型名也要用真实 API 确认一次）。
- [ ] 前端还没有选来源的 UI（目前只能通过 API 参数选）。

## 3. 新增交易体验（UI/UX）  ← **代码完成，未在浏览器实测（未 commit）**

新弹窗在 `voxspend.client/src/components/transactions/TransactionModal/`（`QuickEntry`、`DraftCard`、`drafts.ts`），
旧的 `VoiceRecorder`、`PendingTransactionsList`、`TransactionFooter` 已删除。

- [x] 一句多笔：每笔一张卡片，金额 / 描述 / 类别 / 账户 / 日期 / 货币都能直接改，一键"保存（N）"。
- [x] 不用确认 ID：类别、账户是下拉选单；AI `confidence < 0.7` 的卡片标黄并显示原句，改过就取消标记。
- [x] 手机：底部抽屉，输入框在拇指位置，按住麦克风说话（短按 = 开始 / 结束）。
      电脑：居中弹窗，自动聚焦输入框，Enter 添加、Ctrl/⌘+Enter 全部保存。
- [x] 打字输入：同一个输入框，走 `POST /voice/text-to-transaction`。
- [x] 关闭时有未保存的交易会先确认；保存失败时卡片保留，不会丢。
- [ ] 在浏览器 / 手机上实测（需要后端 + DB；本机浏览器不信任 Vite 的 https 自签证书）。
- [ ] 旧录音界面的"选麦克风 / 选语言 / 回放调试"已拿掉，需要的话再加回来。

## 4. 新功能（先做前 3 个）

- [x] 预算：按类别设每月上限，用到 80% / 100% 提醒
- [x] 统计报表：类别饼图、每月趋势、收支对比
- [x] 定期交易 / 订阅：已有代码，关掉了（`FeatureFlags:EnableRecurringTransactions`），打开并完善
- [ ] 储蓄目标
- [ ] 账单提醒
- [ ] 标签 + 全文搜索
- [ ] 拍收据识别（OCR）
- [ ] 导入 CSV / 银行账单
- [ ] AI 月度小结（"本月餐饮比上月多 30%"）

## 5. AI 用一句话查数据（Text-to-SQL）  ← **代码完成（PR 待合并）**

- [x] 用户问一句话 → AI 查询 → 用自然语言回答（附表格 / 柱状图）。页面：「问一问」（`/assistant`）。
- [x] 安全：采用下面更安全的方案，AI **不写 SQL**，所以不需要只读 DB 账号 / RLS。
      查询只按当前登录用户过滤；有查询超时、行数上限（最多 50 行）、工具调用上限（4 次）；记录每次工具调用（只记工具名和参数名，不记参数值、问题、回答或数据）。
- [x] 更安全的方案：AI 只调用固定的只读查询工具（总额、按类别 / 账户汇总、最大几笔、两个时间段对比、按条件列出交易），不直接写 SQL。

## 6. 代码整理和简化

- [ ] 删掉没用的注释、重复的 `<summary>`、死代码（例如没在用的 DeepSeek / GitHubDeepSeek 服务）。
- [ ] 改成好懂的变量和方法名称。
- [ ] 检查项目结构：前端目录、后端各层的职责。
- [ ] 每做完一块就顺手整理，不留到最后一次性大改。

## 7. 其他建议要做的

- [x] **测试进 CI**：`VoxSpend.Tests` 不在 sln 里，CI 也没跑测试。加进去，评估集才有意义。
- [x] **Repair stale tests**：5 个测试文件跟不上代码已编译不过，暂时在 `VoxSpend.Tests.csproj` 里排除了
      （SimplifiedTransferController、CurrencyController、AuthService、CurrencyServiceCache、TransactionService）。
      另外 `AuthControllerTests.Login_WithValidCredentials_ReturnsOkResult` 原本就失败。
      `RateLimitOptionsTests` 已从 xUnit 改成 NUnit。
- [x] **Refresh token 存在内存**：重启服务器所有人都会被登出，也无法多台扩展。改存 DB 或 Redis。（已改存 PostgreSQL `RefreshTokens` 表，只存哈希，带轮换和重用检测）
- [ ] **AI 成本 / 滥用控制**：每个用户每天的 AI 调用次数上限，记录 token 用量。
- [ ] **隐私**：用户可以导出全部数据、删除账号；语音文件处理完就删。
- [x] **错误监控**：接 Sentry 或 Application Insights，前后端都要。（已接 Sentry，未配置 DSN 时完全关闭）
- [ ] **界面多语言**：中文 / 英文切换（AI 已经支持多语言，界面还没有）。
- [ ] **离线记账**（手机）：没网时先存在本地，有网再同步。
- [x] **E2E 测试**：Playwright 跑注册、登录、语音新增交易等关键流程。（`voxspend.client/e2e/`，桌面 + 手机视口；AI 步骤在网络层 mock，录音本身未覆盖；CI 见 `.github/workflows/e2e.yml`）

---

## 建议顺序

0 紧急 → 1 Prompt + 评估集 → 2 多 AI 来源 → 3 新增交易 UI → 4 预算 / 报表 / 定期交易 → 5 Text-to-SQL → 7 其他；6 代码整理贯穿全程。
