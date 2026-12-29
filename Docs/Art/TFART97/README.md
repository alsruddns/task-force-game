# ART97: normal / reduced altered tree static transfer candidates

Two static, art-only FBX files exported from unchanged ART96 source (SHA in manifest). Existing TFART05/06 / ART89 convention: mesh selection only, file unit scale, Y-up / -Z forward, no animation bake, stripped texture paths. Excludes sculptural surface motif mesh, review scene, lights, camera and gameplay data. Both candidates share ground pivot and 4.844 art unit height. Not an actual TreeVariantSite binding.

| Candidate | Meshes | Triangles | Material slots |
|---|---:|---:|---:|
| Normal | 2 | 1,704 | 2 |
| Reduced fictional altered | 2 | 1,438 | 3 |

Independent clean Blender 4.3.2 FBX reimport: 4/4 meshes, triangle counts by named material, ordered slot names, SurfaceUV corner coordinates, scale/ground origin/bounds, static object count verified. Maximum bidirectional world vertex nearest difference 8.60e-7 art unit; UV corner difference 0; bounds/origin max error 7.16e-7. FBX 7400/Y-up/UnitScaleFactor 1.0. This is Blender offline verification, not Unity conversion or runtime tests.

Reuse exact original ART06 Bark_Albedo.jpg, Bark_Normal.jpg, LeafCard_Albedo.png; file bytes SHA match prior packed source. Existing RGBA leaf original has both transparent and opaque pixels and fractional edges; alpha-plane hash and counts recorded. Source has alpha connected in both foliage materials. The generic FBX import omits altered bark albedo mapping and altered foliage ramp, and may duplicate a normal foliage image reference. Therefore manual named material remap is required, not a shader-equivalent export. Manifest records original images, colorspaces, normal strength, bark multiply factor/color, and altered foliage grayscale ramp. Do not treat FBX automatic texture references as definitive. Preserve original texture asset permissions. URP alpha clip/blending/edge overdraw, tint/ramp and texture importer settings must be tested in a disposable engine scene against source before any integration. No new external assets, runtime behavior, gameplay registration or production merge; no additional imagery because ART96 review remains the reference. Cloud CPU only.
