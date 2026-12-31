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
        private TraitRun developmentTraits;

        internal static bool IsDevelopmentTrait(CommonTrait trait) =>
            trait is CommonTrait.Escape or CommonTrait.SurvivalInstinct;

        internal CommonTrait DevelopmentTraitAt(int slot) => Member.TraitAt(slot);
        internal bool CanSetDevelopmentTrait(int slot, CommonTrait trait) =>
            (trait == CommonTrait.None || IsDevelopmentTrait(trait)) && Member.CanSetTraitSelection(slot, trait);
        internal double DevelopmentTraitCooldown(CommonTrait trait) => developmentTraits?.Seconds(trait, clock) ?? 0;

        internal bool SetDevelopmentTrait(int slot, CommonTrait trait)
        {
            if ((trait != CommonTrait.None && !IsDevelopmentTrait(trait)) ||
                !Member.TrySetTraitSelection(slot, trait)) return false;

            var first = DevelopmentTraitAt(0);
            var second = DevelopmentTraitAt(1);
            developmentTraits = first == CommonTrait.None && second == CommonTrait.None ? null : new TraitRun(first, second);
            return true;
        }

        private TraitCheckpoint CaptureDevelopmentTraits() => developmentTraits?.CaptureTraits(clock);

        private bool RestoreDevelopmentTraits(TraitCheckpoint saved)
        {
            if (saved == null) return true;
            if (saved.lastStand || saved.instinctStacks != 0 || saved.instinctRemaining != 0) return false;
            var restored = TraitRun.FromCheckpoint(saved, Member.RoleId, clock);
            if (restored == null ||
                (restored.At(0) != CommonTrait.None && !IsDevelopmentTrait(restored.At(0))) ||
                (restored.At(1) != CommonTrait.None && !IsDevelopmentTrait(restored.At(1))) ||
                !Member.TryRestoreTraits(restored)) return false;
            developmentTraits = restored;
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
