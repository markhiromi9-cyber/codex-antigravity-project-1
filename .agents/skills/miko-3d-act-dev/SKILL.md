---
name: miko-3d-act-dev
description: >-
  Specialized 3D Action (ACT) game development, combat feel tuning, procedural
  Three.js shrine/character rigging, and verification skill for Crimson Kagura
  (巫女驱魔). Activate this skill whenever implementing, tuning, debugging, or
  QA-testing combat mechanics, enemy AI, 3D visuals, audio synthesis, or level
  progression in this repository.
---

# 3D ACT Game Development Skill (`miko-3d-act-dev`)

Use this skill to ensure every feature built for **《绯月神乐：祓魔录》(Crimson Kagura: Exorcism Chronicles)** meets professional 3D action game standards in responsiveness, visual clarity, and deterministic testability.

## Core Reference Documents

1. **Game Design Document (GDD)**: [`docs/GAME_DESIGN_DOCUMENT.md`](../../../docs/GAME_DESIGN_DOCUMENT.md) — Canonical source of truth for frame data, damage/posture numbers, Shrine Blessings, enemy behaviors, and Boss phases.
2. **Technical Specification**: [`docs/TECHNICAL_SPEC_FOR_CODEX.md`](../../../docs/TECHNICAL_SPEC_FOR_CODEX.md) — Canonical architecture (`src/sim/` vs `src/render/`), directory layout, and milestones.
3. **Combat Feel & Visual Readability Checklist**: [`references/combat-feel-checklist.md`](./references/combat-feel-checklist.md) — Detailed implementation recipes for Hitstop, Witch Time, Soft Homing, Slash Ribbons, and Telegraph cues.

## Mandatory Engineering Workflow

1. **Keep Simulation Headless & Deterministic (`src/sim/`)**:
   - Never import `three`, `window`, or `document` inside `src/sim/`.
   - Pass explicit `rawDt` into `WorldState.step(rawDt)` and compute `playerDt` (`1.0x`) vs `worldDt` (`0.3x` during Witch Time) internally.
   - Respect `hitstopTimer`: freeze attacker/defender state timers during hitstop while keeping input buffering active.

2. **Enforce 3D Action Game Feel ("打击感五要素")**:
   - Read [`references/combat-feel-checklist.md`](./references/combat-feel-checklist.md) before implementing player attacks, enemy telegraphs, or camera logic.
   - Every attack must define explicit `startupMs`, `activeMs`, `recoveryMs`, and allow dodge/parry cancel during recovery.
   - Buffer combat inputs for `180ms` so rapid clicks or pre-dodge inputs never drop.

3. **Procedural-First 3D Assets with `.glb` Override Support**:
   - Route model creation through `AssetRegistry`: attempt loading `public/assets/models/<id>.glb` if configured, and cleanly fall back to articulated procedural `THREE.Group` rigs so the game runs at 60 FPS out-of-the-box with zero missing-asset errors.

4. **Verification Gate Before Committing**:
   - Run unit tests: `npm test` (validating combo chaining, parry `160ms` window, Witch Time `180ms` window, 5-stack Ofuda detonation, and Boss phase transition).
   - Run production typecheck & bundle: `npm run build`.
   - Ensure `window.__GAME_DEBUG__` remains intact for browser-based live QA.
