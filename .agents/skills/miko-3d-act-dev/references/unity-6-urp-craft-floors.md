# Unity 6 (3D URP) Craft Floors & Known API Traps

Distilled from Unity's official `craft-game-floors`, `camera-rigs`, `toon-shading`, `scene-lighting`, `character-motion`, `placeholder-assets`, `game-feel`, `vfx`, `game-audio`, `game-shell`, and `initialize-ai-navigation` skills.

## 1. Cinemachine 3.x Only (Never 2.x!)
- Package `com.unity.cinemachine` `3.1.x` uses `Unity.Cinemachine` namespace (`CinemachineCamera`, `CinemachineThirdPersonFollow`, `CinemachineImpulseSource`, `CinemachineImpulseListener`).
- **Never** reference `CinemachineVirtualCamera`, `CinemachineFreeLook`, or `CinemachineCollider` (2.x types removed/replaced in 3.x).
- Keep `CinemachineDeoccluder` **off** in tight Torii corridors (prevents camera distance collapse and Unity 6 obstacle recursion); use smooth spherical raycast clamping or elevated framing (`FOV = 56`, shoulder offset `(0.55, 1.35, 0)`).
- Route all impact shakes through `CinemachineImpulseSource.GenerateImpulse()`, never by mutating `Camera.main.transform.position` directly.

## 2. URP Post-Processing & Whole-Frame Toon Shader
- Script-created cameras have `UniversalAdditionalCameraData.renderPostProcessing = false` by default — **always set it to `true` in C#**!
- Bloom (`Threshold = 1.1`, `Intensity = 0.35`) requires HDR enabled on the camera / URP asset.
- Apply `CrimsonKaguraToon.shader` across **both** characters and shrine architecture (never mix a cel-shaded character with default PBR `Universal Render Pipeline/Lit` walls).
- Include `#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE` and `#pragma multi_compile_fragment _ _SHADOWS_SOFT`, and tint shadow bands with `Palette.MoonShadow` (`#16192B`), never black.

## 3. Procedural Character Motion & Collider Traps
- Layer continuous procedural motion onto compound primitive hierarchies (`MikoRigBuilder` / `YokaiRigBuilder`):
  - Idle breathing (`0.6 Hz`, `±2%` height) — nothing is ever frozen like a chess piece.
  - Gait bob (`2.5 Hz`), alternating limb swing, velocity-delta forward lean (`8°`), turn bank (`5°`), and `0.25s` smooth settle on stop.
  - Exponential-damp secondary motion (`0.06~0.10s` lag) on Miko wide sleeves, hair ribbons, and Gohei paper shide.
- **Collider Trap**: Non-uniformly scaled primitives (e.g., squashed cylinders) distort or clamp built-in `CapsuleCollider` bounds into invisible domes. Always `Destroy` default colliders on decorative child primitives and place clean colliders (`CharacterController` / root `CapsuleCollider` + kinematic `Rigidbody`) on the entity root only.

## 4. AI Navigation (`com.unity.ai.navigation` 2.x)
- Use `Unity.AI.Navigation.NavMeshSurface` (supports runtime `surface.BuildNavMesh()`) and `UnityEngine.AI.NavMeshAgent`.
- **Never** use deprecated `OffMeshLink` (use `NavMeshLink` if needed).

## 5. Pooled VFX & Curve Mode Trap
- Pool all transient `ParticleSystem` instances with `UnityEngine.Pool.ObjectPool<ParticleSystem>` (zero `Instantiate`/`Destroy` per hit).
- When configuring `ParticleSystem.VelocityOverLifetimeModule` in C#, set **all three axes (`x`, `y`, `z`) to the exact same `ParticleSystemCurveMode`**, otherwise Unity spams console errors every frame.
- Ensure particle materials use transparent surface rendering (or `Sprites/Default` tinted from `Palette`) so alpha fade-outs never render as solid opaque squares.

## 6. UI, Shell & Tweens
- Implement a single 4-state shell (`Title, Playing, Paused, Ended`) with a live orbiting 3D Shrine backdrop on `Title` and `0.3s` unscaled-time crossfades.
- `UnityEngine.UI.Image` with `Image.Type.Filled` **silently ignores `fillAmount` if `image.sprite` is `null`** — always assign a generated `1x1` white `Sprite` first!
- Run UI tweens (`Ease.OutCubic`, `Ease.OutBack`) on `Time.unscaledDeltaTime` so pause menus, blessing selection cards, and hitstop flashes never freeze when `Time.timeScale` changes.

## 7. Synthesized PCM Audio (`AudioClip.Create`)
- Silence reads as broken: synthesize crisp procedural `AudioClip` buffers at startup (`44100 Hz` mono) with a mandatory `5ms` fade-in and `5ms` fade-out envelope to prevent clicks.
- Expose `MusicVol` and `SFXVol` controls bound to Pause/Settings sliders, and duck music by `-6 dB` while paused.
