using System;

namespace TaskForce.Rts
{
    internal enum DevelopmentAction
    {
        Unavailable, Passive, SelfAid, PyroShield, PyroMovement, BioRecovery, BioProtection,
        EnergyToggle, Concealment, MarksmanFocus, SupplyRequest, SupplyTransfer
    }

    internal readonly struct DevelopmentSkillStatus
    {
        internal readonly DevelopmentAction Action;
        internal readonly double Cooldown;
        internal readonly bool Active;
        internal readonly SkillResult Block;

        internal DevelopmentSkillStatus(DevelopmentAction action, SkillResult block,
            double cooldown = 0, bool active = false)
        {
            Action = action;
            Block = block;
            Cooldown = cooldown;
            Active = active;
        }
    }

    internal sealed partial class DevelopmentRosterMember
    {
        internal bool CanExerciseRecovery => vitals != null || support != null || demolition != null;
        internal double Shield => vitals?.Shield ?? 0;
        internal int ShieldCapacityBonus => support?.ShieldCapacityBonus ?? 0;
        internal bool ImmuneToGameInfection => vitals?.ImmuneToGameInfection ?? false;
        internal bool Concealed => support?.Concealed ?? false;
        internal double? EnergyRecovery => vitals?.EnergyRecovery ?? support?.EnergyRecovery ?? demolition?.EnergyRecovery;
        internal double? HealthRecovery => vitals?.HealthRecovery ?? demolition?.HealthRecovery;
        internal int FocusRange => support?.RangeBonus ?? 0;
        internal float FocusActionRate => support?.ActionRateBonus ?? 0;

        internal bool ExerciseRecovery()
        {
            if (!CanExerciseRecovery || Health <= 1) return false;
            double loss = Math.Min(100, Health - 1);
            vitals?.ApplyResolvedHealthLoss(loss, clock);
            support?.ApplyResolvedHealthLoss(loss, clock);
            demolition?.ApplyResolvedHealthLoss(loss, clock);
            return true;
        }

        internal DevelopmentSkillStatus ReadSkill(GrowthSkill slot, bool selfAid = false)
        {
            var action = ActionFor(slot, selfAid);
            int required = action is DevelopmentAction.Concealment or DevelopmentAction.SupplyTransfer ? 2 : 1;
            if (action == DevelopmentAction.Unavailable) return new(action, SkillResult.Unsupported);
            if (Progression.SkillRank(slot) < required) return new(action, SkillResult.Locked);
            if (action == DevelopmentAction.Passive) return new(action, SkillResult.Unsupported);
            if (Health <= 0) return new(action, SkillResult.Blocked);
            if (action == DevelopmentAction.SupplyRequest)
            {
                double cooldown = logistics.SupplyCooldown(slot, clock);
                return new(action, logistics.SupplyPending ? SkillResult.Preparing :
                    cooldown > 0 ? SkillResult.Cooldown : Energy < (slot == GrowthSkill.W ? 60 : 70)
                    ? SkillResult.Energy : SkillResult.None, cooldown);
            }
            var (cost, remaining, active) = ActionResources(action);
            var block = remaining > 0 ? SkillResult.Cooldown : Energy < cost ? SkillResult.Energy :
                (action is DevelopmentAction.SelfAid or DevelopmentAction.BioRecovery) && Health >= MaximumHealth
                    ? SkillResult.NoBenefit : SkillResult.None;
            if (!active && Energy <= 0 &&
                action is DevelopmentAction.BioProtection or DevelopmentAction.EnergyToggle or DevelopmentAction.Concealment)
                block = SkillResult.Energy;
            return new(action, block, remaining, active);
        }

        internal SkillResult UseSkill(GrowthSkill slot, bool selfAid = false)
        {
            var status = ReadSkill(slot, selfAid);
            if (status.Block != SkillResult.None) return status.Block;
            bool used = status.Action switch
            {
                DevelopmentAction.SelfAid => vitals?.TryUseSelfAid(clock) ?? support?.TrySelfAid(clock) ??
                    demolition?.TrySelfAid(clock) ?? false,
                DevelopmentAction.PyroShield or DevelopmentAction.BioRecovery => vitals.TryUseW(clock),
                DevelopmentAction.PyroMovement or DevelopmentAction.BioProtection => vitals.TryUseE(clock),
                DevelopmentAction.EnergyToggle or DevelopmentAction.Concealment => support.Toggle(clock),
                DevelopmentAction.MarksmanFocus => support.TryFocus(clock),
                DevelopmentAction.SupplyTransfer => logistics.SetAutoTransfer(!logistics.AutoTransferEnabled, clock),
                _ => false
            };
            if (used) ApplyNavigationStats();
            return used ? SkillResult.Applied : SkillResult.Blocked;
        }

        private DevelopmentAction ActionFor(GrowthSkill slot, bool selfAid)
        {
            string role = Member.RoleId;
            if (Design == null) return DevelopmentAction.Unavailable;
            if (slot == GrowthSkill.Training)
            {
                if (logistics != null) return DevelopmentAction.SupplyTransfer;
                if (!selfAid && role == "infiltration-specialist" && Progression.SkillRank(slot) >= 2)
                    return DevelopmentAction.Concealment;
                if (role != "bio-enhanced-operative" && (vitals != null || support != null || demolition != null))
                    return DevelopmentAction.SelfAid;
                return DevelopmentAction.Passive;
            }
            if (slot == GrowthSkill.Q) return DevelopmentAction.Passive;
            if (logistics != null && slot is GrowthSkill.W or GrowthSkill.E) return DevelopmentAction.SupplyRequest;
            return (role, slot) switch
            {
                ("pyro-specialist", GrowthSkill.W) => DevelopmentAction.PyroShield,
                ("pyro-specialist", GrowthSkill.E) => DevelopmentAction.PyroMovement,
                ("bio-enhanced-operative", GrowthSkill.W) => DevelopmentAction.BioRecovery,
                ("bio-enhanced-operative", GrowthSkill.E) => DevelopmentAction.BioProtection,
                ("advanced-weapons-specialist", GrowthSkill.W) => DevelopmentAction.EnergyToggle,
                ("designated-marksman", GrowthSkill.E) => DevelopmentAction.MarksmanFocus,
                _ => DevelopmentAction.Unavailable
            };
        }

        private (double Cost, double Cooldown, bool Active) ActionResources(DevelopmentAction action) => action switch
        {
            DevelopmentAction.PyroShield => (90, vitals.WRemaining, Shield > 0),
            DevelopmentAction.PyroMovement => (SkillCatalog.Find("rifle-stimulant").TryGetRank(
                Progression.SkillRank(GrowthSkill.E), out var data) ? data.Energy : 0, vitals.ERemaining, vitals.MovementActive),
            DevelopmentAction.BioRecovery => (70, vitals.WRemaining, vitals.RecoveryActive),
            DevelopmentAction.BioProtection => (0, 0, vitals.ProtectionActive),
            DevelopmentAction.EnergyToggle or DevelopmentAction.Concealment => (0, 0, support.ToggleActive),
            DevelopmentAction.MarksmanFocus => (40, support.FocusRemaining, FocusActionRate > 0),
            DevelopmentAction.SupplyTransfer => (0, 0, logistics.AutoTransferEnabled),
            DevelopmentAction.SelfAid => (SkillCatalog.SelfAid.TryRank(Progression, out var aid) ? aid.Energy : 0,
                vitals?.SelfAidRemaining ?? support?.SelfAidRemaining ?? demolition?.SelfAidRemaining ?? 0, false),
            _ => default
        };
    }
}
