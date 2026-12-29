using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool PlacementToolsSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore14C") >= 0;

        internal static bool HasAuthoredPlacements(Encounter encounter, Map01Layout map)
        {
            if (encounter == null || map == null || encounter.SideObjectives?.Sites.Count != 2) return false;
            var terrain = new MapSupplyPlacement(map);
            var points = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.Fixed).ToArray();
            int expected = encounter.GetComponent<UnitCommand>().EncyclopediaEquipment.Supplies.FixedPlacementCount;
            return points.Length == expected && points.All(crate => terrain.TryResolve(crate.Position, 1, out _)) &&
                encounter.SideObjectives.Sites.All(site => terrain.TryResolve(site.Point, site.Floor, out _) &&
                    map.objectivePoints.Any(point => point.id == site.Id && point.region == site.Region &&
                        terrain.TryResolve(point.position, point.floor, out var resolved) && resolved == site.Point));
        }

        private IEnumerator VerifyPlacementToolsPlayer()
        {
            yield return null;
            bool deployed = DeployRosterForProbe(GetComponent<UnitCommand>(), new TraitProfile(), 1);
            yield return null;
            yield return null;
            var command = GetComponent<UnitCommand>();
            var encounter = command.ActiveEncounter;
            bool authored = deployed && HasAuthoredPlacements(encounter, layout);
            bool farming = authored && encounter.Farming?.GuaranteedRolls == 100;
            bool objective = false;
            if (authored)
            {
                var site = encounter.SideObjectives.Sites[0];
                encounter.Evacuation.Advance(site.AvailableAt - encounter.Evacuation.Elapsed);
                bool approached = ApproachObjective(command, site);
                yield return null;
                objective = approached && Press("Side objective 1") && site.Completed;
            }
            bool pass = authored && farming && objective;
            Debug.Log($"TFCORE14C: authored={authored}; farming={farming}; objective={objective}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }
    }
}
