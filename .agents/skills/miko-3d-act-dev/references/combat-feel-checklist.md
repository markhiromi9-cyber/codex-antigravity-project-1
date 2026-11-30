# 3D ACT Combat Feel & Readability Checklist

## 1. Input Responsiveness
- **Input Buffer (`180ms`)**: Store the latest `attack`, `ofuda`, `dash`, `parry`, `finisher`, or `ultimate` press with timestamp. Consume buffered input immediately on entering cancelable `recovery` or `idle`.
- **Dodge / Parry Cancel**: Player `recovery` frames must be immediately interruptible by `dash` (`Shift`/`Space`) or `parry` (`F`). Never lock the player into long uncancelable post-swing animations when an enemy flashes gold or red.
- **Soft Homing (`1.4m ~ 3.8m`)**: On melee `startup`, rotate the Shrine Maiden toward the locked target (or nearest enemy within a `90°` forward cone) and apply a brief forward step impulse so combos naturally stay in range.

## 2. Hit Confirmation ("卡肉感 / 打击确认")
- **Hitstop (`40ms ~ 150ms`)**: Freeze simulation clocks of combatant animations on impact; keep camera shake decay and hit sparks updating at real-time `rawDt`.
- **Emissive Hit Flash (`70ms`)**: Temporarily override struck mesh emissive color to bright white/crimson (`0xffffff` / `0xff5577`) on impact.
- **3D Slash Ribbon (`SlashTrailMesh`)**: Record `[goheiBaseWorldPos, goheiTipWorldPos]` across recent substeps during `active` frames; render an additive double-sided triangle strip with alpha fade and bloom.
- **Layered Impact Audio**: Pair a short sub-bass pitch drop (`140Hz -> 45Hz` sine envelope, `90ms`) with a crisp bandpass burst so hits have physical weight.

## 3. Enemy Telegraph Semantics (Never Violate!)
- **Gold Starburst + High Chime (`parryable: true, unblockable: false`)**: Signals the player to press `F` within `160ms` before impact for **神镜返 (Parry)** -> `+48` enemy posture damage + loud harmonic bell chord (`880Hz + 1320Hz + 1760Hz`).
- **Crimson「危」Glyph + Low Gong (`unblockable: true`)**: Signals an unparryable/unblockable attack -> dodge within `180ms` before impact for **净眼见切 (Witch Time)** -> `1.8s` of `0.3x` enemy time scale + cyan/crimson afterimages.
- **Attack Token Cap**: At most **2** non-boss enemies may hold active melee attack tokens simultaneously; remaining enemies circle/strafe at mid-range.

## 4. Camera & Framing
- **Spring-Arm Collision**: Raycast from character shoulder pivot (`y = 1.45m`) to desired camera position; pull camera forward smoothly if obstructed by Torii pillars or walls.
- **Lock-On Framing**: Blend look-at target `35%` toward locked enemy and apply slight horizontal screen-space offset so the Shrine Maiden never obscures enemy telegraph animations.
