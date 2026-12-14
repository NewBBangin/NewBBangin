using UnityEngine;
using UnityEngine.UI;

namespace Hyunwoo._7thMerge
{
    // 설정창(SettingUI, CHO 폴더) 안의 버튼 연결
    // X      : ESC 누른 것처럼 설정창 닫고 게임 계속
    // 런 종료 : 설정창을 닫고 바로 런을 끝내 정산표를 띄움
    //          → 정산표 "다음"(GaugeEmptyScreen의 SceneMoveButton)으로 KSMScene 이동
    public class SettingMenuButtons : MonoBehaviour
    {
        [SerializeField] private SettingUI settingUI;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button mainButton; // "런 종료" 버튼 (오브젝트 이름은 예전 그대로 GoMain)
        [SerializeField] private GaugeEmptyPanel gaugeEmptyPanel;

        // 정산표 "다음"이 가는 씬 (전체 경로 또는 씬 이름). 빌드 세팅에 없으면 런을 끝내지 않음 (SafeSceneLoad)
        [SerializeField] private string mainScenePath = "Assets/Hyunwoo/7thMerge/KSMScene.unity";

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (mainButton != null) mainButton.onClick.AddListener(EndRun);
        }

        private void Close()
        {
            settingUI.SettingTogle(); // 열려있는 상태에서 누르니 닫히고 timeScale 1로 돌아감
        }

        private void EndRun()
        {
            // 갈 씬이 없으면 런을 끝내지 않고 그대로 둠 (끝내 놓고 못 넘어가면 정산표에서 멈춘 채 남음)
            if (!SafeSceneLoad.TryGetBuildIndex(mainScenePath, out _)) return;
            if (gaugeEmptyPanel == null) return;

            settingUI.SettingTogle();        // 설정창 닫기 (바로 뒤 정산표가 timeScale 0으로 다시 멈춤)
            gaugeEmptyPanel.ShowResultNow(); // 런 종료 보상(기본 보상·이자) 지급 후 정산표 표시
        }
    }
}
