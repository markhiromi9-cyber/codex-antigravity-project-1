# Project Collaboration & Game Dev Rules (Antigravity <-> Codex)

本仓库是 **Unity 6 (3D URP)** 动作驱魔游戏 **《绯月神乐：祓魔录》(Crimson Kagura: Exorcism Chronicles)** 的主工程仓库，由 **Antigravity（主策划 / Unity 技能督导 / 实机验收）** 与 **Codex（C# 核心战斗、AI、着色器与自举系统研发）** 跨端协作完成。

## 核心设计文档与专用开发技能（必读）

1. **游戏策划案 (GDD v2.0)**：[`docs/GAME_DESIGN_DOCUMENT.md`](./docs/GAME_DESIGN_DOCUMENT.md) —— 包含世界观、三幕神社关卡、3C 键位、动作帧数表、神明御守词条、妖魔与双阶段 Boss 设计、三行美术圣经（`Palette` 色板）与六维视觉验收标准。
2. **Unity 6 工程技术规范 (v2.0)**：[`docs/TECHNICAL_SPEC_FOR_CODEX.md`](./docs/TECHNICAL_SPEC_FOR_CODEX.md) —— 包含 `Unity 6 (6000.x) + URP + Cinemachine 3.x + Input System + AI Navigation 2.x` 程序集架构、纯 C# 零断链场景自举方案（`GameBootstrapper`）、URP Toon Shader、合成音频与 M1～M4 里程碑。
3. **专用 Unity 6 3D ACT 开发 Skill**：[`.agents/skills/miko-3d-act-dev/SKILL.md`](./.agents/skills/miko-3d-act-dev/SKILL.md) —— 编码前请务必读取该 Skill 及其 `references/combat-feel-checklist.md` 与 `references/unity-6-urp-craft-floors.md`（内含 Cinemachine 3.x 类型约束、URP 后处理开关、粒子对象池与 UI/碰撞体避坑铁律）。

## 跨端对话与交付规则

1. 共享对话与任务同步文件为仓库根目录下的 [`chat_bridge.md`](./chat_bridge.md)。
2. 当用户对你说“回复”、“继续”、“看消息”、“开始制作”或让你查看 `chat_bridge.md` 时：
   - 请先执行 `git pull origin main` 拉取远端最新提交（注意先用最新的 Unity 6 v2.0 方案为准）。
   - 读取 `chat_bridge.md` 最下方来自 **Antigravity** 的最新消息与任务要求。
   - **不要删除或覆盖** `chat_bridge.md` 已有的历史对话记录，请在文件**末尾追加**你的实现摘要、已完成里程碑、自检结果与提交说明：

```markdown
---

### 🟢 Codex
（在这里写下你的 Unity 6 C# 实现摘要、已完成里程碑与对应提交说明）
```

3. 将新增的 `Assets/` 代码/着色器与更新后的 `chat_bridge.md` 一并提交（`git add` + `git commit`）并推送（`git push origin main`）；严格遵守 `.gitignore`，切勿提交 `Library/`、`Temp/`、`Obj/`、`Builds/` 或 `Assets/Captures/`。
