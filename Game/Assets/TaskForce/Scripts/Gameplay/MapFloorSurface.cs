using UnityEngine;

namespace TaskForce.Rts
{
    public sealed class MapFloorSurface : MonoBehaviour
    {
        [SerializeField, Min(1)] private int floor = 1;
        [SerializeField] private bool transition;
        [SerializeField] private Material transparentMaterial;

        [SerializeField] private MapExposure exposure;
        internal MapExposure Exposure => exposure;

        private Renderer surface;
        private Material opaque;
        public int DisplayFloor => floor;
        internal int? LogicalFloorTag => !transition && floor > 0 ? floor : null;

        internal int FloorAt(Vector3 point, float floorHeight) =>
            transition ? Mathf.Clamp(Mathf.RoundToInt(point.y / floorHeight) + 1, floor, floor + 1) : floor;

        internal void Display(int visibleFloor)
        {
            if (transparentMaterial == null) return;
            if (surface == null)
            {
                surface = GetComponent<Renderer>();
                opaque = surface.sharedMaterial;
            }

            surface.sharedMaterial = floor > visibleFloor ? transparentMaterial : opaque;
        }
    }
}
