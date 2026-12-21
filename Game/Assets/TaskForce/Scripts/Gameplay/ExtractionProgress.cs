using UnityEngine;

namespace TaskForce.Rts
{
    internal readonly struct ExtractionProgress
    {
        internal int Boarded { get; }
        internal int Required { get; }
        internal bool Complete => Required > 0 && Boarded >= Required;

        internal ExtractionProgress(int living, int boarded, SurvivalSettings settings)
        {
            Boarded = boarded;
            Required = settings.BoardingRequirement(living);
        }

        internal static bool IsInside(Vector3 point, Vector3 center, float radius) =>
            (point - center).sqrMagnitude <= radius * radius;
    }
}
