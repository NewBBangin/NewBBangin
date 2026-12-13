using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hyunwoo._7thMerge
{
    // 설정창(SettingUI, CHO 폴더) 안의 버튼 연결
    // X       : ESC 누른 것처럼 설정창 닫고 게임 계속
    // 메인으로 : 게이지가 다 닳아 끝난 것처럼 런 종료 처리 후 KSMScene으로 이동
    public class SettingMenuButtons : MonoBehaviour
    {
        [SerializeField] private SettingUI settingUI;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button mainButton;
        [SerializeField] private GaugeEmptyPanel gaugeEmptyPanel;

        // 전체 경로 또는 씬 이름. 빌드 세팅에 없으면 이동하지 않고 경고만 남김 (SafeSceneLoad)
        [SerializeField] private string mainScenePath = "Assets/Hyunwoo/7thMerge/KSMScene.unity";

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (mainButton != null) mainButton.onClick.AddListener(GoMain);
        }

        private void Close()
        {
            settingUI.SettingTogle(); // 열려있는 상태에서 누르니 닫히고 timeScale 1로 돌아감
        }

        private void GoMain()
        {
            // 갈 씬이 없으면 런을 끝내지 않고 그대로 둠 (끝내 놓고 못 넘어가면 게임이 멈춘 채 남음)
            if (!SafeSceneLoad.TryGetBuildIndex(mainScenePath, out int buildIndex)) return;

            if (gaugeEmptyPanel != null) gaugeEmptyPanel.EndRun(); // 런 종료 알림(이자 노드 등)
            Time.timeScale = 1f;
            SceneManager.LoadScene(buildIndex);
        }
    }
}
