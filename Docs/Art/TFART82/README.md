# ART82 — Cloud rig-only animation handoff candidate (Unity replay pending)

An **offline handoff candidate**, not a new production clip. This takes the original cloud ART81 neutral Claire pose study, reuses the original ART26 FBX's Idle frame 1 at both ends, and bakes the previous visual display height correction into skeletal pelvis movement (not the caller-owned actor or Root). The approved original FBX, prefab/Avatar/Idle assets, controller and all production game files are untouched. ART80 is unrelated and remains paused.

## Existing import path

- TFART15B Build15B.cs and TFART17 BuildCreature29 use a separate rig-only FBX with Generic ModelImporter, compression off, copy Transform curves via AnimationUtility into a separate AnimationClip, then sample on the original skinned actor. We follow that candidate format; unlike leaf-name matching, ART82 requires complete parent-relative paths.
- The original Claire ART26 FBX has Generic animationType, compression off, named Idle/Run/Walk takes. Its settings remain unchanged.
- Candidate file: ArtPipeline/TF-ART-82/ART82_Claire_KneelRise_RigOnly.fbx, 622,908 bytes; SHA256 aed4143a9408159a1fe97d82a60ec342cfa05d5af6242b56b0d2f9adfc4772be. No mesh, controller, material or prefab included. Outside Game/Assets; no automatic Unity import.

## Actual cloud offline checks

| Measure | Result |
|---|---|
| Original candidate parent-relative bone paths | 53/53 exact, original/candidate rest matrices equal |
| Original source mesh binding names | 53 selected candidate attachments match original 71 (same parent, skin bone groups, Armature modifier) |
| Fresh FBX reimport | 53/53 exact hierarchy, 0 meshes |
| Source / reimport clip | 85 inclusive frames, 30 fps; reimport 2–86 (take offset), duration 2.8 s |
| Original Idle matrix error at start/end | 0; start-to-end 0 |
| Reimport direct bone pose matrix max error | 4.67e-6 |
| Reimport full parent-relative pose matrix max error | 6.11e-6 |
| Reimport head position max error | 1.44e-6 m |
| Reimport deformation on original bind matrices max error | 5.01e-6 |
| Reimport actor and Root matrix delta | 0 / 0 |
| Original Idle visible mesh min Z / all source samples | -0.002073 m / -0.002073 m, approximately 9.9 mm clearance above prior art floor (-0.012 m) |

**Critical caveat:** a rig-only FBX lacks the original skin BindPose; Blender reimport inferred rest matrices differ (max 0.578); using delta-on-inferred-rest would be wrong (max error 0.746). Absolute parent-relative pose matrices and the original bind basis match offline. Unity model import can still choose different hierarchy or coordinate/bind conventions, so **actual Unity replay is required before reuse**. Do not retarget by applying relative-to-export-rest deltas or replace the original avatar.

Checks include all paths and sampled floor data in checks.json. This is Blender 4.3.2 CPU/offline, not Unity, rendering or performance QA. No user PC render performed.

## Later disposable replay, deliberately inactive now

1. Wait for a genuinely idle PC and no concurrent core tests. Use a separate disposable clone/art project; take hashes of original Claire FBX/.meta, original scene/prefab/controller/Idle before and after. Do not use the user's active Unity scene.
2. Copy the rig-only candidate to Assets/TFART82Temp, and manually place the adjacent Art82DisposableReplay.cs.txt as a .cs Editor script in **that disposable copy**. It is intentionally not compiled/installed in this repository. Run hidden batch Unity with no GPU rendering and two job workers, execute method TaskForce.Art.CompareBodies.Art82DisposableReplay.Run. This is a draft test harness, not yet compiled. Stop if environment busy.
3. It imports only the candidate Generic clip, maps the full Root-relative paths to Claire26 in the existing TFART32 art scene, rejects unmatched/ambiguous/animated actor/Root paths, clones a disposable actor, copies absolute Transform curves into an in-memory AnimationClip, samples 85 times, checks root ownership and original Idle endpoints, original skin deformation and floor minimum, then destroys the clone/clip and closes the preview scene. No save/production edits. Verify the actual Unity import's source paths and clip take/range; fail rather than silently remap by leaf name. If importer normalizes curve bases differently, investigate rather than claim compatibility.
4. Confirm the original immutable asset hashes and references remain identical. Only after passing and actual near/RTS review, consider storing a separate .anim candidate in the appropriate art branch. No automatic integration.

Reproduction on cloud: blender -b --threads 2 --python ArtPipeline/TF-ART-82/export_clip.py -- ORIGINAL_CLAIRE_FBX ART81_BLEND OUTPUT_DIR. All input paths supplied explicitly.
