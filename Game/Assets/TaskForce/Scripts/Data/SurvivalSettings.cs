using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class SurvivalSettings
    {
        public const float PrototypeBoardingRadius = 4;
        [Min(.01f)] public float finalAfterSeconds = 3000;
        [Min(.01f)] public float regularIntervalSeconds = 300;
        [Min(1)] public int miniBossHealth = 144;
        [Min(.01f)] public float demoFinalAfterSeconds = 20;
        [Min(2)] public int finalEnemiesPerPoint = 2;
        [Min(.01f)] public float boardingRadius = PrototypeBoardingRadius;
        [Tooltip("Zero requires the entire living squad. A positive value is a fixed minimum.")]
        [Min(0)] public int requiredBoarders;
        public Vector3[] rescuePoints = Array.Empty<Vector3>();

        internal bool IsValid(float finalSeconds) =>
            float.IsFinite(finalSeconds) && finalSeconds > 0 && finalEnemiesPerPoint >= 2 &&
            float.IsFinite(boardingRadius) && boardingRadius > 0 && requiredBoarders >= 0;

        internal int BoardingRequirement(int living) => requiredBoarders == 0 ? living : requiredBoarders;
    }
}
