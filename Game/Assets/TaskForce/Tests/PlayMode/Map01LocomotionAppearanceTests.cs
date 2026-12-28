using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01LocomotionAppearanceTests
    {
        [UnityTest]
        public IEnumerator SoloVisualStateFollowsMovementAndRestoredPath() => Verify(1);

        [UnityTest]
        public IEnumerator EightVisualAdaptersReactOnlyToTheirOwnMovement() => Verify(8);

        private static IEnumerator Verify(int members)
        {
            float previousCaptureDelta = Time.captureDeltaTime;
            float previousTimeScale = Time.timeScale;
            Time.captureDeltaTime = 1f / 60;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), members), Is.True);
                var encounter = command.ActiveEncounter;
                var roaming = encounter.Roaming;
                for (int slot = 0; slot < roaming.Planned && roaming.Skipped < roaming.Planned; slot++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
                Assert.That(roaming.Created, Is.Zero);
                yield return null;
                yield return null;

                var unit = command.SquadMembers[0];
                var selection = command.GetComponent<UnitSelection>();
                var adapters = command.SquadMembers.Select(member => member.gameObject.AddComponent<LocomotionAppearance>()).ToArray();
                var stateChanges = new List<LocomotionAppearanceState>();
                adapters[0].StateChanged += stateChanges.Add;
                int otherChanges = 0;
                foreach (var adapter in adapters.Skip(1)) adapter.StateChanged += _ => otherChanges++;
                Assert.That(adapters.Select(adapter => adapter.State), Is.All.EqualTo(LocomotionAppearanceState.Idle));

                selection.SelectSingle(unit, false);
                Assert.That(command.MoveSelected(unit.transform.position + Vector3.forward * 45).Status,
                    Is.EqualTo(MoveCommandStatus.Success));
                yield return WaitFor(adapters[0], LocomotionAppearanceState.Walk);
                yield return null;
                Assert.That(stateChanges, Is.EqualTo(new[] { LocomotionAppearanceState.Walk }));

                command.ToggleSprintSelected();
                yield return WaitFor(adapters[0], LocomotionAppearanceState.Jog);
                Time.timeScale = 0;
                yield return null;
                yield return null;
                Assert.That(adapters[0].State, Is.EqualTo(LocomotionAppearanceState.Jog));
                Time.timeScale = previousTimeScale;
                Assert.That(stateChanges, Is.EqualTo(new[] { LocomotionAppearanceState.Walk, LocomotionAppearanceState.Jog }));
                Assert.That(otherChanges, Is.Zero);
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(checkpoint.squad.members[0].hasDestination, Is.True);
                Assert.That(checkpoint.squad.members[0].sprint, Is.True);

                command.Issue(Order.Stop);
                yield return WaitFor(adapters[0], LocomotionAppearanceState.Idle);
                command.Issue(Order.Stop);
                yield return null;
                Assert.That(stateChanges, Is.EqualTo(new[] {
                    LocomotionAppearanceState.Walk, LocomotionAppearanceState.Jog, LocomotionAppearanceState.Idle
                }));
                Assert.That(otherChanges, Is.Zero);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeDiagnostic(checkpoint, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(command.SquadMembers.Count, Is.EqualTo(members));
                var restored = command.SquadMembers.Select(member => member.gameObject.AddComponent<LocomotionAppearance>()).ToArray();
                yield return WaitFor(restored[0], LocomotionAppearanceState.Jog);
                Assert.That(restored.Skip(1).Select(adapter => adapter.State), Is.All.EqualTo(LocomotionAppearanceState.Idle));
                Assert.That(command.ActiveEncounter.Roaming.Created, Is.Zero);

                command.GetComponent<UnitSelection>().SelectSingle(command.SquadMembers[0], false);
                command.Issue(Order.Stop);
                yield return WaitFor(restored[0], LocomotionAppearanceState.Idle);
            }
            finally
            {
                Time.captureDeltaTime = previousCaptureDelta;
                Time.timeScale = previousTimeScale;
            }
        }

        private static IEnumerator WaitFor(LocomotionAppearance appearance, LocomotionAppearanceState state)
        {
            float deadline = Time.realtimeSinceStartup + 3;
            while (appearance.State != state && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(appearance.State, Is.EqualTo(state));
        }
    }
}
