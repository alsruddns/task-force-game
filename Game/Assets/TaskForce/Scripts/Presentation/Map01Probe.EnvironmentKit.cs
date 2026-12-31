using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool EnvironmentKitSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore13B") >= 0;
        internal static readonly Vector3 CampfirePad = new(-1096, 0, -1165);

        internal static InstalledStructure PlaceCampfireFixture(UnitCommand command, Vector3 point)
        {
            var encounter = command.ActiveEncounter;
            var unit = command.SquadMembers[0];
            if (!InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back)) return null;
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            int slot = CampfireSlot();
            if (slot == UnitInventory.GeneralSlots)
            {
                if (!unit.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("campfire")))) return null;
                slot = CampfireSlot();
            }
            var item = unit.Inventory.At(slot);

            int CampfireSlot()
            {
                int index = 0;
                while (index < UnitInventory.GeneralSlots && unit.Inventory.At(index)?.Definition.Installation != InstallationKind.Campfire)
                    index++;
                return index;
            }

            if (command.UseInventorySlot(slot) != SupplyActionResult.AimItem ||
                command.PlaceInventoryFlare(unit, slot, item, point) != SupplyActionResult.Installing) return null;
            encounter.AdvanceInstallations(Time.timeAsDouble + item.Definition.Duration + .001, .001f);
            return encounter.Installations.Count > 0 ? encounter.Installations[^1] : null;
        }

        internal static bool SetEnvironmentFixture(Encounter encounter, bool night, WeatherKind weather) =>
            encounter.WorldTime.TryRestore(new WorldTimeState(night ? 190 : 10)) && ApplyProbeWeather(encounter, weather, 0);

        private IEnumerator VerifyEnvironmentKitPlayer()
        {
            yield return null;
            int count = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfKitSolo") >= 0 ? 1 : 8;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            bool deployed = DeployRosterForProbe(command, profile, count);
            yield return null;
            yield return null;
            if (!deployed || command.ActiveEncounter == null)
            {
                Debug.LogError("TFCORE13B: formation failed.");
                Application.Quit(2);
                yield break;
            }

            var encounter = command.ActiveEncounter;
            var unit = command.SquadMembers[0];
            var actor = unit.GetComponent<Combatant>();
            var campfire = PlaceCampfireFixture(command, CampfirePad);
            bool snow = campfire != null && SetEnvironmentFixture(encounter, true, WeatherKind.Snow);
            double crit = actor.AttackProfile.CriticalChance;
            float sight = actor.SightRange(150);
            bool optic = unit.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("gear.night-vision"))) &&
                Math.Abs(actor.AttackProfile.CriticalChance - crit - EquipmentContent.NightVisionCritical) < .00001 &&
                Mathf.Abs(actor.SightRange(150) - sight - EquipmentContent.NightVisionSight) < .01f;
            command.GetComponent<RtsInputController>().SelectInstallation(campfire);
            yield return null;
            bool hud = GameObject.Find("Installation status")?.GetComponent<Text>().text.Contains(
                UiText.Get("CampfireWarming"), StringComparison.Ordinal) == true;
            bool guide = Press("Pause Match") && Press("Open Encyclopedia") &&
                profile.Encyclopedia.KnowsItem("campfire") && profile.Encyclopedia.KnowsItem("gear.night-vision") &&
                !command.AcceptsWorldInput && Press("Encyclopedia Back") && Press("Resume Match");
            float campfireRate = FacilityRecoverySettings.Read(command.MinimapLayout, InstallationKind.Campfire).Rate;
            bool healing = snow && encounter.CampfireRecoveryAt(unit.transform.position, Time.timeAsDouble) == campfireRate;
            if (campfire != null) encounter.AdvanceInstallations(campfire.ExpiresAt, .01f);
            bool expired = campfire != null && !campfire.Active && encounter.CampfireRecoveryAt(unit.transform.position, Time.timeAsDouble) == 0;
            bool pass = count == command.SquadMembers.Count && healing && optic && hud && guide && expired;
            Debug.Log($"TFCORE13B: members={count}; healing={healing}; nightVision={optic}; HUD={hud}; guide={guide}; expired={expired}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }
    }
}
