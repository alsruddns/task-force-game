# ART78 — Support skill visual pass 2

Original visual-only continuation of ART77. These three separate effects use an intentionally neutral scale mannequin, not an equipped game unit. The artistic forms and movement identify each game state without depending on color alone.

| Visual candidate | Palette | Shape and motion |
|---|---|---|
| Revive | pale gold | fine concentric halo, ascending light ribbons and floating crown |
| Momentum | amber | staggered open pulse rings and upward chevrons |
| Reveal zone | ice-blue / white | broad perimeter, evenly spaced notches and low curved bands |

The independent editable collections have 30 FPS transform keyframes at frames 1/8/18/30/36. Sample images at 0.23, 0.57 and 0.97 s are art timing only, unrelated to game skill timing. No actual technology, combat, weapon, targeting, medical mechanism, player motion or game state changes are implemented. ART77 review stage and sheet layout were intentionally reused for apples-to-apples comparison.

## Check outputs

- Blender 5.3 Cycles CPU, 2 threads, 12 samples, 420x420. Background hidden window, BelowNormal. No Unity or GPU render.
- [ART78_SupportSkill_Overview.png](ART78_SupportSkill_Overview.png) — actual rendered high RTS / near samples.
- [ART78_SupportSkill_Sequence.png](ART78_SupportSkill_Sequence.png) — actual rendered temporal samples, including small thumbnail.
- checks.json and reopen_checks.json document effect-only mesh counts, keyframes and source reopen checks.
- Source: ArtPipeline/TF-ART-78/SupportSkillEffects78.blend. Three labeled collections plus shared stage; revive visible by default.
- Not verified: production integration, actual camera/map lighting, readability with concurrent effects, runtime performance, game values, UI, audio. No performance claim.