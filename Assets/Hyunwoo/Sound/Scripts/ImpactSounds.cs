using System;
using System.Collections.Generic;
using Hyunwoo.Zombies;
using sungwook;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.Sound
{
    public class ImpactSounds : MonoBehaviour
    {
        public enum ImpactKind { None, StreetProps, Wreck, Wood, DryProps, WallBreak, FareGate }

        [Serializable]
        public struct NameRule
        {
            [Tooltip("장애물 이름에 이 글자가 들어 있으면")]
            public string keyword;
            public ImpactKind kind;

            public NameRule(string keyword, ImpactKind kind)
            {
                this.keyword = keyword;
                this.kind = kind;
            }
        }

        [SerializeField, FormerlySerializedAs("bank")] private SoundBank _bank;

        [Header("차 충돌")]
        [Tooltip("이 종류의 장애물에 부딪히면 강충돌 (나머지는 약충돌)")]
        [SerializeField, FormerlySerializedAs("heavyKinds")] private ImpactKind[] _heavyKinds = { ImpactKind.Wreck, ImpactKind.WallBreak };
        [Tooltip("부스터 중에 부딪히면 무엇이든 강충돌 (좀비 빼고). 이상한 부스터 노드가 있으면 거의 항상 부스터라 기본은 끔")]
        [SerializeField, FormerlySerializedAs("heavyWhileBoosting")] private bool _heavyWhileBoosting;

        [Header("콤보 증가음")]
        [SerializeField, Min(0f), FormerlySerializedAs("comboPitchStep")] private float _comboPitchStep = 0.03f;
        [SerializeField, Min(1f), FormerlySerializedAs("comboPitchMax")] private float _comboPitchMax = 1.9f;

        [Header("좀비")]
        [Tooltip("맞고 나서 떨어지는 소리까지 (KillObject가 1초 뒤에 떨어뜨림)")]
        [SerializeField, FormerlySerializedAs("zombieLandingDelay")] private Vector2 _zombieLandingDelay = new(0.85f, 1.15f);

        [Header("마트")]
        [Tooltip("이름이 이걸로 시작하는 장애물을 치면 바코드 삑")]
        [SerializeField, FormerlySerializedAs("scannerPrefixes")] private string[] _scannerPrefixes = { "Mkt_" };

        [Header("장애물 이름 → 소리 (위에서부터 처음 맞는 것)")]
        [SerializeField, FormerlySerializedAs("rules")] private NameRule[] _rules =
        {
            new("PhoneBooth", ImpactKind.WallBreak),
            new("ConcreteBarrier", ImpactKind.WallBreak),
            new("BufferStop", ImpactKind.WallBreak),
            new("Outhouse", ImpactKind.WallBreak),
            new("Taxi", ImpactKind.Wreck),
            new("PoliceCar", ImpactKind.Wreck),
            new("Van", ImpactKind.Wreck),
            new("VendingMachine", ImpactKind.Wreck),
            new("Fridge", ImpactKind.Wreck),
            new("Turnstile", ImpactKind.FareGate),
            new("HayBales", ImpactKind.DryProps),
            new("Cactus", ImpactKind.DryProps),
            new("Tumbleweed", ImpactKind.DryProps),
            new("BoxTower", ImpactKind.DryProps),
            new("CartonPallet", ImpactKind.DryProps),
            new("FlatPacks", ImpactKind.DryProps),
            new("PottedPlant", ImpactKind.DryProps),
            new("Bed", ImpactKind.DryProps),
            new("Sofa", ImpactKind.DryProps),
            new("Armchair", ImpactKind.DryProps),
            new("Suitcases", ImpactKind.DryProps),
            new("GarbagePile", ImpactKind.DryProps),
            new("TrashPile", ImpactKind.DryProps),
            new("West_Safe", ImpactKind.StreetProps),
            new("West_", ImpactKind.Wood),
            new("Bookcase", ImpactKind.Wood),
            new("Wardrobe", ImpactKind.Wood),
            new("DiningSet", ImpactKind.Wood),
            new("Bench", ImpactKind.Wood),
            new("City_", ImpactKind.StreetProps),
            new("Sub_", ImpactKind.StreetProps),
            new("Mkt_", ImpactKind.StreetProps),
        };

        private GameAudio _audio;
        private CarMovement _car;
        private CarCollisionRelay _relay;
        private readonly HashSet<int> _hitByCar = new();
        private int _framePlays;
        private int _frame;

        private void Start()
        {
            if (_bank == null) { enabled = false; return; }
            _audio = GameAudio.Ensure(_bank);
        }

        private void OnEnable()
        {
            ComboSystem.ObjectHit += OnObjectHit;
        }

        private void OnDisable()
        {
            ComboSystem.ObjectHit -= OnObjectHit;
            if (_relay != null) _relay.Hit -= OnCarCollision;
            _relay = null;
            _car = null;
        }

        private void Update()
        {
            if (_car == CarMovement.instance) return;

            if (_relay != null) _relay.Hit -= OnCarCollision;
            _relay = null;
            _car = CarMovement.instance;
            if (_car == null) return;

            Rigidbody body = _car.GetComponentInParent<Rigidbody>();
            if (body == null) return;
            if (!body.TryGetComponent(out _relay)) _relay = body.gameObject.AddComponent<CarCollisionRelay>();
            _relay.Hit += OnCarCollision;
        }

        private void OnCarCollision(Collision collision)
        {
            if (_audio == null || collision.rigidbody == null) return;

            GameObject target = ObstacleRoot(collision.rigidbody.gameObject);
            if (target == null) return;
            if (_hitByCar.Count > 4000) _hitByCar.Clear();
            if (!_hitByCar.Add(target.GetInstanceID())) return;

            bool zombie = IsZombie(target);
            ImpactKind kind = zombie ? ImpactKind.None : KindOf(target.name);
            bool heavy = Array.IndexOf(_heavyKinds, kind) >= 0
                         || _heavyWhileBoosting && !zombie && _car != null && _car.IsBoosting;
            _audio.Play(heavy ? _bank.heavyHit : _bank.lightHit, zombie ? 0.6f : 1f);
        }

        private static GameObject ObstacleRoot(GameObject hit)
        {
            BreakableObject breakable = hit.GetComponentInParent<BreakableObject>();
            if (breakable != null) return breakable.gameObject;
            KillObject kill = hit.GetComponentInParent<KillObject>();
            return kill != null ? kill.gameObject : null;
        }

        private static bool IsZombie(GameObject target)
        {
            return target.GetComponentInParent<ZombieWalker>() != null || target.name.StartsWith("Zmb_", StringComparison.Ordinal);
        }

        private void OnObjectHit(GameObject target)
        {
            if (_audio == null || target == null) return;

            if (_frame != Time.frameCount) { _frame = Time.frameCount; _framePlays = 0; }
            bool allowLayer = _framePlays++ < 3;

            int combo = ComboSystem.Instance != null ? ComboSystem.Instance.ComboCount : 1;
            float comboPitch = Mathf.Min(_comboPitchMax, 1f + Mathf.Max(0, combo - 1) * _comboPitchStep);
            _audio.Play(_bank.comboUp, 1f, comboPitch);

            if (!allowLayer) return;

            if (IsZombie(target))
            {
                _audio.Play(_bank.zombieScream);
                _audio.PlayDelayed(_bank.zombieLanding, UnityEngine.Random.Range(_zombieLandingDelay.x, _zombieLandingDelay.y));
                return;
            }

            string objectName = target.name;
            _audio.Play(CueFor(KindOf(objectName)));

            if (IsScannerTarget(objectName)) _audio.Play(_bank.checkoutScanner);
        }

        private ImpactKind KindOf(string objectName)
        {
            foreach (NameRule rule in _rules)
                if (!string.IsNullOrEmpty(rule.keyword) && objectName.Contains(rule.keyword, StringComparison.Ordinal))
                    return rule.kind;

            StageDataSO stage = ChunkManager.Instance != null ? ChunkManager.Instance.CurrentStage : null;
            return stage != null && stage.location == Locations.Desert ? ImpactKind.Wood : ImpactKind.StreetProps;
        }

        private bool IsScannerTarget(string objectName)
        {
            foreach (string prefix in _scannerPrefixes)
                if (!string.IsNullOrEmpty(prefix) && objectName.StartsWith(prefix, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private SoundCue CueFor(ImpactKind kind)
        {
            return kind switch
            {
                ImpactKind.StreetProps => _bank.streetProps,
                ImpactKind.Wreck       => _bank.wreck,
                ImpactKind.Wood        => _bank.wood,
                ImpactKind.DryProps    => _bank.dryProps,
                ImpactKind.WallBreak   => _bank.wallBreak,
                ImpactKind.FareGate    => _bank.fareGate,
                _                      => null,
            };
        }
    }
}
