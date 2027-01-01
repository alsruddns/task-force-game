using System;

namespace TaskForce.Rts
{
    internal static class GeneralJumpFallRules
    {
        internal const string InfiltrationRole = MatchCoreRules.InfiltrationSpecialistId;
        internal const int InfiltrationTrainingRank = 3;
        private const int InfiltrationPenaltyDivisor = 2;
        internal const int InfiltrationReductionPercent = 100 - 100 / InfiltrationPenaltyDivisor;

        internal static bool TryEvaluateForMember(FloorConnection? connection, string role, int trainingRank,
            out (long BaseHpPenalty, int LegFracturePercent) result)
        {
            if (!TryEvaluate(connection, out result)) return false;
            if (role == InfiltrationRole && trainingRank >= InfiltrationTrainingRank)
                result = (result.BaseHpPenalty / InfiltrationPenaltyDivisor, result.LegFracturePercent / InfiltrationPenaltyDivisor);
            return true;
        }

        internal static (long BaseHpPenalty, int LegFracturePercent) ApplyTraitProtection(
            (long BaseHpPenalty, int LegFracturePercent) effect, TraitRun traits) =>
            traits?.Equipped(CommonTrait.AirborneTraining) == true ? default : effect;

        // The caller supplies an authored connection between its two logical floor tags.
        internal readonly struct FloorConnection
        {
            internal readonly int? DepartureFloor;
            internal readonly int? LandingFloor;

            internal FloorConnection(int? departureFloor, int? landingFloor)
            {
                DepartureFloor = departureFloor;
                LandingFloor = landingFloor;
            }
        }

        internal static bool TryEvaluate(FloorConnection? connection,
            out (long BaseHpPenalty, int LegFracturePercent) result)
        {
            result = default;
            if (connection is not FloorConnection floors ||
                floors.DepartureFloor is not int departure || departure < 1 ||
                floors.LandingFloor is not int landing || landing < 1) return false;

            int droppedFloors = departure - landing;
            if (droppedFloors >= 2)
                result = (100L * (droppedFloors - 1), 20 * Math.Min(droppedFloors, 5));
            return true;
        }
    }
}