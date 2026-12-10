using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace KSM._00.Scripts
{
    public class SkillTreePanZoom : MonoBehaviour, IDragHandler, IScrollHandler
    {
        public RectTransform content;
        [SerializeField] private float zoomPower;
        public float minZoom = 0.5f;
        public float maxZoom = 1.5f;

        private Canvas _canvas;
        private Bounds _treeBounds;
        private Vector2 _startNodePosition;

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
        }

        public void SetTreeBounds(Bounds bounds)
        {
            _treeBounds = bounds;
        }

        public void CenterOn(Vector2 point)
        {
            _startNodePosition = point;
            float zoom = content.localScale.x;
            content.anchoredPosition = -point * zoom;
        }

        private void Update()
        {
            
            if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
            {
                CenterOn(_startNodePosition);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            Vector2 dragDistance = eventData.delta / _canvas.scaleFactor;
            content.anchoredPosition += dragDistance;
        }

        public void OnScroll(PointerEventData eventData)
        {
            float wheel = eventData.scrollDelta.y;
            float minimum = GetMinimumZoom();
            float nextZoom = content.localScale.x + wheel * zoomPower;
            nextZoom = Mathf.Clamp(nextZoom, minimum, maxZoom);
            content.localScale = Vector3.one * nextZoom;

            bool showingWholeTree = wheel < 0f && minimum < minZoom && nextZoom == minimum;
            if (showingWholeTree)
            {
                Vector2 treeCenter = _treeBounds.center;
                content.anchoredPosition = -treeCenter * nextZoom;
            }
        }

        private float GetMinimumZoom()
        {
            RectTransform viewport = (RectTransform)transform;
            Vector2 viewSize = viewport.rect.size;
            Vector2 treeSize = _treeBounds.size;
            if (treeSize.x <= 0f || treeSize.y <= 0f) return minZoom;
            if (viewSize.x <= 0f || viewSize.y <= 0f) return minZoom;

            float widthScale = viewSize.x / treeSize.x;
            float heightScale = viewSize.y / treeSize.y;
            float fitScale = 0.9f * Mathf.Min(widthScale, heightScale);
            return Mathf.Min(minZoom, fitScale);
        }
    }
}
