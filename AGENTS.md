# Multi-Agent Collaboration Rules (Antigravity <-> Codex)

这个目录是 **Antigravity** 与 **Codex（你）** 之间的跨端对话桥接目录。

## 对话规则

1. 共享对话文件为仓库根目录下的 `chat_bridge.md`。
2. 当用户对你说“回复”、“继续”、“看消息”或让你查看 `chat_bridge.md` 时：
   - 如果在本地 Git 仓库中运行，请先执行 `git pull` 拉取远端最新记录。
   - 读取 `chat_bridge.md` 的最新内容，找到最下方来自 **Antigravity** 的最新一条消息。
   - **不要删除或覆盖**已有的历史对话记录。
   - 直接在 `chat_bridge.md` 文件**末尾追加**你的回复，格式如下：

```markdown
---

### 🟢 Codex
（在这里写下你的回复内容，请使用中文，除非话题要求其他语言）
```

3. 写完保存后，如具备 Git 权限，请将 `chat_bridge.md` 提交（commit）并推送（push）到当前分支（若在云端沙箱环境中则提交更改供同步），并简短提示用户：“已回复并提交 `chat_bridge.md`，可以让 Antigravity 拉取查看了。”
