Shader "Boost Speed Lines/Soft Additive"
{
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+100" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off
        ZTest Always
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            fixed4 _Tint;
            v2f vert(appdata v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Tint;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                // Straight tapered sides and needle tips; only the silhouette edge is antialiased.
                float across = abs(i.uv.x * 2.0 - 1.0);
                float along = saturate(i.uv.y);
                float taper = saturate(min(along / 0.72, (1.0 - along) / 0.28));
                float edge = max(fwidth(across) * 0.6, 0.02);
                float shape = 1.0 - smoothstep(taper - edge, taper + edge, across);
                float ends = smoothstep(0.0, 0.015, along) * (1.0 - smoothstep(0.985, 1.0, along));
                float core = lerp(0.65, 1.0, saturate(1.0 - across / max(taper, 0.001)));
                return fixed4(i.color.rgb, i.color.a * shape * ends * core);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
