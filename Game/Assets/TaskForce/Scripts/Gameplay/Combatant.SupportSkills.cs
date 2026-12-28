using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private double radioNetworkUntil;
        private float radioNetworkReduction;

        internal double RadioNetworkSeconds(double now) =>
            EligibleForSupport ? System.Math.Max(0, radioNetworkUntil - now) : 0;

        private float RadioNetworkReductionAt(double now) =>
            RadioNetworkSeconds(now) > 0 ? radioNetworkReduction : 0;

        internal bool HasGroupAidTarget(float radius)
        {
            foreach (var ally in encounter.SupportUnits(this, radius))
                if (ally.NeedsSkillTreatment(InjuryTreatment.GroupAid)) return true;
            return false;
        }

        internal void ApplyGroupAid(float radius, int healing)
        {
            foreach (var ally in encounter.SupportUnits(this, radius))
                ApplySkillTreatment(ally, InjuryTreatment.GroupAid, healing);
        }

        internal void ApplyRadioNetwork(SkillRankData rank, double now)
        {
            foreach (var ally in encounter.SupportUnits(this, rank.AreaRadius))
            {
                if (ally.RadioNetworkReductionAt(now) > rank.CooldownReduction) continue;
                ally.radioNetworkReduction = rank.CooldownReduction;
                ally.radioNetworkUntil = now + rank.Duration;
            }
        }

        private void ClearRadioNetwork()
        {
            radioNetworkUntil = 0;
            radioNetworkReduction = 0;
        }

        internal bool CanPlaceTrainingFlare(Vector3 point) => encounter.CanPlaceTrainingFlare(point);

        internal bool PlaceTrainingFlare(Vector3 point, SkillRankData rank) =>
            encounter.PlaceTrainingFlare(point, rank.AreaRadius, (float)rank.Duration);
    }
}
