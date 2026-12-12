Shader "Truck Flash FX/Particle"
{
    Properties
    {
        [MainTexture] _MainTex ("Particle", 2D) = "white" {}
        [MainColor] _Tint ("Tint", Color) = (1,1,1,1)
        _Gain ("Light intensity", Range(0, 5)) = 1
        [Enum(Additive, 1, Alpha, 10)] _Dst ("Blend mode", Float) = 10
        [Toggle(_AXIAL)] _Axial ("Align mesh to view around local Z", Float) = 0
        _Erosion ("Cool at edges", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha [_Dst], One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_vertex _AXIAL
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Gain, _Dst, _Axial, _Erosion;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                float4 centerAge : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 uvAge : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 pos = TransformObjectToWorld(v.positionOS.xyz);
                o.color = v.color * _Tint;
                o.uvAge = float3(v.uv.xy,0);
                #if defined(_AXIAL)
                    // The mesh normals carry the forward direction. Pivot and age are
                    // explicit particle streams, so separate instances can move independently.
                    float3 axis = TransformObjectToWorldNormal(v.normalOS);
                    float3 pivot = v.centerAge.xyz;
                    float3 eye = GetWorldSpaceNormalizeViewDir(pivot);
                    float3 side = cross(axis, eye);
                    float facing = length(side);
                    float3 d = pos - pivot;
                    float axial = dot(d,axis);
                    float width = length(d - axial * axis);
                    float signY = v.uv.y > 0.5 ? 1.0 : -1.0;
                    pos = pivot + axial * axis + signY * width * side / max(0.0001, facing);
                    o.color.a *= smoothstep(0.07,0.42,facing);
                    o.uvAge.z = v.centerAge.w;
                #endif
                o.positionCS = TransformWorldToHClip(pos);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uvAge.xy);
                half heat = saturate(i.uvAge.z * _Erosion);
                tex.a *= saturate(1.0h + heat * (tex.g * 1.95h - 1.55h));
                tex.rgb *= lerp(half3(1,1,1),half3(1,.42,.09),heat);
                return half4(tex.rgb * i.color.rgb * _Gain,tex.a * i.color.a);
            }
            ENDHLSL
        }
    }
}
