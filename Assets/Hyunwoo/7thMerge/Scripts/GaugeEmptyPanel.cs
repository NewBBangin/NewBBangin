using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo._7thMerge
{
    public class GaugeEmptyPanel : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("gauge")] private GaugeSystem _gauge;
        [SerializeField, FormerlySerializedAs("panel")] private GameObject _panel;

        private const float BlockGameOverDelay = 60f * 60f * 24f;

        [SerializeField, FormerlySerializedAs("modeName")] private string _modeName = "일반";

        private bool _runEnded;
        private bool _resultShown;
        private Coroutine _pendingResult;

        private float _runStartTime;
        private float _runStartZ;
        private float _maxSpeed;
        private int _destroyedCount;
        private int _coinAtStart;

        private void Awake()
        {
            _panel.SetActive(false);
        }

        private void Start()
        {
            _runStartTime = Time.time;
            if (CarMovement.instance != null) _runStartZ = CarMovement.instance.transform.position.z;
            if (NodeManager.Instance != null) _coinAtStart = NodeManager.Instance.Coin;
        }

        private void OnEnable()
        {
            if (_gauge != null) _gauge.OnEmpty += HandleEmpty;
            ComboSystem.ObjectHit += CountDestroyed;
        }

        private void OnDisable()
        {
            if (_gauge != null) _gauge.OnEmpty -= HandleEmpty;
            ComboSystem.ObjectHit -= CountDestroyed;
        }

        private void FixedUpdate()
        {
            if (_runEnded || CarMovement.instance == null) return;
            _maxSpeed = Mathf.Max(_maxSpeed, CarMovement.instance.CurrentSpeed);
        }

        private void CountDestroyed(GameObject target)
        {
            if (!_runEnded) _destroyedCount++;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void HandleEmpty()
        {
            float delay = _gauge.gameOverDelay;
            _gauge.gameOverDelay = BlockGameOverDelay;
            if (!_resultShown) _pendingResult = StartCoroutine(ShowAfter(delay));
        }

        private IEnumerator ShowAfter(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            _pendingResult = null;
            ShowResult();
        }

        public void ShowResultNow()
        {
            if (_pendingResult != null)
            {
                StopCoroutine(_pendingResult);
                _pendingResult = null;
            }
            ShowResult();
        }

        private void ShowResult()
        {
            if (_resultShown) return;
            _resultShown = true;

            SettingUI settingUI = FindAnyObjectByType<SettingUI>();
            if (settingUI != null) settingUI.enabled = false;

            float driveTime = Time.time - _runStartTime;
            float driveDistance = CarMovement.instance != null
                ? Mathf.Max(0f, CarMovement.instance.transform.position.z - _runStartZ)
                : 0f;

            EndRun();

            int earnedMoney = NodeManager.Instance != null ? NodeManager.Instance.Coin - _coinAtStart : 0;

            Time.timeScale = 0f;
            SceneMoveButton move = _panel.GetComponentInChildren<SceneMoveButton>(true);
            DriveResultManager.Instance.ShowResult(
                driveTime, driveDistance, _maxSpeed * 3.6f, _destroyedCount, earnedMoney, _modeName,
                move != null ? move.Move : (Action)(() => _panel.SetActive(true))
            );
        }

        public void EndRun()
        {
            if (_runEnded || _gauge == null) return;
            _runEnded = true;

            _gauge.CancelInvoke("GameOver");
            RaiseGameOverEvent();
        }

        private void RaiseGameOverEvent()
        {
            FieldInfo field = typeof(GaugeSystem).GetField("GameOverEvent", BindingFlags.Instance | BindingFlags.NonPublic);
            (field?.GetValue(_gauge) as Action)?.Invoke();
        }
    }
}
