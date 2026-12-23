using System;
using System.IO;
using Hyunwoo.GamepadInput;
using KSM._00.Scripts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace Hyunwoo._7thMerge
{
    public class MainMenu : MonoBehaviour
    {
        public const string SaveFileName = "skill-tree.json";

        [Header("메뉴 버튼")]
        [SerializeField, FormerlySerializedAs("startButton")] private Button _startButton;
        [SerializeField, FormerlySerializedAs("continueButton")] private Button _continueButton;
        [SerializeField, FormerlySerializedAs("exitButton")] private Button _exitButton;

        [Header("설정창 (CHO SettingUI)")]
        [SerializeField, FormerlySerializedAs("settingUI")] private SettingUI _settingUI;
        [SerializeField, FormerlySerializedAs("settingPanel")] private GameObject _settingPanel;

        [Header("새로 시작 확인창")]
        [SerializeField, FormerlySerializedAs("confirmPanel")] private GameObject _confirmPanel;
        [SerializeField, FormerlySerializedAs("confirmYesButton")] private Button _confirmYesButton;
        [SerializeField, FormerlySerializedAs("confirmNoButton")] private Button _confirmNoButton;

        [Header("이동할 씬 (전체 경로 또는 씬 이름)")]
        [SerializeField, FormerlySerializedAs("newGameScene")] private string _newGameScene = "Assets/Hyunwoo/7thMerge/CarScene_Foreign.unity";
        [SerializeField, FormerlySerializedAs("continueScene")] private string _continueScene = "Assets/Hyunwoo/7thMerge/KSMScene.unity";

        [Tooltip("저장이 없어서 못 누르는 '이어하기' 글자의 투명도")]
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("disabledAlpha")] private float _disabledAlpha = 0.35f;

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        public static bool HasSave => File.Exists(SavePath);

        private bool ConfirmOpen => _confirmPanel != null && _confirmPanel.activeSelf;

        private void Awake()
        {
            if (_startButton != null) _startButton.onClick.AddListener(OnStart);
            if (_continueButton != null) _continueButton.onClick.AddListener(OnContinue);
            if (_exitButton != null) _exitButton.onClick.AddListener(OnExit);
            if (_confirmYesButton != null) _confirmYesButton.onClick.AddListener(BeginNewGame);
            if (_confirmNoButton != null) _confirmNoButton.onClick.AddListener(CloseConfirm);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (_confirmPanel != null) _confirmPanel.SetActive(false);
            RefreshContinue();
        }

        private void Update()
        {
            if (!ConfirmOpen) return;

            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool padBack = Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
            if (escape || padBack) CloseConfirm();
        }

        private void LateUpdate()
        {
            if (Time.timeScale != 1f) Time.timeScale = 1f;
        }

        private void RefreshContinue()
        {
            if (_continueButton == null) return;

            bool hasSave = HasSave;
            _continueButton.interactable = hasSave;

            var fx = _continueButton.GetComponent<HomeMenuButtonFX>();
            if (fx != null) fx.enabled = hasSave;

            var label = _continueButton.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (label != null && !hasSave)
            {
                Color c = label.color;
                c.a = _disabledAlpha;
                label.color = c;
            }
        }

        private void OnStart()
        {
            if (!SafeSceneLoad.TryGetBuildIndex(_newGameScene, out _)) return;

            if (HasSave) OpenConfirm();
            else BeginNewGame();
        }

        private void OnContinue()
        {
            if (!HasSave) return;
            SceneFader.Load(_continueScene);
        }

        private void OnExit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OpenConfirm()
        {
            if (_confirmPanel == null)
            {
                BeginNewGame();
                return;
            }

            if (_settingPanel != null && _settingPanel.activeSelf && _settingUI != null) _settingUI.SettingTogle();
            if (_settingUI != null) _settingUI.enabled = false;

            _confirmPanel.SetActive(true);
            if (EventSystem.current != null && _confirmNoButton != null)
                EventSystem.current.SetSelectedGameObject(_confirmNoButton.gameObject);
        }

        private void CloseConfirm()
        {
            if (_confirmPanel != null) _confirmPanel.SetActive(false);
            if (_settingUI != null) _settingUI.enabled = true;
            // 패드·키보드로 쓰는 중이면 '게임 시작'으로 돌아가서 바로 이어서 고를 수 있게
            GameObject back = PadUI.NavMode && _startButton != null ? _startButton.gameObject : null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(back);
        }

        private void BeginNewGame()
        {
            if (!SafeSceneLoad.TryGetBuildIndex(_newGameScene, out _)) return;
            if (!ResetProgress()) return;

            SceneFader.Load(_newGameScene);
        }

        public static bool ResetProgress()
        {
            string path = SavePath;
            try
            {
                if (File.Exists(path))
                {
                    File.Copy(path, path + ".bak", true);
                    File.Delete(path);
                }
            }
            catch (Exception)
            {
                return false;
            }

            if (VehicleStats.Instance != null) Destroy(VehicleStats.Instance.gameObject);
            if (NodeManager.Instance != null) Destroy(NodeManager.Instance.gameObject);
            return true;
        }
    }
}
