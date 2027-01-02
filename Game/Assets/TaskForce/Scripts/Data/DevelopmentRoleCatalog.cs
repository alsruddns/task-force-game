using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum DevelopmentLeaderEffect
    {
        MagazineCapacity, CriticalChancePoints, FirePercent, EnergyRecovery, Movement, ExplosivePercent, HealthRecovery
    }

    // Pre-release role definitions are discoverable through MatchCoreRules, separately from playable roles.
    internal static class DevelopmentRoleCatalog
    {
        internal const int DesignRevision = 336;
        internal const int ItemDesignRevision = 17;
        internal const string LogisticsRoleId = "logistics-specialist";
        internal const string MarksmanRoleId = "designated-marksman";
        internal const string SupplyScanRoleId = "uav-operator";
        internal const string ElectronicWarfareRoleId = "electronic-warfare-specialist";
        internal const string TankSupportRoleId = "tank-crew";

        internal static IReadOnlyList<DevelopmentRole> Qa16Roles { get; } = Array.AsReadOnly(new DevelopmentRole[]
        {
            new(LogisticsRoleId, "보급병", "Logistics Specialist",
                approved: (300, 250, 3f), suggested: default, approvedUnlockXp: 150,
                leaderAura: (DevelopmentLeaderEffect.MagazineCapacity, 10),
                startingItem: ("기본 경량소총", "Basic light rifle", "primary.rifle-light"),
                skills: new[] { "보급 전문훈련", "소모품 지원요청", "특수소모품 지원요청", "특수 장비 지원요청" },
                training: new DevelopmentTraining[] { new("자가 응급치료"), new("탄창 보급"), new("특급전사"), new("보급망 숙련") }, commonSelfAid: true),
            new(MarksmanRoleId, "분대지정사수", "Designated Marksman",
                approved: (300, 220, 3f), suggested: default, approvedUnlockXp: 250,
                leaderAura: (DevelopmentLeaderEffect.CriticalChancePoints, 5),
                startingItem: ("기본 반자동소총", "Basic semi-auto rifle", "primary.semi-basic"),
                skills: new[] { "사격술 훈련", "관통탄", "집중 태세", "분대 화력지원" },
                training: new DevelopmentTraining[] { new("자가 응급치료"), new("쌍안경"), new("특급전사"), new("특등사수") }, commonSelfAid: true),
            new("pyro-specialist", "화염방사병", "Pyro Specialist",
                approved: (350, 180, 2.9f), suggested: default, approvedUnlockXp: 250,
                leaderAura: (DevelopmentLeaderEffect.FirePercent, 10),
                startingItem: ("기본 화염방사기", "Basic flamethrower", "primary.flamethrower-basic"),
                skills: new[] { "화염 전문훈련", "플라즈마 쉴드", "각성제 투약", "연료방출" },
                training: new DevelopmentTraining[] { new("자가 응급치료"), new("중장비 적응"), new("특급전사"), new("열기 제어") }, commonSelfAid: true),
            new("advanced-weapons-specialist", "특수무기전문병", "Advanced Weapons Specialist",
                approved: (280, 280, 3f), suggested: default, approvedUnlockXp: 350,
                leaderAura: (DevelopmentLeaderEffect.EnergyRecovery, .5f),
                startingItem: ("기본 에너지무기", "Basic energy weapon", "primary.energy-weapon-basic"),
                skills: new[] { "에너지 전문훈련", "에너지 체인", "과충전", "플라즈마 폭풍" },
                training: new DevelopmentTraining[] { new("자가 응급치료"), new("에너지 방호"), new("과충전 제어"), new("공명 숙련") }, commonSelfAid: true),
            new("infiltration-specialist", "특수침투병", "Infiltration Specialist",
                approved: (260, 250, 3.2f), suggested: default, approvedUnlockXp: 400,
                leaderAura: (DevelopmentLeaderEffect.Movement, .1f),
                startingItem: ("기본 경량소총", "Basic light rifle", "primary.rifle-light"),
                skills: new[] { "침투 전문훈련", "위상 충격", "와이어 이동", "궤도 에너지 지원" },
                training: new DevelopmentTraining[] { new("자가 응급치료"), new("은신"),
                    new("수직 기동 훈련"), new("와이어 숙련", approved: false) }, commonSelfAid: true),
            new("demolition-specialist", "폭발물 전문병", "Demolition Specialist",
                approved: (300, 250, 3f), suggested: default, approvedUnlockXp: 300,
                leaderAura: (DevelopmentLeaderEffect.ExplosivePercent, 10),
                startingItem: ("기본 소총", "Basic rifle", "primary.rifle"),
                skills: new[] { "폭발물 전문훈련", "지뢰 설치", "C4 설치", "원격 활성화" },
                training: new DevelopmentTraining[] { new("자가 응급치료"), new("재충전 숙련"),
                    new("폭발물 전문가"), new("임무 지속력") }, commonSelfAid: true),
            new("bio-enhanced-operative", "생체병기", "Bio-Enhanced Operative",
                approved: (400, 250, 3.1f), suggested: default, approvedUnlockXp: 500,
                leaderAura: (DevelopmentLeaderEffect.HealthRecovery, 1),
                startingItem: ("기본 유탄발사기", "Basic grenade launcher", "primary.grenade-launcher-basic"),
                skills: new[] { "변이 적응", "초재생", "변이 보호막", "변이 폭주" },
                training: new DevelopmentTraining[] { new("신경 안정화"), new("변이 안정화"), new("재생 촉진"), new("변이 숙련") })
        });

        internal static IReadOnlyList<DevelopmentRole> Roles { get; } =
            Array.AsReadOnly(Qa16Roles.Concat(ReadExpansion()).ToArray());

        [Serializable]
        private sealed class Expansion
        {
            public DevelopmentRoleResources shared;
            public RoleRow[] roles;
        }

        [Serializable]
        private sealed class RoleRow
        {
            public string id, ko, en, itemKo, itemEn, itemId;
            public string[] skills, training;
            public DevelopmentTrainingBonus trainingBonus;
            public DevelopmentSupplyScanRules supplyScan;
            public DevelopmentSignalRules signal;
            public DevelopmentTankSupportRules tankSupport;
            public DevelopmentUavSupportRules uavSupport;
            public DevelopmentSourceBuffRules sourceBuff;
            public int health, energy, unlockXp;
            public float move;
        }

        private static IEnumerable<DevelopmentRole> ReadExpansion()
        {
            var source = Resources.Load<TextAsset>("Qa21SourceRoles");
            var expansion = source != null ? JsonUtility.FromJson<Expansion>(source.text) : null;
            if (expansion?.roles == null || expansion.shared?.Valid != true)
                throw new InvalidOperationException("QA21 source role defaults are missing or invalid.");

            foreach (var row in expansion.roles)
            {
                if (row == null || !MonsterCatalog.ValidId(row.id) || string.IsNullOrWhiteSpace(row.ko) ||
                    string.IsNullOrWhiteSpace(row.en) || row.health <= 0 || row.energy <= 0 || row.unlockXp < 0 ||
                    !float.IsFinite(row.move) || row.move <= 0 || string.IsNullOrWhiteSpace(row.itemKo) ||
                    string.IsNullOrWhiteSpace(row.itemEn) || !ValidLabels(row.skills) || !ValidLabels(row.training) ||
                    row.trainingBonus is { IsEmpty: false, Valid: false } ||
                    (row.supplyScan?.radius is { Length: > 0 } && !row.supplyScan.Valid) ||
                    (row.signal?.radius is { Length: > 0 } && !row.signal.Valid) ||
                    (row.tankSupport?.repair is { Length: > 0 } && !row.tankSupport.Valid) ||
                    (row.uavSupport?.radius is { Length: > 0 } && !row.uavSupport.Valid) ||
                    (row.sourceBuff?.values is { Length: > 0 } && !row.sourceBuff.Valid) ||
                    (!string.IsNullOrEmpty(row.itemId) &&
                        !ApprovedEquipmentCatalog.Entries.Any(entry => entry.Id == row.itemId)))
                    throw new InvalidOperationException($"Invalid QA21 source role '{row?.id}'.");

                yield return new DevelopmentRole(row.id, row.ko, row.en, approved: (row.health, row.energy, row.move),
                    suggested: default, approvedUnlockXp: row.unlockXp, leaderAura: default,
                    startingItem: (row.itemKo, row.itemEn, string.IsNullOrEmpty(row.itemId) ? null : row.itemId),
                    skills: row.skills, training: row.training.Select(name => new DevelopmentTraining(name)).ToArray(),
                    resources: expansion.shared, trainingBonus: row.trainingBonus is { IsEmpty: false } ? row.trainingBonus : null,
                    supplyScan: row.supplyScan?.radius is { Length: > 0 } ? row.supplyScan : null,
                    signal: row.signal?.radius is { Length: > 0 } ? row.signal : null,
                    tankSupport: row.tankSupport?.repair is { Length: > 0 } ? row.tankSupport : null,
                    uavSupport: row.uavSupport?.radius is { Length: > 0 } ? row.uavSupport : null,
                    sourceBuff: row.sourceBuff?.values is { Length: > 0 } ? row.sourceBuff : null);
            }
        }

        private static bool ValidLabels(string[] labels) => labels?.Length == 4 &&
            labels.All(label => !string.IsNullOrWhiteSpace(label));

        private static readonly IReadOnlyDictionary<string, DevelopmentRole> ById =
            Roles.ToDictionary(role => role.Id, StringComparer.Ordinal);

        internal static DevelopmentRole Find(string id) =>
            id != null && ById.TryGetValue(id, out var role) ? role : null;
    }

    [Serializable]
    internal sealed class DevelopmentRoleResources
    {
        public float healthRecovery, energyRecovery, stamina, defense, criticalDefense, daySight;

        internal bool Valid => float.IsFinite(healthRecovery) && healthRecovery >= 0 &&
            float.IsFinite(energyRecovery) && energyRecovery >= 0 && float.IsFinite(stamina) && stamina > 0 &&
            float.IsFinite(defense) && defense >= 0 && criticalDefense is >= 0 and <= 100 &&
            float.IsFinite(daySight) && daySight > 0;
    }

    [Serializable]
    internal sealed class DevelopmentTrainingBonus
    {
        public int rank;
        public float stamina, move, energyRecovery;

        // JsonUtility can construct an empty object for a missing inline bonus.
        internal bool IsEmpty => rank == 0 && stamina == 0 && move == 0 && energyRecovery == 0;
        internal bool Valid => rank is >= 2 and <= GrowthInvestment.Limit &&
            float.IsFinite(stamina) && stamina >= 0 && float.IsFinite(move) && move >= 0 &&
            float.IsFinite(energyRecovery) && energyRecovery >= 0;
    }

    [Serializable]
    internal sealed class DevelopmentSupplyScanRules
    {
        public float[] radius;
        public float duration, b2DurationBonus, cooldown;
        public int energy;

        internal double DurationAtTrainingRank(int rank) => duration + (rank >= 2 ? b2DurationBonus : 0);

        internal bool Valid => radius?.Length == GrowthInvestment.Limit &&
            radius.All(value => float.IsFinite(value) && value > 0) && float.IsFinite(duration) && duration > 0 &&
            float.IsFinite(b2DurationBonus) && b2DurationBonus >= 0 && float.IsFinite(cooldown) && cooldown >= duration + b2DurationBonus &&
            energy >= 0;
    }

    [Serializable]
    internal sealed class DevelopmentSignalRules
    {
        public float[] radius;
        public int[] discountPercent;
        public float health, preparation, reach, duration, cooldown, b3CooldownReduction;
        public int energy;
        public DevelopmentManaExerciseRules manaExercise;
        public DevelopmentDisruptionPreview disruptionPreview;

        internal double CooldownAtTrainingRank(int rank) => cooldown - (rank >= 3 ? b3CooldownReduction : 0);

        internal int DiscountAtSkillRank(int rank) => rank > 0 && rank <= discountPercent.Length ? discountPercent[rank - 1] : 0;

        internal int DiscountedEnergy(int normalCost, int rank) =>
            (int)Math.Ceiling(normalCost * (100 - DiscountAtSkillRank(rank)) / 100d);

        internal bool Valid => manaExercise?.Valid == true && disruptionPreview?.Valid == true &&
            radius?.Length == GrowthInvestment.Limit && radius.All(Positive) &&
            discountPercent?.Length == GrowthInvestment.Limit && discountPercent.All(value => value is >= 0 and <= 100) &&
            Positive(health) && Positive(preparation) && Positive(reach) && Positive(duration) &&
            Positive(cooldown) && float.IsFinite(b3CooldownReduction) && b3CooldownReduction >= 0 &&
            b3CooldownReduction <= cooldown && energy >= 0;

        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
    }

    [Serializable]
    internal sealed class DevelopmentManaExerciseRules
    {
        public float radius, cooldown;
        public int energy;
        public int[] drain;
        internal bool Valid => float.IsFinite(radius) && radius > 0 && float.IsFinite(cooldown) && cooldown > 0 &&
            energy >= 0 && drain?.Length == GrowthInvestment.Limit && drain.All(value => value > 0);
    }

    [Serializable]
    internal sealed class DevelopmentDisruptionPreview
    {
        public int radius, energy, cooldown, b4RadiusBonus;
        public int[] duration, speedPercent, gradeDurationPercent;

        internal float RadiusAt(float baseRadius, int trainingRank) => baseRadius + (trainingRank >= 4 ? b4RadiusBonus : 0);

        internal double DurationAtGrade(double baseDuration, int grade) => grade is >= 1 and <= GrowthInvestment.Limit
            ? baseDuration * gradeDurationPercent[grade - 1] / 100d : 0;

        internal bool Valid => radius > 0 && energy >= 0 && cooldown > 0 && b4RadiusBonus >= 0 &&
            duration?.Length == GrowthInvestment.Limit && duration.All(value => value > 0) &&
            speedPercent?.Length == GrowthInvestment.Limit && speedPercent.All(value => value >= 0) &&
            gradeDurationPercent?.Length == GrowthInvestment.Limit && gradeDurationPercent.All(value => value > 0);
    }

    [Serializable]
    internal sealed class DevelopmentTankSupportRules
    {
        public int health, mana, manaRecovery, defense, criticalDefense;
        public float walkSpeed, specializationWalkBonus;
        public int specializationPowerPercent, specializationSpeedPercent;
        public int summonCost, summonCooldown, b2HealthRecovery, b4SummonReduction;
        public int repairDuration, repairCost, repairCooldown, b3RepairReduction;
        public int[] repair, protectionPercent;
        public string[] specializations;

        internal int CooldownAtTrainingRank(GrowthSkill slot, int rank) => slot == GrowthSkill.W
            ? summonCooldown - (rank >= 4 ? b4SummonReduction : 0)
            : repairCooldown - (rank >= 3 ? b3RepairReduction : 0);

        internal double ProtectionAtSkillRank(int rank) => rank is >= 1 and <= GrowthInvestment.Limit
            ? protectionPercent[rank - 1] / 100d : 0;

        internal float WalkingSpeedAtSpecialization(int rank) =>
            walkSpeed + (rank >= 1 ? specializationWalkBonus : 0);

        internal bool Valid => health > 0 && mana > 0 && manaRecovery >= 0 && defense >= 0 && criticalDefense is >= 0 and <= 100 &&
            float.IsFinite(walkSpeed) && walkSpeed > 0 &&
            float.IsFinite(specializationWalkBonus) && specializationWalkBonus >= 0 &&
            float.IsFinite(walkSpeed + specializationWalkBonus) &&
            specializationPowerPercent >= 0 && specializationSpeedPercent >= 0 &&
            summonCost >= 0 && summonCooldown > 0 && b2HealthRecovery >= 0 && b4SummonReduction >= 0 && b4SummonReduction <= summonCooldown &&
            repairDuration > 0 && repairCost >= 0 && repairCooldown > 0 && b3RepairReduction >= 0 && b3RepairReduction <= repairCooldown &&
            repair?.Length == GrowthInvestment.Limit && repair.All(value => value > 0) &&
            protectionPercent?.Length == GrowthInvestment.Limit && protectionPercent.All(value => value is >= 0 and <= 100) &&
            specializations?.Length == GrowthInvestment.Limit && specializations.All(value => !string.IsNullOrWhiteSpace(value));
    }

    [Serializable]
    internal sealed class DevelopmentUavSupportRules
    {
        public float[] radius;
        public int[] qDurationBonus;
        public int duration, cost, cooldown, b4CooldownReduction, healthReference, defenseReference, criticalDefenseReference;
        public bool machineRepairReference;
        public float b3Radius, b3EnergyRecovery, movementReference;
        public float finaleRadius;
        public double finaleHealthLoss;
        public string[] specializations;

        internal int DurationAtSkillRank(int rank) =>
            duration + (rank > 0 && rank <= qDurationBonus.Length ? qDurationBonus[rank - 1] : 0);

        internal int CooldownAtTrainingRank(int rank) => cooldown - (rank >= 4 ? b4CooldownReduction : 0);

        internal double EnergyRecoveryAt(int trainingRank, Vector3 center, Vector3 recipient) =>
            trainingRank >= 3 && (center - recipient).sqrMagnitude <= b3Radius * b3Radius ? b3EnergyRecovery : 0;

        internal bool Valid => radius?.Length == GrowthInvestment.Limit && radius.All(value => float.IsFinite(value) && value > 0) &&
            qDurationBonus?.Length == GrowthInvestment.Limit && qDurationBonus.All(value => value >= 0) && duration > 0 &&
            cost >= 0 && cooldown > 0 && b4CooldownReduction >= 0 && b4CooldownReduction <= cooldown &&
            float.IsFinite(b3Radius) && b3Radius > 0 && float.IsFinite(b3EnergyRecovery) && b3EnergyRecovery >= 0 &&
            healthReference > 0 && defenseReference >= 0 && criticalDefenseReference is >= 0 and <= 100 &&
            float.IsFinite(movementReference) && movementReference > 0 &&
            float.IsFinite(finaleRadius) && finaleRadius > 0 &&
            double.IsFinite(finaleHealthLoss) && finaleHealthLoss > 0 &&
            specializations?.Length == GrowthInvestment.Limit &&
            specializations.All(value => !string.IsNullOrWhiteSpace(value));
    }

    [Serializable]
    internal sealed class DevelopmentSourceBuffRules
    {
        public int[] values, qReference;
        public int duration, cost, cooldown, practiceW, practiceR;

        internal bool UsesPracticeTimers => practiceW > 0 && practiceR > 0;
        internal bool Valid => values?.Length == GrowthInvestment.Limit && values.All(value => value > 0) &&
            qReference?.Length == GrowthInvestment.Limit && qReference.All(value => value >= 0) &&
            duration > 0 && cost >= 0 && cooldown > 0 && (UsesPracticeTimers || (practiceW == 0 && practiceR == 0));
    }

    internal sealed class DevelopmentRole
    {
        internal DevelopmentRoleResources Resources { get; }
        internal bool Qa21SourceOnly => Resources != null;
        internal bool CommonSelfAid { get; }
        internal bool ElitePrerequisitePending => Qa21SourceOnly && Qa21TrainingRankLimit == 1 && TrainingBonus?.rank == 3;
        internal DevelopmentTrainingBonus TrainingBonus { get; }

        internal DevelopmentTrainingBonus TrainingBonusAt(int rank) =>
            TrainingBonus is { } bonus && bonus.rank <= Qa21TrainingRankLimit && rank >= bonus.rank ? bonus : null;
        // B1 is common. Only a connected consecutive rank can extend the investment path.
        internal int Qa21TrainingRankLimit => TankSupport != null || UavSupport != null ? 4 : Signal != null ? 3 : TrainingBonus?.rank == 2 || SupplyScan != null ? 2 : 1;
        internal DevelopmentSupplyScanRules SupplyScan { get; }
        internal DevelopmentSignalRules Signal { get; }
        internal DevelopmentTankSupportRules TankSupport { get; }
        internal DevelopmentUavSupportRules UavSupport { get; }
        internal DevelopmentSourceBuffRules SourceBuff { get; }
        internal bool SupportsQa21Slot(GrowthSkill slot) => slot switch
        {
            GrowthSkill.Q => Signal != null || UavSupport != null,
            GrowthSkill.W => Signal != null || TankSupport != null || UavSupport != null,
            GrowthSkill.E => SupplyScan != null || Signal?.manaExercise != null || TankSupport != null || SourceBuff != null,
            GrowthSkill.Training => true,
            _ => false
        };
        internal string Id { get; }
        internal string Korean { get; }
        internal string English { get; }
        internal int ApprovedUnlockXp { get; }
        internal (DevelopmentLeaderEffect Effect, float Amount) ApprovedLeaderAura { get; }
        internal (string Korean, string English, string CatalogId) ApprovedStartingItem { get; }
        internal (int? Health, int? Energy, float? Move) ApprovedStats { get; }
        internal (int? Health, int? Energy, float? Move) SuggestedStats { get; }
        internal MatchCoreRules.RoleStats? ApprovedBaseStats =>
            ApprovedStats.Health is int health && ApprovedStats.Energy is int energy && ApprovedStats.Move is float move
                ? new MatchCoreRules.RoleStats(health, energy, move) : null;
        internal MatchCoreRules.RoleStats TrainingBaseStats { get; }
        internal IReadOnlyList<DevelopmentTraining> Training { get; }
        private readonly string[] skills;

        internal DevelopmentRole(string id, string korean, string english,
            (int? Health, int? Energy, float? Move) approved,
            (int? Health, int? Energy, float? Move) suggested, int approvedUnlockXp,
            (DevelopmentLeaderEffect Effect, float Amount) leaderAura,
            (string Korean, string English, string CatalogId) startingItem, string[] skills, DevelopmentTraining[] training,
            DevelopmentRoleResources resources = null, DevelopmentTrainingBonus trainingBonus = null,
            DevelopmentSupplyScanRules supplyScan = null, DevelopmentSignalRules signal = null,
            DevelopmentTankSupportRules tankSupport = null, DevelopmentUavSupportRules uavSupport = null,
            DevelopmentSourceBuffRules sourceBuff = null, bool commonSelfAid = false)
        {
            Resources = resources;
            CommonSelfAid = commonSelfAid || Qa21SourceOnly;
            TrainingBonus = trainingBonus;
            SupplyScan = supplyScan;
            Signal = signal;
            TankSupport = tankSupport;
            UavSupport = uavSupport;
            SourceBuff = sourceBuff;
            Id = id;
            Korean = korean;
            English = english;
            ApprovedStats = approved;
            SuggestedStats = suggested;
            ApprovedUnlockXp = approvedUnlockXp;
            ApprovedLeaderAura = leaderAura;
            ApprovedStartingItem = startingItem;
            TrainingBaseStats = ApprovedBaseStats ?? new MatchCoreRules.RoleStats((approved.Health ?? suggested.Health).Value,
                (approved.Energy ?? suggested.Energy).Value, (approved.Move ?? suggested.Move).Value);
            this.skills = (string[])skills.Clone();
            Training = Array.AsReadOnly((DevelopmentTraining[])training.Clone());
        }

        internal (string Id, string Korean)? Skill(GrowthSkill slot) => slot switch
        {
            GrowthSkill.Q or GrowthSkill.W or GrowthSkill.E or GrowthSkill.R => (Id + "." + slot.ToString().ToLowerInvariant(), skills[(int)slot]),
            GrowthSkill.Training => (Id + ".b", "군사훈련"),
            _ => null
        };

        internal static readonly GameDamageClassification InstallationClassification = new(GameDamageType.Explosive,
            GameDamageSource.Installation, shape: GameDamageShape.Area);

        internal GameDamageClassification DamageClassification(GrowthSkill slot) => (Id, slot) switch
        {
            ("pyro-specialist", GrowthSkill.Q) => new(GameDamageType.Fire, GameDamageSource.Skill,
                GameDamageApplication.Sustained, GameDamageShape.Area),
            ("advanced-weapons-specialist", GrowthSkill.W) => new(GameDamageType.Energy, GameDamageSource.Skill),
            ("infiltration-specialist", GrowthSkill.R) => new(GameDamageType.Energy, GameDamageSource.Skill,
                shape: GameDamageShape.Area),
            ("demolition-specialist", GrowthSkill.W or GrowthSkill.E) => InstallationClassification,
            ("designated-marksman", GrowthSkill.W) or ("bio-enhanced-operative", GrowthSkill.R) =>
                new(GameDamageType.Physical, GameDamageSource.Skill),
            ("pyro-specialist", GrowthSkill.R) => new(GameDamageType.Fire, GameDamageSource.Skill),
            ("advanced-weapons-specialist", GrowthSkill.E or GrowthSkill.R) or ("infiltration-specialist", GrowthSkill.W) =>
                new(GameDamageType.Energy, GameDamageSource.Skill),
            ("demolition-specialist", GrowthSkill.R) => new(GameDamageType.Explosive, GameDamageSource.Skill),
            _ => new(GameDamageType.None, GameDamageSource.Skill)
        };

        internal static int RankLimit => GrowthInvestment.Limit;
        internal static int RequiredLevel(GrowthSkill slot, int rank) => GrowthInvestment.RequiredLevel(slot, rank - 1);
    }

    internal readonly struct DevelopmentTraining
    {
        internal readonly string Korean;
        internal readonly bool Approved;

        internal DevelopmentTraining(string korean, bool approved = true)
        {
            Korean = korean;
            Approved = approved;
        }
    }
}