using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct NeutralCreaturePlacement
    {
        public string definitionId;
        public Vector3 position;

        internal bool TryResolve(Rect bounds, out Map01MonsterDesign design)
        {
            design = null;
            if (!CheckpointNumber.Vector(position) || !bounds.Contains(MapRoute.Flat(position))) return false;
            design = Map01MonsterDesignCatalog.Find(definitionId);
            return design != null;
        }

        internal static GameObject CreateMarker(Transform parent, string name, Vector3 position, Map01MonsterDesign design,
            float visualHeight = 0)
        {
            var shape = design.Stationary ? PrimitiveType.Cylinder : design.Habitat switch
            {
                MonsterHabitat.Air => PrimitiveType.Sphere,
                MonsterHabitat.Underground => PrimitiveType.Cube,
                _ => PrimitiveType.Capsule
            };
            var marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.position = position;
            var model = GameObject.CreatePrimitive(shape);
            var collider = model.GetComponent<Collider>();
            collider.enabled = false;
            UnityEngine.Object.Destroy(collider);
            model.transform.SetParent(marker.transform, false);
            model.transform.localPosition = Vector3.up * (model.GetComponent<Renderer>().localBounds.extents.y + visualHeight);
            return marker;
        }
    }

    [Serializable]
    internal struct SandboxCreatureCheckpoint
    {
        // Display offsets for the neutral sandbox exercise. They do not set gameplay altitudes or depths.
        internal const float PreviewOffset = 2f;
        public string id, definitionId;
        public Vector3 ground, destination;
        public bool moving;

        internal bool Present => !string.IsNullOrEmpty(id);
        internal bool Valid => Present
            ? Guid.TryParseExact(id, "N", out var instance) && instance != Guid.Empty &&
                SupportsMovement(Map01MonsterDesignCatalog.Find(definitionId)) && CheckpointNumber.Vector(ground) &&
                (moving ? CheckpointNumber.Vector(destination) && !ground.Equals(destination) : destination.Equals(Vector3.zero))
            : string.IsNullOrEmpty(definitionId) && ground.Equals(Vector3.zero) &&
                destination.Equals(Vector3.zero) && !moving;

        internal bool Fits(Rect bounds) => !Present || (bounds.Contains(MapRoute.Flat(ground)) &&
            (!moving || bounds.Contains(MapRoute.Flat(destination))));

        internal static bool SupportsMovement(Map01MonsterDesign design) =>
            design != null && (design.Habitat is MonsterHabitat.Air or MonsterHabitat.Underground) && design.MovementStat > 0;

        internal static float HeightOffset(Map01MonsterDesign design) => HeightOffset(design.Habitat);
        internal static float HeightOffset(MonsterHabitat habitat) =>
            habitat == MonsterHabitat.Air ? PreviewOffset : -PreviewOffset;
    }

    public sealed partial class UnitCommand
    {
        private Map01MonsterDesign pendingMonsterPreview;
        private Map01MonsterDesign movingCreatureDesign;
        private SandboxCreatureCheckpoint sandboxCreature;
        private bool choosingCreatureDestination;
        internal SandboxCreatureCheckpoint SandboxCreature => sandboxCreature;
        internal GameObject SandboxMonsterPreview { get; private set; }
        internal string SandboxMonsterPreviewId { get; private set; }
        internal bool SandboxMonsterPreviewAiming => pendingMonsterPreview != null || choosingCreatureDestination;
        internal string SandboxMonsterPreviewNotice { get; private set; }
        internal event Action SandboxMonsterPreviewChanged;

        internal bool CanAimSandboxMonsterPreview => AcceptsSandboxInput &&
            SandboxMonsterPreview == null && !SandboxMonsterPreviewAiming &&
            !SandboxInstallationAiming && !SandboxInstallationWorking && !SandboxMember.Inventory.IsUsing;

        internal bool CanMoveSandboxCreature => AcceptsSandboxInput && SandboxMonsterPreview != null &&
            sandboxCreature.Present && !SandboxMonsterPreviewAiming && !SandboxInstallationAiming &&
            !SandboxInstallationWorking && !SandboxMember.Inventory.IsUsing;

        internal bool AimSandboxCreatureDestination()
        {
            if (!CanMoveSandboxCreature) return false;
            choosingCreatureDestination = true;
            ReportSandboxMonsterPreview("SandboxCreatureDestination");
            return true;
        }

        internal bool AimSandboxMonsterPreview(string id)
        {
            if (!CanAimSandboxMonsterPreview || Map01MonsterDesignCatalog.Find(id) is not { } design) return false;
            pendingMonsterPreview = design;
            ReportSandboxMonsterPreview("SandboxMonsterChoosePoint");
            return true;
        }

        internal void ConfirmSandboxMonsterPreview(Vector3? point)
        {
            if (!AcceptsSandboxInput || !SandboxMonsterPreviewAiming) return;
            if (choosingCreatureDestination)
            {
                if (!point.HasValue || !CheckpointNumber.Vector(point.Value) ||
                    !TrySandboxPresetPosition(point.Value, out var destination) || sandboxCreature.ground.Equals(destination))
                {
                    ReportSandboxMonsterPreview("SandboxMonsterInvalidPoint");
                    return;
                }
                choosingCreatureDestination = false;
                sandboxCreature.destination = destination;
                sandboxCreature.moving = true;
                ReportSandboxMonsterPreview(null);
                return;
            }

            var placement = new NeutralCreaturePlacement
                { definitionId = pendingMonsterPreview.Id, position = point.GetValueOrDefault() };
            if (!point.HasValue || MinimapLayout == null || !placement.TryResolve(MinimapLayout.Bounds, out var design) ||
                SandboxPlacementFloors is not { } floors ||
                floors.CheckPlacement(placement.position, Time.timeAsDouble) != MapPlacementResult.Placed ||
                (floors.FloorAt(SandboxMember.transform.position) == floors.FloorAt(placement.position) &&
                    (MapRoute.Flat(SandboxMember.transform.position) - MapRoute.Flat(placement.position)).sqrMagnitude <
                    floors.PlacementWidth * floors.PlacementWidth))
            {
                ReportSandboxMonsterPreview("SandboxMonsterInvalidPoint");
                return;
            }

            pendingMonsterPreview = null;
            if (SandboxCreatureCheckpoint.SupportsMovement(design))
                CreateSandboxCreature(placement);
            else
            {
                SandboxMonsterPreview = NeutralCreaturePlacement.CreateMarker(transform, "Sandbox Creature Preview", placement.position, design);
                SandboxMonsterPreviewId = placement.definitionId;
                ReportSandboxMonsterPreview(null);
            }
        }

        // A composition preview request may create one neutral sandbox entity without entering regular wave accounting.
        internal bool TryPlaceSandboxWaveCreature(SurvivalWaveRun.SpawnRequest request)
        {
            if (!CanAimSandboxMonsterPreview || ActiveEncounter != null || MinimapLayout == null ||
                !request.TryGetNeutralPlacement(MinimapLayout.Bounds, out var placement) ||
                !SandboxCreatureCheckpoint.SupportsMovement(Map01MonsterDesignCatalog.Find(placement.definitionId)) ||
                !IsAuthoredSandboxWavePoint(request.Point)) return false;

            CreateSandboxCreature(placement);
            return true;
        }

        private bool IsAuthoredSandboxWavePoint(SurvivalWaveRun.SpawnPoint point)
        {
            var map = MinimapLayout;
            for (int index = 0; index < map.wavePoints.Length; index++)
            {
                if (Map01Layout.WaveId(index) != point.Id) continue;
                var anchor = map.wavePoints[index];
                return map.Bounds.Contains(anchor) && MapRoute.TryGround(anchor, out var ground) && ground.Equals(point.Position);
            }
            return false;
        }

        private void CreateSandboxCreature(NeutralCreaturePlacement placement) =>
            RestoreSandboxCreature(new SandboxCreatureCheckpoint
                { id = Guid.NewGuid().ToString("N"), definitionId = placement.definitionId, ground = placement.position });

        private void RestoreSandboxCreature(SandboxCreatureCheckpoint saved)
        {
            if (!saved.Present) return;
            movingCreatureDesign = Map01MonsterDesignCatalog.Find(saved.definitionId);
            sandboxCreature = saved;
            float offset = SandboxCreatureCheckpoint.HeightOffset(movingCreatureDesign);
            SandboxMonsterPreview = NeutralCreaturePlacement.CreateMarker(transform, "Sandbox Creature Preview",
                saved.ground + Vector3.up * offset, movingCreatureDesign, visualHeight: Mathf.Max(0, -offset));
            SandboxMonsterPreviewId = saved.definitionId;
            ReportSandboxMonsterPreview(null);
        }

        private void AdvanceSandboxCreature(float delta)
        {
            if (!sandboxCreature.moving || SandboxMonsterPreview == null) return;
            float speed = movingCreatureDesign.MovementStat.Value * Map01Layout.MetersPerSecondPerStat;
            sandboxCreature.ground = Vector3.MoveTowards(sandboxCreature.ground, sandboxCreature.destination, speed * delta);
            SandboxMonsterPreview.transform.position = sandboxCreature.ground +
                Vector3.up * SandboxCreatureCheckpoint.HeightOffset(movingCreatureDesign);
            if (!sandboxCreature.ground.Equals(sandboxCreature.destination)) return;
            sandboxCreature.moving = false;
            sandboxCreature.destination = Vector3.zero;
            ReportSandboxMonsterPreview(null);
        }

        internal bool CancelSandboxMonsterPreview()
        {
            if (!SandboxMonsterPreviewAiming) return false;
            pendingMonsterPreview = null;
            choosingCreatureDestination = false;
            ReportSandboxMonsterPreview(null);
            return true;
        }

        internal void ClearSandboxMonsterPreview()
        {
            if (SandboxMonsterPreview != null)
            {
                SandboxMonsterPreview.SetActive(false);
                Destroy(SandboxMonsterPreview);
            }
            SandboxMonsterPreview = null;
            SandboxMonsterPreviewId = null;
            movingCreatureDesign = null;
            sandboxCreature = default;
            choosingCreatureDestination = false;
            pendingMonsterPreview = null;
            ReportSandboxMonsterPreview(null);
        }

        private void ReportSandboxMonsterPreview(string notice)
        {
            SandboxMonsterPreviewNotice = notice;
            SandboxMonsterPreviewChanged?.Invoke();
        }
    }
}
