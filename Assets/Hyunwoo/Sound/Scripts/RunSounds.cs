using System.Collections;
using sungwook;
using UnityEngine;

namespace Hyunwoo.Sound
{
    // 런(한 판) 진행 소리
    //  고철 · 골드 획득 : 게임 중 재화가 늘 때(잭팟·이자 노드) / 길 위 아이템(PickupCollector)을 먹을 때
    //  자폭            : 연료가 다 떨어져 정산표가 뜨는 순간
    //  결과 숫자 집계   : 정산표 숫자가 굴러가는 동안 (숫자가 다 멈추면 꺼짐)
    // 정산표(KSM/DriveResults)와 GaugeSystem(Insik)은 그대로 두고 상태만 봄
    public class RunSounds : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;
        [SerializeField] private GaugeSystem gauge;

        [Header("정산표")]
        [Tooltip("정산표 숫자가 굴러가는 시간 (DriveResultBoard의 마지막 숫자가 2.85초에 멈춤)")]
        [SerializeField, Min(0f)] private float resultCountTime = 2.85f;
        [SerializeField, Min(0f)] private float resultCountFade = 0.2f;

        private GameAudio _audio;
        private NodeManager _nodes;
        private int _lastCoin;
        private PickupCollector _collector;

        private void Start()
        {
            if (bank == null) { enabled = false; return; }
            _audio = GameAudio.Ensure(bank);

            if (gauge == null) gauge = FindAnyObjectByType<GaugeSystem>();
            if (gauge != null) gauge.OnEmpty += OnGaugeEmpty;

            _nodes = NodeManager.Instance;
            if (_nodes != null)
            {
                _lastCoin = _nodes.Coin;
                _nodes.OnChanged += OnCoinChanged;
            }

            _collector = FindAnyObjectByType<PickupCollector>();
            if (_collector != null) _collector.Collected += OnCollected;
        }

        private void OnDestroy()
        {
            if (gauge != null) gauge.OnEmpty -= OnGaugeEmpty;
            if (_nodes != null) _nodes.OnChanged -= OnCoinChanged;
            if (_collector != null) _collector.Collected -= OnCollected;
        }

        private void OnCoinChanged()
        {
            int coin = _nodes.Coin;
            if (coin > _lastCoin) _audio.Play(bank.pickup);
            _lastCoin = coin;
        }

        private void OnCollected(string itemId, int count)
        {
            _audio.Play(bank.pickup);
        }

        private void OnGaugeEmpty()
        {
            // 정산표에서 "다음"을 누르면 이 씬이 사라지므로, 살아있는 GameAudio에서 지켜봄
            _audio.StartCoroutine(WatchResult(bank, resultCountTime, resultCountFade));
        }

        private static IEnumerator WatchResult(SoundBank bank, float countTime, float fade)
        {
            // 라스트 스퍼트를 샀으면 3초 뒤에 뜸 → 뜰 때까지 기다림
            DriveResultManager result = null;
            for (float waited = 0f; waited < 15f; waited += Time.unscaledDeltaTime)
            {
                result = FindAnyObjectByType<DriveResultManager>();
                if (result != null && result.IsShowing) break;
                yield return null;
            }

            GameAudio audio = GameAudio.Instance;
            if (audio == null || result == null || !result.IsShowing) yield break;

            audio.Play(bank.selfDestruct);
            AudioSource counting = audio.Play(bank.resultCount, 1f, 1f, SoundChannel.Ui);

            for (float t = 0f; t < countTime; t += Time.unscaledDeltaTime)
            {
                if (result == null || !result.IsShowing) break; // 다음을 눌러 먼저 닫힘
                yield return null;
            }

            audio.FadeOut(counting, fade);
        }
    }
}
