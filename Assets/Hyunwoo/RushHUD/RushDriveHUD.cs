using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace NewBBangin.RushHUD
{
    public enum RushBiome
    {
        CITY,
        OLDWEST,
        MART,
        SUBWAY
    }

    [RequireComponent(typeof(CanvasRenderer))]
    [AddComponentMenu("UI/NewBBangin/Rush Drive HUD")]
    [DisallowMultipleComponent]
    public sealed class RushDriveHUD : MaskableGraphic
    {
        [Header("세트")]
        [SerializeField, FormerlySerializedAs("atlas")] private Texture2D _atlas = null;
        [SerializeField, FormerlySerializedAs("layout")] private TextAsset _layout = null;

        [Header("표시할 항목")]
        [SerializeField, FormerlySerializedAs("showBiome")] private bool _showBiome = true;
        [SerializeField, FormerlySerializedAs("showSpeed")] private bool _showSpeed = true;
        [SerializeField, FormerlySerializedAs("showBoost")] private bool _showBoost = true;
        [SerializeField, FormerlySerializedAs("showDistance")] private bool _showDistance = true;

        [Header("표시 기준")]
        [SerializeField, Min(1f), FormerlySerializedAs("maxDialKmh")] private float _maxDialKmh = 240f;
        [SerializeField, Min(.3f), FormerlySerializedAs("biomeSeconds")] private float _biomeSeconds = 3.12f;
        [SerializeField, FormerlySerializedAs("previewBiome")] private RushBiome _previewBiome = RushBiome.CITY;
        [Tooltip("플레이 모드에서 충전과 가속 예시를 반복합니다. SetDrive를 호출하면 실제 값으로 바뀝니다.")]
        [SerializeField, FormerlySerializedAs("playPreview")] private bool _playPreview;

        [Header("오버차지 (100% 초과)")]
        [Tooltip("100%를 넘은 충전분을 게이지 프레임 밖으로 몇 칸에 나눠 뻗어 나가게 할지. 200%에서 전부 켜집니다.")]
        [SerializeField, Range(1, 13)] private int _overflowSegments = 5;
        [Tooltip("프레임 밖 칸 사이 간격 (1 = 기존 게이지 칸 간격). 오른쪽 UI와 겹치면 줄이세요.")]
        [SerializeField, Range(.5f, 1.5f)] private float _overflowSpacing = .9f;
        [Tooltip("프레임 밖 칸과 100% 초과 숫자에 곱해지는 색")]
        [SerializeField] private Color _overflowColor = new Color(1f, .8f, .28f, 1f);

        private readonly RushGeometry _geometry = new RushGeometry();
        private RushLayout _data;
        private TextAsset _loaded;
        private RushBiome _biome;
        private float _biomeTime = 100000f;
        private float _kmh;
        private int _meters;
        private int _percent;
        private float _turn;
        private bool _firing;
        private float _phase;
        private float _heat;
        private float _demoTime;
        private float _spill;
        private int _spillFull;
        private float _popTime = 100f;

        public override Texture mainTexture => _atlas != null ? _atlas : base.mainTexture;

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
            _demoTime = 0;
            SetAllDirty();
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            _loaded = null;
            base.OnValidate();
        }
#endif

        /// <param name="charge">1 = 부스트 한 번 분량(100%). 오버차지면 2(200%)까지 들어오고, 1을 넘은 만큼 프레임 밖으로 뻗어 나갑니다.</param>
        public void SetDrive(float speedKmh, float totalMeters, float charge, bool isBoosting, float steering = 0f)
        {
            _playPreview = false;
            _kmh = Mathf.Clamp(speedKmh, 0f, 999f);
            _meters = Mathf.FloorToInt(Mathf.Clamp(totalMeters, 0f, 999999f));
            charge = Mathf.Clamp(charge, 0f, 9.99f);
            _percent = Mathf.FloorToInt(charge * 100f + .001f);
            SetSpill(Mathf.Clamp01(charge - 1f));
            _firing = isBoosting;
            _turn = Mathf.Clamp(steering, -1f, 1f);
            SetVerticesDirty();
        }

        private void SetSpill(float spill)
        {
            int full = Mathf.FloorToInt(spill * _overflowSegments + .0001f);
            if (full > _spillFull) _popTime = 0f; // 넘친 칸 하나가 꽉 찬 순간
            _spillFull = full;
            _spill = spill;
        }

        public void EnterBiome(RushBiome biome)
        {
            _biome = biome;
            _biomeTime = 0f;
            SetVerticesDirty();
        }

        public void SetVisible(bool biome, bool speed, bool boost, bool distance)
        {
            _showBiome = biome;
            _showSpeed = speed;
            _showBoost = boost;
            _showDistance = distance;
            SetVerticesDirty();
        }

        public void ResetRun()
        {
            _biomeTime = 100000f;
            _phase = 0;
            _heat = 0;
            _demoTime = 0;
            _spillFull = 0;
            _popTime = 100f;
            SetDrive(0, 0, 0, false);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (_playPreview)
            {
                _demoTime = (_demoTime + Time.unscaledDeltaTime) % 4f;
                SetVerticesDirty();
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool popping = _popTime < RushGeometry.PopSeconds;
            _popTime = Mathf.Min(_popTime + dt, 100f);
            if (_kmh == 0f && _biomeTime > _biomeSeconds && !_firing && _heat <= 0f && !popping) return;

            _phase += _kmh * dt / 144f;
            _heat = Mathf.MoveTowards(_heat, _firing ? 1f : 0f, dt / (_firing ? .16f : .4f));
            _biomeTime += dt;
            SetVerticesDirty();
        }

        private static float Integral(float x)
        {
            if (x <= 0) return 0;
            if (x >= 1) return x - .5f;
            return x * x * x * (1f - .5f * x);
        }

        private Readout Preview(float t)
        {
            var sample = new Readout
            {
                biome = (int)_previewBiome, speed = 168, percent = 80,
                meters = 2184, entry = 1.6f, phase = .136f
            };
            if (!Application.isPlaying) return sample;

            float a = t / 1.23f;
            float b = (t - 1.35f) / .49f;
            float c = (t - 2.8f) / 1.1f;
            float meters = (78 * t + 61.5f * Integral(a) + 46.55f * Integral(b) - 73.7f * Integral(c)) / 3.6f;

            sample.entry = t;
            sample.speed = Mathf.RoundToInt(78 + 50 * RushGeometry.Ease(a) +
                           95 * RushGeometry.Ease(b) - 67 * RushGeometry.Ease(c));
            sample.percent = Mathf.RoundToInt(t < 1.35f ? 55 + 45 * RushGeometry.Ease(t / .98f)
                                   : 37 * RushGeometry.Ease((t - 2.86f) / 1.7f));
            sample.phase = .31f + meters / 40f;
            sample.heat = RushGeometry.Ease((t - 1.35f) / .16f) * (1f - RushGeometry.Ease((t - 2.8f) / .4f));
            sample.turn = .39f * Mathf.Sin(t * 1.67f + (int)_previewBiome);
            sample.meters += Mathf.FloorToInt(meters);
            return sample;
        }

        private Readout Current()
        {
            bool demo = !Application.isPlaying || _playPreview;
            Readout result = demo ? Preview(_demoTime) : new Readout
            {
                biome = (int)_biome,
                speed = Mathf.RoundToInt(_kmh),
                percent = _percent,
                meters = _meters,
                entry = _biomeTime / Mathf.Max(.3f, _biomeSeconds) * 3.12f,
                phase = _phase,
                heat = _heat,
                turn = _turn,
                spill = _spill,
                pop = _popTime
            };
            result.spillSegments = _overflowSegments;
            result.spillSpacing = _overflowSpacing;
            result.ratio = Mathf.Clamp01((demo ? result.speed : _kmh) / Mathf.Max(1f, _maxDialKmh));
            result.visible = (_showBiome ? 1 : 0) | (_showSpeed ? 2 : 0) |
                             (_showBoost ? 4 : 0) | (_showDistance ? 8 : 0);
            return result;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_atlas == null || _layout == null) return;

            if (_loaded != _layout)
            {
                _loaded = _layout;
                _data = null;
                try
                {
                    _data = JsonUtility.FromJson<RushLayout>(_layout.text);
                }
                catch (ArgumentException)
                {
                }
            }
            if (_data == null) return;

            Rect rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width / 1600f, rect.height / 900f);
            if (scale <= 0) return;
            float left = rect.center.x - 800f * scale;
            float top = rect.center.y + 450f * scale;

            _geometry.Build(_data, Current());
            Color32 plain = color;
            Color32 spilled = color * _overflowColor;
            byte opacity = plain.a;

            foreach (Quad q in _geometry.Quads)
            {
                Tile tile = _data.textures[q.tile];
                Color32 tint = q.overflow ? spilled : plain;
                tint.a = (byte)Mathf.RoundToInt(opacity * q.alpha * (q.overflow ? _overflowColor.a : 1f));
                Vector3 origin = new Vector3(left + q.x * scale, top - q.y * scale, 0f);
                Vector3 width = new Vector3(q.widthX * scale, -q.widthY * scale, 0f);
                Vector3 height = new Vector3(q.heightX * scale, -q.heightY * scale, 0f);
                int i = mesh.currentVertCount;
                mesh.AddVert(origin, tint, new Vector4(tile.u0, tile.v1, 0f, 0f));
                mesh.AddVert(origin + width, tint, new Vector4(tile.u1, tile.v1, 0f, 0f));
                mesh.AddVert(origin + width + height, tint, new Vector4(tile.u1, tile.v0, 0f, 0f));
                mesh.AddVert(origin + height, tint, new Vector4(tile.u0, tile.v0, 0f, 0f));
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i, i + 2, i + 3);
            }
        }
    }
}
