using System;

namespace TaskForce.Rts
{
    internal enum Injury { Infection, AdvancedInfection, Bleeding, AdvancedBleeding, ArmFracture, LegFracture, Concussion, Minor, Critical }
    internal enum InjuryTreatment { FirstAidItem, InfectionCure, MedicAid, SelfAid, GroupAid, FieldMedicSelfAid }

    [Serializable]
    public sealed class InjuryProfile
    {
        public bool overrideChance;
        [UnityEngine.Range(0, 1)] public float chance;
        public float[] weights;

        internal void Validate()
        {
            if (overrideChance && !(chance >= 0 && chance <= 1))
                throw new InvalidOperationException("Invalid injury chance.");
            if (weights == null || weights.Length == 0) return;
            double sum = 0;
            foreach (float weight in weights)
            {
                if (!float.IsFinite(weight) || weight < 0) throw new InvalidOperationException("Invalid injury weight.");
                sum += weight;
            }
            if (weights.Length != InjuryRules.Count || sum <= 0)
                throw new InvalidOperationException("An injury profile needs nine weights and a positive total.");
        }
    }

    internal static class InjuryRules
    {
        internal const int Count = 9;
        internal const float LegSpeed = .90f, MinorSprintCost = 1.15f, ArmInterval = 1.30f;
        internal const float ArmAccuracyPenalty = .15f, ConcussionAccuracyPenalty = .30f;
        internal const float ArmRangePenaltyMeters = 100, ConcussionVisionMeters = 50;
        private static readonly double[] GradeChance = { .10, .15, .20, .30 };
        private static readonly float[] Weight = { 20, 10, 20, 10, 5, 5, 15, 12, 3 };
        private static readonly int[] Duration = { 60, 600, 60, 300, 120, 120, 60, 40, 180 };

        internal static int Seconds(Injury injury) => Duration[(int)injury];
        internal static bool Ticks(Injury injury) => injury <= Injury.AdvancedBleeding;

        internal static GameDamageClassification DamageClassification(Injury injury) => injury switch
        {
            Injury.Infection or Injury.AdvancedInfection =>
                new(GameDamageType.Infection, GameDamageSource.Status, GameDamageApplication.Sustained, GameDamageShape.Single),
            Injury.Bleeding or Injury.AdvancedBleeding =>
                new(GameDamageType.Bleeding, GameDamageSource.Status, GameDamageApplication.Sustained, GameDamageShape.Single),
            Injury.Critical => new(null, GameDamageSource.Status),
            _ => new(GameDamageType.None, GameDamageSource.Status)
        };

        internal static Injury? RollCreeperBleeding(double severityRoll) =>
            severityRoll is >= 0 and <= 1
                ? severityRoll < .70 ? Injury.Bleeding : Injury.AdvancedBleeding
                : null;

        internal static Injury? Roll(int grade, InjuryProfile profile, double chanceRoll, double weightRoll, float reduction,
            double? gradeChance = null)
        {
            double chance = Math.Clamp((profile?.overrideChance == true ? profile.chance : gradeChance ?? GradeChance[grade - 1]) - reduction, 0, 1);
            if (chance <= 0 || (chance < 1 && chanceRoll >= chance)) return null;
            float[] weights = profile?.weights?.Length == Count ? profile.weights : Weight;
            double total = 0;
            foreach (float weight in weights) total += weight;
            double ticket = Math.Clamp(weightRoll, 0, 1) * total;
            Injury? last = null;
            for (int i = 0; i < Count; i++)
            {
                if (weights[i] <= 0) continue;
                last = (Injury)i;
                if (ticket < weights[i]) return last;
                ticket -= weights[i];
            }
            return last;
        }

        internal static bool Treats(InjuryTreatment treatment, Injury injury) => treatment switch
        {
            InjuryTreatment.InfectionCure => injury is Injury.Infection or Injury.AdvancedInfection,
            InjuryTreatment.MedicAid => injury >= Injury.Bleeding,
            InjuryTreatment.FirstAidItem => injury is >= Injury.Bleeding and < Injury.Critical,
            InjuryTreatment.SelfAid or InjuryTreatment.GroupAid => injury is Injury.Bleeding or Injury.Minor,
            InjuryTreatment.FieldMedicSelfAid => injury is Injury.Bleeding or Injury.Minor or Injury.ArmFracture or Injury.LegFracture,
            _ => false
        };
    }
}
