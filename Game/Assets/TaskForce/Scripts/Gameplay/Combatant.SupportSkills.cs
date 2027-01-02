using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private double firepowerUntil, suppressionUntil, healthLossMoveUntil;
        private double hunterMobilityUntil, hunterMobilityReadyAt;
        private AlphaPredatorFrenzy alphaFrenzy;

        private void TryActivateAlphaFrenzyAfterHealthLoss(double now, double beforeHealth)
        {
            if (Monster?.Id != Map01MonsterDesignCatalog.AlphaPredatorId || !CanReceiveMatchEffects || Time.timeScale <= 0 ||
                !alphaFrenzy.OnHealthDecreased(ref monsterMana, now, beforeHealth, health)) return;
            RefreshEnemyMovementSpeed(now);
        }

        internal (double Remaining, float MovementBonus, float AttackSpeedBonus) CreatureMobilityAt(double now)
        {
            double hunterRemaining = CheckpointNumber.Remaining(hunterMobilityUntil, now);
            return hunterRemaining > 0
                ? (hunterRemaining, Map01MonsterDesignCatalog.HunterMobilityBonus, 0)
                : (alphaFrenzy.Remaining(now), alphaFrenzy.MovementAt(now), alphaFrenzy.AttackSpeedAt(now));
        }
        internal const string TitanSlowEffectId = "titan-slow";
        private double titanSlowUntil, titanSlowReadyAt;
        private float nearbyMonsterMoveSpeedBonus;
        private float firepowerBonus, suppression;
        private int trainingRank;

        internal double FirepowerSeconds(double now) =>
            EligibleForSupport ? System.Math.Max(0, firepowerUntil - now) : 0;

        internal float ReloadReduction => ClassRole == ClassSkills.MachineGunner && trainingRank >= 2
            ? ClassSkills.VeteranReloadReduction : 0;
        internal double ReloadDuration(double seconds) => seconds * (1 - Mathf.Max(ReloadReduction, ActiveLeaderAura.ReloadReduction));

        private float ActiveFirepowerBonus => FirepowerSeconds(Time.timeAsDouble) > 0 ? firepowerBonus : 0;
        private bool EliteTraining => ClassSkills.HasEliteTraining(ClassRole, trainingRank);
        private bool LogisticsVeteran => encounter?.IsolatedRoleRoster == true &&
            ClassRole == DevelopmentRoleCatalog.LogisticsRoleId && trainingRank >= SupplyShareRules.VeteranRank;
        private float VeteranMoveBonus => LogisticsVeteran ? SkillCatalog.SupplySharing.veteranMove :
            EliteTraining ? ClassSkills.EliteMoveBonus : 0;
        private float VeteranStaminaBonus => LogisticsVeteran ? SkillCatalog.SupplySharing.veteranStamina :
            EliteTraining ? ClassSkills.EliteStaminaBonus : 0;

        private SupplyShareTimer supplyShare;
        internal bool SupplyShareEnabled => supplyShare.Enabled && CanReceiveMatchEffects;
        internal bool CanToggleSupplyShare => CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.LogisticsRoleId) &&
            ClassRank(GrowthSkill.Training) >= SupplyShareRules.RequiredRank;

        internal bool ToggleSupplyShare(double now)
        {
            if (!CanToggleSupplyShare) return false;
            supplyShare.Set(!supplyShare.Enabled, now);
            return true;
        }

        internal bool SupplyShareDue(double now)
        {
            if (!CanReceiveMatchEffects || !isActiveAndEnabled) supplyShare.Set(false, now);
            return supplyShare.Advance(now);
        }
        private float TrainedShieldCapacity => MatchCoreRules.RuntimeShieldCapacity(ClassRole, trainingRank,
            EquippedArmor?.Armor.Shield ?? 0) + (traits?.ShieldCapacityBonus ?? 0);

        private void RefreshStaminaCapacity() => navigation.SetStaminaBonus(
            VeteranStaminaBonus + (traits?.StaminaCapacityBonus ?? 0));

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
            RefreshStaminaCapacity();
            RefreshEquipment();
        }

        internal void ConsumeRiotSuppressionResult(HealthEffectResult result, Combatant target)
        {
            if (!result.IsPrimaryBasicResourceLoss || ClassRole != ClassSkills.Riot || !EligibleForSupport ||
                result.SourceEntityId != squadMember.UnitId || target == null || !target.Enemy ||
                target.encounter != encounter || !target.CanReceiveMatchEffects ||
                !System.Guid.TryParseExact(result.TargetEntityId, "N", out var targetId) ||
                targetId != target.WorldEntityId) return;

            float fraction = ClassSkills.SuppressionFraction(ClassRole, ClassRank(GrowthSkill.Q));
            if (fraction > 0) target.TryApplyMoveSlow(fraction, Time.timeAsDouble,
                ClassSkills.SuppressionDuration(target.MonsterGrade));
        }

        private bool TryApplyMoveSlow(float fraction, double now, double duration)
        {
            if (fraction < suppression && now < suppressionUntil) return false;
            suppression = fraction;
            suppressionUntil = now + duration;
            RefreshEnemyMovementSpeed(now);
            return true;
        }

        // Called when a game event explicitly requests this status.
        internal bool TryApplyCreeperBleeding(Combatant recipient, double severityRoll)
        {
            if (Monster?.Id != Map01MonsterDesignCatalog.CreeperId || encounter == null ||
                !isActiveAndEnabled || !CanReceiveMatchEffects || Time.timeScale <= 0 ||
                recipient == null || !recipient.isActiveAndEnabled || recipient.encounter != encounter ||
                InjuryRules.RollCreeperBleeding(severityRoll) is not { } injury) return false;
            return recipient.TryApplyInjury(injury, Time.timeAsDouble);
        }

        internal void AdvanceAutomaticCreatureMovementEffects(double now)
        {
            string species = Monster?.Id;
            if (species is not (Map01MonsterDesignCatalog.HunterId or Map01MonsterDesignCatalog.TitanId) ||
                !isActiveAndEnabled || !CanReceiveMatchEffects || Time.timeScale <= 0 ||
                !CheckpointNumber.Time(now) || !CanSpendMonsterMana) return;

            if (species == Map01MonsterDesignCatalog.HunterId)
            {
                if (now < hunterMobilityReadyAt || !TrySpendMonsterMana()) return;
                hunterMobilityUntil = now + Map01MonsterDesignCatalog.HunterMobilityDuration;
                hunterMobilityReadyAt = now + monsterMana.Profile.Cooldown;
                RefreshEnemyMovementSpeed(now);
            }
            else if (now >= titanSlowReadyAt)
                ApplyTitanSlowInRange(now);
        }

        private void ApplyTitanSlowInRange(double now)
        {
            double until = now + Map01MonsterDesignCatalog.TitanSlowDuration;
            bool spent = false;
            foreach (var unit in encounter.SupportUnits(this, Map01MonsterDesignCatalog.TitanSlowRadius))
            {
                if (!unit.isActiveAndEnabled || !unit.CanReceiveMatchEffects) continue;
                if (!spent)
                {
                    if (!TrySpendMonsterMana()) return;
                    titanSlowReadyAt = now + monsterMana.Profile.Cooldown;
                    spent = true;
                }
                unit.titanSlowUntil = System.Math.Max(unit.titanSlowUntil, until);
                unit.RefreshInventoryWalkSpeed();
            }
            if (spent) encounter.PresentCreatureTerrainCue(this, TerrainCue.TitanImpact, now);
        }

        private float movementAreaSlow;

        internal void AdvanceEnemyMovementStatuses(double now)
        {
            bool slowExpired = suppression > 0 && now >= suppressionUntil;
            bool boostExpired = healthLossMoveUntil > 0 && now >= healthLossMoveUntil;
            bool hunterMobilityExpired = hunterMobilityUntil > 0 && now >= hunterMobilityUntil;
            if (slowExpired)
            {
                suppression = 0;
                suppressionUntil = 0;
            }
            if (boostExpired) healthLossMoveUntil = 0;
            if (hunterMobilityExpired) hunterMobilityUntil = 0;
            float auraSpeed = encounter.NearbyMonsterAuraFor(this).MovementBonus * Map01Layout.MetersPerSecondPerStat;
            bool auraChanged = auraSpeed != nearbyMonsterMoveSpeedBonus;
            nearbyMonsterMoveSpeedBonus = auraSpeed;
            bool frenzyExpired = alphaFrenzy.Advance(now);
            float areaSlow = encounter.CreatureAreaSlowAt(transform.position, now);
            bool areaChanged = areaSlow != movementAreaSlow;
            movementAreaSlow = areaSlow;
            if (slowExpired || boostExpired || hunterMobilityExpired || frenzyExpired || auraChanged || areaChanged)
                RefreshEnemyMovementSpeed(now);
        }

        private void RefreshEnemyMovementSpeed(double now)
        {
            if (!Enemy || agent == null) return;
            float bonus = now < healthLossMoveUntil ? Monster.HealthLossMoveBonus * Map01Layout.MetersPerSecondPerStat : 0;
            if (now < hunterMobilityUntil)
                bonus += Map01MonsterDesignCatalog.HunterMobilityBonus * Map01Layout.MetersPerSecondPerStat;
            bonus += alphaFrenzy.MovementAt(now) * Map01Layout.MetersPerSecondPerStat;
            float slow = Mathf.Max(now < suppressionUntil ? suppression : 0, movementAreaSlow);
            float speed = (EnemySpeed + bonus + nearbyMonsterMoveSpeedBonus) * (1 - slow);
            if (Monster?.Habitat == MonsterHabitat.Ground && encounter.CoreMatch)
                speed *= encounter.WalkingMetersPerSecondPerStat / Map01Layout.MetersPerSecondPerStat;
            agent.speed = speed;
        }

        private void ClearCombatPassives()
        {
            firepowerBonus = 0;
            firepowerUntil = 0;
            suppression = 0;
            suppressionUntil = healthLossMoveUntil = 0;
            hunterMobilityUntil = hunterMobilityReadyAt = 0;
            titanSlowUntil = titanSlowReadyAt = 0;
            alphaFrenzy = default;
            nearbyMonsterMoveSpeedBonus = movementAreaSlow = 0;
            RefreshEnemyMovementSpeed(Time.timeAsDouble);
        }

        private double radioNetworkUntil;
        private float radioNetworkReduction;

        internal double RadioNetworkSeconds(double now) => RadioNetworkEffectAt(now).Remaining;

        private float RadioNetworkReductionAt(double now) => RadioNetworkEffectAt(now).Reduction;

        internal (float Reduction, double Remaining) RadioNetworkEffectAt(double now)
        {
            if (!EligibleForSupport || !CanReceiveMatchEffects || !isActiveAndEnabled) return default;
            var installed = encounter?.RadioNetworkAt(transform.position, now) ?? default;
            float applied = now < radioNetworkUntil ? radioNetworkReduction : 0;
            if (applied > installed.Reduction) return (applied, radioNetworkUntil - now);
            if (applied == installed.Reduction && applied > 0)
                return (applied, System.Math.Max(radioNetworkUntil - now, installed.Remaining));
            return installed;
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

        internal bool CanCommitLogisticsSupply(SkillTarget target) =>
            CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.LogisticsRoleId) &&
            (transform.position - target.SupplyRequestedPoint).sqrMagnitude <=
                ClassSkills.LogisticsSupplyRange * ClassSkills.LogisticsSupplyRange;

        internal bool DeliverLogisticsSupplies(GrowthSkill slot, SkillTarget target) =>
            CanCommitLogisticsSupply(target) && encounter.DeliverLogisticsSupplies(slot, target);

        internal bool HasTankSupport => encounter?.TankSupportFor(squadMember) != null;

        internal bool CanSummonTankSupport() => CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.TankSupportRoleId) &&
            !HasTankSupport && encounter.TrySupportSummonPoint(squadMember, Time.timeAsDouble, out _);

        internal bool SummonTankSupport() => CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.TankSupportRoleId) &&
            !HasTankSupport && encounter.TrySupportSummonPoint(squadMember, Time.timeAsDouble, out var point) &&
            encounter.CreateTankSupport(this, point);

        internal bool CanRepairTankSupport() => CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.TankSupportRoleId) &&
            encounter.TankSupportFor(squadMember)?.CanBeginTrainingTankRepair(Time.timeAsDouble) == true;

        internal bool RepairTankSupport() => CanRepairTankSupport() &&
            encounter.TankSupportFor(squadMember).BeginTrainingTankRepair(Time.timeAsDouble, ClassRank(GrowthSkill.E));

        private SupportEffectWindow disruptionWindow;
        private double disruptionDuration, disruptionSpeedBonus;

        internal (double Remaining, double SpeedBonus) CreatureDisruptionAt(double now) =>
            Alive && disruptionWindow.IsActive(now) ? (disruptionWindow.Remaining(now), disruptionSpeedBonus) : default;

        internal bool HasDisruptedCreatureRival(Combatant other, double now) =>
            other != null && encounter != null && encounter == other.encounter &&
            WorldEntityId != System.Guid.Empty && other.WorldEntityId != System.Guid.Empty &&
            WorldEntityId != other.WorldEntityId && Enemy && other.Enemy && Monster != null && other.Monster != null &&
            CreatureDisruptionAt(now).Remaining > 0 && other.CreatureDisruptionAt(now).Remaining > 0;

        private bool AdvanceDisruptedCreatureContact(double now)
        {
            var disruption = CreatureDisruptionAt(now);
            if (disruption.Remaining <= 0 || Monster?.Attack is not AttackProfile profile ||
                ActionBlocked || IsStunned(now) || IsBuriedAbyssWorm)
                return false;

            Combatant rival = null;
            float closest = float.PositiveInfinity;
            foreach (var other in encounter.Actors)
            {
                if (!HasDisruptedCreatureRival(other, now) || other.CreatureConcealed ||
                    !InRange(other) || !encounter.SameSupportFloor(transform.position, other.transform.position))
                    continue;

                float distance = (other.transform.position - transform.position).sqrMagnitude;
                if (distance >= closest || !HasEnemyAttackLine(other)) continue;
                rival = other;
                closest = distance;
            }
            if (rival == null) return false;

            if (agent != null && (agent.hasPath || agent.pathPending)) Halt();
            if (now >= nextHit)
            {
                nextHit = (float)(now + System.Math.Max(.1, Monster.AttackInterval / (1 + disruption.SpeedBonus)));
                rival.ReceiveAttack(profile, 1, Random.value, Random.value, Random.value, 1);
            }
            return true;
        }

        internal bool CanReceiveCreatureDisruption(double speedBonus, double now) =>
            CanReceiveMatchEffects && Enemy && Monster != null && MonsterGrade is >= 1 and <= GrowthInvestment.Limit &&
            (!disruptionWindow.IsActive(now) || speedBonus >= disruptionSpeedBonus);

        internal void ApplyCreatureDisruption(double duration, double speedBonus, double now)
        {
            disruptionDuration = duration;
            disruptionSpeedBonus = speedBonus;
            disruptionWindow = SupportEffectWindow.Start(now, duration);
        }

        internal CreatureDisruptionCheckpoint CaptureCreatureDisruption(double now) => disruptionWindow.IsActive(now)
            ? new CreatureDisruptionCheckpoint
            {
                remaining = disruptionWindow.Remaining(now), duration = disruptionDuration, speedBonus = disruptionSpeedBonus
            }
            : default;

        internal void RestoreCreatureDisruption(CreatureDisruptionCheckpoint saved, double now)
        {
            disruptionWindow = SupportEffectWindow.Restore(now, saved.remaining);
            disruptionDuration = saved.duration;
            disruptionSpeedBonus = saved.speedBonus;
        }

        internal float CreatureDisruptionRadius(SkillRankData rank) =>
            ClassSkills.CreatureDisruptionRules.RadiusAt(rank.AreaRadius, ClassRank(GrowthSkill.Training));

        internal bool CanDisruptCreatures(SkillRankData rank) =>
            CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.ElectronicWarfareRoleId) &&
            encounter.ChangeCreatureDisruption(transform.position, CreatureDisruptionRadius(rank), rank, apply: false);

        internal bool DisruptCreatures(SkillRankData rank) =>
            CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.ElectronicWarfareRoleId) &&
            encounter.ChangeCreatureDisruption(transform.position, CreatureDisruptionRadius(rank), rank, apply: true);

        internal bool CanUseManaReduction(float radius) =>
            CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.ElectronicWarfareRoleId) &&
            encounter.HasManaInReductionArea(transform.position, radius);

        internal bool UseManaReduction(SkillRankData rank) =>
            CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.ElectronicWarfareRoleId) &&
            encounter.ReduceManaInArea(transform.position, rank.AreaRadius, rank.ManaReduction);

        internal bool CanPlaceSurveyFacility(Vector3 point) =>
            CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.ElectronicWarfareRoleId) &&
            encounter.CanPlaceSurveyFacility(this, point, Time.timeAsDouble);

        internal bool PlaceSurveyFacility(Vector3 point, float yaw, SkillRankData rank) =>
            CanPlaceSurveyFacility(point) && encounter.PlaceSurveyFacility(this, point, yaw, rank);

        internal bool HasStaticSupport(double now) => encounter?.StaticSupportRemaining(squadMember, now) > 0;

        internal void AdvanceStaticSupport(double now) => encounter?.AdvanceStaticSupport(now);

        internal bool PlaceStaticSupport(SkillRankData rank) =>
            CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.SupplyScanRoleId) &&
            encounter.PlaceStaticSupport(squadMember, rank.AreaRadius);

        internal bool StartSupplyScan(SkillRankData rank) =>
            CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.SupplyScanRoleId) &&
            encounter.StartSupplyScan(squadMember, rank);

        internal bool DeliverRadioSupplies(SkillTarget target) => encounter.DeliverRadioSupplies(target);

        internal LogisticsSupplyBundle[] RestoreRadioSupplies(LogisticsSupplyBundle[] bundles)
        {
            var restored = bundles is { Length: > 0 } ? (LogisticsSupplyBundle[])bundles.Clone() :
                encounter.CaptureRadioSupplies(legacy: true);
            return encounter.MatchesRadioSupplies(restored) ? restored : null;
        }

        internal bool CanPlaceTrainingFlare(Vector3 point) => encounter.CanPlaceTrainingFlare(point);

        internal bool PlaceTrainingFlare(Vector3 point, SkillRankData rank) =>
            encounter.PlaceTrainingFlare(point, rank.AreaRadius, (float)rank.Duration);
    }
}
