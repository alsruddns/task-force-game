using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class WaveSettings
    {
        [Min(.01f)] public float intervalSeconds = 10;
        [Min(1)] public int pointsPerWave = 2;
        public Vector3[] spawnPoints = Array.Empty<Vector3>();

        internal bool IsValid => float.IsFinite(intervalSeconds) && intervalSeconds > 0 && pointsPerWave > 0;
    }
}
