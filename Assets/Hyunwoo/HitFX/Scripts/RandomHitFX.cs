using System;
using System.Collections.Generic;
using GGW.Codes;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hyunwoo.HitFX
{
    /// <summary>
    /// 오브젝트가 처음 맞을 때(차 충돌 / 톱날 / TNT 등, 콤보가 오르는 순간) 랜덤 이펙트를 띄운다.
    ///  - 월드 이펙트: 팀원들이 만들어 둔 히트 이펙트(GGW Epic Toon FX, CHO FX 등) 중 하나를 가중치 랜덤으로 맞은 자리에서 터뜨림
    ///  - 화면 이펙트: GGW의 Feels(RandomHitParticle: Crack/Crash/Boom/KaPow 글자 팝 + 카메라 흔들림)를 쿨타임/확률로 재생
    /// ComboSystem.ObjectHit 이벤트를 받으므로 같은 오브젝트에서는 한 번만 나온다.
    /// GGW / CHO 폴더의 원본 프리팹·스크립트는 수정하지 않고 참조만 한다.
    /// </summary>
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
        [SerializeField] private Entry[] worldEffects = Array.Empty<Entry>();
        [Tooltip("모든 월드 이펙트에 곱하는 크기. 장애물이 커서 기본 3배")]
        [SerializeField, Min(0.05f)] private float worldScale = 3f;
        [Tooltip("이펙트를 카메라 쪽으로 당겨서 장애물 메쉬에 묻히지 않게 하는 거리(m)")]
        [SerializeField, Min(0f)] private float pullTowardCamera = 2f;
        [SerializeField, Min(0.1f)] private float lifetime = 2.5f;
        [Tooltip("동시에 살아있는 월드 이펙트 최대 수. 넘으면 가장 오래된 것부터 지움")]
        [SerializeField, Min(1)] private int maxAlive = 14;
        [Tooltip("한 번 맞을 때 월드 이펙트가 2개 겹쳐 나올 확률")]
        [SerializeField, Range(0f, 1f)] private float doubleChance = 0.25f;
        [Tooltip("이펙트 프리팹에 들어있는 소리(Epic Toon FX 등)를 끔. 충돌·파괴 소리는 Hyunwoo/Sound(ImpactSounds)가 냄")]
        [SerializeField] private bool muteEffectAudio = true;

        [Header("화면 이펙트 (GGW Feels: 글자 팝 + 카메라 흔들림)")]
        [SerializeField] private RandomHitParticle screenFeels;
        [SerializeField, Range(0f, 1f)] private float screenChance = 0.75f;
        [Tooltip("화면 이펙트 최소 간격(초). 연속으로 많이 맞아도 화면이 글자로 덮이지 않게")]
        [SerializeField, Min(0f)] private float screenCooldown = 0.35f;

        private readonly Queue<(GameObject go, float dieAt)> alive = new();
        private float nextScreenTime;
        private Camera cam;

        private void Awake()
        {
            Instance = this;
            if (screenFeels == null) screenFeels = FindAnyObjectByType<RandomHitParticle>();
        }

        private void OnEnable()  => ComboSystem.ObjectHit += OnObjectHit;
        private void OnDisable() => ComboSystem.ObjectHit -= OnObjectHit;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            while (alive.Count > 0 && (alive.Peek().go == null || alive.Peek().dieAt <= Time.time))
            {
                var (go, _) = alive.Dequeue();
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

        /// <summary>지정한 위치에서 랜덤 히트 이펙트를 재생 (다른 스크립트에서 직접 호출해도 됨).</summary>
        public void Play(Vector3 point, Vector3 direction)
        {
            SpawnWorldEffect(point, direction);
            if (Random.value < doubleChance)
                SpawnWorldEffect(point + Random.insideUnitSphere * 1.5f, direction);

            PlayScreenFeel();
        }

        private void SpawnWorldEffect(Vector3 point, Vector3 direction)
        {
            Entry entry = PickEntry();
            if (entry == null) return;

            while (alive.Count >= maxAlive)
            {
                var (old, _) = alive.Dequeue();
                if (old != null) Destroy(old);
            }

            Quaternion rot = direction.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(direction.normalized, Vector3.up)
                : Quaternion.identity;
            GameObject fx = Instantiate(entry.prefab, point, rot);
            fx.transform.localScale = entry.prefab.transform.localScale * (worldScale * entry.scale);

            if (muteEffectAudio)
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
                main.scalingMode = ParticleSystemScalingMode.Hierarchy; // 루트 크기를 자식 파티클까지 반영
                main.stopAction  = ParticleSystemStopAction.None;       // 정리는 이 스크립트가 함
            }
            if (fx.TryGetComponent(out ParticleSystem root) && !root.isPlaying) root.Play(true);

            alive.Enqueue((fx, Time.time + lifetime));
        }

        private void PlayScreenFeel()
        {
            if (screenFeels == null || Time.time < nextScreenTime || Random.value > screenChance) return;
            nextScreenTime = Time.time + screenCooldown;
            screenFeels.PlayingParticles();
        }

        private Entry PickEntry()
        {
            float total = 0f;
            foreach (Entry e in worldEffects)
                if (e != null && e.prefab != null) total += e.weight;
            if (total <= 0f) return null;

            float r = Random.value * total;
            foreach (Entry e in worldEffects)
            {
                if (e == null || e.prefab == null) continue;
                r -= e.weight;
                if (r <= 0f) return e;
            }
            return null;
        }

        // 맞은 대상의 콜라이더 표면 중 차에 가장 가까운 점을 카메라 쪽으로 조금 당긴 위치.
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

            if (cam == null) cam = Camera.main;
            if (cam != null && pullTowardCamera > 0f)
                point = Vector3.MoveTowards(point, cam.transform.position, pullTowardCamera);
            return point;
        }
    }
}
