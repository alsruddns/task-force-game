using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool appearanceNativeRunning;
        private static bool AppearanceSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore15B") >= 0;

        internal static IEnumerator VerifyAppearancePlayer()
        {
            if (!Application.isBatchMode || SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                Application.Quit(2);
                yield break;
            }
            int count = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfAppearanceSolo") >= 0 ? 1 : 8;
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            bool passed = false;
            yield return ExerciseAppearance(count, outcome => passed = outcome);
            passed &= PlayerPrefs.GetString(TraitProfile.SaveKey) == regular;
            Debug.Log($"TFCORE15B: members={count}; isolated={PlayerPrefs.GetString(TraitProfile.SaveKey) == regular}; pass={passed}.");
            Application.Quit(passed ? 0 : 2);
        }

        internal static IEnumerator ExerciseAppearance(int count, Action<bool> done)
        {
            yield return null;
            string directory = Path.Combine(Path.GetTempPath(), "TaskForce-Appearance-" + Guid.NewGuid().ToString("N"));
            var profile = new TraitProfile();
            var command = FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(directory);
            try
            {
                bool deployed = DeployRosterForProbe(command, profile, count);
                if (deployed)
                {
                    // This visual fixture skips initial NPC spawn requests without instantiating actors.
                    var roaming = command.ActiveEncounter.Roaming;
                    for (int batch = 0; batch < 300 && roaming != null &&
                        roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                        roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                    deployed = roaming != null && roaming.Created == 0 && roaming.Skipped == roaming.Planned;
                }
                yield return null;
                yield return null;

                bool formation = deployed && command.SquadMembers.Count == count;
                string liveError = formation ? ExerciseAppearanceInventory(command) : "formation";
                if (liveError != null)
                {
                    Debug.LogError($"TFCORE15B: live fixture failed at {liveError}; squad={command.SquadMembers.Count}; " +
                        $"registered={command.ActiveEncounter != null}; roamingSkipped={command.ActiveEncounter?.Roaming?.Skipped}.");
                    done(false);
                    yield break;
                }
                var ids = command.SquadMembers.Select(unit => unit.UnitId).ToArray();
                var equipped = command.SquadMembers[0].Inventory.At(UnitInventory.ArmorSlot);
                bool saved = Press("Pause Match") && Press("Create Match Save");
                if (saved)
                {
                    GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Appearance fixture";
                    saved = Press("Confirm Match Save") &&
                        command.PlayerSaves.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok &&
                        slots.Count == 1 && slots[0].CanResume && Press("Resume Match");
                }
                if (!saved)
                {
                    Debug.LogError("TFCORE15B: manual save fixture failed.");
                    done(false);
                    yield break;
                }

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(directory);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                bool browser = Press("Match Save Browser");
                bool selected = browser && Press("Continue Slot 0");
                yield return null;
                yield return null;

                bool resumed = command.ActiveEncounter != null;
                bool matching = selected && resumed && command.SquadMembers.Select(unit => unit.UnitId).SequenceEqual(ids) &&
                    command.SquadMembers.Select(unit => unit.GetComponent<EquipmentAppearance>()).Distinct().Count() == count &&
                    command.SquadMembers[0].GetComponent<EquipmentAppearance>().ArmorId == InventoryCatalog.Light.Id &&
                    command.SquadMembers[0].Inventory.At(UnitInventory.ArmorSlot)?.InstanceId == equipped.InstanceId &&
                    ShowsArmorTint(command.SquadMembers[0]) &&
                    command.SquadMembers.Skip(1).All(HasDefaultAppearance);
                Debug.Log($"TFCORE15B: live=True; manualSave={saved}; browser={browser}; selected={selected}; " +
                    $"resumed={resumed}; resumeAndIdentity={matching}; squad={count}.");
                done(matching);
            }
            finally
            {
                Time.timeScale = 1;
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            }
        }

        private static string ExerciseAppearanceInventory(UnitCommand command)
        {
            if (!command.SquadMembers.All(HasDefaultAppearance) ||
                command.SquadMembers.Select(unit => unit.UnitId).Distinct().Count() != command.SquadMembers.Count ||
                !Press("Select member 1")) return "default appearances or selection";
            var unit = command.SquadMembers[0];
            var appearance = unit.GetComponent<EquipmentAppearance>();
            int changes = 0;
            appearance.AppearanceChanged += _ => changes++;
            if (!PickUpAppearanceArmor(command, unit) || appearance.ArmorId != InventoryCatalog.Light.Id ||
                changes != 1 || !ShowsArmorTint(unit)) return "first pickup or tint";
            var equipped = unit.Inventory.At(UnitInventory.ArmorSlot);
            if (!PickUpAppearanceArmor(command, unit) || unit.Inventory.At(UnitInventory.ArmorSlot) == equipped ||
                changes != 1 || !ShowsArmorTint(unit)) return "same-ID replacement";
            appearance.SetSkinId("unmapped-preview-skin");
            appearance.SetSkinId("unmapped-preview-skin");
            bool fallbackSafe = changes == 2 && appearance.SkinId == "unmapped-preview-skin" && ShowsArmorTint(unit);
            appearance.SetSkinId(null);
            if (!fallbackSafe || changes != 3) return "skin fallback";
            if (GameObject.Find("Inventory F8") == null || !Press("Drop Armor Button") ||
                appearance.ArmorId != null || changes != 4 || !ShowsTorsoDefault(unit)) return "drop and default tint";
            if (!PickUpAppearanceArmor(command, unit) || appearance.ArmorId != InventoryCatalog.Light.Id || changes != 5 ||
                !ShowsArmorTint(unit)) return "re-equip";
            return command.SquadMembers.Skip(1).All(HasDefaultAppearance) ? null : "teammate appearance";
        }

        private static bool PickUpAppearanceArmor(UnitCommand command, SquadUnit unit)
        {
            var crate = new SupplyCrate(unit.transform.position, new ItemInstance(InventoryCatalog.Light), 2);
            ((List<SupplyCrate>)command.ActiveEncounter.SupplyCrates).Insert(0, crate);
            return command.TakeNearbySupply() == SupplyActionResult.Collected;
        }

        private static bool HasDefaultAppearance(SquadUnit unit) =>
            unit.GetComponent<EquipmentAppearance>() is { ArmorId: "armor.basic" } &&
            ShowsTorsoDefault(unit);

        private static bool ShowsArmorTint(SquadUnit unit) =>
            unit.GetComponent<EquipmentAppearance>().PrototypeTint is Color tint &&
            MatchesTorsoColor(unit, tint);

        private static bool ShowsTorsoDefault(SquadUnit unit) =>
            unit.GetComponent<EquipmentAppearance>().PrototypeTint == null && MatchesTorsoColor(unit, null);

        private static Renderer Torso(SquadUnit unit) =>
            unit.transform.Find("VisualModel/Torso")?.GetComponent<Renderer>();

        private static bool MatchesTorsoColor(SquadUnit unit, Color? tint)
        {
            var renderer = Torso(unit);
            if (renderer == null) return false;
            var material = renderer.sharedMaterial;
            bool nullDevice = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
            if (material == null) return nullDevice;
            string color = material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            if (!material.HasProperty(color)) return nullDevice;
            int property = Shader.PropertyToID(color);
            Color baseline = material.GetColor(property);
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            if (nullDevice && !Application.isEditor && !block.HasColor(property))
                return !tint.HasValue || unit.GetComponent<EquipmentAppearance>().PrototypeTint == tint;
            Color actual = block.HasColor(property) ? block.GetColor(property) : baseline;
            return actual == (tint ?? baseline);
        }
    }
}
