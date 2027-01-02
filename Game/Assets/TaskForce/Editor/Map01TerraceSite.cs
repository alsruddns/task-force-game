using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts.Editor
{
    [CreateAssetMenu(menuName = "Task Force/Map01 Terrace Site")]
    public sealed class Map01TerraceSite : ScriptableObject
    {
        [SerializeField] internal string siteId;
        [SerializeField] internal string regionId;
        [SerializeField] internal string sceneLabel;
        [SerializeField] internal string rampAssetName;
        [SerializeField] internal string[] massingPaths;
        [SerializeField] internal Rect approvedFootprint;
        [SerializeField, Min(.01f)] internal float laneWidth;
        [SerializeField] internal float courtCenterOffsetX;
        [SerializeField] internal float turnFromCenterZ;
        [SerializeField, Min(.01f)] internal float turnDepth;
        [SerializeField, Min(.01f)] internal float upperRunInset;
        [SerializeField, Min(.01f)] internal float upperLandingInset;

        internal string GroupName => sceneLabel + " | Open terraces";
        internal string RampAssetPath => Map01NavigationBaker.Root + "/Data/" + rampAssetName + ".asset";

        internal void ValidateIdentity(Map01Layout map)
        {
            if (string.IsNullOrEmpty(siteId) || siteId.Any(c => c != '-' && !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9')) ||
                string.IsNullOrWhiteSpace(sceneLabel) || sceneLabel.Contains('/') || string.IsNullOrWhiteSpace(rampAssetName) ||
                rampAssetName.Any(c => !char.IsLetterOrDigit(c) && c != '-' && c != '_') ||
                massingPaths?.Length != 3 || massingPaths.Any(string.IsNullOrWhiteSpace) ||
                massingPaths.Distinct(StringComparer.Ordinal).Count() != 3)
                throw new InvalidOperationException("The terrace site needs a stable ID, a label, an asset name, and three distinct massing paths.");
            if (!map.TryGetRegion(regionId, out var region) || region.floors != 3)
                throw new InvalidOperationException($"Terrace site {siteId} needs a region with three authored floors: {regionId}.");
            if (Map01Audit.TerrainBoundsIssue(approvedFootprint, map.Bounds) != null)
                throw new InvalidOperationException($"The approved footprint for terrace site {siteId} is invalid or outside Map01.");
        }

        internal Court Resolve(Bounds first, Bounds second, Bounds third, float floorHeight)
        {
            var footprint = Rect.MinMaxRect(first.min.x, first.min.z, first.max.x, first.max.z);
            if (footprint != approvedFootprint)
                throw new InvalidOperationException($"Terrace site {siteId} massing does not match its approved footprint.");
            if (!float.IsFinite(floorHeight) || floorHeight <= 0 || !IsInsetTier(first, second, floorHeight) ||
                !IsInsetTier(second, third, floorHeight) || !Mathf.Approximately(third.size.y, floorHeight))
                throw new InvalidOperationException($"Terrace site {siteId} needs three inset tiers at the map floor height.");
            if (!float.IsFinite(laneWidth) || laneWidth <= 0 || !float.IsFinite(courtCenterOffsetX) ||
                !float.IsFinite(turnFromCenterZ) || !float.IsFinite(turnDepth) || turnDepth <= 0 ||
                !float.IsFinite(upperRunInset) || upperRunInset <= 0 ||
                !float.IsFinite(upperLandingInset) || upperLandingInset <= 0)
                throw new InvalidOperationException($"Terrace site {siteId} has invalid ramp or deck dimensions.");

            float center = first.center.x + courtCenterOffsetX;
            float west = center - 2 * laneWidth;
            float bend = first.center.z + turnFromCenterZ;
            float north = bend + turnDepth;
            float end = third.min.z + upperRunInset;
            float deckSouth = second.min.z + upperLandingInset;
            if (west <= third.min.x || center >= third.max.x || north >= third.max.z ||
                deckSouth >= end || end >= bend || bend <= first.min.z)
                throw new InvalidOperationException($"Terrace site {siteId} cannot fit the ramp and deck geometry inside its approved tiers.");

            return new Court(west, center, first.min.z, bend, north, end, deckSouth, first.min.y, floorHeight, laneWidth);
        }

        private static bool IsInsetTier(Bounds lower, Bounds upper, float height) =>
            Mathf.Approximately(lower.size.y, height) &&
            Mathf.Approximately(lower.max.y, upper.min.y) &&
            upper.min.x > lower.min.x && upper.max.x < lower.max.x &&
            upper.min.z > lower.min.z && upper.max.z < lower.max.z;

        internal readonly struct Court
        {
            internal readonly float West, East, South, Bend, North, UpperEnd, DeckSouth, BaseY, Step, LaneWidth;

            internal Court(float west, float east, float south, float bend, float north, float upperEnd, float deckSouth,
                float baseY, float step, float laneWidth)
            {
                West = west;
                East = east;
                South = south;
                Bend = bend;
                North = north;
                UpperEnd = upperEnd;
                DeckSouth = deckSouth;
                BaseY = baseY;
                Step = step;
                LaneWidth = laneWidth;
            }

            internal float Middle => West + LaneWidth;
            internal Vector3 GroundEntry => new(West + LaneWidth / 2, BaseY, South - 3);
            internal Vector3 Turn => new(Middle, BaseY + Step, (Bend + North) / 2);
            internal Vector3 Landing => new(East - LaneWidth / 2, BaseY + 2 * Step, (DeckSouth + UpperEnd) / 2);
        }
    }
}
