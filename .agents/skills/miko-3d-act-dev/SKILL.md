---
name: miko-3d-act-dev
description: >-
  Specialized Unity 6 (3D URP) action game development, C# combat feel tuning,
  URP toon shading, Cinemachine 3.x camera rigging, procedural audio synthesis,
  and visual scorecard verification skill for Crimson Kagura (巫女驱魔).
  Activate this skill whenever implementing, tuning, debugging, or QA-testing
  C# gameplay, shaders, AI, UI, or scenes in this repository.
---

# Unity 6 (3D URP) Action Game Skill (`miko-3d-act-dev`)

Use this skill to build and verify **《绯月神乐：祓魔录》(Crimson Kagura: Exorcism Chronicles)** on **Unity 6 (`6000.x`) + Universal Render Pipeline (URP)** to professional 3D action game standards.

## Mandatory References (Read Before Coding)

1. **Game Design Document (GDD v2.0)**: [`docs/GAME_DESIGN_DOCUMENT.md`](../../../docs/GAME_DESIGN_DOCUMENT.md) — Canonical frame data, damage/posture tables, Shrine Blessings, enemy/Boss designs, Art Bible hex palette, and 6-axis Visual Scorecard.
2. **Unity 6 Technical Specification (v2.0)**: [`docs/TECHNICAL_SPEC_FOR_CODEX.md`](../../../docs/TECHNICAL_SPEC_FOR_CODEX.md) — Assembly definitions (`CrimsonKagura.Core`, `CrimsonKagura.Runtime`, `CrimsonKagura.Editor`), C# runtime bootstrap architecture, and M1–M4 milestones.
3. **3D ACT Combat Feel Checklist**: [`references/combat-feel-checklist.md`](./references/combat-feel-checklist.md) — Input buffer (`180ms`), dodge/parry recovery cancels, soft homing, hitstop, and Gold/Red telegraph semantics.
4. **Unity 6 URP Craft Floors & API Traps**: [`references/unity-6-urp-craft-floors.md`](./references/unity-6-urp-craft-floors.md) — Distilled Unity 6 URP rules (Cinemachine 3.x types, URP Volume HDR Bloom, Toon shader shadow keywords, `ObjectPool<T>` VFX, TMP/uGUI traps, and `AudioClip.Create` synthesis).

## Core Engineering Rules

1. **Zero-Broken-YAML Self-Bootstrapping**:
   - Do not hand-author brittle multi-thousand-line `.unity` or `.prefab` YAML files by guesswork.
   - Build the full Shrine campaign, URP Global Volume, Cinemachine 3.x rig, character hierarchies, and UI cleanly in C# via `GameBootstrapper` (`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`), plus an Editor menu generator (`CrimsonKaguraSceneMenu.cs`) to persist assets when opened in the Unity Editor.

2. **Isolated Testable Combat Kernel (`CrimsonKagura.Core`)**:
   - Keep pure frame-data state machines, `180ms` input buffering, dual-clock Witch Time (`playerDt` vs `worldDt = 0.3x`), `160ms` Parry, 5-stack Ofuda detonation, and `AttackTokenCoordinator` cleanly unit-tested in `Assets/Tests/EditMode/`.

3. **Strict Palette & Style Discipline**:
   - Every material, light, fog setting, particle system, and UI element must read colors from `Palette.cs`. Never leave `Default-Material`, untinted gray UI, pure black `#000000` shadows, or the default procedural skybox in frame.
