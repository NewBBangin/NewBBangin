using System;
using System.Collections.Generic;
using Hyunwoo.Zombies;
using sungwook;
using UnityEngine;

namespace Hyunwoo.Sound
{
    // 부딪히고 부서지는 소리 (ComboSystem·CarCollision은 그대로 두고 이벤트만 받음)
    //  ① 차가 장애물에 부딪힘 (차 루트에 CarCollisionRelay를 붙여서 받음, 장애물 하나당 한 번)
    //     → 약충돌 / 강충돌 (차량·벽처럼 큰 장애물, 또는 부스터 중이면 강충돌)
    //  ② 오브젝트가 처음 맞음 (ComboSystem.ObjectHit: 차·TNT·톱날·미니건 무엇이든)
    //     → 장애물 종류(프리팹 이름)에 맞는 바이옴 소리 + 콤보 증가음(콤보가 오를수록 피치 ↑)
    //     → 좀비면 비명 + 잠시 뒤 떨어지는 소리, 마트 물건이면 바코드 삑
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

        [SerializeField] private SoundBank bank;

        [Header("차 충돌")]
        [Tooltip("이 종류의 장애물에 부딪히면 강충돌 (나머지는 약충돌)")]
        [SerializeField] private ImpactKind[] heavyKinds = { ImpactKind.Wreck, ImpactKind.WallBreak };
        [Tooltip("부스터 중에 부딪히면 무엇이든 강충돌 (좀비 빼고). 이상한 부스터 노드가 있으면 거의 항상 부스터라 기본은 끔")]
        [SerializeField] private bool heavyWhileBoosting;

        [Header("콤보 증가음")]
        [SerializeField, Min(0f)] private float comboPitchStep = 0.03f;
        [SerializeField, Min(1f)] private float comboPitchMax = 1.9f;

        [Header("좀비")]
        [Tooltip("맞고 나서 떨어지는 소리까지 (KillObject가 1초 뒤에 떨어뜨림)")]
        [SerializeField] private Vector2 zombieLandingDelay = new(0.85f, 1.15f);

        [Header("마트")]
        [Tooltip("이름이 이걸로 시작하는 장애물을 치면 바코드 삑")]
        [SerializeField] private string[] scannerPrefixes = { "Mkt_" };

        [Header("장애물 이름 → 소리 (위에서부터 처음 맞는 것)")]
        [SerializeField] private NameRule[] rules =
        {
            // 건물 벽 뚫림: 건물·콘크리트 벽 같은 큰 구조물
            new("PhoneBooth", ImpactKind.WallBreak),
            new("ConcreteBarrier", ImpactKind.WallBreak),
            new("BufferStop", ImpactKind.WallBreak),
            new("Outhouse", ImpactKind.WallBreak),
            // 버려진 차량
            new("Taxi", ImpactKind.Wreck),
            new("PoliceCar", ImpactKind.Wreck),
            new("Van", ImpactKind.Wreck),
            new("VendingMachine", ImpactKind.Wreck),
            new("Fridge", ImpactKind.Wreck),
            // 개찰구
            new("Turnstile", ImpactKind.FareGate),
            // 건초 · 선인장 (+ 마트 종이상자·화분처럼 푹신한 것)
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
            // 금속 소품은 도시 소품 소리
            new("West_Safe", ImpactKind.StreetProps),
            // 나무 울타리 · 술통 (서부는 거의 나무, 마트 가구)
            new("West_", ImpactKind.Wood),
            new("Bookcase", ImpactKind.Wood),
            new("Wardrobe", ImpactKind.Wood),
            new("DiningSet", ImpactKind.Wood),
            new("Bench", ImpactKind.Wood),
            // 나머지 도시·지하철·마트 소품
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
            if (bank == null) { enabled = false; return; }
            _audio = GameAudio.Ensure(bank);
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
            // 차는 씬마다 새로 생겨서 instance가 바뀔 수 있음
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

            // 장애물(BreakableObject / KillObject) 루트 하나당 한 번만. 파편 같은 건 무시
            GameObject target = ObstacleRoot(collision.rigidbody.gameObject);
            if (target == null) return;
            if (_hitByCar.Count > 4000) _hitByCar.Clear();
            if (!_hitByCar.Add(target.GetInstanceID())) return;

            bool zombie = IsZombie(target);
            ImpactKind kind = zombie ? ImpactKind.None : KindOf(target.name);
            bool heavy = Array.IndexOf(heavyKinds, kind) >= 0
                         || heavyWhileBoosting && !zombie && _car != null && _car.IsBoosting;
            _audio.Play(heavy ? bank.heavyHit : bank.lightHit, zombie ? 0.6f : 1f);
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

            // TNT 한 방에 여러 개가 맞아도 한 프레임에 소리는 몇 개만
            if (_frame != Time.frameCount) { _frame = Time.frameCount; _framePlays = 0; }
            bool allowLayer = _framePlays++ < 3;

            int combo = ComboSystem.Instance != null ? ComboSystem.Instance.ComboCount : 1;
            float comboPitch = Mathf.Min(comboPitchMax, 1f + Mathf.Max(0, combo - 1) * comboPitchStep);
            _audio.Play(bank.comboUp, 1f, comboPitch);

            if (!allowLayer) return;

            if (IsZombie(target))
            {
                _audio.Play(bank.zombieScream);
                _audio.PlayDelayed(bank.zombieLanding, UnityEngine.Random.Range(zombieLandingDelay.x, zombieLandingDelay.y));
                return;
            }

            string objectName = target.name;
            _audio.Play(CueFor(KindOf(objectName)));

            if (IsScannerTarget(objectName)) _audio.Play(bank.checkoutScanner);
        }

        private ImpactKind KindOf(string objectName)
        {
            foreach (NameRule rule in rules)
                if (!string.IsNullOrEmpty(rule.keyword) && objectName.Contains(rule.keyword, StringComparison.Ordinal))
                    return rule.kind;

            // 이름으로 모르면 지금 스테이지 기준
            StageDataSO stage = ChunkManager.Instance != null ? ChunkManager.Instance.CurrentStage : null;
            return stage != null && stage.location == Locations.Desert ? ImpactKind.Wood : ImpactKind.StreetProps;
        }

        private bool IsScannerTarget(string objectName)
        {
            foreach (string prefix in scannerPrefixes)
                if (!string.IsNullOrEmpty(prefix) && objectName.StartsWith(prefix, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private SoundCue CueFor(ImpactKind kind)
        {
            return kind switch
            {
                ImpactKind.StreetProps => bank.streetProps,
                ImpactKind.Wreck       => bank.wreck,
                ImpactKind.Wood        => bank.wood,
                ImpactKind.DryProps    => bank.dryProps,
                ImpactKind.WallBreak   => bank.wallBreak,
                ImpactKind.FareGate    => bank.fareGate,
                _                      => null,
            };
        }
    }
}
