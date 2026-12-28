# TF-ART-02 — cosmetic gear and motion pilot

Independent art track, built on TF-ART-01 GNM v4 / 22-bone skeleton. Original editable source and four clips per character. No gameplay code, inventory rules, item stats, collision or hit/target calculations are changed. Held visuals are deliberately abstract, fictional cosmetic blocks, not functional designs.

## Preview
Open `Game/Assets/TaskForce/Art/TFART02/TFART02_Preview.unity` in the separate feature/graphics checkout. Play to use the buttons: Light+Amber, Reinforced+Ice, Unequip, Attack gesture, Hit reaction, Idle/Walk.
- `Light_Amber.png` and `Reinforced_Ice.png` are actual Blender renders using the SAME shared body/rig and camera; visible armor silhouette and hand-held prop differ. `Reinforced_AttackPose.png`, `Infected_Hit.png` are sampled actual animation poses, not concept illustrations.
- Collar and raised seams/boot cuffs cover rough painted anatomical boundaries; base clothing remains separate from armor. Still prototype: facial differentiation, clothing topology, finger grip, nuanced textures/UV, artistic silhouette and motion refinement, optional death clips and performance/LOD are next steps.

## Production
Execute Blender with existing TF-ART-01 source:
`blender -b --factory-startup --python ArtPipeline/TF-ART-02/build_modular.py -- <absolute_graphics_repo>`
`blender -b --factory-startup --python ArtPipeline/TF-ART-02/verify_modular_fbx.py -- <absolute_graphics_repo>`
Copy generated `ArtPipeline/TF-ART-02/*.fbx` into `Game/Assets/TaskForce/Art/TFART02`, retaining their Unity .meta files.
Run Unity 6000.3.31f1 batchmode on the separate graphics project with `-executeMethod TaskForce.Art.Preview.TfArt02Import.Build` to regenerate preview materials, model-only prefabs, Generic Animator, cosmetic catalog and scene. Never execute on the active backend checkout.
Original GNM attribution and Apache 2.0 license retained from TF-ART-01 in Docs/ASSET_LICENSES.md and Docs/Art/TFART01/GNM-LICENSE.txt. No new third-party assets, paid services, upstream raw weights, or functional weapon modeling.

## Data/appearance proof
Catalog maps item-like visual IDs to cosmetic skin prefixes:
- visual.armor.light → Light_, olive / 18 parts; visual.armor.reinforced → Heavy_, slate / 25 parts.
- visual.held.amber → Amber_ compact abstract prop / 2 parts; visual.held.ice → Ice_ long abstract prop / 2 parts.
- Base_ clothed body and seam meshes always stay active (8 rifleman, 15 infected); the two armor/held groups toggle independently using one rig; missing/unknown and crossed-slot IDs safely fall back to just base for affected slot. No renderer or GameObject is instantiated during equipment swaps. Both cosmetic IDs are independent of live game data; use only preview.
- AttackVisual / HitVisual animator triggers play 0.7s original gestures and hit reactions, return to locomotion, no root motion. Existing Idle/Walk retained. Events only affect animator states, no simulation or gameplay writes. Infected uses base costume, no item slots.
- Proof files: metrics.json, fbx_roundtrip.json, unity_import_result.txt. Unity imported all parts and verified 22-bone rigs, motion clips and in-engine skinned deformation. Actual rendered PNGs are Blender previews; Unity graphical GUI render not claimed.

## Play Mode validation
Targeted Unity Play Mode tests `TaskForce.Art.Preview.Tests.Art02PlayMode`: 2/2 passed, 0 failed, elapsed 4.18 s. Both rig instances entered the actual AttackAnimation and HitAnimation states after visual trigger calls then returned to Locomotion. Rifleman runtime equipment toggles retained the model part count and exclusive armor groups. See unity_playmode_result.txt. This is isolated preview testing, not Map01 combat/inventory integration.
