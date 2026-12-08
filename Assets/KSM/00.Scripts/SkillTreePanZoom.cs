using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace KSM._00.Scripts
{
    public class SkillTreePanZoom : MonoBehaviour ,IDragHandler ,IScrollHandler
    {
        public RectTransform content;
        private Canvas _canvas;
        [SerializeField] private float zoomPower;
        public float minZoom = 0.5f;  
        public float maxZoom = 1.5f;
        private Vector2 centerPos;
        private Bounds treeBounds;

        public void SetTreeBounds(Bounds bounds)
        {
            treeBounds = bounds;
        }

        private void Awake()
        {
           
            _canvas = GetComponentInParent<Canvas>();
        }

        public void CenterOn(Vector2 point)
        {
            content.anchoredPosition = -point * content.localScale.x;
            centerPos = point;

        }

        private void Update()
        {
            if (Keyboard.current?.tKey.wasPressedThisFrame == true)
            {
                content.anchoredPosition = -centerPos * content.localScale.x;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            Vector2 move =  eventData.delta / _canvas.scaleFactor;
             content.anchoredPosition += move;
        }

        public void OnScroll(PointerEventData eventData)
        {
            Vector2 viewSize = ((RectTransform)transform).rect.size;
            float minimum = minZoom;
            if (treeBounds.size.x > 0f && treeBounds.size.y > 0f && viewSize.x > 0f && viewSize.y > 0f)
            {
                // 가장 바깥 노드까지 들어오게 화면 가장자리에 5%씩 여백을 둔다.
                float fitScale = 0.9f * Mathf.Min(viewSize.x / treeBounds.size.x, viewSize.y / treeBounds.size.y);
                minimum = Mathf.Min(minZoom, fitScale);
            }

            float scale = Mathf.Clamp(content.localScale.x + eventData.scrollDelta.y * zoomPower, minimum, maxZoom);
            content.localScale = Vector3.one * scale;
            if (eventData.scrollDelta.y < 0f && minimum < minZoom && scale == minimum)
                content.anchoredPosition = -(Vector2)treeBounds.center * scale;
        }
    }
}
