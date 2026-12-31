using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class DevelopmentSupportState
    {
        private enum Role { Marksman, Energy, Infiltration }
        private const string MarksmanId = "designated-marksman";
        private const string EnergyId = MatchCoreRules.EnergySpecialistId;
        private const string InfiltrationId = MatchCoreRules.InfiltrationSpecialistId;
        internal const float AuraRadius = 60;
        internal const double TrainingActionLockSeconds = 2;
        private const double SupportDuration = 15;
        private const int FocusCost = 40, FocusCooldown = 60, AuraCost = 80, AuraCooldown = 120;
        private static readonly int[] FocusRange = { 0, 50, 100, 150, 200 };
        private static readonly float[] FocusRate = { 0, .10f, .15f, .20f, .25f };
        private static readonly double[] AuraCritical = { 0, .10, .15, .20, .25 };
        private static readonly double[] SideEffect = { 0, .50, .60, .70, .80 };
        private static readonly int[] MoveRange = { 0, 150, 200, 250, 300 };
        private readonly string id;
        private readonly Role role;
        private readonly float baseMove;
        private SkillRecharge focus = new(), aura = new(), binoculars = new(), selfAid = new(), areaExercise = new(), infiltrationExercise = new(), overchargeExercise = new();
        private const int OverchargePreviewEnergy = 60, OverchargeCooldown = 120;
        private const int InfiltrationDuration = 5, InfiltrationCooldown = 300;
        private static readonly int[] InfiltrationInitial = { 5000, 6000, 7000, 8000 };
        private static readonly int[] InfiltrationPerTick = { 1000, 1500, 2000, 2500 };
        internal static double SustainedExerciseHealth => InfiltrationInitial[^1] + InfiltrationDuration * InfiltrationPerTick[^1];
        internal double InfiltrationExerciseRemaining => CheckpointNumber.Remaining(infiltrationExercise.ReadyAt, clock);
        private double clock, focusUntil, auraUntil, binocularUntil;
        private int focusRank, auraRank;
        private Vector3 binocularPoint;
        private bool toggled;

        internal UnitProgression Progression { get; }
        private readonly int baseHealth;
        internal int MaximumHealth => baseHealth + HealthEnhancement;
        private readonly int baseEnergy;
        internal int MaximumEnergy => baseEnergy + energyGear.Capacity;
        internal double Health { get; private set; }
        private int HealthEnhancement { get; set; }
        internal void SetHealthEnhancement(int value)
        {
            HealthEnhancement = value;
            Health = Math.Min(Health, MaximumHealth);
        }
        internal void RestoreHealth(double amount) => Health = Math.Min(MaximumHealth, Health + amount);
        internal void RestoreEnergy(double amount)
        {
            Energy = Math.Clamp(Energy + amount, 0, MaximumEnergy);
            if (Energy == 0) toggled = false;
        }
        private DevelopmentEnergyGear energyGear;
        internal double Energy { get; private set; }

        internal void ApplyEnergyGear(DevelopmentEnergyGear gear)
        {
            energyGear = gear;
            Energy = Math.Min(Energy, MaximumEnergy);
        }
        internal bool ToggleActive => toggled;
        internal bool AuraActive => clock < auraUntil;
        internal double AuraRemaining => CheckpointNumber.Remaining(aura.ReadyAt, clock);
        internal double BinocularRemaining => CheckpointNumber.Remaining(binoculars.ReadyAt, clock);
        internal double AreaExerciseRemaining => CheckpointNumber.Remaining(areaExercise.ReadyAt, clock);

        internal double OverchargeRemaining => CheckpointNumber.Remaining(overchargeExercise.ReadyAt, clock);

        internal bool CommitOvercharge(double now) => role == Role.Energy && AdvanceTo(now) && Health > 0 &&
            SkillPreview(GrowthSkill.E) is SkillRankData data && Spend(overchargeExercise, data.Energy, data.Cooldown);

        internal bool CommitAreaExercise(GrowthSkill slot, double now) =>
            ((role, slot) is (Role.Energy, GrowthSkill.R) or (Role.Infiltration, GrowthSkill.W or GrowthSkill.R)) &&
            AdvanceTo(now) && Health > 0 && SkillPreview(slot) is SkillRankData data &&
            Spend(role == Role.Infiltration && slot == GrowthSkill.R ? infiltrationExercise : areaExercise,
                data.Energy, data.Cooldown);

        internal double FocusRemaining => CheckpointNumber.Remaining(focus.ReadyAt, clock);
        internal double SelfAidRemaining => CheckpointNumber.Remaining(selfAid.ReadyAt, clock);
        internal bool Concealed => role == Role.Infiltration && toggled;
        internal double EnergyTrainingBonus => MatchCoreRules.RolePassiveStats(id, Q, Training).EnergyRecovery;
        internal float MovementTrainingBonus => MatchCoreRules.RolePassiveStats(id, Q, Training).Move;
        internal double EnergyRecovery => MatchCoreRules.RecoveryPerSecond + energyGear.Recovery + EnergyTrainingBonus;
        internal int ShieldCapacityBonus => role == Role.Energy && Training >= 2 ? 50 : 0;
        internal float StaminaBonus => role == Role.Marksman && Training >= 3 ? ClassSkills.EliteStaminaBonus : 0;
        internal float Move => baseMove + (StaminaBonus > 0 ? ClassSkills.EliteMoveBonus : 0) +
            MovementTrainingBonus;
        internal int RangeBonus => role == Role.Marksman
            ? (Training >= 4 ? 50 : 0) + (clock < focusUntil ? FocusRange[focusRank] : 0) : 0;
        internal float ActionRateBonus => clock < focusUntil ? FocusRate[focusRank] : 0;
        internal (double Accuracy, double Critical, double CriticalDamage) StatSheet
        {
            get
            {
                if (role != Role.Marksman) return default;
                var (accuracy, critical, damage) = ClassSkills.Marksmanship(ClassSkills.Rifleman, Q);
                return (accuracy, critical + (Training >= 4 ? .05 : 0) + AuraBonusAt(Vector3.zero, Vector3.zero), damage);
            }
        }

        private int Q => Rank(GrowthSkill.Q);
        private int Training => Rank(GrowthSkill.Training);
        private int Rank(GrowthSkill slot) => Progression.SkillRank(slot);

        internal DevelopmentSupportState(string id, double now = 0) : this(id, MatchCoreRules.NewProgression(), now) { }

        private DevelopmentSupportState(string id, UnitProgression progress, double now)
        {
            if (!CheckpointNumber.Time(now)) throw new ArgumentOutOfRangeException(nameof(now));
            role = id switch
            {
                MarksmanId => Role.Marksman,
                EnergyId => Role.Energy,
                InfiltrationId => Role.Infiltration,
                _ => throw new ArgumentOutOfRangeException(nameof(id))
            };
            this.id = id;
            var stats = MatchCoreRules.FindPreReleaseRole(id).TrainingBaseStats;
            baseHealth = stats.Health;
            baseEnergy = stats.Energy;
            baseMove = stats.MoveStat;
            Progression = progress;
            clock = now;
            Health = MaximumHealth;
            Energy = MaximumEnergy;
        }

        internal bool AdvanceTo(double now, double energyRecoveryBonus = 0)
        {
            if (!CheckpointNumber.Time(now) || now < clock) return false;
            if (Health <= 0)
            {
                clock = now;
                return true;
            }
            double seconds = now - clock;
            double recovery = EnergyRecovery + energyRecoveryBonus;
            double drain = role == Role.Infiltration ? ClassSkills.ReconStealthEnergyPerSecond :
                DevelopmentRosterMember.ResonanceEnergyPerSecond;
            if (toggled)
            {
                double net = recovery - drain;
                if (net < 0 && seconds >= Energy / -net)
                {
                    seconds -= Energy / -net;
                    Energy = 0;
                    toggled = false;
                }
                else
                {
                    Energy = Math.Clamp(Energy + net * seconds, 0, MaximumEnergy);
                    seconds = 0;
                }
            }
            Energy = Math.Min(MaximumEnergy, Energy + recovery * seconds);
            Health = Math.Min(MaximumHealth, Health + MatchCoreRules.RecoveryPerSecond * (now - clock));
            clock = now;
            return true;
        }

        internal bool Toggle(double now)
        {
            if (!AdvanceTo(now) || Health <= 0 || (role == Role.Infiltration ? Training < 2 : Rank(GrowthSkill.W) == 0) ||
                (!toggled && Energy <= 0)) return false;
            toggled = !toggled;
            return true;
        }

        internal bool TryUseMovement(double now, SkillRankData definition, Func<bool> move)
        {
            if (role != Role.Infiltration || !AdvanceTo(now) || Health <= 0 || Energy < definition.Energy ||
                !move()) return false;
            Energy -= definition.Energy;
            return true;
        }

        internal (int Energy, int Cooldown, double Duration, int RangeBonus, float ActionBonus)? FocusPreview
        {
            get
            {
                int rank = Rank(GrowthSkill.E);
                return role == Role.Marksman && rank > 0 ?
                    (FocusCost, FocusCooldown, SupportDuration, FocusRange[rank], FocusRate[rank]) : null;
            }
        }

        internal (int Energy, int Cooldown, double Duration, float Radius, double CriticalBonus)? AuraPreview
        {
            get
            {
                int rank = Rank(GrowthSkill.R);
                return role == Role.Marksman && rank > 0 ?
                    (AuraCost, AuraCooldown, SupportDuration, AuraRadius, AuraCritical[rank]) : null;
            }
        }

        internal bool TryFocus(double now)
        {
            if (!AdvanceTo(now) || Health <= 0 || FocusPreview is not { } focusData || !Spend(focus, focusData.Energy, focusData.Cooldown))
                return false;
            focusRank = Rank(GrowthSkill.E);
            focusUntil = clock + focusData.Duration;
            return true;
        }

        internal bool TryAura(double now)
        {
            if (!AdvanceTo(now) || AuraPreview is not { } auraData || !Spend(aura, auraData.Energy, auraData.Cooldown))
                return false;
            auraRank = Rank(GrowthSkill.R);
            auraUntil = clock + auraData.Duration;
            return true;
        }

        // Query one source for an ally already resolved by the caller. Cross-source stacking is undecided.
        internal double AuraBonusAt(Vector3 source, Vector3 ally) =>
            clock < auraUntil && (MapRoute.Flat(ally) - MapRoute.Flat(source)).sqrMagnitude <= AuraRadius * AuraRadius
                ? AuraCritical[auraRank] : 0;

        internal bool TryBinoculars(Vector3 origin, Vector3 validMapPoint, double now)
        {
            if (role != Role.Marksman || Training < 2 || !AdvanceTo(now) || Health <= 0 || !Finite(validMapPoint) ||
                !ClassSkills.TrainingBinoculars.TryRank(Progression, out var data) ||
                !((MapRoute.Flat(validMapPoint) - MapRoute.Flat(origin)).sqrMagnitude <= data.Range * data.Range) ||
                !Spend(binoculars, data.Energy, data.Cooldown, ordinarySupport: true)) return false;
            binocularPoint = validMapPoint;
            binocularUntil = clock + data.Duration;
            return true;
        }

        internal (Vector3 Point, float Radius)? BinocularArea =>
            clock < binocularUntil && ClassSkills.TrainingBinoculars.TryRank(Progression, out var data)
                ? (binocularPoint, data.AreaRadius) : null;

        internal bool TrySelfAid(double now, bool clearsStatus = false)
        {
            if (!AdvanceTo(now) || Training < 1 || Health <= 0 || (Health >= MaximumHealth && !clearsStatus) ||
                !SkillCatalog.SelfAid.TryGetRank(1, out var data) || !Spend(selfAid, data.Energy, data.Cooldown, ordinarySupport: true)) return false;
            Health = Math.Min(MaximumHealth, Health + data.Healing);
            return true;
        }

        internal void ApplyResolvedHealthLoss(double amount, double now)
        {
            if (!double.IsFinite(amount) || amount <= 0 || !AdvanceTo(now)) return;
            Health = Math.Max(0, Health - amount);
            if (Health == 0)
            {
                toggled = false;
                focusUntil = auraUntil = binocularUntil = 0;
            }
        }

        internal void ClearRevivalEffects()
        {
            toggled = false;
            focusUntil = auraUntil = binocularUntil = 0;
        }

        private static bool Finite(Vector3 point) =>
            float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);

        internal bool TryFallPreview(GeneralJumpFallRules.FloorConnection? connection,
            out (double HealthLoss, double InjuryChancePercent) result)
        {
            result = default;
            if (role != Role.Infiltration ||
                !GeneralJumpFallRules.TryEvaluateForMember(connection, GeneralJumpFallRules.InfiltrationRole, Training, out var fall))
                return false;
            result = (fall.BaseHpPenalty, fall.LegFracturePercent);
            return true;
        }

        internal (int Count, double Ratio, float Distance)? TogglePreview()
        {
            int rank = Rank(GrowthSkill.W);
            if (rank == 0 || role == Role.Infiltration) return null;
            return role == Role.Marksman ? (1, SideEffect[rank], 5f) : (rank, Training >= 4 ? .80 : .70, 5f);
        }

        internal SkillRankData? SkillPreview(GrowthSkill slot)
        {
            int rank = Rank(slot);
            if (rank == 0) return null;
            int index = rank - 1;
            return (role, slot) switch
            {
                (Role.Energy, GrowthSkill.E) => new(OverchargePreviewEnergy, Training >= 3 ? OverchargeCooldown - 10 : OverchargeCooldown, range: 150,
                    areaRadius: 5, areaHealthLoss: new[] { 1000, 1500, 2000, 3000 }[index]),
                (Role.Energy, GrowthSkill.R) => new(100, 180, range: 300 + 50 * index, areaRadius: 50,
                    duration: 3, tick: 1, areaHealthLoss: new[] { 2000, 2500, 3000, 3500 }[index]),
                (Role.Infiltration, GrowthSkill.W) => new(40, 30, range: 300, areaRadius: 30,
                    duration: TrainingActionLockSeconds, areaHealthLoss: new[] { 1000, 1500, 2000, 2500 }[index]),
                (Role.Infiltration, GrowthSkill.E) => new(40, 45, range: MoveRange[rank]),
                (Role.Infiltration, GrowthSkill.R) => new(120, InfiltrationCooldown, range: 600, areaRadius: 50,
                    duration: InfiltrationDuration, tick: 1, directHealthLoss: InfiltrationInitial[index],
                    areaHealthLoss: InfiltrationPerTick[index]),
                _ => null
            };
        }

        internal int ProposedMovementTrainingRangeBonus => role == Role.Infiltration && Training >= 4 ? 50 : 0;

        internal Func<float> RadioCooldownReduction { get; set; }
        internal Func<double> SupportCooldownFactor { get; set; }

        private bool Spend(SkillRecharge cooldown, int energy, double interval, bool ordinarySupport = false)
        {
            double radioFactor = 1d - (RadioCooldownReduction?.Invoke() ?? 0);
            interval *= ordinarySupport ? SupportCooldownFactor?.Invoke() ?? radioFactor : radioFactor;
            cooldown.Update(clock, 1, interval);
            if (Energy < energy || !cooldown.CanSpend(clock)) return false;
            Energy -= energy;
            cooldown.Spend(clock, interval);
            return true;
        }

        internal DevelopmentSupportCheckpoint Capture() => new()
        {
            role = id, progress = Progression.CaptureProgress(), health = Health, energy = Energy, toggled = toggled,
            focusRank = focusRank, auraRank = auraRank, binocularPoint = binocularPoint,
            focusRemaining = CheckpointNumber.Remaining(focusUntil, clock),
            auraRemaining = CheckpointNumber.Remaining(auraUntil, clock),
            binocularRemaining = CheckpointNumber.Remaining(binocularUntil, clock),
            focus = focus.Capture("focus", clock), aura = aura.Capture("aura", clock),
            binoculars = binoculars.Capture("binoculars", clock), selfAid = selfAid.Capture("self-aid", clock),
            areaExercise = areaExercise.Capture("area-exercise", clock),
            infiltrationExercise = infiltrationExercise.Capture("infiltration-exercise", clock),
            overchargeExercise = overchargeExercise.Capture("overcharge-exercise", clock)
        };

        internal static DevelopmentSupportState Restore(DevelopmentSupportCheckpoint saved, double now, int healthEnhancement = 0, DevelopmentEnergyGear gear = default)
        {
            if (saved == null || saved.role is not (MarksmanId or EnergyId or InfiltrationId) ||
                !CheckpointNumber.Time(now) || !CheckpointNumber.Time(saved.health) || !CheckpointNumber.Time(saved.energy) ||
                !CheckpointNumber.Time(saved.focusRemaining) || saved.focusRemaining > SupportDuration ||
                !CheckpointNumber.Time(saved.auraRemaining) || saved.auraRemaining > SupportDuration ||
                !CheckpointNumber.Time(saved.binocularRemaining) || saved.binocularRemaining > 5 || !Finite(saved.binocularPoint) ||
                saved.focusRank is < 0 or > 4 || saved.auraRank is < 0 or > 4 ||
                (saved.focusRemaining > 0 && saved.focusRank == 0) || (saved.auraRemaining > 0 && saved.auraRank == 0))
                return null;

            var progress = UnitProgression.FromCheckpoint(saved.progress);
            if (progress == null) return null;
            var state = new DevelopmentSupportState(saved.role, progress, now) { HealthEnhancement = healthEnhancement, energyGear = gear };
            if (saved.health > state.MaximumHealth || saved.energy > state.MaximumEnergy ||
                (saved.focusRemaining > 0 && saved.focusRank > state.Rank(GrowthSkill.E)) ||
                (saved.auraRemaining > 0 && saved.auraRank > state.Rank(GrowthSkill.R)) ||
                (saved.binocularRemaining > 0 && state.Training < ClassSkills.TrainingBinoculars.RequiredRank) ||
                (saved.toggled && (saved.health <= 0 || saved.energy <= 0 || (state.role == Role.Infiltration
                    ? state.Training < 2 : state.Rank(GrowthSkill.W) == 0))) ||
                (state.role != Role.Marksman && (saved.focusRemaining > 0 || saved.auraRemaining > 0 || saved.binocularRemaining > 0)))
                return null;

            state.focus = RestoreRecharge(saved.focus, now);
            state.aura = RestoreRecharge(saved.aura, now);
            state.binoculars = RestoreRecharge(saved.binoculars, now);
            state.selfAid = RestoreRecharge(saved.selfAid, now);
            state.areaExercise = RestoreRecharge(saved.areaExercise, now);
            state.overchargeExercise = RestoreRecharge(saved.overchargeExercise, now);
            if (state.overchargeExercise == null || saved.overchargeExercise.useLockRemaining != 0 ||
                (state.role != Role.Energy && state.overchargeExercise.Maximum != 0) ||
                state.OverchargeRemaining > OverchargeCooldown) return null;
            state.infiltrationExercise = RestoreRecharge(saved.infiltrationExercise, now);
            if (state.infiltrationExercise == null || saved.infiltrationExercise.useLockRemaining != 0 ||
                (state.role != Role.Infiltration && state.infiltrationExercise.Maximum != 0) ||
                state.InfiltrationExerciseRemaining > InfiltrationCooldown) return null;
            if (state.focus == null || state.aura == null || state.binoculars == null || state.selfAid == null ||
                state.areaExercise == null || state.AreaExerciseRemaining > (state.role == Role.Energy ? 180 :
                    state.role == Role.Infiltration ? 30 : 0)) return null;
            state.Health = saved.health;
            state.Energy = saved.energy;
            state.toggled = saved.toggled;
            state.focusRank = saved.focusRank;
            state.auraRank = saved.auraRank;
            state.binocularPoint = saved.binocularPoint;
            state.focusUntil = CheckpointNumber.Deadline(saved.focusRemaining, now);
            state.auraUntil = CheckpointNumber.Deadline(saved.auraRemaining, now);
            state.binocularUntil = CheckpointNumber.Deadline(saved.binocularRemaining, now);
            return state;
        }

        private static SkillRecharge RestoreRecharge(RechargeCheckpoint saved, double now) =>
            saved is { maximum: 0, count: 0, remaining: 0, useLockRemaining: 0 } ? new SkillRecharge() :
                saved?.maximum == 1 ? SkillRecharge.FromCheckpoint(saved, now) : null;
    }

    [Serializable]
    internal sealed class DevelopmentSupportCheckpoint
    {
        public string role;
        public ProgressCheckpoint progress;
        public double health, energy, focusRemaining, auraRemaining, binocularRemaining;
        public int focusRank, auraRank;
        public bool toggled;
        public Vector3 binocularPoint;
        public RechargeCheckpoint focus, aura, binoculars, selfAid, areaExercise, infiltrationExercise, overchargeExercise;
    }
}
