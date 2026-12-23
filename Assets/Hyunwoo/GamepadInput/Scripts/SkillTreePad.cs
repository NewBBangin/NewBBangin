using System;
using System.Reflection;
using KSM._00.Scripts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hyunwoo.GamepadInput
{
    /// <summary>
    /// 스킬트리(KSM SkillTreeView)를 게임패드로 조작. PadUI가 스킬트리가 있는 씬에서 자동으로 붙임.
    /// 왼쪽 스틱/D-pad = 노드 이동(툴팁), A = 구매, 오른쪽 스틱 = 트리 이동, LT/RT = 축소/확대,
    /// Y = 처음 위치로(T 키), Start = 다시 달리기, View(⧉) = 노드 ↔ 아래 버튼, B = 버튼에서 트리로 돌아가기.
    /// 노드에는 Selectable + SkillNodePadTarget을 붙여서 UI 내비게이션으로 옮겨 다님.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SkillTreeView))]
    public class SkillTreePad : MonoBehaviour
    {
        [Tooltip("오른쪽 스틱으로 트리를 미는 속도 (캔버스 픽셀/초)")]
        [SerializeField, Min(0f)] private float _panSpeed = 1400f;
        [Tooltip("LT/RT 확대·축소 속도")]
        [SerializeField, Min(0f)] private float _zoomSpeed = 1.6f;
        [Tooltip("선택한 노드가 화면 가장자리에서 이 비율만큼 안쪽에 오도록 트리를 따라 움직임")]
        [SerializeField, Range(0f, 0.45f)] private float _followMargin = 0.2f;
        [SerializeField, Min(0.01f)] private float _followTime = 0.12f;

        [Header("패드 커서 (선택된 노드 테두리)")]
        [SerializeField] private Color _cursorColor = new Color32(255, 214, 92, 255);
        [SerializeField, Min(1f)] private float _cursorScale = 1.22f;

        [Tooltip("Start로 누를 버튼 이름 (다시 달리기)")]
        [SerializeField] private string _runButtonName = "RunBtn";

        private const float StickDeadZone = 0.2f;
        private const float TriggerDeadZone = 0.1f;
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo BorderField = typeof(SkillNodeUI).GetField("border", Private);
        private static readonly FieldInfo StartPosField = typeof(SkillTreePanZoom).GetField("_startNodePosition", Private);
        private static readonly MethodInfo MinZoomMethod = typeof(SkillTreePanZoom).GetMethod("GetMinimumZoom", Private);

        private SkillTreeView _view;
        private SkillTreePanZoom _zoom;
        private RectTransform _content;
        private RectTransform _viewport;
        private Button _runButton;
        private Func<GameObject> _defaultSelection;
        private int _nodeCount = -1;
        private GameObject _selected;
        private GameObject _lastNode;
        private GameObject _pendingHover;
        private bool _following;
        private Vector2 _followTarget;
        private Vector2 _followVelocity;
        private Image _cursor;
        private bool _openBtnHidden;
        private Navigation _openBtnNav;

        private void Awake()
        {
            _view = GetComponent<SkillTreeView>();
            _zoom = _view.zoomPan;
            _content = _zoom != null ? _zoom.content : null;
            _viewport = _content != null ? _content.parent as RectTransform : null;
            _defaultSelection = DefaultTarget;

            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (button.name != _runButtonName) continue;
                _runButton = button;
                break;
            }
        }

        private void OnEnable()
        {
            PadUI.DefaultSelection = _defaultSelection;
        }

        private void OnDisable()
        {
            if (PadUI.DefaultSelection == _defaultSelection) PadUI.DefaultSelection = null;
        }

        private void Update()
        {
            if (_content == null || _viewport == null) return;

            PrepareNodes();
            HideCoveredOpenButton();
            TrackSelection();
            HandlePad();
            Follow();
            UpdateCursor();
        }

        // 노드는 SkillTreeView가 런타임에 만들어서(다시 만들기도 함) 개수가 바뀔 때마다 붙임
        private void PrepareNodes()
        {
            Transform layer = _view.nodesLayer;
            if (layer == null || layer.childCount == _nodeCount) return;
            _nodeCount = layer.childCount;

            foreach (SkillNodeUI node in layer.GetComponentsInChildren<SkillNodeUI>(true))
            {
                if (node.TryGetComponent(out SkillNodePadTarget _)) continue;

                if (!node.TryGetComponent(out Selectable selectable)) selectable = node.gameObject.AddComponent<Selectable>();
                selectable.transition = Selectable.Transition.None;
                node.gameObject.AddComponent<SkillNodePadTarget>();
            }
        }

        // OpenBtn은 트리 패널 뒤에 가려져 있어서, 트리가 열려 있는 동안엔 패드로 못 가게
        private void HideCoveredOpenButton()
        {
            Button open = _view.openBtn;
            if (open == null) return;

            bool hide = TreeOpen;
            if (hide == _openBtnHidden) return;

            if (hide)
            {
                _openBtnNav = open.navigation;
                open.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            else
            {
                open.navigation = _openBtnNav;
            }

            _openBtnHidden = hide;
        }

        private bool TreeOpen => _view.a != null && _view.a.activeInHierarchy;

        private void TrackSelection()
        {
            EventSystem es = EventSystem.current;
            GameObject selected = es != null ? es.currentSelectedGameObject : null;

            // 마우스로 돌아오면 패드로 잡아 둔 노드 올림(커짐·툴팁)은 풀어 줌
            if (!PadUI.NavMode && selected != null && selected.TryGetComponent(out SkillNodePadTarget padNode) && padNode.PadHovered)
            {
                PadUI.Select(null);
                selected = es.currentSelectedGameObject;
            }

            if (selected == _selected) return;
            _selected = selected;

            if (!IsNode(selected)) return;
            _lastNode = selected;

            if (!selected.TryGetComponent(out SkillNodePadTarget target) || !target.PadHovered) return;
            _following = false;
            if (IsOpening(selected)) _pendingHover = selected; // 트리 열림 연출 중엔 노드가 올림을 무시해서, 끝나면 다시
            FollowNode((RectTransform)selected.transform);
        }

        private void HandlePad()
        {
            Gamepad pad = Gamepad.current;
            if (pad == null || PadUI.SettingsOpen) return;

            float dt = Time.unscaledDeltaTime;

            if (pad.startButton.wasPressedThisFrame && !PadUI.HasSettings) PressRun();
            if (pad.selectButton.wasPressedThisFrame) ToggleTreeAndButtons();
            if (pad.buttonEast.wasPressedThisFrame && _selected != null && !IsNode(_selected))
            {
                GameObject node = NodeToReturnTo();
                if (node != null) PadUI.Select(node);
            }

            if (!TreeOpen) return;

            bool moved = false;
            Vector2 stick = pad.rightStick.ReadValue();
            if (stick.magnitude > StickDeadZone)
            {
                _following = false;
                _content.anchoredPosition -= stick * (_panSpeed * dt);
                moved = true;
            }

            float zoom = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
            if (Mathf.Abs(zoom) > TriggerDeadZone) moved |= Zoom(zoom, dt);

            if (pad.buttonNorth.wasPressedThisFrame)
            {
                Recenter();
                moved = true;
            }

            if (moved) RefreshTooltip();
        }

        private void PressRun()
        {
            if (_runButton == null || !PadUI.Usable(_runButton.gameObject)) return;
            ExecuteEvents.Execute(_runButton.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }

        private void ToggleTreeAndButtons()
        {
            if (_selected == null || IsNode(_selected))
            {
                if (_runButton != null && PadUI.Usable(_runButton.gameObject)) PadUI.Select(_runButton.gameObject);
                return;
            }

            PadUI.Select(NodeToReturnTo());
        }

        private GameObject NodeToReturnTo()
        {
            if (!TreeOpen) return null;
            return PadUI.Usable(_lastNode) ? _lastNode : DefaultTarget();
        }

        private bool Zoom(float input, float dt)
        {
            float current = _content.localScale.x;
            if (current <= 0f) return false;

            float min = _zoom.minZoom;
            if (MinZoomMethod != null) min = (float)MinZoomMethod.Invoke(_zoom, null);
            float next = Mathf.Clamp(current * Mathf.Exp(input * _zoomSpeed * dt), min, Mathf.Max(min, _zoom.maxZoom));
            if (Mathf.Approximately(next, current)) return false;

            // 화면 가운데를 기준으로 확대·축소
            float ratio = next / current;
            _content.localScale = Vector3.one * next;
            _content.anchoredPosition *= ratio;
            _followTarget *= ratio;
            _followVelocity = Vector2.zero;
            return true;
        }

        private void Recenter()
        {
            _following = false;
            Vector2 start = StartPosField != null ? (Vector2)StartPosField.GetValue(_zoom) : Vector2.zero;
            _zoom.CenterOn(start);
            if (PadUI.NavMode) PadUI.Select(DefaultTarget());
        }

        /// <summary>PadUI가 선택할 게 없을 때 고르는 기본 항목: 화면 가운데에 가장 가까운 노드</summary>
        private GameObject DefaultTarget()
        {
            if (!TreeOpen) return _runButton != null && PadUI.Usable(_runButton.gameObject) ? _runButton.gameObject : null;

            PrepareNodes();
            Vector3 center = _viewport.TransformPoint(_viewport.rect.center);
            GameObject best = null;
            float bestDistance = float.MaxValue;
            foreach (Transform child in _view.nodesLayer)
            {
                if (!PadUI.Usable(child.gameObject) || !IsNode(child.gameObject)) continue;
                float distance = (child.position - center).sqrMagnitude;
                if (distance >= bestDistance) continue;
                best = child.gameObject;
                bestDistance = distance;
            }

            return best;
        }

        private void FollowNode(RectTransform node)
        {
            Rect view = _viewport.rect;
            Vector2 local = _viewport.InverseTransformPoint(node.TransformPoint(node.rect.center));
            float marginX = view.width * _followMargin;
            float marginY = view.height * _followMargin;

            Vector2 offset = new Vector2(
                Outside(local.x, view.xMin + marginX, view.xMax - marginX),
                Outside(local.y, view.yMin + marginY, view.yMax - marginY));
            if (offset == Vector2.zero) return;

            _followTarget = _content.anchoredPosition - offset;
            _followVelocity = Vector2.zero;
            _following = true;
        }

        private static float Outside(float value, float min, float max)
        {
            if (value < min) return value - min;
            if (value > max) return value - max;
            return 0f;
        }

        private void Follow()
        {
            if (!_following) return;

            // 마우스로 끌기 시작하면 따라가기 중단
            if (!PadUI.NavMode)
            {
                _following = false;
                return;
            }

            Vector2 next = Vector2.SmoothDamp(_content.anchoredPosition, _followTarget, ref _followVelocity,
                _followTime, Mathf.Infinity, Time.unscaledDeltaTime);
            if ((next - _followTarget).sqrMagnitude < 0.25f)
            {
                next = _followTarget;
                _following = false;
            }

            _content.anchoredPosition = next;
            RefreshTooltip();
        }

        // 트리가 움직이면 툴팁 위치도 노드 옆으로 다시
        private void RefreshTooltip()
        {
            if (_pendingHover != null) return;
            if (!IsNode(_selected) || !_selected.TryGetComponent(out SkillNodePadTarget target) || !target.PadHovered) return;

            SkillTooltip tooltip = SkillTooltip.Instance;
            NodeManager manager = NodeManager.Instance;
            SkillNodeUI node = _selected.GetComponent<SkillNodeUI>();
            if (tooltip == null || manager == null || !manager.Nodes.TryGetValue(node.NodeId, out NodeData data)) return;

            tooltip.RefreshContent(data, (RectTransform)node.transform);
        }

        private void UpdateCursor()
        {
            if (_pendingHover != null)
            {
                if (_pendingHover != _selected) _pendingHover = null;
                else if (!IsOpening(_pendingHover))
                {
                    ExecuteEvents.Execute(_pendingHover, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
                    _pendingHover = null;
                }
            }

            SkillNodeUI node = PadUI.NavMode && IsNode(_selected) ? _selected.GetComponent<SkillNodeUI>() : null;
            Image border = node != null && BorderField != null ? BorderField.GetValue(node) as Image : null;
            if (border == null)
            {
                if (_cursor != null) _cursor.enabled = false;
                return;
            }

            if (_cursor == null) _cursor = CreateCursor(border);

            RectTransform rect = _cursor.rectTransform;
            RectTransform source = border.rectTransform;
            if (rect.parent != source.parent) rect.SetParent(source.parent, false);
            if (rect.GetSiblingIndex() != rect.parent.childCount - 1) rect.SetAsLastSibling();

            rect.anchorMin = source.anchorMin;
            rect.anchorMax = source.anchorMax;
            rect.pivot = source.pivot;
            rect.anchoredPosition = source.anchoredPosition;
            rect.sizeDelta = source.sizeDelta;
            rect.localRotation = source.localRotation;

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            rect.localScale = Vector3.one * (_cursorScale + 0.05f * pulse);
            Color color = _cursorColor;
            color.a *= Mathf.Lerp(0.65f, 1f, pulse);
            _cursor.color = color;
            _cursor.enabled = true;
        }

        private static Image CreateCursor(Image border)
        {
            Image cursor = Instantiate(border, border.transform.parent);
            cursor.name = "PadCursor";
            cursor.raycastTarget = false;
            for (int i = cursor.transform.childCount - 1; i >= 0; i--) Destroy(cursor.transform.GetChild(i).gameObject);
            return cursor;
        }

        private static bool IsNode(GameObject go)
        {
            return go != null && go.TryGetComponent(out SkillNodeUI _);
        }

        private static bool IsOpening(GameObject node)
        {
            return node.TryGetComponent(out CanvasGroup group) && !group.blocksRaycasts;
        }
    }
}
