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

        // 같은 이름의 씬이 빌드 세팅에 여러 개 있어서 전체 경로로 불러옴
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
            if (gaugeEmptyPanel != null) gaugeEmptyPanel.EndRun(); // 런 종료 알림(이자 노드 등)
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainScenePath);
        }
    }
}
