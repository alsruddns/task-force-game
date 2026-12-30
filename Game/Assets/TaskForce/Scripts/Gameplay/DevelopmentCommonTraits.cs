namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRoster
    {
        internal bool CanEditDevelopmentTraits => !Started && Environment == null;

        internal bool SetDevelopmentTrait(DevelopmentRosterMember member, int slot, CommonTrait trait) =>
            CanEditDevelopmentTraits && member != null && StateFor(member.Member) == member &&
            member.SetDevelopmentTrait(slot, trait);
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private CommonTrait firstDevelopmentTrait, secondDevelopmentTrait;
        private TraitRun developmentTraits;

        internal static bool IsDevelopmentTrait(CommonTrait trait) =>
            trait is CommonTrait.Escape or CommonTrait.SurvivalInstinct;

        internal CommonTrait DevelopmentTraitAt(int slot) => slot == 0 ? firstDevelopmentTrait : secondDevelopmentTrait;
        internal double DevelopmentTraitCooldown(CommonTrait trait) => developmentTraits?.Seconds(trait, clock) ?? 0;

        internal bool SetDevelopmentTrait(int slot, CommonTrait trait)
        {
            if ((uint)slot >= CommonTraits.Slots || (trait != CommonTrait.None &&
                (!IsDevelopmentTrait(trait) || DevelopmentTraitAt(1 - slot) == trait))) return false;

            if (slot == 0) firstDevelopmentTrait = trait;
            else secondDevelopmentTrait = trait;
            developmentTraits = firstDevelopmentTrait == CommonTrait.None && secondDevelopmentTrait == CommonTrait.None
                ? null : new TraitRun(firstDevelopmentTrait, secondDevelopmentTrait);
            return true;
        }

        private TraitCheckpoint CaptureDevelopmentTraits() => developmentTraits?.CaptureTraits(clock);

        private bool RestoreDevelopmentTraits(TraitCheckpoint saved)
        {
            if (saved == null) return true;
            if (saved.equipped?.Length != CommonTraits.Slots || saved.lastStand ||
                saved.instinctStacks != 0 || saved.instinctRemaining != 0 ||
                !CommonTraits.TryParse(saved.equipped[0], out var first) ||
                !CommonTraits.TryParse(saved.equipped[1], out var second) ||
                (first != CommonTrait.None && !IsDevelopmentTrait(first)) ||
                (second != CommonTrait.None && !IsDevelopmentTrait(second))) return false;

            developmentTraits = TraitRun.FromCheckpoint(saved, Member.RoleId, clock);
            if (developmentTraits == null) return false;
            firstDevelopmentTrait = first;
            secondDevelopmentTrait = second;
            return true;
        }

        private void ObserveDevelopmentTraitHealth()
        {
            if (developmentTraits == null || navigation == null || Health <= 0 || PracticeInactive) return;
            if (developmentTraits.ObserveLowHealth(Health <= MaximumHealth * .20,
                !DevelopmentActionLocked && navigation.CanRestoreStamina, clock))
                navigation.RestoreStamina(navigation.StaminaCapacity);
        }
    }
}
