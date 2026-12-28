# TF-ART-34 — Marcus / Owen tailored wardrobe study

Two original non-functional clothing/decoration candidates based on the approved ETHAN MPFB2 body, 53-bone rig, existing fabric maps and ART32 motion component. No actual military, communications, weapon or equipment functionality, and no game-rule changes.

- Marcus: contrasting shoulder yoke and lower sleeve style, with the existing removable outer shell. The jacket mesh is partitioned into two additional textile material groups with exact planar cut boundaries. Crossed triangles are split and original skin/UV attributes interpolated at the seam, eliminating jagged centroid-cut edges. No original body vertex changes.
- Owen: a muted woodland-grey jacket with contrasting yoke and cuffs, plus a deliberately ordinary rounded cloth shoulder satchel, shaped fabric flap and draped strap. The cosmetic geometry is skinned to the existing base using the original jacket's influences; it is not an interactive item or carry/loadout decision and no new bone/renderer is introduced.
- Near/far variants preserve the original mesh vertices, UVs, weights and bind transforms. The same LOD component, face/outer-clothing modules and ART32 idle/walk/jog clips remain in use. The bag alone adds 176 near / 88 far triangles; after clean seam subdivision, Marcus totals +707 near / +308 far and Owen +866 near / +375 far over their respective original shell configurations. Existing original PBR texture maps remain shared; material variants are original in-project cosmetic choices.
- `BuildWardrobes34.cs` is the procedural source and can rebuild these derived mesh assets without external tools/assets. The TFART34 scene replaces the remaining generic operator and adds one actor so six approved/proposed class appearances can be compared. Static scene geometry remains unchanged.

## Preview and verification

`Six_Quarter.png`, `Six_RTS.png`: Ethan, Noah, Alex, Claire, Marcus, Owen from left to right. `Pair_Detail.png`, `Pair_Walk.png`, `Pair_Jog.png`: Marcus and Owen close diagnostic. Actual offscreen Unity renders, not AI artwork or production gameplay. `wardrobe_metrics.txt` lists geometry and renderer counts.

This stage is a repeatable clothes silhouette prototype, not final separately sculpted body/face or fully authored wearable inventory. Small fabric interpenetrations may still need artist correction for extreme poses. No live FPS benchmark or real-world equipment capability test. No changes to production Map01 or the develop branch.
