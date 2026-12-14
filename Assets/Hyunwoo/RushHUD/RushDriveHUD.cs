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

        public void SetDrive(float speedKmh, float totalMeters, float charge01, bool isBoosting, float steering = 0f)
        {
            _playPreview = false;
            _kmh = Mathf.Clamp(speedKmh, 0f, 999f);
            _meters = Mathf.FloorToInt(Mathf.Clamp(totalMeters, 0f, 999999f));
            _percent = charge01 >= 1f ? 100 : Mathf.FloorToInt(Mathf.Clamp01(charge01) * 100f);
            _firing = isBoosting;
            _turn = Mathf.Clamp(steering, -1f, 1f);
            SetVerticesDirty();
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
            if (_kmh == 0f && _biomeTime > _biomeSeconds && !_firing && _heat <= 0f) return;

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
                turn = _turn
            };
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
            Color32 tint = color;
            byte opacity = tint.a;

            foreach (Quad q in _geometry.Quads)
            {
                Tile tile = _data.textures[q.tile];
                tint.a = (byte)Mathf.RoundToInt(opacity * q.alpha);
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
