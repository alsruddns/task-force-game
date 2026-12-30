using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal const int ConsumableSupplyGustMetersPerLevel = 15;

        internal static int SupplyGustDistance(WeatherCycle.WeatherEvent weather, int metersPerLevel = ConsumableSupplyGustMetersPerLevel) =>
            weather.Kind == WeatherKind.Gust && weather.Level is >= 1 and <= 4 ? metersPerLevel * weather.Level : 0;

        internal static Vector3 SupplyGustOffset(int matchSeed, WeatherCycle.WeatherEvent weather, Vector3 point, float yaw,
            int metersPerLevel = ConsumableSupplyGustMetersPerLevel)
        {
            int distance = SupplyGustDistance(weather, metersPerLevel);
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
