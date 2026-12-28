# TF-ART-58 — Floor-level visual pose draft (NOT ACCEPTED)

Original character-only decorative pose preview on the existing Ethan and Claire 53-bone rigs. No production integration, input, gameplay, simulation, or weapon behavior was implemented. This candidate was present as untracked work before the recovery run; its source is preserved.

## Verified recovery run
- Unity 6000.3.31f1 hidden batch, BelowNormal priority, 2 job workers.
- Art PlayMode regression: 59 passed, 0 failed, 1 skipped; 62.733376 seconds. New Art58 test passed (0.257942 s). The test verifies external model root invariance and exact idle local pose return.
- Actual D3D11 RX 570 draft render succeeded (`ART58_RENDER_PASS 0`, exit 0); four side and four high-view 1920x1080 PNG stills were rendered. No motion movie was rendered; the `duration: 8` field in JSON represents intended movie timeline, not actual video footage.
- Visual acceptance blocked: candidate Ethan/Claire mesh minimum height -0.0868/-0.0665 m against the preview plane at -0.012 m, with knee marker minima -0.0283/-0.0280 m. Peak per-60Hz joint step 33.18/30.53 degrees. Side_120.png visibly shows foot/leg floor intersection and unnatural pose. Passing tests therefore do not establish visual quality.
- No commit or push. Local and remote remain at ART57 e3ed6b7f875b9218bb7e7aef40b624ba46304aaa. Unity also generated a QualitySettings.asset serialization-only diff during the hidden render; do not include it in any art commit.

Historical evidence: `draft_motion_metrics.json`, `Draft_Side_120.png` (same comparison camera as refined evidence). The complete original source, eight original stills, XML, and logs are preserved locally under `TestResults/TFART58Original`. The refined stage is documented in README.md.
