using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace Hyunwoo._7thMerge
{
    public class SettingMenuButtons : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("settingUI")] private SettingUI _settingUI;
        [SerializeField, FormerlySerializedAs("closeButton")] private Button _closeButton;
        [SerializeField, FormerlySerializedAs("mainButton")] private Button _mainButton;
        [SerializeField, FormerlySerializedAs("gaugeEmptyPanel")] private GaugeEmptyPanel _gaugeEmptyPanel;

        [SerializeField, FormerlySerializedAs("mainScenePath")] private string _mainScenePath = "Assets/Hyunwoo/7thMerge/KSMScene.unity";

        private void Awake()
        {
            if (_closeButton != null) _closeButton.onClick.AddListener(Close);
            if (_mainButton != null) _mainButton.onClick.AddListener(EndRun);
        }

        private void Close()
        {
            _settingUI.SettingTogle();
        }

        private void EndRun()
        {
            if (!SafeSceneLoad.TryGetBuildIndex(_mainScenePath, out _)) return;
            if (_gaugeEmptyPanel == null) return;

            _settingUI.SettingTogle();
            _gaugeEmptyPanel.ShowResultNow();
        }
    }
}
