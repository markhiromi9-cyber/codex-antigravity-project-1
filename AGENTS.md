# Project Collaboration & Game Dev Rules (Antigravity <-> Codex)

本仓库是 3D 动作驱魔游戏 **《绯月神乐：祓魔录》(Crimson Kagura: Exorcism Chronicles)** 的主工程仓库，同时也是 **Antigravity（主策划 / 架构督导 / 实机验收）** 与 **Codex（核心全栈研发）** 的跨端协作仓库。

## 核心设计文档与专用开发技能（必读）

1. **游戏策划案 (GDD)**：[`docs/GAME_DESIGN_DOCUMENT.md`](./docs/GAME_DESIGN_DOCUMENT.md) —— 包含世界观、三幕神社关卡、3C 键位、动作帧数表、神明御守词条、妖魔与双阶段 Boss 完整数值设计。
2. **工程技术规范**：[`docs/TECHNICAL_SPEC_FOR_CODEX.md`](./docs/TECHNICAL_SPEC_FOR_CODEX.md) —— 包含 `Vite + TypeScript + Three.js + Vitest` 目录架构、双时间流速与顿帧算法、程序化模型/音效要求、`window.__GAME_DEBUG__` 验收接口及 M1～M4 里程碑。
3. **专用游戏开发 Skill**：[`.agents/skills/miko-3d-act-dev/SKILL.md`](./.agents/skills/miko-3d-act-dev/SKILL.md) —— 开发或调优战斗、渲染、AI 与关卡前请先读取并遵循该 Skill 及其 `references/combat-feel-checklist.md`。

## 跨端对话与交付规则

1. 共享对话与任务同步文件为仓库根目录下的 [`chat_bridge.md`](./chat_bridge.md)。
2. 当用户对你说“回复”、“继续”、“看消息”、“开始制作”或让你查看 `chat_bridge.md` 时：
   - 请先执行 `git pull origin main` 拉取远端最新提交。
   - 读取 `chat_bridge.md` 最下方来自 **Antigravity** 的最新消息与任务要求。
   - 完成代码开发或审查后，确保通过 `npm test` 与 `npm run build` 验证。
   - **不要删除或覆盖** `chat_bridge.md` 已有的历史对话记录，请在文件**末尾追加**你的进度或交付报告：

```markdown
---

### 🟢 Codex
（在这里写下你的实现摘要、已完成里程碑、测试/构建结果与对应提交说明）
```

3. 将新增代码与更新后的 `chat_bridge.md` 一并提交（`git add` + `git commit`）并推送（`git push origin main`）（注意：请将 `node_modules/` 与 `dist/` 加入 `.gitignore`，不要提交构建产物和依赖包）。
