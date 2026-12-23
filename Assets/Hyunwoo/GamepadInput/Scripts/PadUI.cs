using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hyunwoo.GamepadInput
{
    /// <summary>
    /// 게임패드로 메뉴를 쓰게 해 주는 공통 관리자. Assets/Hyunwoo 아래 씬이 열리면 자동으로 생기고 씬을 넘어 유지된다.
    /// - Start: 설정창 열기/닫기 (ESC와 같음. SettingUI가 꺼져 있는 정산표·확인창 중에는 안 열림)
    /// - B: 열린 설정창 닫기
    /// - 설정창이 열리면 안쪽 첫 항목을 선택하고, 닫히면 원래 선택으로 돌려놓음
    /// - 선택된 게 없거나(마우스로 빈 곳 클릭 등) 가려진 걸 잡고 있을 때 패드/방향키를 누르면 기본 항목을 다시 선택
    /// 스킬트리 씬에는 SkillTreePad를 붙여 노드를 패드로 고르게 한다.
    /// </summary>
    [DefaultExecutionOrder(500)] // EventSystem 다음에 돌아서, 선택을 새로 잡은 그 입력이 같은 프레임에 또 눌리지 않게
    public class PadUI : MonoBehaviour
    {
        private const string ScenePrefix = "Assets/Hyunwoo/";
        private const float AutoSelectWindow = 2f;

        public static PadUI Instance { get; private set; }

        /// <summary>마지막 입력이 게임패드였는지</summary>
        public static bool PadMode { get; private set; }

        /// <summary>마지막 입력이 게임패드나 키보드였는지 (마우스를 움직이거나 누르면 false). 메뉴 항목 자동 선택은 이때만.</summary>
        public static bool NavMode { get; private set; }

        /// <summary>씬마다 기본으로 고를 항목 (스킬트리 노드 등). null을 주면 다음 후보로 넘어감.</summary>
        public static Func<GameObject> DefaultSelection;

        private static readonly FieldInfo SettingPanelField =
            typeof(SettingUI).GetField("SettingPanal", BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly Selectable[] _buffer = new Selectable[256];
        private IDisposable _anyButton;
        private SettingUI _settingUI;
        private GameObject _settingPanel;
        private bool _panelWasOpen;
        private GameObject _beforeSettings;
        private float _autoSelectUntil;

        public static bool SettingsOpen => Instance != null && Instance._settingPanel != null && Instance._settingPanel.activeInHierarchy;

        /// <summary>이 씬에 설정창(SettingUI)이 있어서 Start를 설정창이 쓰는지</summary>
        public static bool HasSettings => Instance != null && Instance._settingUI != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            PadMode = false;
            NavMode = false;
            DefaultSelection = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Instance == null)
            {
                if (string.IsNullOrEmpty(scene.path) || !scene.path.StartsWith(ScenePrefix, StringComparison.Ordinal)) return;
                new GameObject(nameof(PadUI)).AddComponent<PadUI>();
            }

            Instance.BindScene();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            _anyButton = InputSystem.onAnyButtonPress.Call(OnAnyButton);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            _anyButton?.Dispose();
            _anyButton = null;
        }

        private void BindScene()
        {
            _settingUI = FindAnyObjectByType<SettingUI>(FindObjectsInactive.Include);
            _settingPanel = _settingUI != null && SettingPanelField != null ? SettingPanelField.GetValue(_settingUI) as GameObject : null;
            _panelWasOpen = false;
            _beforeSettings = null;
            _autoSelectUntil = Time.unscaledTime + AutoSelectWindow;

            SkillTreeView tree = FindAnyObjectByType<SkillTreeView>(FindObjectsInactive.Include);
            if (tree != null && !tree.TryGetComponent(out SkillTreePad _)) tree.gameObject.AddComponent<SkillTreePad>();
        }

        private void OnAnyButton(InputControl control)
        {
            switch (control.device)
            {
                case Gamepad:
                    PadMode = true;
                    NavMode = true;
                    break;
                case Keyboard:
                    PadMode = false;
                    NavMode = true;
                    break;
                case Mouse:
                case UnityEngine.InputSystem.Pointer:
                    PadMode = false;
                    NavMode = false;
                    break;
            }
        }

        private void Update()
        {
            TrackSticksAndMouse();

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.startButton.wasPressedThisFrame) ToggleSettings();
                else if (pad.buttonEast.wasPressedThisFrame && SettingsOpen) ToggleSettings();
            }

            WatchSettingsPanel();

            bool keep = NavPressedThisFrame(pad);
            if (!keep && PadMode && Time.unscaledTime < _autoSelectUntil) keep = true; // 패드로 씬에 들어왔으면 첫 항목을 바로 잡아 줌
            if (keep && !SelectionUsable() && SelectDefault()) _autoSelectUntil = 0f;
        }

        private static void TrackSticksAndMouse()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > 0.25f || pad.rightStick.ReadValue().sqrMagnitude > 0.25f))
            {
                PadMode = true;
                NavMode = true;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 9f || mouse.scroll.ReadValue().sqrMagnitude > 0.01f))
            {
                PadMode = false;
                NavMode = false;
            }
        }

        private static bool NavPressedThisFrame(Gamepad pad)
        {
            if (pad != null)
            {
                if (pad.buttonSouth.wasPressedThisFrame
                    || Pressed(pad.dpad.up, pad.dpad.down, pad.dpad.left, pad.dpad.right)
                    || Pressed(pad.leftStick.up, pad.leftStick.down, pad.leftStick.left, pad.leftStick.right)) return true;
            }

            Keyboard keyboard = Keyboard.current;
            return keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame
                                        || keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame
                                        || keyboard.enterKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame);
        }

        private static bool Pressed(ButtonControl up, ButtonControl down, ButtonControl left, ButtonControl right)
        {
            return up.wasPressedThisFrame || down.wasPressedThisFrame || left.wasPressedThisFrame || right.wasPressedThisFrame;
        }

        private void ToggleSettings()
        {
            if (_settingUI == null || !_settingUI.isActiveAndEnabled) return;
            _settingUI.SettingTogle();
        }

        private void WatchSettingsPanel()
        {
            bool open = SettingsOpen;
            if (open == _panelWasOpen) return;
            _panelWasOpen = open;

            EventSystem es = EventSystem.current;
            if (es == null) return;

            if (open)
            {
                GameObject current = es.currentSelectedGameObject;
                _beforeSettings = current != null && !current.transform.IsChildOf(_settingPanel.transform) ? current : null;
                if (NavMode) Select(PanelDefault());
                return;
            }

            GameObject selected = es.currentSelectedGameObject;
            bool insideClosedPanel = selected != null && _settingPanel != null && selected.transform.IsChildOf(_settingPanel.transform);
            if (selected != null && !insideClosedPanel) return;

            Select(NavMode && Usable(_beforeSettings) ? _beforeSettings : null);
            _beforeSettings = null;
        }

        /// <summary>지금 선택이 패드로 계속 움직일 수 있는 상태인지 (없음·꺼짐·설정창 뒤에 가려짐이면 false)</summary>
        private bool SelectionUsable()
        {
            EventSystem es = EventSystem.current;
            if (es == null) return true;

            GameObject selected = es.currentSelectedGameObject;
            if (!Usable(selected)) return false;
            return !SettingsOpen || selected.transform.IsChildOf(_settingPanel.transform);
        }

        private bool SelectDefault()
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;

            GameObject target = null;
            if (SettingsOpen) target = PanelDefault();
            if (target == null && DefaultSelection != null) target = DefaultSelection();
            if (target == null && Usable(es.firstSelectedGameObject)) target = es.firstSelectedGameObject;
            if (target == null) target = TopMost(null);
            if (target == null) return false;

            Select(target);
            return true;
        }

        // 설정창 안: 첫 슬라이더(볼륨)부터, 없으면 맨 위 항목
        private GameObject PanelDefault()
        {
            if (_settingPanel == null) return null;

            Selectable best = null;
            float bestY = float.MinValue;
            foreach (Slider slider in _settingPanel.GetComponentsInChildren<Slider>())
            {
                float y = slider.transform.position.y;
                if (!Usable(slider.gameObject) || y <= bestY) continue;
                best = slider;
                bestY = y;
            }

            return best != null ? best.gameObject : TopMost(_settingPanel.transform);
        }

        private GameObject TopMost(Transform within)
        {
            int count = Selectable.AllSelectablesNoAlloc(_buffer);
            Selectable best = null;
            Vector2 bestPos = default;
            for (int i = 0; i < count; i++)
            {
                Selectable s = _buffer[i];
                if (!Usable(s.gameObject)) continue;
                if (within != null && !s.transform.IsChildOf(within)) continue;
                if (within == null && !OnScreen(s.transform as RectTransform)) continue;

                Vector2 p = s.transform.position;
                bool better = best == null || p.y > bestPos.y + 1f || Mathf.Abs(p.y - bestPos.y) <= 1f && p.x < bestPos.x;
                if (!better) continue;
                best = s;
                bestPos = p;
            }

            Array.Clear(_buffer, 0, count);
            return best != null ? best.gameObject : null;
        }

        private static bool OnScreen(RectTransform rect)
        {
            if (rect == null) return false;
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, rect.TransformPoint(rect.rect.center));
            return screen.x >= 0f && screen.y >= 0f && screen.x <= Screen.width && screen.y <= Screen.height;
        }

        public static bool Usable(GameObject go)
        {
            if (go == null || !go.activeInHierarchy) return false;
            if (!go.TryGetComponent(out Selectable s)) return false;
            return s.isActiveAndEnabled && s.IsInteractable() && s.navigation.mode != Navigation.Mode.None;
        }

        public static void Select(GameObject go)
        {
            EventSystem es = EventSystem.current;
            if (es == null || es.alreadySelecting) return;
            es.SetSelectedGameObject(go);
        }
    }
}
