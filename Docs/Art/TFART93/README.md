# ART93 — Static reduced crowd crow candidate

Exact ART92 generator and .blend are preserved. Derived only the authored geometry sampling: keep all large primary/secondary/tail feather paths/endpoints and closed beak outline, use fewer rings/segments, omit selected inner coverts/mantle details and share three near-matching existing dark materials. No automatic indiscriminate decimation, new texture, external asset or animation. This is static art for consideration as a future lower LOD, not a runtime controller.

| Metric | ART92 original | ART93 reduced |
|---|---:|---:|
| Mesh objects | 1 | 1 |
| Vertices | 4,236 | 1,838 |
| Triangles | 8,220 | 3,452 |
| Named material slots | 6 | 3 |
| Image textures / atlas | 0 | 0 |

Triangles reduced by 58.00%; ART92 source SHA preserved b41a8ce767cf9cb06fe0d58e6d3f578ade8c6b7d81c94fb66ff8610bdee999c2. ART93 source SHA-256 5e301adf30ae2994c039f5d54ea5574cc8ba13eafd5ca802bfd802fe0983dfca. Bounds unchanged in X/Z and Y differs by ~0.0000162 art units; same pivot to float precision. Fresh source reopen verified exact stored geometry hash and 56 separately closed shell components, all positive signed volumes; zero boundary or non-manifold edges. Not a boolean union or deformation-ready mesh.

Six actual matched Blender 4.3.2 Cycles CPU renders (20 samples, 2 threads): each original/reduced 420×420 with review ground and true separate 96×96 / 48×48 transparent renders. Small alpha masks (threshold 128) overlap IoU 97.985% at 96px and 96.765% at 48px; mask areas 1489→1459 and 371→359 px respectively. Actual small bounding boxes 71×46→71×45 and 34×22→34×22 px. Enlarged views use nearest-neighbor only. The main 420px cut shows less layered feather detail and slightly darker mantle; high-level wing, tail and closed beak silhouette are retained in this one camera/pose. The low model is still above ultra-distant billboard budget; no automatic LOD or billboard is implemented here. No Unity import, camera, animation, FPS or large-flock test, no runtime or game integration claim. The source retains the original artistic hover pose, not a game flight-height assignment.

Cloud-only Blender CPU. No Windows render/GUI, third-party asset/install/cost, real-world biological mechanism, fight/attack or simulation behavior. Reproduction: run build_reduced.py with output dir and exact ART92 build_crow.py (normalized LF hash guard), then render_compare.py with output dir and exact ART92 .blend; verify_reopen.py and compose.py. Raw comparison source hashes and camera matrix are in comparison_checks.json.
