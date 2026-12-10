Shader "Truck Wheel FX/Soft Dust"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Grit ("Grit Shape", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _Grit;
            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = v.uv;
                return o;
            }
            float puff(float2 p, float2 center, float radius)
            {
                float distance = length(p - center) / radius;
                return 1.0 - smoothstep(0.35, 1.0, distance);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float shape = puff(p, float2(-0.28, -0.10), 0.66);
                shape = max(shape, puff(p, float2(0.25, -0.14), 0.60));
                shape = max(shape, puff(p, float2(-0.05, 0.26), 0.58));
                shape = max(shape, puff(p, float2(0.35, 0.24), 0.42));
                float mottling = 0.91 + 0.05 * sin(p.x * 17.0 + sin(p.y * 13.0)) + 0.04 * sin(p.y * 23.0 + p.x * 9.0);
                float grit = 1.0 - smoothstep(0.35, 0.72, abs(p.x) + abs(p.y) * 1.15);
                float alpha = lerp(shape * mottling, grit, _Grit) * i.color.a;
                float light = lerp(0.90 + 0.10 * saturate(i.uv.y), 1.0, _Grit);
                return fixed4(i.color.rgb * light, alpha);
            }
            ENDCG
        }
    }
}
