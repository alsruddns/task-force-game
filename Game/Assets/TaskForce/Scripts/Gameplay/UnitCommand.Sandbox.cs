using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        internal SquadUnit SandboxMember { get; private set; }
        internal bool AcceptsSandboxInput => SandboxMember != null && Time.timeScale > 0 &&
            Time.frameCount > sandboxEnteredFrame;
        internal event Action SandboxSuppliesChanged;
        internal string SandboxSupplyNotice { get; private set; }
        internal IReadOnlyList<ItemDefinition> SandboxSupplyOptions { get; private set; } = Array.Empty<ItemDefinition>();
        internal IReadOnlyList<SupplyCrate> SandboxPiles { get; private set; } = Array.Empty<SupplyCrate>();
        private int sandboxEnteredFrame;
        private readonly List<SquadUnit> sandboxHiddenUnits = new();
        private readonly List<SquadUnit> sandboxPriorSelection = new();

        internal bool EnterSandboxSession()
        {
            if (!HasMapSettlement || encounterStarted || restoreAttempted || SandboxMember != null) return false;
            if (selection.Units.Count == 0 || !selection.Units[0].Navigation.IsReady) return false;

            var template = selection.Units[0];
            if (template.GetComponent<Combatant>() != null || template.Inventory != null) return false;
            var preview = template.CreateDeploymentSlot("map01-sandbox-avatar", template.transform.position);
            if (!preview.Navigation.IsReady)
            {
                preview.gameObject.SetActive(false);
                Destroy(preview.gameObject);
                return false;
            }

            sandboxPriorSelection.AddRange(selection.Selected);
            foreach (var unit in selection.Units)
            {
                if (!unit.gameObject.activeSelf) continue;
                sandboxHiddenUnits.Add(unit);
                unit.gameObject.SetActive(false);
            }
            preview.Inventory = UnitInventory.CreateSandboxPack();
            SandboxSupplyOptions = Array.FindAll(new[]
            {
                ItemDefinition.ForSupply(settings.supplies?.treatment),
                ItemDefinition.ForSupply(settings.supplies?.infectionCure),
                EquipmentContent.Find("energy"), EquipmentContent.Find("stamina")
            }, definition => definition != null && (definition.Kind is ItemKind.Treatment or ItemKind.InfectionCure ||
                definition.Effect is ItemEffect.Energy or ItemEffect.Stamina));
            selection.Register(preview);
            selection.SelectSingle(preview, false);
            SandboxMember = preview;
            sandboxEnteredFrame = Time.frameCount;
            return true;
        }

        internal void PlaceSandboxSupply(int index)
        {
            if (!AcceptsSandboxInput || (uint)index >= SandboxSupplyOptions.Count || SandboxPiles.Count != 0) return;
            var navigation = SandboxMember.Navigation;
            Vector3 position = SandboxMember.transform.position;
            float radius = settings.MovementSettings.sampleRadius;
            if (settings.supplies?.IsValid != true || !navigation.IsReady ||
                !navigation.TrySpawnPosition(position, radius, out var point) ||
                (FloorRules != null && !FloorRules.AllowsMoveSnap(position, point)) ||
                !navigation.CanReachDirectly(point))
            {
                ReportSandboxSupply("SandboxSupplyBadGround");
                return;
            }

            var definition = SandboxSupplyOptions[index];
            SandboxPiles = new[] { new SupplyCrate(point, new[] { new ItemInstance(definition) }, settings.supplies.pickupDistance) };
            ReportSandboxSupply("SandboxSupplyPlaced");
        }

        internal bool TryPickSandboxSupply(Camera camera, Vector2 pointer)
        {
            if (!AcceptsSandboxInput || SandboxPiles.Count == 0) return false;
            var pile = SupplyMarkers.Pick(camera, SandboxPiles, pointer, SandboxSupplyVisibility);
            if (pile == null) return false;
            PickUpSandboxSupply();
            return true;
        }

        internal void PickUpSandboxSupply()
        {
            if (!AcceptsSandboxInput || SandboxPiles.Count == 0) return;
            var pile = SandboxPiles[0];
            if (!pile.InRange(SandboxMember.transform.position) || !SandboxMember.Navigation.CanReachDirectly(pile.Position))
            {
                ReportSandboxSupply("SandboxSupplyTooFar");
                return;
            }

            var result = pile.Take(SandboxMember.Inventory, alive: true, SandboxMember.transform.position);
            if (result == SupplyActionResult.Collected) SandboxPiles = Array.Empty<SupplyCrate>();
            ReportSandboxSupply(result == SupplyActionResult.Collected ? "SupplyCollected" : "InventoryFull");
        }

        internal void CancelSandboxSupply()
        {
            if (!AcceptsSandboxInput || SandboxPiles.Count == 0) return;
            SandboxPiles = Array.Empty<SupplyCrate>();
            ReportSandboxSupply("SandboxSupplyCancelled");
        }

        internal static SupplyMarkerVisibility SandboxSupplyVisibility(SupplyCrate _) => SupplyMarkerVisibility.Normal;

        private void ReportSandboxSupply(string key)
        {
            SandboxSupplyNotice = key;
            SandboxSuppliesChanged?.Invoke();
        }

        internal void ExitSandboxSession()
        {
            if (SandboxMember == null) return;
            var preview = SandboxMember;
            SandboxMember = null;
            SandboxPiles = Array.Empty<SupplyCrate>();
            SandboxSupplyOptions = Array.Empty<ItemDefinition>();
            SandboxSupplyNotice = null;
            preview.Inventory = null;
            selection.Unregister(preview);
            preview.gameObject.SetActive(false);
            Destroy(preview.gameObject);
            foreach (var unit in sandboxHiddenUnits) unit.gameObject.SetActive(true);
            sandboxHiddenUnits.Clear();
            foreach (var unit in sandboxPriorSelection) selection.SelectSingle(unit, true);
            sandboxPriorSelection.Clear();
        }
    }
}
