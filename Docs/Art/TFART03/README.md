# TF-ART-03 - textured modular character and inventory presentation preview

## What changed
- GNM-derived 22-bone bodies remain modular with original animation. Deterministic, original repeating 256px albedo and normal maps provide cloth weave, surface grain and subdued steel/cloth/skin variation. Actual UV coordinates are added to each mesh; this is a tile-based prototype, not a finished atlas. Original face shell, iris/pupil inserts and knee panel/seam geometry remain editable. Helmet and boots use matte texture rather than smooth plastic.
- Ethan: 17,937 -> 19,169 triangles across ALL alternate parts (+6.9%), 63 parts. Infected: 11,777 -> 13,009 (+10.5%), 23 parts. Inactive variants are not drawn. 66 PNG maps total 7.9 MB (source; final memory and draw-call optimization are not yet measured). 20/21 and 12/13 imported materials have real albedo + normal maps assigned to URP Lit; the eye uses a plain color.
- All 4 clips deform the actual imported skinned model in Blender and Unity. Original synthetic mesh provenance is unchanged; these are not final release assets.

## Review images
- Matched camera/lighting/pose **Ethan_Before.png -> Ethan_Detail.png**, **Infected_Before.png -> Infected_Detail.png**. Full body views: Light_Polished.png, Reinforced_Polished.png, Infected_Polished.png. All are original actual Blender renders from the meshes, not concept images or Unity gameplay screenshots.
- Still prototype: garment/armor silhouette, fingers, facial gaze, eye placement, hair and close camera cloth/skin details need further art work. Mesh split/material count is unsuitable for large crowds until batching/LODs/atlas work. No actual weapon technical details.

## Isolated Unity preview
In the separate graphics checkout, open Game/Assets/TaskForce/Art/TFART03/TFART03_Preview.unity and enter Play Mode. The left model's buttons use an actual UnitInventory, InventoryCatalog.FindPickup, ItemInstance, TryEquip and Unequip. The right model displays infected. Preview actor has no map/game battle logic.

InventoryAppearanceBinding subscribes to EquipmentChanged and derives presentation from the existing inventory's F7 (PrimarySlot) and F8 (ArmorSlot) ItemDefinition.Id. It never changes inventory, stats, or gameplay. The mock scene's controller fixture invokes existing inventory operations; output is a single existing model with named cosmetic renderers toggled. Inventory assembly internals access is explicitly restricted to the art assembly via the new ArtInventoryPreviewFriend.cs; no gameplay function/configuration or existing scene has changed.

Mappings (visual prototypes, not final distinct asset for each item):
- armor.basic / armor.light -> Light_.
- armor.reinforced -> Heavy_.
- primary.rifle-light -> Amber_; primary.rifle -> Ice_. These are original abstract cosmetic props, not functional designs.
- armor.special, armor.special-suit, primary.precision/support/close, unknown/empty: safe base/no held visual as no corresponding artwork was created yet.

Preview fixture shows replacement, removal and re-equipping the same ItemInstance. Binding unsubscribes on disable, re-reads on enable; test verifies preserved inventory during disable/re-enable. Actual Map01 ground drop/revive and gameplay prefab attachment are NOT tested or integrated. Revival uses the existing SquadUnit.Inventory contract; future production integration should bind on spawn/inventory replacement and retest a real corpse/revival. No gameplay assembly dependencies from ArtEquipmentPreview; the narrow adapter lives separately.

## Reproducibility
- blender -b --factory-startup --python ArtPipeline/TF-ART-03/build_polished.py -- <absolute_graphics_repo>
- blender -b --factory-startup --python ArtPipeline/TF-ART-03/verify_polished_fbx.py -- <absolute_graphics_repo>
- blender -b --factory-startup --python ArtPipeline/TF-ART-03/render_before.py -- <absolute_graphics_repo>
- Copy generated *_Polished.fbx from ArtPipeline/TF-ART-03 to Game/Assets/TaskForce/Art/TFART03; retain Unity .meta files.
- Unity 6000.3.31f1 on the graphics project: -batchmode -nographics -executeMethod TaskForce.Art.InventoryPreview.TfArt03Import.Build -quit.
- Targeted Play Mode suite TaskForce.Art.InventoryPreview.Tests.Art03PlayMode. See evidence files.
- Current develop read-only inspection 10b74968 confirmed compatible existing inventory contract; no merge/rebase, no modifications to that checkout.

No paid services, external image assets or raw GNM weights used. See Docs/ASSET_LICENSES.md and Docs/Art/TFART01/GNM-LICENSE.txt.

Final targeted Play Mode result: 3/3 passed, including actual preview scene loading and equipment changes. (1.64s).
