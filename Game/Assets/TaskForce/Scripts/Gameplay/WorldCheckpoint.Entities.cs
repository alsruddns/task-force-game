using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        internal Guid WorldEntityId { get; private set; }
        internal int SpawnWave { get; set; }
        internal string SpawnPointId { get; set; }
        internal long SilenceEventSequence { get; set; }
        internal Guid HiveSummonOwnerId { get; set; }
        internal double? HiveSummonDueAt { get; set; }

        internal void RestoreFixedTreeIdentity(Guid id, double savedHealth, CreatureResourceCheckpoint resources)
        {
            WorldEntityId = id;
            if (resources.Present) creatureHealthMaximum = resources.maximumHealth;
            health = savedHealth;
        }

        internal bool RestoreMonster(RestoredMonster restored, double now)
        {
            var saved = restored.State;
            if (saved.resources.Present)
            {
                creatureHealthMaximum = saved.resources.maximumHealth;
                monsterMana = new MonsterMana(saved.resources.ApplyTo(monsterMana.Profile));
            }
            if (!monsterMana.Restore(saved.monsterManaRecorded, saved.monsterMana) || !saved.ValidAlphaFrenzy ||
                !alphaFrenzy.Restore(now, saved.alphaFrenzyRemaining, saved.alphaFrenzyCooldown)) return false;
            if (!saved.UsesDirectWaveMovement && !agent.isOnNavMesh) return false;
            WorldEntityId = Guid.ParseExact(saved.id, "N");
            SpawnWave = saved.wave;
            SpawnPointId = saved.spawnPoint;
            SilenceEventSequence = saved.silenceSequence;
            HiveSummonOwnerId = saved.source == MonsterSpawnSource.HiveSummon ? Guid.ParseExact(saved.hiveSummonOwner, "N") : Guid.Empty;
            HiveSummonDueAt = saved.hiveSummonArmed ? now + saved.hiveSummonRemaining : null;
            generation = saved.generation;
            reward.BeginLife(generation);
            health = saved.health;
            shield = restored.Shield;
            transform.rotation = Quaternion.Euler(saved.facing);
            if (restored.PatrolRandom != null)
            {
                RoamingRegion = saved.region;
                roamingRegionBounds = saved.regionBounds;
                roamingRandom = restored.PatrolRandom;
                nextPatrol = now + saved.patrol;
            }
            Current = saved.order;
            nextHit = (float)(now + saved.attackRemaining);
            nextPath = (float)(now + saved.repathRemaining);
            nextHoldScan = (float)(now + saved.holdRemaining);
            RestoreGameStun(now, saved.stun);
            creatureLeapReadyAt = CheckpointNumber.Deadline(saved.RemainingCreatureLeap, now);
            healthVulnerability = saved.vulnerability;
            healthVulnerabilityUntil = now + saved.vulnerabilityRemaining;
            suppressionUntil = now + saved.suppression;
            suppression = saved.suppressionFraction;
            healthLossMoveUntil = saved.healthLossMoveRemaining > 0 ? now + saved.healthLossMoveRemaining : 0;
            hunterMobilityUntil = CheckpointNumber.Deadline(saved.hunterMobilityRemaining, now);
            hunterMobilityReadyAt = CheckpointNumber.Deadline(saved.hunterMobilityCooldown, now);
            titanSlowReadyAt = CheckpointNumber.Deadline(saved.titanSlowCooldown, now);
            RefreshEnemyMovementSpeed(now);
            if (saved.UsesDirectWaveMovement)
                creatureNavigation.RestoreDirectMovement(saved.DirectMovement);
            else
            {
                if (saved.hasDestination && !creatureNavigation.SetDestination(saved.destination)) return false;
                agent.isStopped = saved.stopped;
            }
            RestoreCreatureVisibility(saved.creatureIdleSeconds, now);
            RestoreCreatureDisruption(saved.disruption, now);
            if (IsAbyssWorm)
                abyssWormEmergence.Restore(now, saved.abyssWormEmergenceRemaining, saved.abyssWormSurfaced);
            return true;
        }

        internal MonsterCheckpoint CaptureMonster(double now, int floor)
        {
            bool onMesh = agent != null && agent.isOnNavMesh;
            var movement = creatureNavigation;
            bool destination = movement.HasDestination;
            var direct = UsesDirectCreatureMovement ? movement.Snapshot : default;
            return new MonsterCheckpoint
            {
                id = WorldEntityId.ToString("N"), definition = Monster?.Id ?? stats.id, usesCatalog = Monster != null,
                grade = MonsterGrade, generation = generation, miniBossHealth = miniBossHealth,
                floor = floor, position = UsesDirectCreatureMovement ? direct.anchor : transform.position,
                habitat = Monster?.Habitat ?? MonsterHabitat.Ground, heightOffset = direct.heightOffset,
                facing = transform.eulerAngles,
                source = IsRoaming ? MonsterSpawnSource.Roaming : SpawnWave > 0 ? MonsterSpawnSource.Wave :
                    HiveSummonOwnerId != Guid.Empty ? MonsterSpawnSource.HiveSummon :
                    SilenceEventSequence > 0 ? MonsterSpawnSource.SilenceEvent : MonsterSpawnSource.Independent,
                silenceSequence = SilenceEventSequence,
                hiveSummonOwner = HiveSummonOwnerId == Guid.Empty ? null : HiveSummonOwnerId.ToString("N"),
                hiveSummonArmed = HiveSummonDueAt.HasValue,
                hiveSummonRemaining = HiveSummonDueAt is double due ? CheckpointNumber.Remaining(due, now) : 0,
                monsterManaRecorded = monsterMana.Profile.Maximum > 0, monsterMana = monsterMana.Current,
                resources = Monster != null ? new CreatureResourceCheckpoint(Maximum, monsterMana.Profile,
                    hunter: Monster.Id == Map01MonsterDesignCatalog.HunterId) : default,
                wave = SpawnWave, spawnPoint = SpawnPointId, region = RoamingRegion, regionBounds = roamingRegionBounds,
                hasDestination = destination, destination = destination ? movement.Destination : default,
                stopped = onMesh && agent.isStopped, order = Current, targetUnit = Target?.InstallationOwner?.UnitId,
                targetGeneration = Target != null ? targetGeneration : 0,
                health = health, maximum = Maximum, shield = Shield, shieldMaximum = MaximumShield, shieldDelay = shield.CaptureDelay(now),
                attackRemaining = CheckpointNumber.Remaining(nextHit, now), repathRemaining = CheckpointNumber.Remaining(nextPath, now),
                holdRemaining = CheckpointNumber.Remaining(nextHoldScan, now), stun = GameStunRemaining(now),
                creatureIdleSeconds = CaptureCreatureIdle(now),
                creatureLeapRemaining = CheckpointNumber.Remaining(creatureLeapReadyAt, now),
                hunterMobilityRemaining = CheckpointNumber.Remaining(hunterMobilityUntil, now),
                hunterMobilityCooldown = CheckpointNumber.Remaining(hunterMobilityReadyAt, now),
                titanSlowCooldown = CheckpointNumber.Remaining(titanSlowReadyAt, now),
                alphaFrenzyRemaining = alphaFrenzy.Remaining(now), alphaFrenzyCooldown = alphaFrenzy.CooldownRemaining(now),
                disruption = CaptureCreatureDisruption(now),
                abyssWormSurfaced = abyssWormEmergence.PhaseAt(now) == AbyssWormEmergencePhase.Exposed,
                abyssWormEmergenceRemaining = abyssWormEmergence.Remaining(now),
                suppression = CheckpointNumber.Remaining(suppressionUntil, now),
                suppressionFraction = suppressionUntil > now ? suppression : 0,
                vulnerability = healthVulnerabilityUntil > now ? healthVulnerability : 0,
                vulnerabilityRemaining = CheckpointNumber.Remaining(healthVulnerabilityUntil, now),
                healthLossMoveRemaining = Math.Min(Monster?.HealthLossMoveDuration ?? 0, CheckpointNumber.Remaining(healthLossMoveUntil, now)),
                patrol = CheckpointNumber.Remaining(nextPatrol, now), patrolRandom = roamingRandom?.Snapshot ?? default
            };
        }
    }

    internal sealed partial class SupplyCrate
    {
        internal SupplyCheckpoint CaptureSupply(double now, int floor) => new()
        {
            id = EntityId.ToString("N"), source = Source, floor = floor, revision = Revision, position = Position,
            generatedQuantity = generatedQuantity, initialBoxCount = initialBoxCount,
            pickupDistance = PickupDistance, storage = equipment != null ? SupplyStorage.Equipment :
                items != null ? SupplyStorage.Loose : SupplyStorage.Treatment,
            items = items != null ? items.Select(item => item.CaptureItem(now)).ToArray() :
                new[] { (equipment ?? treatment).CaptureItem(now) }
        };

        internal static SupplyCrate RestorePreview(SupplyCheckpoint saved, ItemInstance[] items)
        {
            var crate = saved.storage switch
            {
                SupplyStorage.Equipment => new SupplyCrate(saved.position, items[0], saved.pickupDistance, saved.source),
                SupplyStorage.Loose => new SupplyCrate(saved.position, items, saved.pickupDistance, saved.source),
                _ => new SupplyCrate(saved.position, saved.pickupDistance, items[0], saved.source)
            };
            crate.EntityId = Guid.ParseExact(saved.id, "N");
            crate.Revision = saved.revision;
            // Legacy partial bundles cannot recover their starting count from a revision alone.
            crate.generatedQuantity = saved.generatedQuantity > 0 ? saved.generatedQuantity :
                saved.revision == 0 ? items.Length : 0;
            crate.initialBoxCount = saved.initialBoxCount > 0 ? saved.initialBoxCount :
                saved.source == SupplySource.InitialSuppliesQa && items[0].Definition.Kind == ItemKind.MagazineBox
                    ? items[0].BoxCount : 0;
            return crate;
        }

        private SupplyCrate(Vector3 position, float pickupDistance, ItemInstance restoredTreatment, SupplySource source)
        {
            Position = position;
            PickupDistance = pickupDistance;
            treatment = restoredTreatment;
            Source = source;
        }
    }

    internal sealed partial class InstalledStructure
    {
        internal void RestoreInstallation(InstallationCheckpoint saved)
        {
            EntityId = Guid.ParseExact(saved.id, "N");
            BaseMaximumHealth = saved.LegacyCampfireHealth ? EquipmentContent.CampfireHealth : saved.baseMaximum;
            health = saved.LegacyCampfireHealth ? BaseMaximumHealth : saved.health;
            if (saved.resources.Present)
            {
                MaximumEnergy = saved.resources.energyCapacity;
                tankManaRecovery = saved.resources.manaRecovery;
                if (saved.resources.HasRecovery)
                {
                    if (Kind == InstallationKind.Generator) generatorTransferPerSecond = saved.resources.recoveryRate;
                    else RecoveryArea = (saved.resources.recoveryRadius, saved.resources.recoveryRate);
                }
            }
            Energy = saved.energy;
            SetLightState(saved.lightOn);
            RecoveryPlanned = saved.recoveryPlanned;
        }

        internal InstallationCheckpoint CaptureInstallation(double now, int floor) => new()
        {
            id = EntityId.ToString("N"), kind = Kind, owner = Owner?.UnitId, floor = floor, position = transform.position,
            yaw = transform.eulerAngles.y, health = Health, maximum = MaximumHealth, baseMaximum = BaseMaximumHealth,
            energy = Energy, lightOn = LightOn, recoveryPlanned = RecoveryPlanned, usesItem = Item != null, item = Item?.CaptureItem(now),
            resources = InstallationResourceCheckpoint.Supports(Kind)
                ? new InstallationResourceCheckpoint(BaseMaximumHealth, MaximumEnergy, lifetime, tankManaRecovery)
                {
                    recoveryRadius = RecoveryArea.Radius,
                    recoveryRate = Kind == InstallationKind.Generator ? generatorTransferPerSecond : RecoveryArea.Rate
                } : default,
            storage = Storage?.CaptureInventory(now).slots,
            tankRepairRemaining = TrainingTankRepairRemaining(now),
            tankRepairRank = TrainingTankRepairRemaining(now) > 0 ? tankRepairRank : 0,
            tankRecovery = TrainingTankRepairRemaining(now) > 0 ? tankRepairTuning : default,
            revealRadius = RevealRadius, remaining = Timed ?
                CheckpointNumber.Remaining(ExpiresAt, now) : 0,
            occupant = Occupant?.CanReceiveMatchEffects == true ? Occupant.InstallationOwner.UnitId : null,
            stationRunning = StationRunning && Occupant?.CanReceiveMatchEffects == true,
            tankWalkingPosition = TankUsesWalkingPosition,
            charging = Charging.Where(actor => actor != null).Select(actor => actor.InstallationOwner.UnitId).ToArray()
        };
    }

    internal sealed partial class FlareVision
    {
        internal void RestoreFrom(FlareVision restored)
        {
            active.Clear();
            active.AddRange(restored.active);
        }

        internal RevealCheckpoint[] CaptureReveal(double now, HashSet<Guid> exclude = null) =>
            active.Where(area => area.ExpiresAt > now && exclude?.Contains(area.Id) != true)
            .Select(area => new RevealCheckpoint
            {
                id = area.Id.ToString("N"), owner = area.Owner, point = area.Center, radius = area.Radius,
                remaining = area.ExpiresAt - now, planar = area.Planar, source = area.Source, movementSlow = area.MovementSlow
            }).ToArray();

        internal static FlareVision RestorePreview(IEnumerable<RevealCheckpoint> saved, double now)
        {
            var vision = new FlareVision();
            foreach (var area in saved)
                vision.active.Add(new RevealArea(area.point, area.radius, now + area.remaining, area.planar,
                    area.owner, Guid.ParseExact(area.id, "N"), area.source, area.movementSlow));
            return vision;
        }
    }
}
