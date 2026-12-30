using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TaskForce.Rts
{
    internal enum MapExposure { Unknown, Indoor, Outdoor, Rooftop }

    internal sealed class MapEnvironmentExposure
    {
        // Matches the existing terrain-collider parent emitted by Map01NavigationBaker.
        private const string AuthoredTerrainRoot = "Map01 Generated Nav Ground";
        internal const string AuthoredOverviewRoot = "Map01 | 6 x 6 sectors";
        private readonly List<(Transform Building, Bounds Interior)> rooms = new();
        private readonly Map01Layout layout;
        private readonly Scene scene;
        private readonly int surfaces = LayerMask.GetMask("Ground", "Obstacle");
        private readonly RaycastHit[] overhead = new RaycastHit[16];

        internal MapEnvironmentExposure(Map01Layout layout, Scene scene)
        {
            this.layout = layout;
            this.scene = scene;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != AuthoredOverviewRoot) continue;
                AddRoom(root.transform.Find("city-hospital | schematic/Civilian Clinic"));
                AddRoom(root.transform.Find("industry-logistics | schematic/Logistics Warehouse"));
            }
        }

        private void AddRoom(Transform building)
        {
            // Use the inner faces of the existing walls and jambs. The door itself can move.
            if (building == null ||
                !TryWall(building, "West wall", out var west) || !TryWall(building, "East wall", out var east) ||
                !TryWall(building, "North wall", out var north) ||
                !TryWall(building, "Entrance west jamb", out var westJamb) ||
                !TryWall(building, "Entrance east jamb", out var eastJamb)) return;

            var min = new Vector3(west.max.x, Mathf.Max(west.min.y, east.min.y, north.min.y, westJamb.min.y, eastJamb.min.y),
                Mathf.Max(westJamb.max.z, eastJamb.max.z));
            var max = new Vector3(east.min.x, Mathf.Min(west.max.y, east.max.y, north.max.y, westJamb.max.y, eastJamb.max.y), north.min.z);
            if (min.x >= max.x || min.y >= max.y || min.z >= max.z) return;
            var volume = new Bounds();
            volume.SetMinMax(min, max);
            rooms.Add((building, volume));
        }

        private static bool TryWall(Transform building, string name, out Bounds localBounds)
        {
            localBounds = default;
            var child = building.Find(name);
            if (child == null || child.localRotation != Quaternion.identity ||
                !child.TryGetComponent<BoxCollider>(out var box) || !box.enabled) return false;
            var scale = child.localScale;
            if (scale.x <= 0 || scale.y <= 0 || scale.z <= 0) return false;
            localBounds = new Bounds(child.localPosition + Vector3.Scale(box.center, scale), Vector3.Scale(box.size, scale));
            return true;
        }

        internal static bool? IsIndoor(MapExposure exposure) => exposure switch
        {
            MapExposure.Indoor => true,
            MapExposure.Outdoor or MapExposure.Rooftop => false,
            _ => null
        };

        internal MapExposure Read(Vector3 point)
        {
            if (layout == null || !CheckpointNumber.Vector(point) || !layout.Bounds.Contains(MapRoute.Flat(point)) ||
                !Physics.Raycast(point + Vector3.up * .5f, Vector3.down, out var support, 1.25f, surfaces,
                    QueryTriggerInteraction.Ignore) ||
                support.collider.gameObject.scene != scene)
                return MapExposure.Unknown;

            var tag = support.collider.GetComponent<MapFloorSurface>();
            if (tag?.Exposure is MapExposure.Rooftop or MapExposure.Indoor)
                return tag.Exposure;

            bool authoredGround = support.collider is MeshCollider &&
                support.collider.transform.parent?.name == AuthoredTerrainRoot;
            if (!authoredGround && tag?.Exposure != MapExposure.Outdoor) return MapExposure.Unknown;

            foreach (var (building, interior) in rooms)
            {
                if (building != null && building.gameObject.activeInHierarchy &&
                    interior.Contains(building.InverseTransformPoint(point)))
                    return MapExposure.Indoor;
            }

            int count = Physics.RaycastNonAlloc(support.point + Vector3.up * .1f, Vector3.up, overhead,
                Mathf.Infinity, surfaces, QueryTriggerInteraction.Ignore);
            for (int index = 0; index < count; index++)
            {
                var collider = overhead[index].collider;
                if (collider.gameObject.scene == scene &&
                    collider.GetComponent<MapFloorSurface>()?.Exposure == MapExposure.Rooftop)
                    return MapExposure.Indoor;
            }

            return count == 0 ? MapExposure.Outdoor : MapExposure.Unknown;
        }
    }
}
