using System.Collections.Generic;
using AJH.Scripts;
using Hyunwoo.MakeSkill;
using Hyunwoo.MinigunTurret;
using UnityEngine;

namespace Hyunwoo.Sound
{
    // 특수 스킬 소리 (스킬 스크립트들은 그대로 두고 상태만 보고 냄)
    //  부스터 지속 : CarMovement.IsBoosting 동안 루프 (Shift 부스터 + 이상한 부스터 노드)
    //  톱날 회전   : 톱날(GearRotor)이 켜져 있는 동안 루프
    //  미니건 연사 : MinigunFlashRelay가 발사를 감지할 때마다
    //  TNT 폭발    : 새 TNTExplosion(AJH)이 생길 때마다 (TNTExplosion은 생기자마자 Init에서 터짐)
    public class SkillSounds : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;

        private GameAudio _audio;
        private LoopVoice _booster;
        private LoopVoice _saw;
        private GearRotor[] _rotors;
        private float _nextRotorSearch;
        private MinigunFlashRelay[] _relays = System.Array.Empty<MinigunFlashRelay>();
        private readonly HashSet<int> _knownTnt = new();
        private readonly HashSet<int> _currentTnt = new();

        private void Start()
        {
            if (bank == null) { enabled = false; return; }

            _audio = GameAudio.Ensure(bank);
            _booster = new LoopVoice(transform, "Booster Loop", bank.boosterLoop, bank.sfxGroup);
            _saw = new LoopVoice(transform, "Saw Loop", bank.sawLoop, bank.sfxGroup);

            // 미니건은 해금 안 됐으면 꺼져 있음 → 꺼진 것도 찾아서 구독 (꺼져 있으면 발사도 안 함)
            _relays = FindObjectsByType<MinigunFlashRelay>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (MinigunFlashRelay relay in _relays) relay.Fired += OnMinigunFired;

            foreach (TNTExplosion tnt in FindObjectsByType<TNTExplosion>(FindObjectsSortMode.None))
                _knownTnt.Add(tnt.GetInstanceID());
        }

        private void OnDestroy()
        {
            foreach (MinigunFlashRelay relay in _relays)
                if (relay != null) relay.Fired -= OnMinigunFired;
        }

        private void Update()
        {
            if (_audio == null) return;

            float dt = Time.unscaledDeltaTime;
            bool running = Time.timeScale > 0f;
            CarMovement car = CarMovement.instance;

            bool boosting = running && car != null && car.IsBoosting;
            _booster.Tick(boosting ? 1f : 0f, 1f, 0.1f, 0.35f, dt);

            _saw.Tick(running && SawSpinning() ? 1f : 0f, 1f, 0.25f, 0.25f, dt);
        }

        private void LateUpdate()
        {
            if (_audio == null) return;

            // TNT는 생긴 프레임에 바로 터지므로 매 프레임 새로 생긴 것만 찾음 (없어진 건 목록에서 뺌)
            _currentTnt.Clear();
            foreach (TNTExplosion tnt in FindObjectsByType<TNTExplosion>(FindObjectsSortMode.None))
            {
                int id = tnt.GetInstanceID();
                _currentTnt.Add(id);
                if (!_knownTnt.Contains(id)) _audio.Play(bank.tntExplosion);
            }

            _knownTnt.Clear();
            _knownTnt.UnionWith(_currentTnt);
        }

        private bool SawSpinning()
        {
            if (_rotors == null || Time.unscaledTime >= _nextRotorSearch && _rotors.Length == 0)
            {
                _rotors = FindObjectsByType<GearRotor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                _nextRotorSearch = Time.unscaledTime + 2f;
            }

            foreach (GearRotor rotor in _rotors)
                if (rotor != null && rotor.isActiveAndEnabled) return true;
            return false;
        }

        private void OnMinigunFired()
        {
            _audio.Play(bank.minigunShot);
        }
    }
}
