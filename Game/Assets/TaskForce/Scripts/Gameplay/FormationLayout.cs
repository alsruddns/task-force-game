using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public static class FormationLayout
    {
        public static void FillCandidates(Vector3 center, int count, float spacing, int extraRings, List<Vector3> candidates)
        {
            candidates.Clear();
            if (count <= 0)
                return;

            if (count == 1)
                candidates.Add(center);
            else
            {
                int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
                int rows = Mathf.CeilToInt((float)count / columns);
                int remaining = count;
                for (int row = 0; row < rows; row++)
                {
                    int inRow = Mathf.Min(columns, remaining);
                    for (int column = 0; column < inRow; column++)
                    {
                        float x = (column - (inRow - 1) * 0.5f) * spacing;
                        float z = (row - (rows - 1) * 0.5f) * spacing;
                        candidates.Add(center + new Vector3(x, 0f, z));
                    }
                    remaining -= inRow;
                }
            }

            // Search alternate slots around the formation when a wall or edge blocks a slot.
            int firstRing = Mathf.CeilToInt(Mathf.Sqrt(count) * 0.5f);
            for (int ring = firstRing; ring < firstRing + extraRings; ring++)
            {
                for (int i = -ring; i <= ring; i++)
                {
                    candidates.Add(center + new Vector3(i * spacing, 0f, -ring * spacing));
                    candidates.Add(center + new Vector3(i * spacing, 0f, ring * spacing));
                }

                for (int i = -ring + 1; i < ring; i++)
                {
                    candidates.Add(center + new Vector3(-ring * spacing, 0f, i * spacing));
                    candidates.Add(center + new Vector3(ring * spacing, 0f, i * spacing));
                }
            }
        }

        public static bool IsSeparated(Vector3 candidate, IReadOnlyList<Vector3> assigned, float minimumDistance)
        {
            float minimumSquared = minimumDistance * minimumDistance;
            foreach (Vector3 point in assigned)
            {
                Vector2 offset = new(candidate.x - point.x, candidate.z - point.z);
                if (offset.sqrMagnitude < minimumSquared)
                    return false;
            }
            return true;
        }
    }
}
