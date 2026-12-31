namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRoster
    {
        internal bool CanEditDevelopmentTraits => !Started && Environment == null;
        private bool initialSuppliesIssued;

        // These IDs resolve through the same catalog used by pickup and checkpoint restore.
        private static readonly (string Id, int QuantityIndex)[] InitialSupplyItems =
        {
            ("ammo.box", 0), ("treatment", 2), ("infection-cure", 3),
            ("flare", 4), ("energy", 5), ("barricade", 6)
        };

        private static int InitialSupplyQuantity(int index) =>
            (int)ApprovedCommonTraits.Value(CommonTrait.InitialSupplies, index);
        private static int InitialSupplyBoxCount => InitialSupplyQuantity(1);

        internal void IssueInitialSupplies(System.Collections.Generic.IReadOnlyList<SquadUnit> units,
            System.Func<string, ItemDefinition> resolve, float pickupDistance)
        {
            if (initialSuppliesIssued) return;
            initialSuppliesIssued = true;
            foreach (var unit in units)
            {
                if (StateFor(unit.DeploymentMember)?.HasDevelopmentTrait(CommonTrait.InitialSupplies) != true) continue;
                var position = unit.transform.position;
                foreach (var (id, quantityIndex) in InitialSupplyItems)
                {
                    var definition = resolve(id) ??
                        throw new System.InvalidOperationException("Missing initial-supply item: " + id);
                    var crate = SupplyCrate.CreateBundle(position, definition, InitialSupplyQuantity(quantityIndex),
                        pickupDistance, SupplySource.InitialSuppliesQa);
                    if (definition.Kind == ItemKind.MagazineBox)
                        crate.FillInitialSupplyBoxes(InitialSupplyBoxCount);
                    TrainingSupplies.Add(crate);
                }
            }
        }

        private static bool ValidInitialSupply(SupplyCheckpoint crate, ItemInstance[] items)
        {
            if (crate.storage != SupplyStorage.Loose || crate.revision != 0) return false;
            string id = items[0].Definition.Id;
            foreach (var (candidate, quantityIndex) in InitialSupplyItems)
                if (candidate == id)
                    return items.Length == InitialSupplyQuantity(quantityIndex) &&
                        (id != "ammo.box" || System.Linq.Enumerable.All(items, item => item.BoxCount == InitialSupplyBoxCount));
            return false;
        }

        internal bool SetDevelopmentTrait(DevelopmentRosterMember member, int slot, CommonTrait trait) =>
            CanEditDevelopmentTraits && member != null && StateFor(member.Member) == member &&
            member.SetDevelopmentTrait(slot, trait);
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private TraitRun developmentTraits;

        internal static bool IsDevelopmentTrait(CommonTrait trait) =>
            trait == CommonTrait.SurvivalInstinct || ApprovedCommonTraits.Find(trait)?.active == true;

        internal bool HasDevelopmentTrait(CommonTrait trait) => developmentTraits?.Equipped(trait) == true;
        internal static bool HasDevelopmentTraitEffect(CommonTrait trait) => trait is
            CommonTrait.LastStand or CommonTrait.Escape or CommonTrait.EnergyCycle or CommonTrait.SurvivalInstinct or CommonTrait.Vaccine or
            CommonTrait.Physical or CommonTrait.EnergyCirculation or CommonTrait.LongMarch or CommonTrait.NightOwl or
            CommonTrait.WeatherAdaptation or CommonTrait.SteelHeart or CommonTrait.CoolJudgment or CommonTrait.FieldMedic or
            CommonTrait.SupplyManagement or CommonTrait.AirborneTraining or CommonTrait.InitialSupplies;
        internal float DevelopmentTraitValue(CommonTrait trait, int index) =>
            HasDevelopmentTrait(trait) ? ApprovedCommonTraits.Value(trait, index) : 0;

        private int TraitHealthCapacity => (int)(DevelopmentTraitValue(CommonTrait.Physical, 0) +
            DevelopmentTraitValue(CommonTrait.SteelHeart, 1));
        private int TraitEnergyCapacity => (int)DevelopmentTraitValue(CommonTrait.EnergyCirculation, 1);
        private int TraitStackBonus => (int)DevelopmentTraitValue(CommonTrait.SupplyManagement, 0);

        internal SupportEnergyQuote QuoteDevelopmentSupport(int cost) => new(cost, developmentTraits, clock);
        private void SpendDevelopmentSupport(int normalCost)
        {
            var quote = QuoteDevelopmentSupport(normalCost);
            RestoreDevelopmentEnergy(-quote.Cost);
            quote.Commit();
        }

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
            Inventory.DevelopmentStackBonus = TraitStackBonus;
            SetHealthEnhancement(healthUntil > clock ? (int)HealthEnhancer.Magnitude : 0);
            RefreshDevelopmentEquipment();
            return true;
        }

        private SupportEffectWindow developmentLastStand;
        private float LastStandMove => developmentLastStand.IsActive(clock) ? ApprovedCommonTraits.Value(CommonTrait.LastStand, 2) : 0;
        private double LastStandRecovery(double seconds) => developmentLastStand.IsActive(clock)
            ? developmentLastStand.RecoveryDuring(clock, clock + seconds, ApprovedCommonTraits.Value(CommonTrait.LastStand, 3),
                ApprovedCommonTraits.Value(CommonTrait.LastStand, 1)) : 0;

        private double PreserveLastStandHealth(double healthLoss)
        {
            if (healthLoss < Health || developmentTraits?.TrySaveLife() != true) return healthLoss;
            developmentLastStand = SupportEffectWindow.Start(clock, ApprovedCommonTraits.Value(CommonTrait.LastStand, 3));
            return System.Math.Max(0, Health - ApprovedCommonTraits.Value(CommonTrait.LastStand, 0));
        }

        private TraitCheckpoint CaptureDevelopmentTraits()
        {
            var saved = developmentTraits?.CaptureTraits(clock);
            if (saved != null) saved.developmentLastStandRemaining = developmentLastStand.Remaining(clock);
            return saved;
        }

        private bool RestoreDevelopmentTraits(TraitCheckpoint saved)
        {
            if (saved == null) return true;
            if (saved.instinctStacks != 0 || saved.instinctRemaining != 0 ||
                !CheckpointNumber.Time(saved.developmentLastStandRemaining) ||
                saved.developmentLastStandRemaining > ApprovedCommonTraits.Value(CommonTrait.LastStand, 3) ||
                (!saved.lastStand && saved.developmentLastStandRemaining != 0)) return false;
            var restored = TraitRun.FromCheckpoint(saved, Member.RoleId, clock, development: true);
            if (restored == null ||
                (restored.At(0) != CommonTrait.None && !IsDevelopmentTrait(restored.At(0))) ||
                (restored.At(1) != CommonTrait.None && !IsDevelopmentTrait(restored.At(1))) ||
                !Member.TryRestoreTraits(restored)) return false;
            developmentTraits = restored;
            developmentLastStand = SupportEffectWindow.Restore(clock, saved.developmentLastStandRemaining);
            return true;
        }

        private void ObserveDevelopmentTraitHealth()
        {
            if (developmentTraits == null || navigation == null || Health <= 0 || PracticeInactive) return;
            if (developmentTraits.ObserveLowHealth(Health <= MaximumHealth * ApprovedCommonTraits.Value(CommonTrait.Escape, 0) / 100d,
                !developmentInjuries.Has(Injury.Critical) && !DevelopmentActionLocked && navigation.CanRestoreStamina, clock))
                navigation.RestoreStamina(navigation.StaminaCapacity * ApprovedCommonTraits.Value(CommonTrait.Escape, 1) / 100);
        }
    }
}
