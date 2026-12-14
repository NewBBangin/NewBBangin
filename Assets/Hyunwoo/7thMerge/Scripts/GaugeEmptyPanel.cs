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

        [SerializeField] private string modeName = "일반"; // 정산표 오른쪽 위에 표시할 모드 이름

        private bool runEnded; // 런 종료 알림을 두 번 보내지 않게
        private bool resultShown; // 정산표를 두 번 띄우지 않게 (게이지 소진 / 설정창 "런 종료")
        private Coroutine pendingResult; // 라스트 스퍼트가 끝나길 기다리는 중

        // 정산표(KSM/DriveResults)에 넘길 이번 주행 기록
        private float runStartTime;
        private float runStartZ;
        private float maxSpeed;   // m/s
        private int destroyedCount;
        private int coinAtStart;

        private void Awake()
        {
            panel.SetActive(false);
        }

        private void Start()
        {
            runStartTime = Time.time;
            if (CarMovement.instance != null) runStartZ = CarMovement.instance.transform.position.z;
            if (NodeManager.Instance != null) coinAtStart = NodeManager.Instance.Coin;
        }

        private void OnEnable()
        {
            if (gauge != null) gauge.OnEmpty += HandleEmpty;
            ComboSystem.ObjectHit += CountDestroyed;
        }

        private void OnDisable()
        {
            if (gauge != null) gauge.OnEmpty -= HandleEmpty;
            ComboSystem.ObjectHit -= CountDestroyed;
        }

        private void FixedUpdate()
        {
            if (runEnded || CarMovement.instance == null) return;
            maxSpeed = Mathf.Max(maxSpeed, CarMovement.instance.CurrentSpeed);
        }

        // ComboSystem은 오브젝트 하나당 한 번만 ObjectHit을 보내므로 그대로 파괴 수로 씀
        private void CountDestroyed(GameObject target)
        {
            if (!runEnded) destroyedCount++;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void HandleEmpty()
        {
            float delay = gauge.gameOverDelay; // 라스트 스퍼트를 샀으면 3초, 아니면 0초
            gauge.gameOverDelay = BlockGameOverDelay;
            if (!resultShown) pendingResult = StartCoroutine(ShowAfter(delay));
        }

        private IEnumerator ShowAfter(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            pendingResult = null;
            ShowResult();
        }

        // 설정창 "런 종료": 기다리지 않고 지금 바로 런을 끝내고 정산표를 띄움 (라스트 스퍼트 중이면 그것도 끊음)
        public void ShowResultNow()
        {
            if (pendingResult != null)
            {
                StopCoroutine(pendingResult);
                pendingResult = null;
            }
            ShowResult();
        }

        private void ShowResult()
        {
            if (resultShown) return;
            resultShown = true;

            // 정산표가 떠 있는 동안 ESC로 설정창이 열리면, 닫을 때 timeScale이 1로 돌아가 뒤에서 게임이 다시 움직임
            SettingUI settingUI = FindAnyObjectByType<SettingUI>();
            if (settingUI != null) settingUI.enabled = false;

            float driveTime = Time.time - runStartTime;
            float driveDistance = CarMovement.instance != null
                ? Mathf.Max(0f, CarMovement.instance.transform.position.z - runStartZ) // 차는 +Z로만 달림
                : 0f;

            EndRun(); // 이자(PayBack) 등 런 종료 보상이 여기서 지급됨 → 그 뒤에 획득액 계산

            int earnedMoney = NodeManager.Instance != null ? NodeManager.Instance.Coin - coinAtStart : 0;

            Time.timeScale = 0f;
            // 기존 패널 대신 정산표를 띄우고, 다음을 누르면 기존 패널의 SceneMoveButton으로 씬 이동
            SceneMoveButton move = panel.GetComponentInChildren<SceneMoveButton>(true);
            DriveResultManager.Instance.ShowResult(
                driveTime, driveDistance, maxSpeed * 3.6f, destroyedCount, earnedMoney, modeName,
                move != null ? move.Move : (Action)(() => panel.SetActive(true))
            );
        }

        // 런 종료 처리: 원래 게임오버(씬 6 로드)는 막고 GameOverEvent만 보냄 (정산표를 띄우기 직전에 부름)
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
