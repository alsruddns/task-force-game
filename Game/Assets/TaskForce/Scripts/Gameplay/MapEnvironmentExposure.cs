using UnityEngine;
using UnityEngine.SceneManagement;

namespace TaskForce.Rts
{
    internal enum MapExposure { Unknown, Indoor, Outdoor, Rooftop }

    internal sealed class MapEnvironmentExposure
    {
        // Matches the existing terrain-collider parent emitted by Map01NavigationBaker.
        private const string AuthoredTerrainRoot = "Map01 Generated Nav Ground";
        private readonly Map01Layout layout;
        private readonly Scene scene;
        private readonly int surfaces = LayerMask.GetMask("Ground", "Obstacle");
        private readonly RaycastHit[] overhead = new RaycastHit[16];

        internal MapEnvironmentExposure(Map01Layout layout, Scene scene)
        {
            this.layout = layout;
            this.scene = scene;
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
