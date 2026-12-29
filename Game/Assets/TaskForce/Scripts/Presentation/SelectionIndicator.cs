using UnityEngine;

namespace TaskForce.Rts
{
    public sealed class SelectionIndicator : MonoBehaviour
    {
        [SerializeField] private GameObject marker;
        public bool IsVisible => marker != null && marker.activeSelf;

        private LineRenderer ring;
        private float defaultWidth;
        private const float EmphasizedWidthMultiplier = 2f;

        private void Awake()
        {
            if (marker != null && marker.TryGetComponent(out ring)) defaultWidth = ring.widthMultiplier;
            SetSelected(false);
        }

        internal void SetEmphasis(bool enabled)
        {
            if (ring != null) ring.widthMultiplier = defaultWidth * (enabled ? EmphasizedWidthMultiplier : 1f);
        }

        public void SetSelected(bool selected)
        {
            if (marker != null)
                marker.SetActive(selected);
        }
    }
}
