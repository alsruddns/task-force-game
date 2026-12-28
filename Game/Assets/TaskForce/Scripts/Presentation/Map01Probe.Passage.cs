using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool PassageSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore12C") >= 0;

        private IEnumerator VerifyPassagePlayer()
        {
            yield return null;
            int count = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfPassageSolo") >= 0 ? 1 : 8;
            var command = GetComponent<UnitCommand>();
            bool deployed = DeployRosterForProbe(command, new TraitProfile(), count);
            yield return null;
            yield return null;
            if (!deployed || command.SquadMembers.Count != count || !Press("Select squad"))
            {
                Debug.LogError("TFCORE12C: formation or squad selection unavailable.");
                Application.Quit(2);
                yield break;
            }

            int routes = 0, bridges = 0;
            foreach (var region in layout.regions)
                foreach (var candidate in layout.rescueCandidates)
                    if (MapRoute.TryMeasure(region.center, candidate, out _, out _)) routes++;
            foreach (var bridge in layout.internalBridges.Concat(layout.outerBridges))
                if (MapRoute.TryGround(bridge.from, out var from) && MapRoute.TryGround(bridge.to, out var to) &&
                    !NavMesh.Raycast(from, to, out _, NavMesh.AllAreas)) bridges++;

            var input = GetComponent<RtsInputController>();
            var camera = Camera.main;
            Vector3 gate = layout.gate;
            camera.transform.SetPositionAndRotation(gate + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            input.IssueWorldMove(camera.WorldToScreenPoint(gate));
            bool accepted = command.LastResult.Status == MoveCommandStatus.Success && command.LastResult.MovedCount == count;
            var units = command.SquadMembers.ToArray();
            var destinations = units.Select(unit => unit.Navigation.Destination).ToArray();
            bool separated = destinations.Select((point, index) => FormationLayout.IsSeparated(point,
                destinations.Take(index).ToArray(), 1.35f)).All(valid => valid);
            double until = Time.timeAsDouble + 14;
            while (accepted && Time.timeAsDouble < until && !Arrived())
                yield return null;
            bool arrived = accepted && Arrived();

            command.QueueSelectedMove(layout.timingStart);
            bool queued = units.All(unit => unit.SkillOrders.Pending == 1);
            var outside = new Vector3(layout.Bounds.xMax + 12, 0, 0);
            command.QueueSelectedMove(outside);
            bool rejected = command.LastResult.Status == MoveCommandStatus.InvalidDestination &&
                units.All(unit => unit.SkillOrders.Pending == 1);
            command.Issue(Order.Stop);
            bool stopped = units.All(unit => !unit.Navigation.HasDestination && unit.SkillOrders.Pending == 0);
            bool pass = arrived && separated && queued && rejected && stopped && routes == 35 && bridges == 5;
            Debug.Log($"TFCORE12C: members={count}; routes={routes}/35; bridges={bridges}/5; accepted={accepted}; " +
                $"arrived={arrived}; separated={separated}; queued={queued}; rejected={rejected}; stopped={stopped}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);

            bool Arrived() => units.Select((unit, index) => Vector3.Distance(unit.transform.position, destinations[index]))
                .All(distance => distance <= .7f);
        }
    }
}
