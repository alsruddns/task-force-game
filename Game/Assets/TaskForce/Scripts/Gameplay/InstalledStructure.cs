using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum InstallationKind { Barricade, Light, Generator, ReconRadar, Campfire, SupplyStorage, RestSite, FieldInfirmary, OccupiedStation, EngineerAirFacility, EngineerGroundFacility, TrainingTankSupport, SurveyFacility, StaticExplorationSupport }

    internal sealed partial class InstalledStructure : MonoBehaviour
    {
        internal Guid EntityId { get; private set; } = Guid.NewGuid();
        internal InstallationKind Kind { get; private set; }
        internal string DestinationTypeId { get; private set; }
        internal SquadUnit Owner { get; private set; }
        internal ItemInstance Item { get; private set; }
        internal UnitInventory Storage { get; private set; }
        internal FacilityRetrievalPolicy RetrievalPolicy { get; private set; }
        internal double BaseMaximumHealth { get; private set; }
        internal double MaximumHealth => FixedHealth(Kind) ? BaseMaximumHealth :
            BaseMaximumHealth * (1 + (encounter?.AuraAt(transform.position).InstallationHealth ?? 0));
        internal float RevealRadius { get; private set; }
        internal double ExpiresAt { get; private set; } = double.PositiveInfinity;
        internal bool Timed => Kind is InstallationKind.ReconRadar or InstallationKind.Campfire or InstallationKind.SurveyFacility
            or InstallationKind.StaticExplorationSupport;
        internal static bool FixedHealth(InstallationKind kind) =>
            kind is InstallationKind.ReconRadar or InstallationKind.SurveyFacility or InstallationKind.TrainingTankSupport
                or InstallationKind.StaticExplorationSupport ||
            IsEngineerFacility(kind);
        private double lifetime;
        internal (float Radius, float Rate) RecoveryArea { get; private set; }
        private float generatorTransferPerSecond;
        internal void SetExpiry(double expiresAt, double? lifetime = null)
        {
            ExpiresAt = expiresAt;
            if (lifetime.HasValue) this.lifetime = lifetime.Value;
        }
        internal void SetReveal(float radius, double expiresAt)
        {
            RevealRadius = radius;
            ExpiresAt = expiresAt;
        }
        internal double Health => Math.Min(health, MaximumHealth);
        internal double DamageReduction
        {
            get
            {
                if (!Active) return 0;
                double defense = encounter?.InstallationDamageReductionAt(transform.position) ?? 0;
                return tankSupport == null ? defense :
                    Math.Max(defense, tankSupport.ProtectionAtSkillRank(Owner.Progression.SkillRank(GrowthSkill.Q)));
            }
        }
        private double health;
        private Encounter encounter;
        internal double Energy { get; private set; }
        internal double MaximumEnergy { get; private set; }
        internal static bool IsEngineerFacility(InstallationKind kind) =>
            kind is InstallationKind.EngineerAirFacility or InstallationKind.EngineerGroundFacility;

        internal static double EnergyCapacity(InstallationKind kind) => kind switch
        {
            InstallationKind.EngineerAirFacility or InstallationKind.EngineerGroundFacility => ClassSkills.EngineerFacilityEnergy,
            InstallationKind.Light or InstallationKind.OccupiedStation => 300,
            InstallationKind.Generator => 250,
            _ => 0
        };
        internal bool LightOn { get; private set; }
        internal bool CanToggleLight => Active && Kind == InstallationKind.Light && (LightOn || Energy > 0);
        internal bool Active { get; private set; }
        internal bool WasDestroyed { get; private set; }
        internal bool RecoveryPlanned { get; set; }

        internal bool SupportsAutomaticRepair => Kind is InstallationKind.RestSite or InstallationKind.FieldInfirmary or
            InstallationKind.SupplyStorage or InstallationKind.Light or InstallationKind.Generator or
            InstallationKind.Campfire or InstallationKind.TrainingTankSupport;
        internal static bool SupportsRecoveryPlanning(InstallationKind kind) => kind is InstallationKind.Light or
            InstallationKind.Generator or InstallationKind.SupplyStorage or InstallationKind.RestSite or InstallationKind.FieldInfirmary;
        internal bool Recoverable => Active && !Timed && Kind != InstallationKind.TrainingTankSupport && Occupant == null &&
            (Storage == null || Storage.StorageEmpty) && (Item == null || Health >= MaximumHealth * RetrievalPolicy.minimumHealthFraction);
        internal bool HasSupportRecoverySpace(UnitInventory inventory) =>
            (!SupportsRecoveryPlanning(Kind) && Kind != InstallationKind.Barricade) ||
            Item == null || inventory?.CanStoreItem(Item, ignoreActiveUse: true) == true;

        internal readonly List<Combatant> Charging = new();
        private Action<InstalledStructure> remove;

        internal void Initialize(Encounter encounter, InstallationKind kind, SquadUnit owner, ItemInstance item, double maximumHealth,
            Action<InstalledStructure> remove, UnitInventory storage = null, FacilityRetrievalPolicy? retrieval = null,
            Map01Layout recoveryMap = null)
        {
            this.encounter = encounter;
            Kind = kind;
            RecoveryArea = FacilityRecoverySettings.Read(recoveryMap, kind);
            generatorTransferPerSecond = kind == InstallationKind.Generator ? FacilityRecoverySettings.GeneratorRate(recoveryMap) : 0;
            RetrievalPolicy = (retrieval ?? encounter?.FacilityRetrieval ?? FacilityRetrievalPolicy.Default).For(kind);
            DestinationTypeId = kind.ToString();
            Owner = owner;
            Item = item;
            Storage = kind == InstallationKind.SupplyStorage ? storage ?? UnitInventory.CreateStorage() : null;
            // The caller supplies the installed capacity. A recovered item retains its condition, not its previous installer's bonus.
            BaseMaximumHealth = maximumHealth;
            health = Math.Min(item?.InstallationHealth ?? BaseMaximumHealth, BaseMaximumHealth);
            MaximumEnergy = EnergyCapacity(kind);
            Energy = item?.InstallationEnergy ?? (kind == InstallationKind.Generator ? 100 : MaximumEnergy);
            this.remove = remove;
            Active = true;
        }

        internal void RestoreStaticSupportHealth(Guid id, double currentHealth)
        {
            EntityId = id;
            health = currentHealth;
        }

        internal void ToggleLight()
        {
            if (CanToggleLight) SetLightState(!LightOn);
        }

        private void SetLightState(bool on)
        {
            if (LightOn == on) return;
            LightOn = on;
            encounter?.InvalidateExplorationShade();
        }

        internal void Advance(float seconds)
        {
            if (!Active || seconds <= 0 || Kind is InstallationKind.ReconRadar or InstallationKind.TrainingTankSupport) return;
            Heal(seconds);
            if (Kind == InstallationKind.OccupiedStation)
            {
                AdvanceStation(seconds);
                return;
            }

            double idleSeconds = seconds;
            if (Kind == InstallationKind.Light && LightOn)
            {
                double runningSeconds = Math.Min(Energy, seconds);
                Energy -= runningSeconds;
                idleSeconds -= runningSeconds;
                if (Energy == 0) SetLightState(false);
            }

            if (idleSeconds > 0)
                Energy = Math.Min(MaximumEnergy,
                    Energy + (IsEngineerFacility(Kind) ? ClassSkills.EngineerFacilityIdleRecovery : 1.5) * idleSeconds);
        }

        internal double GeneratorChargeShare(float seconds, int recipients) =>
            Math.Min(Energy, generatorTransferPerSecond * seconds) / recipients;

        internal float RecoveryRateAt(InstallationKind kind, Vector3 point, double now)
        {
            var (radius, rate) = RecoveryArea;
            return Kind == kind && Active && ExpiresAt > now &&
                (transform.position - point).sqrMagnitude <= radius * radius ? rate : 0;
        }

        internal double TransferEnergy(double amount)
        {
            double value = Math.Min(Energy, amount);
            Energy -= value;
            return value;
        }

        // Existing shared sight only uses this while the light is running.
        internal bool Illuminates(Vector3 point) => Active && LightOn && InLight(transform.position, transform.forward, point);

        internal static bool InLight(Vector3 origin, Vector3 direction, Vector3 point)
        {
            Vector3 offset = point - origin;
            offset.y = 0;
            const float radius = 400;
            const float cosineOfHalfAngle = .70710678f; // 90° prototype cone, pending design.
            return offset.sqrMagnitude <= radius * radius &&
                Vector3.Dot(direction, offset) >= offset.magnitude * cosineOfHalfAngle;
        }

        internal void ClampHealthToCurrentMaximum() => health = Health;

        internal void Heal(double amount) => health = Math.Min(MaximumHealth, Health + amount);

        internal bool SetDevelopmentRepairFixture()
        {
            if (encounter != null || !Active || Kind == InstallationKind.Campfire || Health <= MaximumHealth * .5)
                return false;
            health = MaximumHealth * .5;
            return true;
        }

        internal bool SetDevelopmentSignalRemoved()
        {
            if (encounter != null || !Active || Kind != InstallationKind.ReconRadar) return false;
            health = 0;
            WasDestroyed = true;
            Remove();
            return true;
        }

        internal bool SetDevelopmentLockerRemoved()
        {
            if (encounter != null || !Active || Kind != InstallationKind.SupplyStorage) return false;
            health = 0;
            WasDestroyed = true;
            Remove();
            return true;
        }

        internal void Damage(double amount)
        {
            if (!Active || Kind == InstallationKind.Campfire || amount <= 0 || !double.IsFinite(amount)) return;
            health = Math.Max(0, Health - amount * (1 - DamageReduction));
            if (health == 0)
            {
                WasDestroyed = true;
                Remove();
            }
        }

        internal bool TryRecoverTo(UnitInventory inventory)
        {
            if (!Recoverable) return false;
            if (Item != null)
            {
                if (!inventory.TryStore(Item)) return false;
                Item.InstallationHealth = Math.Min(Health, BaseMaximumHealth);
                Item.InstallationMaximum = BaseMaximumHealth;
                Item.InstallationEnergy = Energy;
            }
            Remove();
            return true;
        }

        internal void Remove()
        {
            if (!Active) return;
            ReleaseSeat();
            Active = false;
            SetLightState(false);
            Charging.Clear();
            encounter?.CancelFacilityUse(this);
            remove(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
