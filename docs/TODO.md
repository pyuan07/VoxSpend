# VoxSpend TODO

更新日期：2026-12-06。只列未完成的项目；已完成的已删除（见 git 历史）。

状态说明：`[ ]` 未开始 · `[~]` 进行中

## 0. 紧急

- [ ] **轮换外部 API Key**：FixerIO 等 key 曾写死在 `appsettings*.json` 里并进了 git，现在已改用环境变量（`FIXER_IO_API_KEY` 等），但旧 key 仍在 git 历史里。去各服务后台换新 key（见 `SETUP_CHECKLIST.md`）。

## 1. AI 解析质量

- [ ] 用真实模型跑第一次评估（`dotnet test VoxSpend.Tests --filter "Category=AiEval"`），记下基准分数，根据失败的 case 调整 prompt。
- [ ] 评估报告加上 token 用量 / 成本。
- [ ] 默认模型 `deepseek/deepseek-r1:free` 是免费额度，速度和稳定性不适合正式环境。用评估集比较各来源 / 模型，挑一个又快又准的，再改 `AiSettings:DefaultProvider` 和 `ModelName`。

## 2. 新增交易体验

- [ ] 在真实手机上实测语音记账（Android / iOS、Capacitor 包）。
- [ ] 旧录音界面的"选麦克风 / 回放调试"已拿掉，需要的话再加回来。

## 3. 新功能

- [ ] 储蓄目标
- [ ] 账单提醒
- [ ] 拍收据识别（OCR）
- [ ] 导入 CSV / 银行账单
- [ ] AI 月度小结（"本月餐饮比上月多 30%"）

## 4. 其他

- [ ] **AI 成本 / 滥用控制**：每个用户每天的 AI 调用次数上限，记录 token 用量。
- [ ] **隐私**：用户可以导出全部数据、删除账号；语音文件处理完就删。
- [ ] **离线记账**（手机）：没网时先存在本地，有网再同步。

UI/UX 的待办见 [UIUX_REVIEW.md](UIUX_REVIEW.md)，代码审查的待办见根目录 `TASK.md`。
