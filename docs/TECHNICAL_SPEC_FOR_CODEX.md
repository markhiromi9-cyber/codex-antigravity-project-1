# 《绯月神乐：祓魔录》— Codex 工程架构与执行规范 (Technical Specification)

> **面向对象**：Codex（主程研发 Agent） & Antigravity（架构协同 / 实机验收 Agent）  
> **关联策划案**：请结合 [`docs/GAME_DESIGN_DOCUMENT.md`](./GAME_DESIGN_DOCUMENT.md) 中的完整数值、帧数表与关卡设计进行开发。

---

## 1. 技术选型与为什么采用此架构

为了让 Codex 能够在无需人工打开闭源图形编辑器点选拖拽的前提下，**100% 通过代码独立完成编译、自动化测试与高品质 3D 实机交付**，本项目采用现代 Web 3D 动作游戏工程栈：

- **构建与语言**：`Vite` + `TypeScript 5.x`（开启 `strict: true`）
- **3D 渲染与后处理**：`three`（Three.js）+ `EffectComposer` / `UnrealBloomPass`（用于表现刀光弧线、灵符金芒、鬼火、石灯笼与绯月辉光）
- **物理与空间判定**：自研轻量级确定性 3D 战斗碰撞体库（胶囊体移动滑墙、扇形圆柱近战判定 `SectorHitbox`、球体/射线弹道检测）——避免重型外部 WASM 物理引擎在自动化测试和极速顿帧/双时间流速（魔女时间）控制下的同步复杂度
- **音频系统**：基于原生 `Web Audio API` 封装的零依赖程序化合成器（`ProceduralAudioEngine`），首次交互解锁 `AudioContext`，合成刀风、太鼓重击、神乐铃弹反和弦、见切时停声与都节音阶（In-Sen）动态背景乐
- **UI 层**：高性能 HTML/CSS 覆盖层（和风朱砂/苍蓝/金箔视觉风格），通过响应式状态订阅驱动，避免每帧无差别重建 DOM
- **自动化测试**：`Vitest` 针对纯逻辑模拟层（`src/sim/`）编写确定性单元测试

---

## 2. 核心工程目录结构

请在仓库根目录下直接搭建项目（保留根目录已有的 `AGENTS.md`、`chat_bridge.md`、`docs/` 与 `.agents/`）：

```text
.
├── AGENTS.md                        # 跨 Agent 协作协议与项目开发守则
├── chat_bridge.md                   # Antigravity <-> Codex 对话与联调面板
├── docs/
│   ├── GAME_DESIGN_DOCUMENT.md      # 完整游戏策划案 (GDD)
│   └── TECHNICAL_SPEC_FOR_CODEX.md  # 本工程技术规范
├── .agents/
│   └── skills/
│       └── miko-3d-act-dev/         # 仓库级 3D ACT 游戏开发专用 Skill
├── index.html                       # 游戏入口与 HUD 挂载根节点
├── package.json
├── tsconfig.json
├── vite.config.ts
├── public/
│   └── assets/models/               # 可选外部 .glb 模型目录（支持无缝覆盖程序化模型）
├── src/
│   ├── main.ts                      # 启动引导、主循环、输入绑定与调试钩子挂载
│   ├── config/
│   │   ├── combatData.ts            # 严格对应 GDD 第 4 章的招式帧数表与属性常量
│   │   ├── enemyData.ts             # 3 类妖魔 + 双阶段 Boss 数值与招式配置
│   │   └── blessingData.ts          # 6 种神明御守词条定义
│   ├── sim/                         # 【纯逻辑层：严禁直接引用 Three.js WebGL 或 DOM】
│   │   ├── WorldState.ts            # 完整世界状态（支持双时间缩放：playerDt vs worldDt）
│   │   ├── InputBuffer.ts           # 180ms 预输入缓冲队列
│   │   ├── PlayerController.ts      # 巫女状态机（Idle/Move/Combo1-4/Ofuda/Dash/Parry/Finisher/Ult）
│   │   ├── CombatResolver.ts        # 扇形/球形命中判定、顿帧 Hitstop、弹反/见切窗口结算、5层灵符雷爆
│   │   ├── AttackTokenManager.ts    # 同屏敌人近战攻击令牌调度器（防止无序围殴）
│   │   ├── enemies/                 # OnibiWisp, Ashigaru, HannyaRonin, BossYamata 状态机
│   │   ├── LevelDirector.ts         # 三幕区域推进、结界石净化进度、波次刷怪与御守三选一触发
│   │   └── ScoreTracker.ts          # 连击风格评级 (D~SS) 与通关 S/A/B/C 结算算法
│   ├── render/                      # 【表现渲染层：订阅 WorldState 驱动 Three.js】
│   │   ├── SceneManager.ts          # WebGLRenderer, ACESFilmic 色调映射, UnrealBloomPass, 夜雾灯光
│   │   ├── CameraRig.ts             # 第三人称弹簧臂防穿墙、锁定构图偏置、Trauma 震屏与动态 FOV
│   │   ├── AssetRegistry.ts         # 优先尝试加载 public/assets/models/*.glb，自动回退程序化模型
│   │   ├── rigs/
│   │   │   ├── MikoProceduralRig.ts # 多关节层级巫女模型（黑发姬发式、白小袖、绯袴、御币纸垂）与程序化动作插值
│   │   │   └── YokaiProceduralRigs.ts # 鬼火、足轻武士、般若侍、八岐绯怨巨型 Boss 层级骨骼模型
│   │   ├── environment/
│   │   │   └── ShrineBuilder.ts     # 千本鸟居、石灯笼点光源、镇社结界石、绯樱本殿、巨型血月与枯樱
│   │   └── vfx/
│   │       ├── SlashTrailMesh.ts    # 动态顶点环缓冲御币 3D 刀光丝带网格
│   │       ├── ParticleSystem.ts    # 樱吹雪、受击灵火飞溅、五层封印环绕符纸、弹反金芒十字星、红光「危」字标记
│   │       └── AfterimagePool.ts    # 净眼见切触发时的巫女半透明苍蓝/绯色残影池
│   ├── audio/
│   │   └── ProceduralAudioEngine.ts # Web Audio 合成音效与动态都节音阶鼓点/古琴背景音
│   └── ui/
│       ├── HudController.ts         # 血条残影、灵力勾玉槽、锁定环、Boss 血条与架势条、连击评价
│       └── OverlayScreens.ts        # 标题开始页、御守三选一卡片弹窗、暂停键位提示、通关结算页
└── tests/
    ├── combat.test.ts               # 测试连段衔接、预输入缓冲、精准弹反窗口、净眼见切时停、5层灵符引爆
    ├── enemyAi.test.ts              # 测试攻击令牌上限、鬼火反弹、Boss 50% HP 转二阶段
    └── levelFlow.test.ts            # 测试一区 -> 二区结界石 -> 御守选择 -> 三区 Boss 通关结算闭环
```

---

## 3. 关键核心算法实现要求（必读细节）

### 3.1 双时间流速（净眼见切 Witch Time）与顿帧（Hitstop）更新管线
主循环采用固定步长累加器（如 `FIXED_STEP = 1 / 120` 或限制最大帧间隔 `min(dt, 0.05)`）：
```ts
// 1. 若 hitstopTimer > 0：递减 hitstopTimer，冻结角色与敌人动作状态机推进，但允许相机抖动、粒子消散与预输入缓冲记录！
// 2. 若 witchTimeTimer > 0：
//    playerDt = rawDt * 1.0;        // 巫女保持 100% 正常高速行动
//    worldDt  = rawDt * 0.30;       // 所有妖魔动作、敌方弹幕飞行速度降为 30%
//    否则 playerDt = worldDt = rawDt;
```

### 3.2 近战扇形命中与防重复结算
- 每次进入新的攻击段（`atk_light_1` ~ `atk_light_4`），初始化一个 `hitEntityIds = new Set<string>()`（多段伤害招式如 `atk_light_3` 按命中波次重置 `Set`），保证单次挥砍对同一敌人只结算一次伤害与一次顿帧。
- **扇形判定公式**：检查目标水平距离 `dist <= range + target.radius`，且 `dot(playerForwardXZ, dirToTargetXZ) >= Math.cos(halfAngleRad)`。
- **软吸附（Soft Homing）**：按下攻击进入 `Startup` 时，若锁定目标或前方 `6m` 内存在敌人且距离在 `[1.4m, 3.8m]` 之间，自动将角色朝向对齐目标并赋予短促前移初速度，杜绝动作游戏最忌讳的“原地挥空感”。

### 3.3 金光弹反 vs 红光危招的判定优先级
当敌方攻击命中巫女时，按以下严格顺序判定：
1. 若巫女处于处决/奥义无敌态 -> **完全免疫**。
2. 若该招式为**可弹反招式（`parryable: true`）**且巫女处于 `def_parry` 的前 `160ms`（持有【天照之八咫镜】时为 `220ms`）窗口 -> **触发「神镜返」**：巫女零伤、敌方承受高额破势伤害并进入受挫硬直（飞行道具则反转速度向量、`owner = 'player'`、伤害翻倍射回发射者！）。
3. 若巫女处于闪避无敌帧（`dashIFrameTimer > 0`）：
   - 若此时距离闪避按下不超过 `180ms` -> **触发「净眼见切」**：激活 `witchTimeTimer = 1.8s`，生成巫女残像，回复灵力与体力，播放时停音效！
   - 否则 -> 普通无敌闪避躲过伤害。
4. 若巫女按住普通格挡（`blocking: true`）且敌招**非红光危招（`unblockable === false`）** -> 减免 `70%` 伤害并扣除体力。
5. 否则 -> 巫女受击扣血、连击风格评级降级、给予 `250ms` 短暂受击保护帧防止多段瞬秒。

### 3.4 自动化实机验收钩子 (`window.__GAME_DEBUG__`)
为了方便 Antigravity 在本机启动开发服务器并用浏览器工具进行自动化验证与联调，请在 `src/main.ts` 中暴露只读/调试接口：
```ts
declare global {
  interface Window {
    __GAME_DEBUG__?: {
      getStateSummary: () => {
        phase: 'title' | 'playing' | 'blessing_select' | 'victory' | 'defeat' | 'paused';
        zone: 1 | 2 | 3;
        playerHp: number;
        playerSpirit: number;
        witchTimeActive: boolean;
        enemyCount: number;
        bossPhase: 0 | 1 | 2;
        fps: number;
      };
      startNewRun: () => void;
      warpToZone: (zone: 1 | 2 | 3) => void;
      grantFullSpirit: () => void;
    };
  }
}
```

---

## 4. 分阶段开发里程碑 (Milestones for Codex)

建议 Codex 按以下 **4 个清晰里程碑**推进（可以一次性连续完成全部里程碑并提交，若体量较大也可按里程碑分批提交并在 `chat_bridge.md` 同步进度）：

### Milestone 1：工程底座 + 3C 操控 + 巫女核心战斗闭环
- 初始化 `Vite + TypeScript + Three.js + Vitest` 工程。
- 实现巫女层级程序化模型与动画、弹簧臂防穿墙相机、目标硬锁定系统。
- 完整实现 4 段御币连击（含 3D 刀光丝带网格）、急射/蓄力灵符、5 层封印雷爆、精准弹反「神镜返」、极限闪避「净眼见切」、破魔处决与 `R` 键奥义。
- 通过 `tests/combat.test.ts` 全部核心机制单测。

### Milestone 2：妖魔生态 AI + 危招预警 + 程序化音效
- 实现「怨灵鬼火（含弹幕反弹）」、「秽骸足轻」、「咒缚般若侍」及 `AttackTokenManager`。
- 实现金光星芒（可弹反）与红色汉字「危」（不可防御）3D 头顶预警特效、受击闪白与架势破势条。
- 接入 `ProceduralAudioEngine` 合成全套战斗音效与动态和风背景乐。

### Milestone 3：三幕神社箱庭关卡 + 御守三选一 + 双阶段祟神 Boss
- 构建一区「千本鸟居参道」、二区「秽雾石灯庭院（3 座镇社结界石守护战）」、三区「绯樱本殿祭坛」3D 场景与过场结界门。
- 实现 6 种「神明御守」局内三选一强化卡片与实际战斗词条生效逻辑。
- 实现镇关 Boss **「祟神·八岐绯怨」** 完整 P1/P2 招式池、50% 血量红月狂化演出与通关樱吹雪天晴演出。

### Milestone 4：和风 HUD 打磨 + 结算评级 + 构建验证
- 完善左上状态栏、右侧 `D~SS` 连击风格表、Boss 专用顶部血条、标题画面、操作指引与 `S/A/B/C` 通关结算页。
- 挂载 `window.__GAME_DEBUG__` 接口。
- 确保执行 `npm test` 全部通过、`npm run build` 零类型错误与零打包报错。
