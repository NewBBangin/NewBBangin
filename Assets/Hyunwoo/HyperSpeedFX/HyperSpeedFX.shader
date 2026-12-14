// 초고속 화면 효과 (HyperSpeedFX.cs가 메인 카메라에 패스로 끼워 넣음)
//  - 진행 방향(소실점)을 중심으로 화면 가장자리만 방사형으로 번지게 + 가장자리 색 번짐 + 살짝 어둡게
//  - 가운데(트럭 쪽)는 그대로 두어서 조작에 방해되지 않게
Shader "Hidden/Hyunwoo/HyperSpeedFX"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        Pass
        {
            Name "HyperSpeed"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _HS_Center;  // xy = 소실점(uv), z = 화면 가로/세로 비율
            float4 _HS_Params;  // x = 세기(0~1), y = 블러 길이, z = 안 번지는 반경, w = 번짐이 다 들어오는 폭
            float4 _HS_Params2; // x = 색 번짐, y = 가장자리 어둡게, z = 프레임 번호(노이즈)
            float4 _HS_Tint;    // 가장자리 색

            #define HS_TAPS 10

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float k = _HS_Params.x;
                float2 d = uv - _HS_Center.xy;
                float r = length(d * float2(_HS_Center.z, 1.0));
                float m = smoothstep(_HS_Params.z, _HS_Params.z + _HS_Params.w, r) * k;
                if (m <= 0.001) return src; // 가운데는 원본 그대로

                // 소실점 쪽으로 여러 번 샘플링 → 바깥으로 뻗는 줄무늬. 노이즈로 계단 무늬를 숨김
                float noise = InterleavedGradientNoise(input.positionCS.xy, (int)_HS_Params2.z);
                float spread = _HS_Params.y * m;
                float ca = _HS_Params2.x * m;
                half3 acc = 0;
                [unroll]
                for (int i = 0; i < HS_TAPS; i++)
                {
                    float t = (i + noise) / HS_TAPS;
                    float2 p = uv - d * (spread * t);
                    acc.r += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, p - d * ca).r;
                    acc.g += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, p).g;
                    acc.b += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, p + d * ca).b;
                }
                half3 col = acc / HS_TAPS;

                // 가장자리를 살짝 어둡고 차갑게 → 시야가 좁아지는 느낌
                float vig = smoothstep(0.45, 1.15, r) * _HS_Params2.y * k;
                col = lerp(col, col * _HS_Tint.rgb, saturate(vig));

                return half4(col, src.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
