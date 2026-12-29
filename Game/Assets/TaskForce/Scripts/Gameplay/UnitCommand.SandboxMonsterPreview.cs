using System;
using UnityEngine;

namespace TaskForce.Rts
{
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
            if (point is not Vector3 position || SandboxPlacementFloors is not { } floors ||
                floors.CheckPlacement(position, Time.timeAsDouble) != MapPlacementResult.Placed ||
                (floors.FloorAt(SandboxMember.transform.position) == floors.FloorAt(position) &&
                    (MapRoute.Flat(SandboxMember.transform.position) - MapRoute.Flat(position)).sqrMagnitude <
                    floors.PlacementWidth * floors.PlacementWidth))
            {
                ReportSandboxMonsterPreview("SandboxMonsterInvalidPoint");
                return;
            }

            var design = pendingMonsterPreview;
            pendingMonsterPreview = null;
            var shape = design.Stationary ? PrimitiveType.Cylinder : design.Habitat switch
            {
                MonsterHabitat.Air => PrimitiveType.Sphere,
                MonsterHabitat.Underground => PrimitiveType.Cube,
                _ => PrimitiveType.Capsule
            };
            var preview = new GameObject("Sandbox Creature Preview");
            preview.transform.SetParent(transform, false);
            preview.transform.position = position;
            var model = GameObject.CreatePrimitive(shape);
            var collider = model.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            model.transform.SetParent(preview.transform, false);
            model.transform.localPosition = Vector3.up * model.GetComponent<Renderer>().localBounds.extents.y;

            SandboxMonsterPreview = preview;
            SandboxMonsterPreviewId = design.Id;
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
