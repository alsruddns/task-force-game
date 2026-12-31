using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        internal bool DevelopmentInstallationLightCovers(Vector3 point) =>
            DevelopmentInstallations.Any(site => site.Illuminates(point) &&
                SameDevelopmentInventoryFloor(site.transform.position, point));

        internal bool ToggleDevelopmentInstallationLight(InstalledStructure site)
        {
            if (!CanInteractDevelopmentInstallation(site) || !site.CanToggleLight) return false;
            site.ToggleLight();
            return true;
        }

        internal bool DevelopmentIsChargingAt(InstalledStructure site) => DevelopmentSkillMember is { } member &&
            trainingRoster.InstallationCharging.TryGetValue(member.Member.Id, out var current) && current == site;

        internal bool ToggleDevelopmentInstallationCharging(InstalledStructure site)
        {
            if (site == null || site.Kind != InstallationKind.Generator || !CanInteractDevelopmentInstallation(site)) return false;
            var member = DevelopmentSkillMember;
            if (DevelopmentIsChargingAt(site)) return trainingRoster.InstallationCharging.Remove(member.Member.Id);
            if (!member.CanExerciseRecovery || member.Energy >= member.MaximumEnergy || site.Energy <= 0) return false;
            selection.Selected[0].Navigation.Stop();
            trainingRoster.InstallationCharging[member.Member.Id] = site;
            return true;
        }

        private bool PlaceDevelopmentLightArea(SquadUnit unit, int slot, ItemInstance item, Vector3 point, double now)
        {
            var offset = MapRoute.Flat(point) - MapRoute.Flat(unit.transform.position);
            if (!DevelopmentPointInMap(point) || offset.sqrMagnitude > Encounter.InventoryLightRange * Encounter.InventoryLightRange)
                return false;
            return unit.Inventory.TryUseDevelopmentLight(slot, item, definition => trainingRoster.Reveals.Add(point, now,
                new VisionSettings.FlareSettings { radius = definition.Magnitude, durationSeconds = definition.Duration },
                planar: true, source: RevealSource.InventoryIllumination));
        }
    }

    internal sealed partial class DevelopmentRoster
    {
        internal Dictionary<int, InstalledStructure> InstallationCharging { get; } = new();
        internal Func<Vector3, Vector3, bool> InstallationContactFloor { get; set; }

        internal void RemoveInstallationCharging(InstalledStructure site)
        {
            foreach (int owner in InstallationCharging.Where(entry => entry.Value == site).Select(entry => entry.Key).ToArray())
                InstallationCharging.Remove(owner);
        }

        private void ExpireEnvironmentInstallations(double now)
        {
            for (int index = Installations.Count - 1; index >= 0; index--)
                if (Installations[index].ExpiresAt <= now) Installations[index].Remove();
        }

        private double EnvironmentInstallationStep(double seconds, double now)
        {
            if (InstallationCharging.Count > 0) seconds = Math.Min(seconds, 1);
            foreach (var site in Installations)
            {
                seconds = Math.Min(seconds, site.ExpiresAt - now);
                if (site.LightOn) seconds = Math.Min(seconds, site.Energy);
            }
            return seconds;
        }

        private void AdvanceEnvironmentInstallations(double now, double seconds)
        {
            foreach (var site in Installations)
            {
                if (site.Kind == InstallationKind.TrainingTankSupport)
                {
                    var owner = StateFor(site.Owner.DeploymentMember);
                    site.AdvanceTrainingTankSupport(now, seconds, owner.Progression.SkillRank(GrowthSkill.Training));
                    continue;
                }
                site.Advance((float)seconds);
                if (site.Kind != InstallationKind.Generator || InstallationCharging.Count == 0) continue;
                var users = InstallationCharging.Where(entry => entry.Value == site).Select(entry => states[entry.Key]).ToArray();
                foreach (var member in users)
                {
                    if (Expedition?.HasBoarded(member.Member.Id) == true || !member.CanChargeAt(site, InstallationContactFloor))
                        InstallationCharging.Remove(member.Member.Id);
                }
                int count = users.Count(member => InstallationCharging.ContainsKey(member.Member.Id));
                if (count == 0) continue;
                double share = site.GeneratorChargeShare((float)seconds, count);
                foreach (var member in users)
                    if (InstallationCharging.ContainsKey(member.Member.Id))
                        member.ReceiveEnvironmentEnergy(site.TransferEnergy(Math.Min(share, member.MaximumEnergy - member.Energy)));
                if (site.Energy <= 0) RemoveInstallationCharging(site);
            }
        }
    }

    internal sealed partial class DevelopmentRosterMember
    {
        internal bool CanChargeAt(InstalledStructure site, Func<Vector3, Vector3, bool> sameFloor)
        {
            if (Health <= 0 || !CanExerciseRecovery || Energy >= MaximumEnergy || Inventory.IsUsing ||
                navigation == null || navigation.HasDestination || sameFloor == null) return false;
            var origin = navigation.transform.position;
            var point = site.transform.position;
            return UnitInventory.InTransferRange(origin, point) && sameFloor(origin, point);
        }

        internal void ReceiveEnvironmentEnergy(double amount) => RestoreDevelopmentEnergy(amount);
    }

    internal sealed partial class UnitInventory
    {
        internal bool TryUseDevelopmentLight(int slot, ItemInstance expected, Action<ItemDefinition> reveal)
        {
            if (IsUsing || (uint)slot >= generalCount || At(slot) != expected ||
                !UnitCommand.DevelopmentLightItem(expected?.Definition)) return false;
            bool reusable = expected.Definition.Effect == ItemEffect.FlareTool;
            if (reusable && expected.Charges <= 0) return false;
            reveal(expected.Definition);
            if (!reusable || --expected.Charges == 0) RemoveFrom(slot, expected);
            Changed?.Invoke();
            return true;
        }
    }
}
