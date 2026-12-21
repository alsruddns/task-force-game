using UnityEngine;

namespace TaskForce.Rts
{
    public sealed class SelectionBox : MonoBehaviour
    {
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private RectTransform box;

        public bool IsVisible => box != null && box.gameObject.activeSelf;

        private void Awake() => Hide();

        public void Show(Vector2 start, Vector2 end)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, start, null, out Vector2 a) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, end, null, out Vector2 b))
                return;

            box.anchoredPosition = (a + b) * 0.5f;
            box.sizeDelta = new Vector2(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
            box.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (box != null)
                box.gameObject.SetActive(false);
        }
    }
}
