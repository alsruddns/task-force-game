using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum MagazineAction { None, Reload, Repair }

    public sealed partial class Combatant
    {
        internal const double GameMalfunctionChance = .03;
        internal const double GameRepairSeconds = 2;
        private ItemInstance magazineActionItem;
        private int magazineActionCapacity;
        private double magazineActionEndsAt;

        internal MagazineAction CurrentMagazineAction { get; private set; }
        internal int LoadedRounds => PrimaryItem?.LoadedRounds ?? 0;
        internal int SpareMagazines => squadMember?.Inventory?.ReserveCount ?? 0;
        internal bool HasGameMalfunction => PrimaryItem?.GameMalfunction == true;

        internal double MagazineActionSeconds(double now) =>
            CurrentMagazineAction != MagazineAction.None ? Math.Max(0, magazineActionEndsAt - now) : 0;

        private bool CanOperateMagazine => EligibleForSupport && !ActionBlocked && roleStats.HasValue &&
            encounter.WaveDemo?.Status.Phase != WavePhase.Cleared && squadMember.Inventory?.IsUsing == false;

        internal bool CanRequestMagazineAction(MagazineAction action)
        {
            if (!CanOperateMagazine || CurrentMagazineAction != MagazineAction.None ||
                PrimaryItem?.Definition.Weapon == null) return false;
            return action switch
            {
                MagazineAction.Reload => !HasGameMalfunction && SpareMagazines > 0 && LoadedRounds < GameMagazineCapacity,
                MagazineAction.Repair => HasGameMalfunction,
                _ => false
            };
        }

        internal bool BeginMagazineAction(MagazineAction action, double now, bool manual)
        {
            if (!CanRequestMagazineAction(action)) return false;
            if (manual && !OrdinaryTravelInProgress) SetOrder(Order.Stop);
            if (action == MagazineAction.Reload && traits?.Ready(CommonTrait.QuickHands, now) == true &&
                squadMember.Inventory.TryCommitMagazine(PrimaryItem))
            {
                traits.TrySpend(CommonTrait.QuickHands, now);
                RecordUse(ItemDefinition.Magazine.Id, skill: false);
                return true;
            }
            magazineActionItem = PrimaryItem;
            magazineActionCapacity = GameMagazineCapacity;
            double baseReload = magazineActionItem.Definition.Weapon.Value.ReloadSeconds;
            magazineActionEndsAt = now + (action == MagazineAction.Repair ? GameRepairSeconds : ReloadDuration(baseReload));
            CurrentMagazineAction = action;
            return true;
        }

        internal bool CancelMagazineAction()
        {
            if (CurrentMagazineAction == MagazineAction.None) return false;
            CurrentMagazineAction = MagazineAction.None;
            magazineActionItem = null;
            magazineActionEndsAt = 0;
            return true;
        }

        private bool MagazineActionStillValid => CanOperateMagazine && PrimaryItem == magazineActionItem &&
            GameMagazineCapacity == magazineActionCapacity;

        internal void AdvanceMagazineAction(double now)
        {
            if (Time.timeScale <= 0) return;
            if (PrimaryItem?.FinishGameMalfunction(now) == true) HealthChanged?.Invoke();
            if (CurrentMagazineAction == MagazineAction.None)
            {
                if (!Enemy && LoadedRounds == 0 && SpareMagazines > 0)
                    BeginMagazineAction(MagazineAction.Reload, now, manual: false);
                return;
            }
            if (!MagazineActionStillValid)
            {
                CancelMagazineAction();
                return;
            }
            if (now < magazineActionEndsAt) return;

            var action = CurrentMagazineAction;
            var item = magazineActionItem;
            CancelMagazineAction();
            if (action == MagazineAction.Repair)
            {
                item.ClearGameMalfunction();
                HealthChanged?.Invoke();
            }
            else if (squadMember.Inventory.TryCommitMagazine(item)) RecordUse(ItemDefinition.Magazine.Id, skill: false);
        }

        private bool TrySpendBasicAttackRound(double malfunctionRoll, double now)
        {
            if (!roleStats.HasValue || Enemy) return true;
            var item = PrimaryItem;
            if (!CanOperateMagazine || item?.Definition.Weapon == null ||
                CurrentMagazineAction != MagazineAction.None || item.GameMalfunction) return false;

            if (item.LoadedRounds == 0)
            {
                BeginMagazineAction(MagazineAction.Reload, now, manual: false);
                return false;
            }

            if (malfunctionRoll < GameMalfunctionChance)
            {
                RegisterGameMalfunction(now);
                return false;
            }

            item.SpendRound();
            HealthChanged?.Invoke();
            return true;
        }

        internal bool RegisterGameMalfunction(double now)
        {
            if (PrimaryItem?.BeginGameMalfunction(now) != true) return false;
            encounter?.AnnounceGameMalfunction(squadMember);
            HealthChanged?.Invoke();
            return true;
        }

        internal double GameMalfunctionSeconds(double now) => PrimaryItem?.GameMalfunctionRemaining(now) ?? 0;

        private void CancelMagazineActionIfEquipmentChanged()
        {
            if (CurrentMagazineAction != MagazineAction.None && !MagazineActionStillValid) CancelMagazineAction();
        }
    }
}
