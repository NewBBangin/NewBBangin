using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Hyunwoo.HyperSpeedFX
{
    // 초고속 화면 효과: 부스터로 일반 최고속도를 한참 넘을 때(종결 노드 '광속 부스터'까지 산 부스터)만 서서히 켜짐
    //  - 화면 가장자리 방사형 블러 + 색 번짐 + 가장자리 살짝 어둡게 (가운데 트럭 쪽은 깨끗하게 둠)
    //  - 카메라 미세 진동은 HyperSpeedLens(시네머신 카메라에 붙음)가 Intensity를 읽어서 처리
    //    (시야각은 부스터 때 이미 CarCameraFX 한계 115도 근처라서 더 넓히지 않음)
    // 렌더러 에셋(sungwook RetroRenderer)은 건드리지 않고, 이 스크립트가 매 프레임 메인 카메라에 패스를 끼워 넣음
    // 설치: Tools > Hyper Speed FX > Install in CarScene_Foreign
    public class HyperSpeedFX : MonoBehaviour
    {
        public static HyperSpeedFX Instance { get; private set; }

        // 0~1. 다른 효과(HyperSpeedLens 등)가 읽어 감
        public static float Intensity => Instance != null ? Instance.intensity : 0f;

        [SerializeField] private Camera targetCamera;     // 비워두면 Camera.main
        [SerializeField] private CarMovement movement;    // 비워두면 CarMovement.instance
        [SerializeField] private Shader shader;           // Hidden/Hyunwoo/HyperSpeedFX

        [Header("켜지는 속도 (일반 최고속도 상한 120 / 부스터 속도 업그레이드 전부 ≈ 204 / 광속 부스터까지 ≈ 306)")]
        [Tooltip("이 속도부터 서서히 켜짐")]
        [SerializeField] private float startSpeed = 180f;
        [Tooltip("이 속도에서 최대 세기")]
        [SerializeField] private float fullSpeed = 290f;
        [Tooltip("켜질 때 걸리는 시간(초)")]
        [SerializeField] private float riseTime = 0.45f;
        [Tooltip("꺼질 때 걸리는 시간(초). 켜질 때보다 길게 해야 부스터가 끝난 뒤 여운이 남음")]
        [SerializeField] private float fallTime = 0.9f;

        [Header("화면")]
        [Tooltip("가장자리 줄무늬(방사형 블러) 길이")]
        [Range(0f, 0.4f)] [SerializeField] private float blurLength = 0.14f;
        [Tooltip("소실점 주변에서 안 번지는 반경 (화면 높이 기준)")]
        [Range(0f, 0.8f)] [SerializeField] private float clearRadius = 0.3f;
        [Tooltip("번짐이 다 들어오기까지의 폭. 클수록 자연스럽게 퍼짐")]
        [Range(0.05f, 1f)] [SerializeField] private float feather = 0.5f;
        [Tooltip("가장자리 색 번짐 (빨강/파랑 어긋남)")]
        [Range(0f, 0.05f)] [SerializeField] private float chromatic = 0.012f;
        [Tooltip("가장자리 어둡게")]
        [Range(0f, 1f)] [SerializeField] private float vignette = 0.5f;
        [SerializeField] private Color vignetteTint = new Color(0.45f, 0.52f, 0.75f);
        [Tooltip("세기가 살짝 출렁이는 정도 (바람을 맞는 느낌)")]
        [Range(0f, 0.5f)] [SerializeField] private float flutter = 0.12f;
        [SerializeField] private float flutterSpeed = 3f;

        [Header("미리보기 (0이면 속도대로)")]
        [Range(0f, 1f)] [SerializeField] private float previewIntensity;

        private static readonly int CenterId = Shader.PropertyToID("_HS_Center");
        private static readonly int ParamsId = Shader.PropertyToID("_HS_Params");
        private static readonly int Params2Id = Shader.PropertyToID("_HS_Params2");
        private static readonly int TintId = Shader.PropertyToID("_HS_Tint");

        private Material material;
        private Pass pass;
        private float intensity;

        private void OnEnable()
        {
            Instance = this;
            if (shader == null) shader = Shader.Find("Hidden/Hyunwoo/HyperSpeedFX");
            if (shader != null && material == null)
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            pass ??= new Pass();
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            if (Instance == this) Instance = null;
            intensity = 0f;
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            pass?.Release();
        }

        private void LateUpdate()
        {
            // 정산표·설정창처럼 시간이 멈추면 화면을 깨끗하게 돌려놓음
            bool paused = Time.timeScale <= 0f;
            float dt = paused ? Time.unscaledDeltaTime : Time.deltaTime;

            float target = 0f;
            CarMovement car = movement != null ? movement : CarMovement.instance;
            if (!paused && car != null)
            {
                float s = Mathf.InverseLerp(startSpeed, fullSpeed, car.CurrentSpeed);
                target = s * s * (3f - 2f * s); // 처음과 끝을 부드럽게
            }
            if (previewIntensity > 0f) target = previewIntensity;

            float time = target > intensity ? riseTime : fallTime;
            intensity = Mathf.MoveTowards(intensity, target, dt / Mathf.Max(0.01f, time));
        }

        private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (material == null || intensity <= 0.001f) return;
            Camera main = targetCamera != null ? targetCamera : Camera.main;
            if (cam != main) return; // 씬 뷰·UI 카메라에는 안 씀

            // 소실점: 차가 달리는 방향(+Z) 먼 곳이 화면 어디에 있는지. 카메라가 기울거나 옆으로 가도 따라감
            Vector3 vp = cam.WorldToViewportPoint(cam.transform.position + Vector3.forward * 1000f);
            Vector2 center = vp.z > 0f
                ? new Vector2(Mathf.Clamp(vp.x, 0.15f, 0.85f), Mathf.Clamp(vp.y, 0.15f, 0.85f))
                : new Vector2(0.5f, 0.5f);

            float wobble = 1f + flutter * (Mathf.PerlinNoise(Time.time * flutterSpeed, 0.37f) - 0.5f) * 2f;
            material.SetVector(CenterId, new Vector4(center.x, center.y, cam.aspect, 0f));
            material.SetVector(ParamsId, new Vector4(intensity, blurLength * wobble, clearRadius, feather));
            material.SetVector(Params2Id, new Vector4(chromatic, vignette, Time.frameCount % 64, 0f));
            material.SetColor(TintId, vignetteTint);

            pass.material = material;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
        }

        // 카메라 색 버퍼를 셰이더로 한 번 거쳐서 다시 카메라 색으로 돌려놓음.
        // RetroToon 잉크 외곽선까지 그려진 뒤에 넣어야 외곽선도 같이 번져서 자연스러움
        private sealed class Pass : ScriptableRenderPass
        {
            public Material material;
            private RTHandle temp;

            public Pass()
            {
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing + 1; // RetroToon 잉크·인쇄 효과(600) 다음
                requiresIntermediateTexture = true;
            }

            public void Release()
            {
                temp?.Release();
                temp = null;
            }

#if !UNITY_6000_4_OR_NEWER
            // 이 프로젝트는 URP 호환 모드(Render Graph 끔)라서 이 경로로 그려짐
#pragma warning disable CS0618, CS0672
            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
            {
                RenderTextureDescriptor desc = renderingData.cameraData.cameraTargetDescriptor;
                desc.depthBufferBits = 0;
                desc.msaaSamples = 1;
                RenderingUtils.ReAllocateHandleIfNeeded(ref temp, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_HyperSpeedTemp");
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                if (material == null || temp == null) return;
                RTHandle color = renderingData.cameraData.renderer.cameraColorTargetHandle;
                if (color == null) return;

                CommandBuffer cmd = CommandBufferPool.Get("Hyper Speed FX");
                Blitter.BlitCameraTexture(cmd, color, temp, material, 0);
                Blitter.BlitCameraTexture(cmd, temp, color);
                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
#pragma warning restore CS0618, CS0672
#endif

            // Render Graph를 켰을 때의 경로
            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resources = frameData.Get<UniversalResourceData>();
                if (material == null || resources.isActiveTargetBackBuffer) return;

                TextureHandle source = resources.activeColorTexture;
                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.name = "_HyperSpeedColor";
                desc.clearBuffer = false;
                TextureHandle destination = renderGraph.CreateTexture(desc);

                renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0), "Hyper Speed FX");
                resources.cameraColor = destination;
            }
        }
    }
}
