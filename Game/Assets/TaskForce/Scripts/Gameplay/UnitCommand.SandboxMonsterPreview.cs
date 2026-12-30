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

        internal static GameObject CreateMarker(Transform parent, string name, Vector3 position, Map01MonsterDesign design)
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
            model.transform.localPosition = Vector3.up * model.GetComponent<Renderer>().localBounds.extents.y;
            return marker;
        }
    }

    public sealed partial class UnitCommand
    {
        private Map01MonsterDesign pendingMonsterPreview;
        internal GameObject SandboxMonsterPreview { get; private set; }
        internal string SandboxMonsterPreviewId { get; private set; }
        internal bool SandboxMonsterPreviewAiming => pendingMonsterPreview != null;
        internal string SandboxMonsterPreviewNotice { get; private set; }
        internal event Action SandboxMonsterPreviewChanged;

        internal bool CanAimSandboxMonsterPreview => AcceptsSandboxInput &&
            SandboxMonsterPreview == null && !SandboxMonsterPreviewAiming &&
            !SandboxInstallationAiming && !SandboxInstallationWorking && !SandboxMember.Inventory.IsUsing;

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
            SandboxMonsterPreview = NeutralCreaturePlacement.CreateMarker(transform, "Sandbox Creature Preview", placement.position, design);
            SandboxMonsterPreviewId = placement.definitionId;
            ReportSandboxMonsterPreview(null);
        }

        internal bool CancelSandboxMonsterPreview()
        {
            if (!SandboxMonsterPreviewAiming) return false;
            pendingMonsterPreview = null;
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
