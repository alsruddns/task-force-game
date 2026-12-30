using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private double firepowerUntil, suppressionUntil;
        private float firepowerBonus, suppression;
        private int trainingRank;

        internal double FirepowerSeconds(double now) =>
            EligibleForSupport ? System.Math.Max(0, firepowerUntil - now) : 0;

        internal float ReloadReduction => ClassRole == ClassSkills.MachineGunner && trainingRank >= 2
            ? ClassSkills.VeteranReloadReduction : 0;
        internal double ReloadDuration(double seconds) => seconds * (1 - Mathf.Max(ReloadReduction, ActiveLeaderAura.ReloadReduction));

        private float ActiveFirepowerBonus => FirepowerSeconds(Time.timeAsDouble) > 0 ? firepowerBonus : 0;
        private bool EliteTraining => ClassSkills.HasEliteTraining(ClassRole, trainingRank);
        private float TrainedShieldCapacity => (EquippedArmor?.Armor.Shield ?? 0) +
            (ClassRole == ClassSkills.Riot && trainingRank >= 2 ? ClassSkills.GuardShieldBonus : 0);

        internal void ApplyFirepower(SkillRankData rank, double now)
        {
            firepowerBonus = rank.AttackBonus;
            firepowerUntil = now + rank.Duration;
        }

        private void RefreshTrainingStats()
        {
            int rank = ClassRank(GrowthSkill.Training);
            if (rank == trainingRank) return;
            trainingRank = rank;
            navigation.SetStaminaBonus(EliteTraining ? ClassSkills.EliteStaminaBonus : 0);
            RefreshEquipment();
        }

        private void ApplySuppression(float fraction, double now) =>
            TryApplyMoveSlow(fraction, now, ClassSkills.SuppressionDuration(MonsterGrade));

        private bool TryApplyMoveSlow(float fraction, double now, double duration)
        {
            if (fraction < suppression && now < suppressionUntil) return false;
            suppression = fraction;
            suppressionUntil = now + duration;
            if (agent != null) agent.speed = EnemySpeed * (1 - fraction);
            return true;
        }

        private void AdvanceSuppression(double now)
        {
            if (suppression > 0 && now >= suppressionUntil) ClearSuppression();
        }

        private void ClearSuppression()
        {
            if (suppression > 0 && agent != null) agent.speed = EnemySpeed;
            suppression = 0;
            suppressionUntil = 0;
        }

        private void ClearCombatPassives()
        {
            firepowerBonus = 0;
            firepowerUntil = 0;
            ClearSuppression();
        }

        private double radioNetworkUntil;
        private float radioNetworkReduction;

        internal double RadioNetworkSeconds(double now) => RadioNetworkEffectAt(now).Remaining;

        private float RadioNetworkReductionAt(double now) => RadioNetworkEffectAt(now).Reduction;

        internal (float Reduction, double Remaining) RadioNetworkEffectAt(double now)
        {
            if (!EligibleForSupport) return default;
            var installed = encounter?.RadioNetworkAt(transform.position, now) ?? default;
            return (Mathf.Max(now < radioNetworkUntil ? radioNetworkReduction : 0, installed.Reduction),
                System.Math.Max(radioNetworkUntil - now, installed.Remaining));
        }

        internal bool CanPlaceRadioNetwork(Vector3 point) => encounter.CanPlaceRadioNetwork(this, point, Time.timeAsDouble);

        internal bool PlaceRadioNetwork(Vector3 point) =>
            encounter.PlaceRadioNetwork(this, point, ClassRank(GrowthSkill.W), Time.timeAsDouble);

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

        internal bool TrySupplyPreview(double now, out Vector3 point, out double remaining)
        {
            point = default;
            remaining = 0;
            return squadMember?.SkillOrders?.TrySupplyPreview(now, out point, out remaining) == true;
        }

        internal bool DeliverRadioSupplies(Vector3 point) => encounter.DeliverRadioSupplies(point);

        internal bool CanPlaceTrainingFlare(Vector3 point) => encounter.CanPlaceTrainingFlare(point);

        internal bool PlaceTrainingFlare(Vector3 point, SkillRankData rank) =>
            encounter.PlaceTrainingFlare(point, rank.AreaRadius, (float)rank.Duration);
    }
}
