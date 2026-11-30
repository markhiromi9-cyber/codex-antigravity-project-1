# 《绯月神乐：祓魔录》— Unity 6 (3D URP) 工程架构与 Codex 执行规范

> **文档版本**：v2.0（基于 Unity 官方插件 `using-unity` / `craft-game-floors` / `camera-rigs` / `toon-shading` / `scene-lighting` / `character-motion` / `game-feel` / `vfx` / `game-audio` / `game-shell` / `initialize-ai-navigation` 规范编制）  
> **面向对象**：Codex（C# 核心与工程构建研发 Agent） & Antigravity（主策划 / Unity CLI 联调与视觉评分验收 Agent）  
> **关联策划案**：[`docs/GAME_DESIGN_DOCUMENT.md`](./GAME_DESIGN_DOCUMENT.md)

---

## 1. 核心架构设计原则：纯 C# 自举（Zero-Broken-YAML）+ 纯逻辑可测

在跨端 Git 协作开发 Unity 6 项目时，手写复杂的 `.unity` 场景或 `.prefab` YAML 极易引发 GUID 断链与序列化损坏。因此，本工程采用 **“标准 Unity 6 目录结构 + 纯代码运行时/编辑器一键自举（Code-Driven Bootstrap）+ 核心战斗纯 C# 程序集隔离”** 架构：

1. **`CrimsonKagura.Core`（纯 C# 无引擎强耦合战斗内核，`Assets/Scripts/Core/`）**：
   - 封装招式帧数表（`Startup / Active / Recovery`）、`180ms` 预输入缓冲（`InputBuffer`）、双时间流速（`playerDt` vs `worldDt` 净眼见切 `0.3x`）、顿帧（`Hitstop`）、5 层灵符雷爆结算、6 种神明御守增益、同屏攻击令牌调度器（`AttackTokenManager`）与 `S/A/B/C` 评分器。
   - 配套完整的 **NUnit EditMode 单元测试**（`Assets/Tests/EditMode/`），既可在 Unity Test Runner 运行，也可通过标准 `.NET` 分析器静态校验。
2. **`CrimsonKagura.Runtime`（Unity 6 URP 表现与交互层，`Assets/Scripts/Runtime/`）**：
   - 通过 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` 入口 `GameBootstrapper.cs`：若当前打开的是空白/默认场景，**自动在运行时完整构建三幕神社舞台、URP 全局后处理 Volume、Cinemachine 3.x 第三人称锁定相机、巫女与妖魔复合几何体角色模型（或优先加载 `Resources/Models/` 下的外部预制体/FBX/GLB）、动态网格刀光丝带、对象池粒子特效、`AudioClip.Create` 合成音效引擎以及和风 HUD 外壳**！
   - 这意味着用户或验收 Agent 只需在任意 Unity 6 (3D URP) 编辑器中打开本工程按下 **Play**，**无需任何手工拖拽配置即可直接体验完整的 3D ACT 游戏**！
3. **`CrimsonKagura.Editor`（编辑器辅助生成层，`Assets/Scripts/Editor/`）**：
   - 提供菜单项 `CrimsonKagura -> Setup Project & Bake Shrine Scene`，支持一键导入 TMP 基础资源、烘焙 `NavMeshSurface`、生成可持久化的 `.mat` / `.asset` / `MainShrine.unity` 场景并保存。

---

## 2. Unity 6 关键包版本与避坑铁律（源自官方 Unity Skills 实测规范）

Codex 在编写 `Packages/manifest.json` 与 C# 脚本时，**必须严格遵守以下 Unity 6 API 规范，避开已知陷阱**：

| 模块 | 指定包名与版本规范 | 强制技术铁律（违者会导致编译失败或运行异常） |
| :--- | :--- | :--- |
| **渲染管线** | `com.unity.render-pipelines.universal` (Unity 6 内置 `17.x`) | 脚本创建的相机默认不渲染后处理！必须显式获取 `UniversalAdditionalCameraData` 并设置 `renderPostProcessing = true`；开启 HDR 以使 Bloom (`Threshold = 1.1`) 生效。 |
| **相机系统** | `com.unity.cinemachine` (**必须使用 `3.x`，如 `3.1.x`**) | **严禁使用已废弃的 2.x API（`CinemachineVirtualCamera` / `CinemachineCollider` / `CinemachineFreeLook`）！**<br>必须使用 3.x 类型：`Unity.Cinemachine.CinemachineCamera` + `CinemachineThirdPersonFollow`（距离 `5.5m`，肩部偏移 `(0.55, 1.35, 0)` 将角色置于左下黄金位，位置阻尼 `0.6s`，`FOV = 56`）+ `CinemachineImpulseSource` / `CinemachineImpulseListener` 实现受击与重劈震屏。**注意：室内/近距廊道默认关闭 `CinemachineDeoccluder` 以防相机塌缩或递归栈溢出**，改用轻量平滑球形射线修正或抬高俯角。 |
| **输入系统** | `com.unity.inputsystem` (`1.11.x+`) | 使用代码中直接构建的 `InputActionAsset` / `InputActionMap` 同时绑定键鼠（`WASD`、`Mouse Delta`、`LMB`、`RMB`、`Shift/Space`、`F`、`E`、`R`、`Tab`、`Esc`）与标准手柄（`<Gamepad>`），无需依赖易损坏的外部生成类；同时预留调试注入钩子 `DebugInputOverride` 供自动化实机测试驱动。 |
| **AI 寻路** | `com.unity.ai.navigation` (`2.0.16`) | 使用 `Unity.AI.Navigation.NavMeshSurface`（支持运行时 `BuildNavMesh()`！）与 `UnityEngine.AI.NavMeshAgent`。**严禁使用已废弃的 `OffMeshLink`**（如需跨区连接一律用 `NavMeshLink`）。 |
| **物理触发器陷阱** | `UnityEngine.Physics` | 巫女与妖魔根节点除了 `CharacterController` / `NavMeshAgent` 外，确保交互判定与缩放原语碰撞体准确：**切勿在非均匀缩放（如压扁的圆柱体）上保留原始 `CapsuleCollider`**（其高度会被锁死在 `2×radius` 变成隐形空气墙），应移除装饰子物体碰撞体，统一在根节点挂规范的 `CapsuleCollider` + 运动学 `Rigidbody`（或由 `CombatResolver` 确定性空间几何查询驱动核心受击，物理层仅负责场景阻挡）。 |
| **UI 与字体** | `com.unity.ugui` (`2.0.0`, 含 `TMPro`) | 全新 URP 工程首次创建 `TextMeshProUGUI` 若未导入 TMP Essential Resources 会抛出 `Value cannot be null (source)`！在编辑器脚本中先调用 `TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false)`，运行时提供 `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")` 兜底保障零报错；`Image` 使用 `Type.Filled` 做平滑血条时**必须赋予非空 `Sprite`**（纯白 `Texture2D.whiteTexture` 生成 `Sprite.Create`），否则 `fillAmount` 会静默失效！HUD Canvas 推荐使用 `ScreenSpaceCamera` 或规范的 `ScreenSpaceOverlay`。 |
| **粒子对象池** | `UnityEngine.Pool` | 严禁在每次挥刀/受击时 `Instantiate` / `Destroy` 粒子！必须使用内置 `UnityEngine.Pool.ObjectPool<ParticleSystem>` 池化管理；URP 粒子材质必须使用透明通道（或 `Sprites/Default` 配合 `Palette` 着色）；设置 `VelocityOverLifetimeModule` 曲线时**必须将 X/Y/Z 三轴设为同一 Curve Mode**，否则控制台会刷满曲线模式不匹配报错。 |

---

## 3. 工程目录与程序集划分 (`asmdef`)

请在仓库根目录下创建完整规范的 Unity 6 工程骨架：

```text
.
├── AGENTS.md
├── chat_bridge.md
├── .gitignore                                    # 标准 Unity 忽略规则（排除 Library/Temp/Obj/Builds/Assets/Captures）
├── docs/
│   ├── GAME_DESIGN_DOCUMENT.md
│   └── TECHNICAL_SPEC_FOR_CODEX.md
├── .agents/
│   └── skills/
│       └── miko-3d-act-dev/                      # 双端共享 Unity 6 3D ACT 开发技能包
├── ProjectSettings/                              # 精简必要的 ProjectVersion.txt (如 6000.0.41f1) 等配置或说明
├── Packages/
│   └── manifest.json                             # 声明 URP, Cinemachine 3.1+, InputSystem, AI Navigation 2.0.16, Test Framework
└── Assets/
    ├── Shaders/
    │   └── CrimsonKaguraToon.shader              # 全场景统一的 URP 三阶卡通渲染 + 反面挤出描边 HLSL 着色器
    ├── Scripts/
    │   ├── Core/                                 # CrimsonKagura.Core.asmdef (noEngineReferences: false 仅用 Vector3/Mathf 或纯 C# 结构体)
    │   │   ├── Palette.cs                        # 唯一色彩源（严格对应 GDD 8.1 色板 Hex）
    │   │   ├── CombatConfig.cs                   # GDD 4.1 招式帧数表、伤害、破势、顿帧配置
    │   │   ├── BlessingCatalog.cs                # GDD 第 5 章 6 种神明御守词条逻辑
    │   │   ├── InputBuffer.cs                    # 180ms 预输入缓冲队列
    │   │   ├── CombatSimulation.cs               # 双时钟 (playerDt / worldDt)、Hitstop、扇形判定、弹反/见切/5层雷爆核心状态机
    │   │   ├── AttackTokenCoordinator.cs         # 同屏最多 2 名普通近战妖魔出招令牌控制
    │   │   ├── EnemyBrain.cs                     # 鬼火、足轻、般若侍、双阶段祟神 Boss 状态机与出招决策
    │   │   ├── StageProgression.cs               # 一区参道 -> 二区三座结界石 -> 御守三选一 -> 三区 Boss 流程状态机
    │   │   └── ScoreCalculator.cs                # D~SS 实时连舞评级与通关 S/A/B/C 评分
    │   ├── Runtime/                              # CrimsonKagura.Runtime.asmdef (引用 Core, URP, Cinemachine, InputSystem, AI.Navigation, TMP)
    │   │   ├── Bootstrap/
    │   │   │   ├── GameBootstrapper.cs           # [RuntimeInitializeOnLoadMethod] 自动装配全套场景、灯光、Volume、相机与系统
    │   │   │   └── Ease.cs                       # OutCubic / OutBack / OutElastic 协程缓动工具（默认 unscaled 时间）
    │   │   ├── Rendering/
    │   │   │   ├── MaterialLibrary.cs            # 基于 CrimsonKaguraToon + Palette 统一创建材质球与程序化渐变天空盒
    │   │   │   ├── MikoRigBuilder.cs             # 复合倾斜缩放原语拼装巫女（或加载 Resources/Models/Miko）+ 呼吸/步态/袖摆次级跟随动画
    │   │   │   ├── YokaiRigBuilder.cs            # 鬼火、足轻、般若侍、八岐绯怨 Boss 模型构建与金光/红光「危」头顶预警标识
    │   │   │   ├── ShrineEnvironmentBuilder.cs   # 千本鸟居、石灯笼暖光、手水舍、三座镇社结界石、绯樱本殿与血月构建器
    │   │   │   ├── SlashRibbonRenderer.cs        # 御币挥砍 3D 动态网格刀光丝带（Mesh 环形顶点缓冲 + HDR 自发光）
    │   │   │   └── PooledVfxManager.cs           # ObjectPool<ParticleSystem>：樱吹雪、命中灵火、5层环绕符纸、弹反金星、见切残影
    │   │   ├── Camera/
    │   │   │   └── KaguraCameraDirector.cs       # Cinemachine 3.x 第三人称跟随、目标硬锁定偏置构图、CinemachineImpulse 震屏与动态 FOV
    │   │   ├── Audio/
    │   │   │   └── ProceduralSynthAudio.cs       # AudioClip.Create 实时合成御币风声、太鼓重击、神乐铃弹反和弦、见切时停与都节音阶鼓点 + MusicVol/SFXVol 控制
    │   │   ├── Gameplay/
    │   │   │   └── ShrineGameRunner.cs           # 连接 Unity 输入、CharacterController/NavMeshAgent、CombatSimulation 与表现层的主控器
    │   │   └── UI/
    │   │       ├── GameShellUI.cs                # 四态外壳：Title (实景环绕镜头) / Playing / Paused (含音量滑条) / Ended (结算与干净重开)
    │   │       └── KaguraHudView.cs              # 血条残影缓动、灵力槽、锁定环、御守三选一卡片界面、Boss 血条与架势条、连击榜
    │   └── Editor/                               # CrimsonKagura.Editor.asmdef (仅 Editor 平台)
    │       └── CrimsonKaguraSceneMenu.cs         # 菜单项：导入 TMP 资源、生成并保存 MainShrine.unity 场景与材质资产、运行自检扫描
    └── Tests/
        └── EditMode/                             # CrimsonKagura.Tests.EditMode.asmdef
            ├── CombatSimulationTests.cs          # 验证 4 连段、180ms 预输入、160ms 神镜返弹反、180ms 净眼见切 0.3x 时停、5 层灵符雷爆
            ├── EnemyAndTokenTests.cs             # 验证攻击令牌上限=2、鬼火弹幕反弹双倍伤害、Boss 50% 血量转二阶段狂化
            └── ProgressionAndScoreTests.cs       # 验证三幕推进、御守词条增益生效与 S 级评价结算
```

---

## 4. 关键着色器与系统实现蓝图

### 4.1 全画面统一 URP 卡通着色器 (`Assets/Shaders/CrimsonKaguraToon.shader`)
请编写一个约 `120~160` 行的干净 URP HLSL Shader（`Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }`）：
- **Pass 1 (`ForwardLit`)**：
  - 调用 `GetMainLight(shadowCoord)`，声明 `#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE` 与 `#pragma multi_compile_fragment _ _SHADOWS_SOFT`。
  - 计算 `half lit = saturate(dot(normalWS, mainLight.direction)) * mainLight.shadowAttenuation`，通过 `smoothstep` 量化为 2～3 阶硬朗而抗锯齿的色带。
  - 暗部使用属性 `_ShadowTint`（默认绑定 `Palette.MoonShadow`），**绝不乘成死黑**；叠加额外点光源（`GetAdditionalLightsCount()`）以接收石灯笼暖光，并支持 `_EmissionColor`（用于受击 `70ms` 闪白、灵符发光与 Boss 咒轮 HDR 辉光）。
- **Pass 2 (`Outline`)**：
  - `Cull Front`，在裁剪空间沿法线外扩约 `2px` 屏幕等宽描边，颜色取 `_OutlineColor`（`Palette.MoonShadow` 加深值）。

### 4.2 程序化角色动态生命力 (`CharacterMotion` 规范)
复合几何体拼装的巫女与妖魔绝不能像国际象棋一样僵硬平移！必须在模型驱动脚本中按归一化速度 `speed01` 叠加：
- **呼吸律动（Idle Breathe）**：静止时躯干以 `0.6 Hz` 做 `±2%` 高度正弦起伏，御币纸垂轻微摆动。
- **步态颠簸与倾侧（Gait & Lean）**：奔跑时 `2.5 Hz` 步频上下律动 + 四肢反相摆动 + 加速前倾 `8°` + 转向侧倾 `5°`；停步时在 `0.25s` 内平滑过渡回静止呼吸，严禁瞬时卡死。
- **次级延迟跟随（Secondary Motion）**：巫女宽大白小袖、发带与御币纸垂采用 `0.06~0.10s` 指数阻尼滞后跟随父节点旋转，挥舞时极具神乐舞飘逸感！

### 4.3 程序化合成音效引擎 (`ProceduralSynthAudio.cs`)
使用 `AudioClip.Create(name, sampleCount, 1, 44100, false)` 在初始化时生成全部高品质 PCM 音效缓存（每个音频首尾强制施加 `5ms` 线性淡入淡出包络消除爆音）：
- **御币挥砍**：带通滤波噪声扫频 + 纸垂抖动高频包络（每次播放随机 `±8%` 音高微调防听觉疲劳）。
- **命中重击**：`145Hz -> 42Hz` 快速下潜正弦冲击（`90ms`）叠加短促瞬态。
- **八咫神镜返（精准弹反）**：`880Hz + 1320Hz + 1760Hz` 泛音列清脆神乐铃共鸣（`280ms` 指数衰减）。
- **净眼见切时停**：低通下潜嗡鸣 + `1046Hz` 空灵泛音。
- **都节音阶（In-Sen: `D, Eb, G, A, Bb`）动态音乐层**：探索态拨弦泛音 + 战斗态太鼓低频律动，暴露全局 `MusicVol` 与 `SFXVol` 增益系数与暂停菜单滑条实时绑定（暂停时自动 `-6dB` 压低音乐）。

---

## 5. 分阶段开发里程碑 (Milestones for Codex)

请 Codex 按以下 4 个里程碑完成研发（可一次性完整实现并推送，也可分里程碑提交）：

1. **Milestone 1（Unity 6 URP 骨架 + Core 纯逻辑层 + NUnit 单测）**：
   - 建立 `Packages/manifest.json`、`.asmdef` 程序集、`Palette.cs`、全部帧数与御守配置、`CombatSimulation`、`EnemyBrain`、`AttackTokenCoordinator`、`StageProgression` 与 `Assets/Tests/EditMode/` 全套单元测试。
2. **Milestone 2（URP 卡通渲染器 + 神社三幕场景 + 巫女/妖魔动态模型与刀光特效）**：
   - 编写 `CrimsonKaguraToon.shader`、`MaterialLibrary`、`ShrineEnvironmentBuilder`（千本鸟居、石灯笼、结界石、本殿、血月）、`MikoRigBuilder`、`YokaiRigBuilder`、`SlashRibbonRenderer` 与 `PooledVfxManager`。
3. **Milestone 3（Cinemachine 3.x 相机 + 输入控制 + 合成音频 + 完整三幕 Boss 战闭环）**：
   - 完成 `KaguraCameraDirector`、`ProceduralSynthAudio`、`ShrineGameRunner`、鬼火反弹、般若侍与双阶段镇关 Boss「祟神·八岐绯怨」全招式演出。
4. **Milestone 4（四态和风 UI 外壳 + 编辑器一键建场景工具 + 代码审查自检）**：
   - 完成 `GameShellUI`（`Title / Playing / Paused / Ended`）、`KaguraHudView`（含御守三选一与结算评分面板）、`CrimsonKaguraSceneMenu.cs` 编辑器脚本，静态核查所有命名空间、`.asmdef` 引用与 Unity 6 API 零冲突，提交推送至 `main` 并在 `chat_bridge.md` 汇报！
