using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace Hyunwoo._7thMerge
{
    // 게이지가 다 닳으면 "게이지 소진" 화면을 띄우고 게임을 멈춤 (다음 버튼은 SceneMoveButton이 처리)
    // GaugeSystem(Insik 폴더)은 그대로 두고, 원래 하던 SceneManager.LoadScene(6) 대신 이 화면이 뜨도록 가로챔
    public class GaugeEmptyPanel : MonoBehaviour
    {
        [SerializeField] private GaugeSystem gauge;
        [SerializeField] private GameObject panel;

        // GaugeSystem은 OnEmpty를 부른 다음에 gameOverDelay를 읽어서 Invoke(GameOver)를 예약함
        // 그래서 OnEmpty 안에서 이 값을 크게 바꿔두면 원래 게임오버(씬 6 로드)가 실행되지 않음
        private const float BlockGameOverDelay = 60f * 60f * 24f;

        private bool runEnded; // 런 종료 알림을 두 번 보내지 않게

        private void Awake()
        {
            panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (gauge != null) gauge.OnEmpty += HandleEmpty;
        }

        private void OnDisable()
        {
            if (gauge != null) gauge.OnEmpty -= HandleEmpty;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void HandleEmpty()
        {
            float delay = gauge.gameOverDelay; // 라스트 스퍼트를 샀으면 3초, 아니면 0초
            gauge.gameOverDelay = BlockGameOverDelay;
            StartCoroutine(ShowAfter(delay));
        }

        private IEnumerator ShowAfter(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            EndRun();

            Time.timeScale = 0f;
            panel.SetActive(true);
        }

        // 런 종료 처리: 원래 게임오버(씬 6 로드)는 막고 GameOverEvent만 보냄 (설정창 "메인으로"에서도 사용)
        public void EndRun()
        {
            if (runEnded || gauge == null) return;
            runEnded = true;

            gauge.CancelInvoke("GameOver");
            RaiseGameOverEvent(); // 런이 끝났다는 알림(이자 노드 등)은 원래대로 보내줌
        }

        // GameOverEvent는 GaugeSystem 밖에서 직접 부를 수 없어서 리플렉션으로 구독자들을 호출
        private void RaiseGameOverEvent()
        {
            FieldInfo field = typeof(GaugeSystem).GetField("GameOverEvent", BindingFlags.Instance | BindingFlags.NonPublic);
            (field?.GetValue(gauge) as Action)?.Invoke();
        }
    }
}
