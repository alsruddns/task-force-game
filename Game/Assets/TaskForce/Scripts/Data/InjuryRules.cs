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

    [Serializable]
    public struct InjuryDistribution
    {
        [UnityEngine.Range(0, 100)] public int infection, advancedInfection, bleeding, advancedBleeding;
        [UnityEngine.Range(0, 100)] public int armFracture, legFracture, concussion, minor, critical;

        internal static InjuryDistribution Default => new()
        {
            infection = 20, advancedInfection = 10, bleeding = 20, advancedBleeding = 10,
            armFracture = 5, legFracture = 5, concussion = 15, minor = 12, critical = 3
        };

        internal int Weight(Injury injury) => injury switch
        {
            Injury.Infection => infection,
            Injury.AdvancedInfection => advancedInfection,
            Injury.Bleeding => bleeding,
            Injury.AdvancedBleeding => advancedBleeding,
            Injury.ArmFracture => armFracture,
            Injury.LegFracture => legFracture,
            Injury.Concussion => concussion,
            Injury.Minor => minor,
            Injury.Critical => critical,
            _ => throw new ArgumentOutOfRangeException(nameof(injury))
        };

        internal bool Valid
        {
            get
            {
                int total = 0;
                for (int i = 0; i < InjuryRules.Count; i++)
                {
                    int weight = Weight((Injury)i);
                    if ((uint)weight > 100) return false;
                    total += weight;
                }
                return total == 100;
            }
        }

        internal static InjuryDistribution Read(Map01Layout map) =>
            map != null && map.injuryDistribution.Valid ? map.injuryDistribution : Default;

        internal bool TryRestore(out InjuryDistribution distribution)
        {
            distribution = Equals(default(InjuryDistribution)) ? Default : this;
            return distribution.Valid;
        }
    }

    internal static class InjuryRules
    {
        internal const int Count = 9;
        internal const float LegSpeed = .90f, MinorSprintCost = 1.15f, ArmInterval = 1.30f;
        internal const float ArmAccuracyPenalty = .15f, ConcussionAccuracyPenalty = .30f;
        internal const float ArmRangePenaltyMeters = 100, ConcussionVisionMeters = 50;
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
            double? gradeChance = null, InjuryDistribution? distribution = null)
        {
            double baseChance = profile?.overrideChance == true ? profile.chance :
                gradeChance ?? MonsterCatalog.Live.InjuryChanceForGrade(grade);
            double chance = Math.Clamp(baseChance - reduction, 0, 1);
            if (chance <= 0 || (chance < 1 && chanceRoll >= chance)) return null;

            var configured = distribution ?? InjuryDistribution.Default;
            float[] overrides = profile?.weights?.Length == Count ? profile.weights : null;
            double total = 100;
            if (overrides != null)
            {
                total = 0;
                foreach (float weight in overrides) total += weight;
            }
            double ticket = Math.Clamp(weightRoll, 0, 1) * total;
            Injury? last = null;
            for (int i = 0; i < Count; i++)
            {
                var injury = (Injury)i;
                float weight = overrides == null ? configured.Weight(injury) : overrides[i];
                if (weight <= 0) continue;
                last = injury;
                if (ticket < weight) return injury;
                ticket -= weight;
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
