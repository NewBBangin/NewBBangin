using sungwook;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.Sound
{
    public class StageMusic : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("bank")] private SoundBank _bank;

        [Tooltip("켜면 스테이지에 따라 바이옴 BGM을 바꿈 (게임 씬). 끄면 타이틀 BGM (스킬트리 씬)")]
        [SerializeField, FormerlySerializedAs("followStage")] private bool _followStage = true;

        private GameAudio _audio;
        private ChunkManager _manager;
        private Locations _location = Locations.End;
        private LoopVoice _trainRide;
        private bool _fallbackPlayed;

        private void Start()
        {
            if (_bank == null) { enabled = false; return; }

            _audio = GameAudio.Ensure(_bank);

            if (!_followStage)
            {
                _audio.PlayMusic(_bank.titleBgm);
                return;
            }

            _trainRide = new LoopVoice(transform, "TrainRide Loop", _bank.trainRideLoop, _bank.sfxGroup);
        }

        private void Update()
        {
            if (!_followStage || _audio == null) return;

            if (_manager == null) Subscribe();

            if (!_fallbackPlayed && _manager != null && _manager.IsSetup && _manager.CurrentStage == null)
            {
                _fallbackPlayed = true;
                _audio.PlayMusic(_bank.cityBgm);
            }

            bool inSubway = _location == Locations.Subway && Time.timeScale > 0f;
            _trainRide?.Tick(inSubway ? 1f : 0f, 1f, 2f, 1f, Time.unscaledDeltaTime);
        }

        private void OnDisable()
        {
            if (_manager != null) _manager.StageChanged -= OnStageChanged;
            _manager = null;
        }

        private void Subscribe()
        {
            _manager = ChunkManager.Instance;
            if (_manager == null) return;

            _manager.StageChanged += OnStageChanged;
            OnStageChanged(_manager.CurrentStage);
        }

        private void OnStageChanged(StageDataSO stage)
        {
            if (stage == null || stage.location == _location) return;

            _location = stage.location;
            _audio.PlayMusic(CueFor(_location));

            if (_location == Locations.Subway) _audio.Play(_bank.subwayEntry);
        }

        private SoundCue CueFor(Locations location)
        {
            return location switch
            {
                Locations.Desert => _bank.westernBgm,
                Locations.Market => _bank.marketBgm,
                Locations.Subway => _bank.subwayBgm,
                _                => _bank.cityBgm,
            };
        }
    }
}
