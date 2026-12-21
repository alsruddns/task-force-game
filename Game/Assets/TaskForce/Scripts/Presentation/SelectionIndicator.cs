using UnityEngine;

namespace TaskForce.Rts
{
    public sealed class SelectionIndicator : MonoBehaviour
    {
        [SerializeField] private GameObject marker;
        public bool IsVisible => marker != null && marker.activeSelf;

        private void Awake() => SetSelected(false);

        public void SetSelected(bool selected)
        {
            if (marker != null)
                marker.SetActive(selected);
        }
    }
}
