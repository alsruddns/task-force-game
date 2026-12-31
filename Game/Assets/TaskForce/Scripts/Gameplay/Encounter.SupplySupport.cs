using UnityEngine;

namespace TaskForce.Rts
{
    [System.Serializable]
    internal struct LogisticsSupplyBundle
    {
        public string id;
        public int quantity;

        private static FarmPolicy.Entry[] Pool(GrowthSkill slot) =>
            slot == GrowthSkill.W ? FarmPolicy.ApprovedBasicSupplies : FarmPolicy.ApprovedSpecialSupplies;

        internal static int Count(GrowthSkill slot) => slot == GrowthSkill.W ? 3 : 2;

        private static SupplyBundleQuantities Quantities(GrowthSkill slot) =>
            new(System.Linq.Enumerable.Select(Pool(slot), entry => (entry.id, entry.quantity)));

        internal static SupplyBundleQuantities.Entry[] CaptureQuantities(GrowthSkill slot) => Quantities(slot).Capture();

        internal static LogisticsSupplyBundle[] Roll(GrowthSkill slot, System.Random random,
            out SupplyBundleQuantities.Entry[] savedQuantities)
        {
            var quantities = Quantities(slot);
            savedQuantities = quantities.Capture();
            var contents = new LogisticsSupplyBundle[Count(slot)];
            for (int i = 0; i < contents.Length; i++)
            {
                var entry = FarmSession.Pick(Pool(slot), random);
                contents[i] = new LogisticsSupplyBundle { id = entry.id, quantity = quantities.Get(entry.id) };
            }
            return contents;
        }

        internal static bool Valid(GrowthSkill slot, LogisticsSupplyBundle[] contents, SupplyBundleQuantities.Entry[] saved)
        {
            if (slot is not (GrowthSkill.W or GrowthSkill.E) || contents?.Length != Count(slot)) return false;
            var quantities = Quantities(slot).Restore(saved);
            if (quantities == null) return false;
            foreach (var bundle in contents)
                if (string.IsNullOrEmpty(bundle.id) || bundle.quantity <= 0 || quantities.Get(bundle.id) != bundle.quantity)
                    return false;
            return true;
        }
    }

    public sealed partial class Encounter
    {
        private const int SupplyGustMetersPerLevel = 15;

        internal static int SupplyGustDistance(WeatherCycle.WeatherEvent weather) =>
            weather.Kind == WeatherKind.Gust && weather.Level is >= 1 and <= 4 ? SupplyGustMetersPerLevel * weather.Level : 0;

        internal static Vector3 SupplyGustOffset(int matchSeed, WeatherCycle.WeatherEvent weather, Vector3 point, float yaw)
        {
            int distance = SupplyGustDistance(weather);
            if (distance == 0) return Vector3.zero;

            int seed = unchecked(matchSeed ^ weather.PathSeed ^ (System.BitConverter.SingleToInt32Bits(point.x) * 397)
                ^ System.BitConverter.SingleToInt32Bits(point.z));
            Vector3 direction = new System.Random(seed).Next(4) switch
            {
                0 => Vector3.forward,
                1 => Vector3.back,
                2 => Vector3.left,
                _ => Vector3.right
            };
            return Quaternion.Euler(0, yaw, 0) * direction * distance;
        }

        internal bool TryAimSupply(SkillTarget target, out SkillTarget landing)
        {
            landing = default;
            if (farmPositions == null || Weather == null || !float.IsFinite(target.Yaw) ||
                !float.IsFinite(target.Point.x) || !float.IsFinite(target.Point.y) || !float.IsFinite(target.Point.z) ||
                !farmPositions.FindFloor(target.Point, out int floor) ||
                !farmPositions.TryResolve(target.Point, floor, out _)) return false;

            int orderSeed = matchSeed ^ System.BitConverter.SingleToInt32Bits((float)(Evacuation?.Elapsed ?? 0));
            var destination = target.Point + SupplyGustOffset(orderSeed, Weather.Active, target.Point, target.Yaw);
            if (!farmPositions.TryResolve(destination, floor, out var point)) return false;
            landing = new SkillTarget(point);
            return true;
        }

        internal bool TryPlanLogisticsSupply(SquadUnit source, SkillDefinition skill, SkillTarget requested,
            SkillRankData rank, out SkillTarget order)
        {
            order = default;
            if (!IsolatedRoleRoster || source.DeploymentMember?.RoleId != DevelopmentRoleCatalog.LogisticsRoleId ||
                (source.transform.position - requested.Point).sqrMagnitude > rank.Range * rank.Range ||
                !TryAimSupply(requested, out var landing)) return false;

            var point = requested.Point;
            int seed = unchecked(matchSeed ^ System.BitConverter.SingleToInt32Bits((float)Evacuation.Elapsed) ^
                System.BitConverter.SingleToInt32Bits(point.x) * 397 ^
                System.BitConverter.SingleToInt32Bits(point.z) ^ source.DeploymentMember.Id ^ (int)skill.Investment);
            var bundles = LogisticsSupplyBundle.Roll(skill.Investment, new System.Random(seed), out var quantities);
            order = new SkillTarget(landing.Point, supplyRequestedPoint: point, supplyBundles: bundles, supplyQuantities: quantities);
            return true;
        }

        internal bool DeliverLogisticsSupplies(GrowthSkill slot, SkillTarget target)
        {
            if (!IsolatedRoleRoster || !LogisticsSupplyBundle.Valid(slot, target.SupplyBundles, target.SupplyQuantities) ||
                farmPositions == null || !farmPositions.FindFloor(target.Point, out int floor) ||
                !farmPositions.TryResolve(target.Point, floor, out var point)) return false;

            var resolve = CheckpointItemLookup();
            var crates = new System.Collections.Generic.List<SupplyCrate>(target.SupplyBundles.Length);
            foreach (var bundle in target.SupplyBundles)
            {
                var definition = resolve(bundle.id);
                if (definition == null) return false;
                crates.Add(SupplyCrate.CreateBundle(point, definition, bundle.quantity, equipmentPickupDistance, SupplySource.RadioSupport));
            }
            supplyCrates.AddRange(crates);
            return true;
        }

        internal bool DeliverRadioSupplies(Vector3 landing)
        {
            if (farmPositions == null || !farmPositions.FindFloor(landing, out int floor) ||
                !farmPositions.TryResolve(landing, floor, out var point)) return false;

            var treatment = ItemDefinition.ForSupply(farmSupplies?.treatment);
            var cure = ItemDefinition.ForSupply(farmSupplies?.infectionCure);
            if (treatment?.Kind != ItemKind.Treatment || cure?.Kind != ItemKind.InfectionCure) return false;

            AddInventoryCrate(point, ItemDefinition.Magazine, 8, SupplySource.RadioSupport);
            AddInventoryCrate(point, treatment, 2, SupplySource.RadioSupport);
            AddInventoryCrate(point, cure, 2, SupplySource.RadioSupport);
            return true;
        }
    }
}
