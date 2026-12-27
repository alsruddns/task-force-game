using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum WavePhase { Regular, Extraction, Cleared, MissingRescuePoint }

    internal readonly struct WaveStatus
    {
        internal WavePhase Phase { get; }
        internal int Number { get; }
        internal int SecondsUntilNext { get; }
        internal int? SecondsUntilFinal { get; }
        internal int RemainingEnemies { get; }
        internal int RequestedPoints { get; }
        internal int LastSpawned { get; }
        internal bool SpawnedMiniBoss { get; }
        internal ExtractionProgress Boarding { get; }

        internal WaveStatus(WavePhase phase, int number, int secondsUntilNext, int? secondsUntilFinal,
            int remainingEnemies, int requestedPoints, int lastSpawned, ExtractionProgress boarding, bool spawnedMiniBoss)
        {
            Phase = phase;
            Number = number;
            SecondsUntilNext = secondsUntilNext;
            SecondsUntilFinal = secondsUntilFinal;
            RemainingEnemies = remainingEnemies;
            RequestedPoints = requestedPoints;
            LastSpawned = lastSpawned;
            SpawnedMiniBoss = spawnedMiniBoss;
            Boarding = boarding;
        }

        internal bool Matches(WaveStatus other) =>
            Phase == other.Phase && Number == other.Number && SecondsUntilNext == other.SecondsUntilNext &&
            SecondsUntilFinal == other.SecondsUntilFinal && RemainingEnemies == other.RemainingEnemies &&
            RequestedPoints == other.RequestedPoints && LastSpawned == other.LastSpawned &&
            SpawnedMiniBoss == other.SpawnedMiniBoss &&
            Boarding.Boarded == other.Boarding.Boarded && Boarding.Required == other.Boarding.Required;
    }

    internal sealed class WaveSession
    {
        private readonly Encounter encounter;
        private readonly WaveSettings settings;
        private readonly SurvivalSettings survival;
        private readonly double finalAt;
        internal bool FullSurvival { get; }
        private bool spawnedMiniBoss;
        private readonly WaveSchedule schedule;
        private readonly System.Random random = new();
        private readonly HashSet<Vector3> uniquePoints = new();
        private readonly List<Vector3> eligiblePoints = new();
        private readonly HashSet<Combatant> livingWaveEnemies = new();
        private WavePhase phase;
        private int lastSpawned;
        private int requestedPoints;
        private ExtractionProgress boarding;

        internal WaveStatus Status { get; private set; }
        internal Vector3? RescuePoint { get; private set; }
        internal float BoardingRadius => survival.boardingRadius;
        internal event Action<WaveStatus> StatusChanged;

        internal WaveSession(Encounter encounter, WaveSettings settings, double now,
            SurvivalSettings survival = null, float finalSeconds = 0, bool fullSurvival = false)
        {
            this.encounter = encounter;
            this.settings = settings;
            this.survival = survival;
            finalAt = survival == null ? double.PositiveInfinity : now + finalSeconds;
            FullSurvival = fullSurvival;
            schedule = new WaveSchedule(now, fullSurvival ? survival.regularIntervalSeconds : settings.intervalSeconds);
            requestedPoints = settings.pointsPerWave;
            Update(now);
        }

        internal void Update(double now)
        {
            if (phase == WavePhase.Cleared) return;

            livingWaveEnemies.RemoveWhere(actor => actor == null || !actor.Alive);
            if (phase == WavePhase.Regular)
            {
                // The final deadline takes priority over a regular wave on the same tick.
                if (now >= finalAt) BeginExtraction();
                else if (schedule.TryAdvance(now)) SpawnWave(final: false);
            }
            else if (phase == WavePhase.Extraction)
            {
                boarding = encounter.ReadBoarding(RescuePoint.Value, survival);
                if (boarding.Complete)
                {
                    phase = WavePhase.Cleared;
                    encounter.StopAfterBoarding(RescuePoint.Value, survival);
                }
            }

            Publish(now);
        }

        private void BeginExtraction()
        {
            SpawnWave(final: true);
            CollectValidPoints(survival.rescuePoints);
            if (eligiblePoints.Count == 0)
            {
                phase = WavePhase.MissingRescuePoint;
                return;
            }

            RescuePoint = eligiblePoints[random.Next(eligiblePoints.Count)];
            boarding = encounter.ReadBoarding(RescuePoint.Value, survival);
            phase = WavePhase.Extraction;
        }

        private void Publish(double now)
        {
            bool regular = phase == WavePhase.Regular;
            var next = new WaveStatus(phase, schedule.Number + (regular ? 0 : 1),
                regular ? ToDisplaySeconds(schedule.SecondsUntilNext(now)) : 0,
                regular && survival != null ? ToDisplaySeconds(finalAt - now) : null,
                livingWaveEnemies.Count, requestedPoints, lastSpawned, boarding, spawnedMiniBoss);
            if (Status.Matches(next)) return;

            Status = next;
            StatusChanged?.Invoke(next);
        }

        private static int ToDisplaySeconds(double seconds) =>
            (int)Math.Min(int.MaxValue, Math.Ceiling(seconds));

        internal void Remove(Combatant enemy) => livingWaveEnemies.Remove(enemy);

        private void CollectValidPoints(Vector3[] points)
        {
            eligiblePoints.Clear();
            uniquePoints.Clear();
            if (points == null) return;

            foreach (var point in points)
                if (Encounter.TryResolveSpawnPoint(point, out var resolved) && uniquePoints.Add(resolved))
                    eligiblePoints.Add(resolved);
        }

        private void SpawnWave(bool final)
        {
            CollectValidPoints(settings.spawnPoints);
            requestedPoints = final ? eligiblePoints.Count : settings.pointsPerWave;
            int count = Math.Min(requestedPoints, eligiblePoints.Count);
            int enemiesPerPoint = final ? survival.finalEnemiesPerPoint : 1;
            lastSpawned = 0;
            spawnedMiniBoss = false;
            for (int index = 0; index < count; index++)
            {
                if (!final)
                {
                    int chosen = random.Next(index, eligiblePoints.Count);
                    (eligiblePoints[index], eligiblePoints[chosen]) = (eligiblePoints[chosen], eligiblePoints[index]);
                }

                Vector3 point = eligiblePoints[index];
                for (int enemyIndex = 0; enemyIndex < enemiesPerPoint; enemyIndex++)
                {
                    livingWaveEnemies.Add(encounter.SpawnResolved(point));
                    lastSpawned++;
                }
            }

            if (!final && FullSurvival && count > 0)
            {
                var point = eligiblePoints[random.Next(count)];
                livingWaveEnemies.Add(encounter.SpawnResolved(point, survival.miniBossHealth));
                lastSpawned++;
                spawnedMiniBoss = true;
            }
        }
    }
}
