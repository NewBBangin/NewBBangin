using System.Collections;
using sungwook;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.Sound
{
    public class RunSounds : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("bank")] private SoundBank _bank;
        [SerializeField, FormerlySerializedAs("gauge")] private GaugeSystem _gauge;

        [Header("정산표")]
        [Tooltip("정산표 숫자가 굴러가는 시간 (DriveResultBoard의 마지막 숫자가 2.85초에 멈춤)")]
        [SerializeField, Min(0f), FormerlySerializedAs("resultCountTime")] private float _resultCountTime = 2.85f;
        [SerializeField, Min(0f), FormerlySerializedAs("resultCountFade")] private float _resultCountFade = 0.2f;

        private GameAudio _audio;
        private NodeManager _nodes;
        private int _lastCoin;
        private PickupCollector _collector;

        private void Start()
        {
            if (_bank == null) { enabled = false; return; }
            _audio = GameAudio.Ensure(_bank);

            if (_gauge == null) _gauge = FindAnyObjectByType<GaugeSystem>();
            if (_gauge != null) _gauge.OnEmpty += OnGaugeEmpty;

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
            if (_gauge != null) _gauge.OnEmpty -= OnGaugeEmpty;
            if (_nodes != null) _nodes.OnChanged -= OnCoinChanged;
            if (_collector != null) _collector.Collected -= OnCollected;
        }

        private void OnCoinChanged()
        {
            int coin = _nodes.Coin;
            if (coin > _lastCoin) _audio.Play(_bank.pickup);
            _lastCoin = coin;
        }

        private void OnCollected(string itemId, int count)
        {
            _audio.Play(_bank.pickup);
        }

        private void OnGaugeEmpty()
        {
            _audio.StartCoroutine(WatchResult(_bank, _resultCountTime, _resultCountFade));
        }

        private static IEnumerator WatchResult(SoundBank bank, float countTime, float fade)
        {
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
                if (result == null || !result.IsShowing) break;
                yield return null;
            }

            audio.FadeOut(counting, fade);
        }
    }
}
