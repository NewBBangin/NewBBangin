using sungwook;
using UnityEngine;

namespace Hyunwoo.Sound
{
    // BGM 담당
    //  게임 씬: 스테이지(ChunkManager.StageChanged)가 바뀌면 바이옴 BGM으로 크로스페이드
    //           도시 → 아포칼립스 도시 / 서부 → 서부 사막 / 마트 → 마트 실내(랜덤) / 지하철 → 지하철역
    //           지하철에 들어가면 "지하철 진입" 한 번 + 지하철에 있는 동안 "열차 내부 주행" 루프
    //  스킬트리 씬: followStage를 끄면 타이틀 · 메인 메뉴 BGM
    public class StageMusic : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;

        [Tooltip("켜면 스테이지에 따라 바이옴 BGM을 바꿈 (게임 씬). 끄면 타이틀 BGM (스킬트리 씬)")]
        [SerializeField] private bool followStage = true;

        private GameAudio _audio;
        private ChunkManager _manager;
        private Locations _location = Locations.End;
        private LoopVoice _trainRide;
        private bool _fallbackPlayed;

        private void Start()
        {
            if (bank == null) { enabled = false; return; }

            _audio = GameAudio.Ensure(bank);

            if (!followStage)
            {
                _audio.PlayMusic(bank.titleBgm);
                return;
            }

            _trainRide = new LoopVoice(transform, "TrainRide Loop", bank.trainRideLoop, bank.sfxGroup);
        }

        private void Update()
        {
            if (!followStage || _audio == null) return;

            if (_manager == null) Subscribe();

            // 스테이지를 안 쓰는 맵이면 도시 BGM
            if (!_fallbackPlayed && _manager != null && _manager.IsSetup && _manager.CurrentStage == null)
            {
                _fallbackPlayed = true;
                _audio.PlayMusic(bank.cityBgm);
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
            if (stage == null || stage.location == _location) return; // null은 ChunkManager가 꺼질 때

            _location = stage.location;
            _audio.PlayMusic(CueFor(_location));

            if (_location == Locations.Subway) _audio.Play(bank.subwayEntry);
        }

        private SoundCue CueFor(Locations location)
        {
            return location switch
            {
                Locations.Desert => bank.westernBgm,
                Locations.Market => bank.marketBgm,
                Locations.Subway => bank.subwayBgm,
                _                => bank.cityBgm,
            };
        }
    }
}
