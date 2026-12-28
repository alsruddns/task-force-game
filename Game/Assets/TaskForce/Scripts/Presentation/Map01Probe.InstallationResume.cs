using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool InstallationResumeSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore12B") >= 0;
        private static InstallationResumeFixture installationFixture;
        private static string installationSaveFolder;
        private static TraitProfile installationProfile;

        internal sealed class InstallationResumeFixture
        {
            private static readonly Vector3 Pad = new(-1096, 0, -1165);
            private Guid lightId, waitingId, recoveredId;
            private double energy;
            internal int Count { get; private set; }
            internal string RunId { get; private set; }

            internal bool Prepare(UnitCommand command, int count)
            {
                Count = count;
                var encounter = command.ActiveEncounter;
                RunId = encounter.RunId;
                var first = encounter.SquadCombatants[0];
                var light = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
                lightId = light.InstanceId;
                energy = first.Energy;
                double now = Time.timeAsDouble;
                if (count > 1)
                {
                    var second = encounter.SquadCombatants[1];
                    var third = encounter.SquadCombatants[2];
                    var waiting = new ItemInstance(light.Definition);
                    var recovered = new ItemInstance(light.Definition);
                    waitingId = waiting.InstanceId;
                    recoveredId = recovered.InstanceId;
                    var recoveryPad = Pad + Vector3.forward * 6;
                    if (!Warp(second, Pad, Vector3.forward)) return PreparationFailed("contender spawn", Pad);
                    if (!Warp(third, recoveryPad, Vector3.back)) return PreparationFailed("recovery spawn", recoveryPad);
                    if (!third.InstallationOwner.Inventory.TryStore(recovered)) return PreparationFailed("recovery item store", recoveryPad);
                    double recoveryStarted = now - recovered.Definition.Duration;
                    if (!encounter.BeginItemInstallation(third, 0, recovered, recoveryPad, 0, recoveryStarted))
                        return PreparationFailed($"recovery placement ({encounter.PlacementFloors.CheckPlacement(recoveryPad, now)})", recoveryPad);
                    // Use the same deadline expression as BeginItemInstallation. Backdating and
                    // adding the duration can round to a value just after the current time.
                    double recoveryReadyAt = recoveryStarted + recovered.Definition.Duration;
                    encounter.AdvanceInstallations(recoveryReadyAt, .01f);
                    if (encounter.Installations.Count != 1)
                        return PreparationFailed($"recovery item completion ({encounter.Installations.Count} placed, " +
                            $"{encounter.InstallationActionLabel(third)}, deadline {recoveryReadyAt:R})",
                            recoveryPad);
                    if (!encounter.BeginRecovery(third, encounter.Installations[0], recoveryReadyAt))
                        return PreparationFailed("recovery start", recoveryPad);
                    if (!second.InstallationOwner.Inventory.TryStore(waiting) ||
                        !encounter.BeginItemInstallation(second, 0, waiting, Pad, 0, now))
                        return PreparationFailed("contender placement", Pad);
                }

                // Shorten the first order within the fixture so the original placement wins the shared cell.
                if (!Warp(first, Pad, Vector3.back) || !first.InstallationOwner.Inventory.TryStore(light) ||
                    !encounter.BeginItemInstallation(first, 0, light, Pad, 90, now - .5))
                    return PreparationFailed("first placement", Pad);
                return true;
            }

            private static bool PreparationFailed(string step, Vector3 point)
            {
                Debug.LogWarning($"Installation resume fixture: {step} failed at {point:F2}.");
                return false;
            }

            internal bool CheckResume(UnitCommand command, bool cancelled = false)
            {
                var encounter = command.ActiveEncounter;
                if (encounter?.RunId != RunId || command.SquadMembers.Count != Count) return false;
                var first = encounter.SquadCombatants[0];
                var others = Count > 1;
                var second = others ? encounter.SquadCombatants[1] : null;
                var third = others ? encounter.SquadCombatants[2] : null;
                if (first.InstallationOwner.Inventory.At(0)?.InstanceId != lightId ||
                    encounter.InstallationActionLabel(first) != (cancelled ? null : "InventoryInstalling") ||
                    (others && (encounter.InstallationActionLabel(second) != "InventoryInstalling" ||
                        encounter.InstallationActionLabel(third) != "InstallationRecovering"))) return false;
                if (!cancelled && (encounter.CaptureCheckpoint(out var snapshot) != CheckpointStatus.Ok ||
                    !snapshot.installationOrders.Any(row => row.reference == lightId.ToString("N") && row.remaining is > .3 and <= 1.5)))
                    return false;

                double now = Time.timeAsDouble;
                encounter.AdvanceInstallations(now + .2, .01f);
                if (encounter.Installations.Count != (others ? 1 : 0) || first.InstallationOwner.Inventory.At(0)?.InstanceId != lightId)
                    return false;

                // Complete the first deadline before the contender and recovery reach theirs.
                encounter.AdvanceInstallations(now + 1.6, .01f);
                encounter.AdvanceInstallations(now + 3, .01f);
                encounter.AdvanceInstallations(now + 4, .01f);
                if (cancelled)
                    return !others && encounter.Installations.Count == 0 &&
                        first.InstallationOwner.Inventory.At(0)?.InstanceId == lightId &&
                        command.SkippedCheckpointOrders.Any(message => message.Contains("installation placement"));
                return encounter.Installations.Count == 1 && encounter.Installations[0].Item?.InstanceId == lightId &&
                    encounter.Installations[0].Kind == InstallationKind.Light &&
                    Mathf.Abs(Mathf.DeltaAngle(encounter.Installations[0].transform.eulerAngles.y, 90)) < .01f &&
                    encounter.Installations[0].Owner == first.InstallationOwner && first.InstallationOwner.Inventory.At(0) == null &&
                    Math.Abs(first.Energy - energy) < .2 &&
                    (!others || (second.InstallationOwner.Inventory.At(0)?.InstanceId == waitingId &&
                        third.InstallationOwner.Inventory.At(0)?.InstanceId == recoveredId &&
                        third.InstallationOwner.Inventory.Count("placed-light") == 1));
            }

            internal static bool WarpForPlacement(SquadUnit unit, Vector3 point, Vector3 direction)
            {
                var navigation = unit.Navigation;
                return navigation.TrySpawnPosition(point + direction * .8f, 1, out var landing) &&
                    navigation.Agent.Warp(landing);
            }

            private static bool Warp(Combatant actor, Vector3 point, Vector3 direction) =>
                WarpForPlacement(actor.InstallationOwner, point, direction);
        }

        private IEnumerator VerifyInstallationResumePlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            if (installationFixture == null)
            {
                installationProfile = new TraitProfile();
                installationSaveFolder = Path.Combine(Path.GetTempPath(), "TaskForce-InstallResume-" + Guid.NewGuid().ToString("N"));
                command.UseIsolatedSaves(installationSaveFolder);
                int count = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfInstallSolo") >= 0 ? 1 : 8;
                if (DeployRosterForProbe(command, installationProfile, count))
                {
                    yield return null;
                    var fixture = new InstallationResumeFixture();
                    if (fixture.Prepare(command, count) && Press("Pause Match") && Press("Save and End Match Session"))
                    {
                        installationFixture = fixture;
                        if (Press("Confirm Match Save"))
                        {
                            // Scene reload restarts the probe with the isolated fixture.
                            yield break;
                        }
                    }
                }
                Debug.LogError("TFCORE12B: could not stage the installation save.");
                Application.Quit(2);
                yield break;
            }

            command.UseIsolatedSaves(installationSaveFolder);
            GetComponent<FormationPanel>().UseTraitProfile(installationProfile);
            yield return null;
            bool continued = Press("Match Save Browser") && Press("Continue Slot 0");
            yield return null;
            bool pass = continued && installationFixture.CheckResume(command);
            Debug.Log($"TFCORE12B: members={installationFixture.Count}; continued={continued}; pass={pass}.");
            if (command.PlayerSaves.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok)
                foreach (var slot in slots) command.PlayerSaves.Delete(MatchSaveType.Manual, slot.Id);
            Application.Quit(pass ? 0 : 2);
        }
    }
}
