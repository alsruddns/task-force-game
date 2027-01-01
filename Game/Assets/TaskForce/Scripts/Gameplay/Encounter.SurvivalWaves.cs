using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal SurvivalWaveRun SurvivalWaves { get; private set; }
        internal int ValidSurvivalPoints { get; private set; }
        internal CreatureLifetimes CreatureLives { get; } = new();
        private Func<SurvivalWaveRun.SpawnRequest, bool> survivalSpawn;

        private void StartSurvivalWaves(Map01Layout map, SurvivalWaveSettings savedSettings = null)
        {
            var candidates = new List<SurvivalWaveRun.SpawnPoint>();
            var unique = new HashSet<Vector3>();
            for (int i = 0; i < map.wavePoints.Length; i++)
            {
                var candidate = map.wavePoints[i];
                if (map.Bounds.Contains(candidate) && MapRoute.TryGround(candidate, out var point) && unique.Add(point))
                    candidates.Add(new SurvivalWaveRun.SpawnPoint(Map01Layout.WaveId(i), point));
            }
            ValidSurvivalPoints = candidates.Count;
            if (ValidSurvivalPoints != SurvivalWaveRun.CandidateCount) return;
            try
            {
                SurvivalWaves = new SurvivalWaveRun(savedSettings ?? map.survivalWaves, matchSeed ^ WaveSeedSalt,
                    candidates.ToArray(), MonsterCatalog.Live, enableExtendedLiveAir: true, enableLiveUnderground: true);
                survivalSpawn = SpawnSurvivalWaveMonster;
            }
            catch (ArgumentException error)
            {
                Debug.LogWarning("Map01 survival waves: " + error.Message);
            }
        }

        internal void AdvanceSurvivalWaves(double seconds) => SurvivalWaves?.Advance(seconds, survivalSpawn);

        internal bool SpawnSurvivalWaveMonster(SurvivalWaveRun.SpawnRequest request)
        {
            if (!request.CanDispatchToFactory || (request.Monster.CanSpawnDirectWave &&
                SurvivalWaves?.CanIssueDirectWaveCreature(request.Wave, request.Monster) != true)) return false;
            var enemy = request.Monster.CanSpawnDirectWave
                ? SpawnDirectWaveCreature(request.Point.Position, request.Monster)
                : SpawnResolved(request.Point.Position, monster: request.Monster);
            if (enemy == null) return false;
            enemy.SpawnWave = request.Wave;
            enemy.SpawnPointId = request.Point.Id;
            if (enemy.UsesDirectCreatureMovement) enemy.SetOrder(Order.Hunt);
            if (!CreatureLives.TryRegister(enemy.WorldEntityId, request.Grade, enemy.CurrentHealth, MonsterSpawnSource.Wave))
                return false;
            if (enemy.Monster.SummonCount > 0) ArmHiveSummon(enemy, Time.timeAsDouble);
            return true;
        }
    }
}
