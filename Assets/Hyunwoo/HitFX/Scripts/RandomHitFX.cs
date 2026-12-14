using System;
using System.Collections.Generic;
using GGW.Codes;
using UnityEngine;
using Random = UnityEngine.Random;
using UnityEngine.Serialization;

namespace Hyunwoo.HitFX
{
    [DisallowMultipleComponent]
    public class RandomHitFX : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public GameObject prefab;
            [Min(0f)]   public float weight = 1f;
            [Min(0.05f)] public float scale = 1f;
        }

        public static RandomHitFX Instance { get; private set; }

        [Header("월드 이펙트 (맞은 자리에서 랜덤으로 터짐)")]
        [SerializeField, FormerlySerializedAs("worldEffects")] private Entry[] _worldEffects = Array.Empty<Entry>();
        [Tooltip("모든 월드 이펙트에 곱하는 크기. 장애물이 커서 기본 3배")]
        [SerializeField, Min(0.05f), FormerlySerializedAs("worldScale")] private float _worldScale = 3f;
        [Tooltip("이펙트를 카메라 쪽으로 당겨서 장애물 메쉬에 묻히지 않게 하는 거리(m)")]
        [SerializeField, Min(0f), FormerlySerializedAs("pullTowardCamera")] private float _pullTowardCamera = 2f;
        [SerializeField, Min(0.1f), FormerlySerializedAs("lifetime")] private float _lifetime = 2.5f;
        [Tooltip("동시에 살아있는 월드 이펙트 최대 수. 넘으면 가장 오래된 것부터 지움")]
        [SerializeField, Min(1), FormerlySerializedAs("maxAlive")] private int _maxAlive = 14;
        [Tooltip("한 번 맞을 때 월드 이펙트가 2개 겹쳐 나올 확률")]
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("doubleChance")] private float _doubleChance = 0.25f;
        [Tooltip("이펙트 프리팹에 들어있는 소리(Epic Toon FX 등)를 끔. 충돌·파괴 소리는 Hyunwoo/Sound(ImpactSounds)가 냄")]
        [SerializeField, FormerlySerializedAs("muteEffectAudio")] private bool _muteEffectAudio = true;

        [Header("화면 이펙트 (GGW Feels: 글자 팝 + 카메라 흔들림)")]
        [SerializeField, FormerlySerializedAs("screenFeels")] private RandomHitParticle _screenFeels;
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("screenChance")] private float _screenChance = 0.75f;
        [Tooltip("화면 이펙트 최소 간격(초). 연속으로 많이 맞아도 화면이 글자로 덮이지 않게")]
        [SerializeField, Min(0f), FormerlySerializedAs("screenCooldown")] private float _screenCooldown = 0.35f;

        private readonly Queue<(GameObject go, float dieAt)> _alive = new();
        private float _nextScreenTime;
        private Camera _cam;

        private void Awake()
        {
            Instance = this;
            if (_screenFeels == null) _screenFeels = FindAnyObjectByType<RandomHitParticle>();
        }

        private void OnEnable()  => ComboSystem.ObjectHit += OnObjectHit;
        private void OnDisable() => ComboSystem.ObjectHit -= OnObjectHit;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            while (_alive.Count > 0 && (_alive.Peek().go == null || _alive.Peek().dieAt <= Time.time))
            {
                var (go, _) = _alive.Dequeue();
                if (go != null) Destroy(go);
            }
        }

        private void OnObjectHit(GameObject target)
        {
            if (target == null) return;
            Vector3 from = CarMovement.instance != null ? CarMovement.instance.transform.position : target.transform.position;
            Vector3 point = HitPoint(target, from, out Vector3 dir);
            Play(point, dir);
        }

        public void Play(Vector3 point, Vector3 direction)
        {
            SpawnWorldEffect(point, direction);
            if (Random.value < _doubleChance)
                SpawnWorldEffect(point + Random.insideUnitSphere * 1.5f, direction);

            PlayScreenFeel();
        }

        private void SpawnWorldEffect(Vector3 point, Vector3 direction)
        {
            Entry entry = PickEntry();
            if (entry == null) return;

            while (_alive.Count >= _maxAlive)
            {
                var (old, _) = _alive.Dequeue();
                if (old != null) Destroy(old);
            }

            Quaternion rot = direction.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(direction.normalized, Vector3.up)
                : Quaternion.identity;
            GameObject fx = Instantiate(entry.prefab, point, rot);
            fx.transform.localScale = entry.prefab.transform.localScale * (_worldScale * entry.scale);

            if (_muteEffectAudio)
            {
                foreach (AudioSource source in fx.GetComponentsInChildren<AudioSource>(true))
                {
                    source.Stop();
                    source.enabled = false;
                }
            }

            foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.stopAction  = ParticleSystemStopAction.None;
            }
            if (fx.TryGetComponent(out ParticleSystem root) && !root.isPlaying) root.Play(true);

            _alive.Enqueue((fx, Time.time + _lifetime));
        }

        private void PlayScreenFeel()
        {
            if (_screenFeels == null || Time.time < _nextScreenTime || Random.value > _screenChance) return;
            _nextScreenTime = Time.time + _screenCooldown;
            _screenFeels.PlayingParticles();
        }

        private Entry PickEntry()
        {
            float total = 0f;
            foreach (Entry e in _worldEffects)
                if (e != null && e.prefab != null) total += e.weight;
            if (total <= 0f) return null;

            float r = Random.value * total;
            foreach (Entry e in _worldEffects)
            {
                if (e == null || e.prefab == null) continue;
                r -= e.weight;
                if (r <= 0f) return e;
            }
            return null;
        }

        private Vector3 HitPoint(GameObject target, Vector3 from, out Vector3 dir)
        {
            Bounds b = default;
            bool any = false;
            foreach (Collider c in target.GetComponentsInChildren<Collider>())
            {
                if (!any) { b = c.bounds; any = true; }
                else b.Encapsulate(c.bounds);
            }
            if (!any) b = new Bounds(target.transform.position, Vector3.one);

            dir = b.center - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            dir = (dir.normalized + Vector3.up * 0.35f).normalized;

            Vector3 point = b.ClosestPoint(from);
            point.y = Mathf.Clamp(b.center.y, b.min.y + 0.5f, b.max.y);

            if (_cam == null) _cam = Camera.main;
            if (_cam != null && _pullTowardCamera > 0f)
                point = Vector3.MoveTowards(point, _cam.transform.position, _pullTowardCamera);
            return point;
        }
    }
}
