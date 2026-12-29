# ART85 — Exact original texture portability (cloud candidate)

The ART83/84 isolated pair preview temporarily used material diffuse colors because the original portable ART26 FBXs referenced external image maps absent in the cloud workspace. This separate ART85 candidate restores **only the exact original FBX-imported material graphs and PNG files**. It does not redesign the uniform, modify original textures, adjust the animation, change the scene lighting or invent substitutes.

## Provenance and actual verification

- Existing source FBXs: Game/Assets/TaskForce/Art/TFART26/Models/MPFB_Claire_Comparison.fbx and MPFB_Ethan_Comparison.fbx, commit 6ab5fda. Source scene: ART84_TwoAvatar_Refinement.blend.
- 15 unique exact PNGs matched from the original Task Force repository: 12 from TFART03/Textures (commit c4da375), 3 from TFART22/Textures (commit c4a1c98). The checks.json manifest records each original repo path, filename, byte size, original commit and SHA256.
- Original imported node graph names/types and links preserved for all 13 fallback materials (the names include Claire/Ethan duplicate-suffix material copies). 17 existing material slots updated. All 27 original image nodes resolved to the 15 original PNGs; missing: 0. No substitutions.
- All image bytes packed; byte-for-byte SHA256 equality checked after fresh reopen of ART85_ExactMaterial_Portable.blend on cloud Blender 4.3.2. All 27 active image nodes remain readable and packed, exact original color-space setting retained. Two original 53-bone rigs remain.
- Mesh vertex-coordinate digest and 7 sampled pose/prop/gold transformation digests unchanged before, after, and after reopening. Existing ART84 source is not modified.
- Exactly two actual cloud CPU 320×320 rendered comparison frames, matched high RTS frame 126 and near frame 125, paired with existing ART84 fallback renders in ART85_ExactMaterial_Review.png. Low-resolution visual difference is subtle; texture portability rather than dramatic appearance change is the result. No additional animation video or quality/performance claim.
- Texture restoration here is an offline Blender review: correct Unity material import, URP shader/lighting, final outfit look, game playback and FPS remain unverified. Original ART84 motion limitations remain unchanged.

## Reproduction

Construct a private ZIP from the 15 original project PNGs and a JSON list named texture_manifest.json containing the manifest records in checks.json. Each texture must be placed at the archive root by its original basename with exact recorded SHA256. No duplicate texture archive is tracked here because the originals already exist in the repository and the new candidate packs their bytes.

Run compatible cloud Blender CPU in background: blender -b --threads 2 --python ArtPipeline/TF-ART-85/relink.py -- CLAIRE_FBX ETHAN_FBX ART84_BLEND TEXTURE_ZIP OUTPUT_DIR. It restores original imported graph connections and exact original byte dependencies, saves a separate portable candidate, verifies and renders two stills. Compose the comparison sheet using compose.py ART84_RENDER_DIRECTORY OUTPUT_DIR [DEJAVU_FONT_DIRECTORY] (source ART84 high frame_025.png and Near_125.png from the prior render).

No Windows Blender, Unity, GPU, GUI, production integration, clinic procedure, weapons or combat features. ART80/81/82/83/84 and all unrelated changes preserved. Only low-overhead file transfer/hash checks and normal art Git commit/push used on the user PC.
