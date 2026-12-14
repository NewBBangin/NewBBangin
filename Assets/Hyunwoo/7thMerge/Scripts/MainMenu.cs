using System;
using System.IO;
using KSM._00.Scripts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hyunwoo._7thMerge
{
    // 메인화면(MainScene) 메뉴. CHO가 만든 홈 화면을 7thMerge 첫 씬으로 가져와서 게임 흐름에 연결함
    //  게임 시작 : 처음부터. 저장(skill-tree.json)이 있으면 확인창을 띄우고,
    //             저장을 skill-tree.json.bak으로 옮긴 뒤 첫 런(CarScene_Foreign)으로
    //  이어하기  : 저장이 있을 때만 눌림 → 스킬트리(KSMScene)
    //  설정      : CHO SettingUI 그대로. 메인화면에선 배경(트럭·도로)이 멈추지 않게 timeScale을 1로 유지
    //  종료      : 게임 끄기 (에디터에선 플레이 모드 종료)
    // 씬 구성은 Tools > 7thMerge > Build Main Scene (MainSceneBuilder)이 만듦
    public class MainMenu : MonoBehaviour
    {
        public const string SaveFileName = "skill-tree.json"; // NodeManager.SavePath와 같은 파일

        [Header("메뉴 버튼")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button exitButton;

        [Header("설정창 (CHO SettingUI)")]
        [SerializeField] private SettingUI settingUI;
        [SerializeField] private GameObject settingPanel;

        [Header("새로 시작 확인창")]
        [SerializeField] private GameObject confirmPanel;
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmNoButton;

        [Header("이동할 씬 (전체 경로 또는 씬 이름)")]
        [SerializeField] private string newGameScene = "Assets/Hyunwoo/7thMerge/CarScene_Foreign.unity";
        [SerializeField] private string continueScene = "Assets/Hyunwoo/7thMerge/KSMScene.unity";

        [Tooltip("저장이 없어서 못 누르는 '이어하기' 글자의 투명도")]
        [SerializeField, Range(0f, 1f)] private float disabledAlpha = 0.35f;

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        public static bool HasSave => File.Exists(SavePath);

        private bool ConfirmOpen => confirmPanel != null && confirmPanel.activeSelf;

        private void Awake()
        {
            if (startButton != null) startButton.onClick.AddListener(OnStart);
            if (continueButton != null) continueButton.onClick.AddListener(OnContinue);
            if (exitButton != null) exitButton.onClick.AddListener(OnExit);
            if (confirmYesButton != null) confirmYesButton.onClick.AddListener(BeginNewGame);
            if (confirmNoButton != null) confirmNoButton.onClick.AddListener(CloseConfirm);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (confirmPanel != null) confirmPanel.SetActive(false);
            RefreshContinue();
        }

        private void Update()
        {
            // 확인창이 떠 있을 땐 ESC = 취소 (SettingUI는 꺼 둬서 설정창이 같이 열리지 않음)
            if (ConfirmOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseConfirm();
        }

        private void LateUpdate()
        {
            // SettingUI는 설정창을 열면 timeScale을 0으로 멈춤 → 메인화면엔 멈출 게임이 없으니 배경이 계속 흐르게 둠
            if (Time.timeScale != 1f) Time.timeScale = 1f;
        }

        // 저장이 없으면 '이어하기'를 흐리게 하고 못 누르게 함
        private void RefreshContinue()
        {
            if (continueButton == null) return;

            bool hasSave = HasSave;
            continueButton.interactable = hasSave;

            // CHO HomeMenuButtonFX는 매 프레임 글자색을 덮어쓰므로 꺼 두고 직접 흐리게 함 (꺼지면 마우스 반응도 안 함)
            var fx = continueButton.GetComponent<HomeMenuButtonFX>();
            if (fx != null) fx.enabled = hasSave;

            var label = continueButton.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (label != null && !hasSave)
            {
                Color c = label.color;
                c.a = disabledAlpha;
                label.color = c;
            }
        }

        private void OnStart()
        {
            if (!SafeSceneLoad.TryGetBuildIndex(newGameScene, out _)) return; // 갈 씬이 없으면 저장도 건드리지 않음

            if (HasSave) OpenConfirm();
            else BeginNewGame();
        }

        private void OnContinue()
        {
            if (!HasSave) return;
            SceneFader.Load(continueScene);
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
            if (confirmPanel == null)
            {
                BeginNewGame();
                return;
            }

            if (settingPanel != null && settingPanel.activeSelf && settingUI != null) settingUI.SettingTogle(); // 설정창 닫기
            if (settingUI != null) settingUI.enabled = false; // 확인창 위에서 ESC로 설정창이 열리지 않게

            confirmPanel.SetActive(true);
            if (EventSystem.current != null && confirmNoButton != null)
                EventSystem.current.SetSelectedGameObject(confirmNoButton.gameObject); // 엔터 연타로 지워지지 않게 '취소'에서 시작
        }

        private void CloseConfirm()
        {
            if (confirmPanel != null) confirmPanel.SetActive(false);
            if (settingUI != null) settingUI.enabled = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void BeginNewGame()
        {
            if (!SafeSceneLoad.TryGetBuildIndex(newGameScene, out _)) return;
            if (!ResetProgress()) return;

            SceneFader.Load(newGameScene);
        }

        // 저장 파일을 .bak으로 옮기고, 살아 있는(DontDestroyOnLoad) 노드 매니저·능력치를 지움
        // → 게임 씬의 UpgradeNodeLink가 빈 저장으로 새로 만듦 (코인 = 시작 금액, 산 노드 없음)
        public static bool ResetProgress()
        {
            string path = SavePath;
            try
            {
                if (File.Exists(path))
                {
                    File.Copy(path, path + ".bak", true); // 실수로 눌렀을 때 되살릴 수 있게 하나 남겨 둠
                    File.Delete(path);
                }
            }
            catch (Exception error)
            {
                Debug.LogError($"[MainMenu] 저장을 초기화하지 못해 새 게임을 시작하지 않습니다. {path}\n{error.Message}");
                return false;
            }

            if (VehicleStats.Instance != null) Destroy(VehicleStats.Instance.gameObject);
            if (NodeManager.Instance != null) Destroy(NodeManager.Instance.gameObject);
            return true;
        }
    }
}
