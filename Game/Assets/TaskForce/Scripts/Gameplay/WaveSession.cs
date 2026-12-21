using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal readonly struct WaveStatus
    {
        internal int Number { get; }
        internal int SecondsUntilNext { get; }
        internal int RemainingEnemies { get; }
        internal int RequestedPoints { get; }
        internal int LastSpawned { get; }

        internal WaveStatus(int number, int secondsUntilNext, int remainingEnemies, int requestedPoints, int lastSpawned)
        {
            Number = number;
            SecondsUntilNext = secondsUntilNext;
            RemainingEnemies = remainingEnemies;
            RequestedPoints = requestedPoints;
            LastSpawned = lastSpawned;
        }
    }

    internal sealed class WaveSession
    {
        private readonly Encounter encounter;
        private readonly WaveSettings settings;
        private readonly WaveSchedule schedule;
        private readonly System.Random random = new();
        private readonly HashSet<Vector3> uniquePoints = new();
        private readonly List<Vector3> eligiblePoints = new();
        private readonly HashSet<Combatant> livingWaveEnemies = new();
        private int lastSpawned;

        internal WaveStatus Status { get; private set; }
        internal event Action<WaveStatus> StatusChanged;

        internal WaveSession(Encounter encounter, WaveSettings settings, double now)
        {
            this.encounter = encounter;
            this.settings = settings;
            schedule = new WaveSchedule(now, settings.intervalSeconds);
            Update(now);
        }

        internal void Update(double now)
        {
            livingWaveEnemies.RemoveWhere(actor => actor == null || !actor.Alive);
            if (schedule.TryAdvance(now))
                SpawnWave();
            int seconds = (int)Math.Min(int.MaxValue, Math.Ceiling(schedule.SecondsUntilNext(now)));
            if (Status.Number == schedule.Number && Status.SecondsUntilNext == seconds &&
                Status.RemainingEnemies == livingWaveEnemies.Count && Status.RequestedPoints == settings.pointsPerWave &&
                Status.LastSpawned == lastSpawned)
                return;

            Status = new WaveStatus(schedule.Number, seconds, livingWaveEnemies.Count, settings.pointsPerWave, lastSpawned);
            StatusChanged?.Invoke(Status);
        }

        internal void Remove(Combatant enemy) => livingWaveEnemies.Remove(enemy);

        private void SpawnWave()
        {
            eligiblePoints.Clear();
            uniquePoints.Clear();
            if (settings.spawnPoints != null)
                foreach (var point in settings.spawnPoints)
                    if (Encounter.TryResolveSpawnPoint(point, out var resolved) && uniquePoints.Add(resolved))
                        eligiblePoints.Add(resolved);

            int count = Math.Min(settings.pointsPerWave, eligiblePoints.Count);
            lastSpawned = 0;
            for (int index = 0; index < count; index++)
            {
                int chosen = random.Next(index, eligiblePoints.Count);
                (eligiblePoints[index], eligiblePoints[chosen]) = (eligiblePoints[chosen], eligiblePoints[index]);
                var enemy = encounter.SpawnResolved(eligiblePoints[index]);
                livingWaveEnemies.Add(enemy);
                lastSpawned++;
            }
        }
    }
}
