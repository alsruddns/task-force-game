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
        internal event Action SandboxRecoveryChanged;
        internal string SandboxSupplyNotice { get; private set; }
        internal WeatherKind SandboxWeather { get; private set; } = WeatherKind.None;
        internal IReadOnlyList<ItemDefinition> SandboxSupplyOptions { get; private set; } = Array.Empty<ItemDefinition>();
        internal IReadOnlyList<SupplyCrate> SandboxPiles { get; private set; } = Array.Empty<SupplyCrate>();
        internal (double Health, double Energy, double Stamina, bool Affected) SandboxRecovery { get; private set; }
        internal (int Health, int Energy, float Stamina) SandboxRecoveryMaximum
        {
            get
            {
                var role = MatchCoreRules.ForRole(MatchCoreRules.DefaultRoleId);
                return (role.Health, role.Energy, SandboxMember?.Navigation.StaminaCapacity ?? 0);
            }
        }

        private int sandboxEnteredFrame;
        private Pose sandboxInitialPose;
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
            }, UnitInventory.IsSandboxRecovery);
            selection.Register(preview);
            selection.SelectSingle(preview, false);
            SandboxMember = preview;
            sandboxInitialPose = new Pose(preview.transform.position, preview.transform.rotation);
            InitializeSandboxInstallation();
            RestoreSandboxRecovery();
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

        internal void SetSandboxWeather(WeatherKind weather)
        {
            if (!AcceptsSandboxInput || weather == SandboxWeather || weather is not (WeatherKind.None or WeatherKind.Snow)) return;
            SandboxWeather = weather;
            SandboxSuppliesChanged?.Invoke();
        }

        internal void SetSandboxRecoverySample()
        {
            if (!AcceptsSandboxInput) return;
            SandboxMember.Inventory.CancelUse();
            SandboxRecovery = (1, 0, 0, true);
            ReportSandboxSupply("SandboxRecoverySampleSet");
        }

        internal void UseSandboxRecovery(int slot)
        {
            if (!AcceptsSandboxInput) return;
            var pack = SandboxMember.Inventory;
            if (pack.IsUsing || SandboxInstallationWorking || SandboxInstallationAiming) return;
            var result = pack.BeginSandboxRecovery(slot, Time.timeAsDouble,
                definition => SandboxRecovery != ApplySandboxRecoveryValue(definition));
            if (result == SupplyActionResult.Treating) SandboxMember.Navigation.Stop();
            ReportSandboxSupply(result == SupplyActionResult.Treating ? "SandboxRecoveryUsing" : "SandboxRecoveryNoEffect");
        }

        internal void CancelSandboxRecovery()
        {
            if (SandboxMember?.Inventory?.CancelUse() == true) ReportSandboxSupply("SandboxRecoveryCancelled");
        }

        private void Update()
        {
            AdvanceManualAid();
            if (!AcceptsSandboxInput) return;
            double now = Time.timeAsDouble;
            AdvanceSandboxInstallations(now, Time.deltaTime);
            AdvanceSandboxCreature(Time.deltaTime);
            if (SandboxMember.Inventory is not { IsUsing: true } pack) return;
            var result = pack.AdvanceSandboxRecovery(Time.timeAsDouble, definition =>
            {
                var next = ApplySandboxRecoveryValue(definition);
                if (next == SandboxRecovery) return false;
                SandboxRecovery = next;
                return true;
            });
            if (result != SupplyActionResult.Treating)
                ReportSandboxSupply(result == SupplyActionResult.ItemApplied ? "SandboxRecoveryApplied" : "SandboxRecoveryNoEffect");
        }

        private (double, double, double, bool) ApplySandboxRecoveryValue(ItemDefinition definition)
        {
            var (hp, mp, stamina, affected) = SandboxRecovery;
            var limit = SandboxRecoveryMaximum;
            if (definition.Kind == ItemKind.Treatment) hp = Math.Min(limit.Health, hp + definition.TreatmentHealing);
            else if (definition.Kind == ItemKind.InfectionCure) affected = false;
            else if (definition.Effect == ItemEffect.Energy) mp = Math.Min(limit.Energy, mp + definition.Magnitude);
            else if (definition.Effect == ItemEffect.Stamina) stamina = Math.Min(limit.Stamina, stamina + definition.Magnitude);
            return (hp, mp, stamina, affected);
        }

        internal SandboxPreset CaptureSandboxPreset(MatchCameraPose camera)
        {
            if (!AcceptsSandboxInput || SandboxMember.Inventory.IsUsing || SandboxInstallationAiming || SandboxInstallationWorking)
                return null;
            var member = SandboxMember;
            if (!TrySandboxPresetPosition(member.transform.position, out var position)) return null;
            var items = new List<SandboxPreset.Supply>(member.Inventory.Capacity);
            for (int slot = 0; slot < member.Inventory.Capacity; slot++)
            {
                var item = member.Inventory.At(slot);
                if (!UnitInventory.IsSandboxRecovery(item?.Definition)) continue;
                items.Add(new SandboxPreset.Supply
                {
                    slot = slot, id = item.Definition.Id, quantity = member.Inventory.Quantity(slot)
                });
            }
            var (health, energy, stamina, affected) = SandboxRecovery;
            return new SandboxPreset
            {
                position = position, yaw = member.transform.eulerAngles.y, camera = camera,
                health = health, energy = energy, stamina = stamina, affected = affected,
                weather = SandboxWeather, supplies = items.ToArray(), creature = sandboxCreature
            };
        }

        internal bool ApplySandboxPreset(SandboxPreset preset)
        {
            if (SandboxMember == null || preset?.Valid != true) return false;
            var maximum = SandboxRecoveryMaximum;
            if (preset.health > maximum.Health || preset.energy > maximum.Energy || preset.stamina > maximum.Stamina)
                return false;
            if (!TrySandboxPresetPosition(preset.position, out var target) || !preset.creature.Fits(mapPreview.Bounds)) return false;
            var pack = UnitInventory.RestoreSandboxPack(preset.supplies, FindSandboxSupply);
            if (pack == null || !RestartSandboxAt(new Pose(target, Quaternion.Euler(0f, preset.yaw, 0f)), pack,
                (preset.health, preset.energy, preset.stamina, preset.affected), preset.weather)) return false;
            RestoreSandboxCreature(preset.creature);
            return true;

            ItemDefinition FindSandboxSupply(string id)
            {
                foreach (var candidate in SandboxSupplyOptions)
                    if (candidate.Id == id) return candidate;
                return null;
            }
        }

        private bool TrySandboxPresetPosition(Vector3 position, out Vector3 target)
        {
            target = default;
            var navigation = SandboxMember.Navigation;
            var bounds = mapPreview.Bounds;
            return navigation.IsReady && bounds.Contains(MapRoute.Flat(position)) &&
                navigation.TrySpawnPosition(position, .2f, out target) && bounds.Contains(MapRoute.Flat(target)) &&
                SandboxPlacementFloors?.AllowsMoveSnap(position, target) != false;
        }

        internal bool ResetSandboxSession()
        {
            if (!AcceptsSandboxInput) return false;
            var maximum = SandboxRecoveryMaximum;
            return RestartSandboxAt(sandboxInitialPose, UnitInventory.CreateSandboxPack(),
                (maximum.Health, maximum.Energy, maximum.Stamina, false), WeatherKind.None);
        }

        private bool RestartSandboxAt(Pose pose, UnitInventory pack,
            (double Health, double Energy, double Stamina, bool Affected) recovery, WeatherKind weather)
        {
            var member = SandboxMember;
            var navigation = member.Navigation;
            if (!navigation.IsReady || !navigation.Agent.Warp(pose.position))
            {
                ReportSandboxSupply("SandboxResetUnavailable");
                return false;
            }

            navigation.Stop();
            navigation.ResetStamina();
            member.transform.rotation = pose.rotation;
            member.Inventory.CancelUse();
            member.Inventory = pack;
            SandboxPiles = Array.Empty<SupplyCrate>();
            ResetSandboxInstallation();
            ClearSandboxMonsterPreview();
            SandboxWeather = weather;
            SandboxRecovery = recovery;
            selection.SelectSingle(member, false);
            sandboxEnteredFrame = Time.frameCount;
            ReportSandboxSupply("SandboxResetApplied");
            return true;
        }


        private void RestoreSandboxRecovery()
        {
            var maximum = SandboxRecoveryMaximum;
            SandboxRecovery = (maximum.Health, maximum.Energy, maximum.Stamina, false);
        }

        internal void ExitSandboxSession()
        {
            if (SandboxMember == null) return;
            var preview = SandboxMember;
            ClearSandboxInstallation();
            ClearSandboxMonsterPreview();
            SandboxMember = null;
            sandboxInitialPose = default;
            SandboxPiles = Array.Empty<SupplyCrate>();
            SandboxSupplyOptions = Array.Empty<ItemDefinition>();
            SandboxSupplyNotice = null;
            SandboxRecovery = default;
            SandboxWeather = WeatherKind.None;
            preview.Inventory.CancelUse();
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
