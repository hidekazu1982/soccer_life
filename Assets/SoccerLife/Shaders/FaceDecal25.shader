// soccer_life: 2.5頭身キャラの顔パーツ（目・眉・口）を頭の上に貼るシェーダー（Built-in RP）
// アトラスの青キー＝虹彩（_EyeColor に置換）、灰キー＝眉（_HairColor に置換）。
// 体の ToonKeyColor と同じ2段階の陰影をかけ、顔だけ浮いて見えないようにする。
Shader "SoccerLife/FaceDecal25"
{
    Properties
    {
        _MainTex ("Face atlas", 2D) = "white" {}
        _EyeColor ("Eye color (blue key)", Color) = (0.25, 0.45, 0.85, 1)
        _HairColor ("Brow color (gray key)", Color) = (0.75, 0.29, 0.23, 1)
        _ShadowColor ("Shadow tint", Color) = (0.72, 0.66, 0.78, 1)
        _ShadowThreshold ("Shadow threshold", Range(-1, 1)) = 0.1
        _ShadowSoftness ("Shadow edge softness", Range(0.001, 0.5)) = 0.04
    }

    SubShader
    {
        Tags { "Queue" = "AlphaTest+50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            Offset -1, -1

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _ShadowColor;
            float _ShadowThreshold, _ShadowSoftness;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _EyeColor)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _HairColor)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float3 RgbToHsv(float3 c)
            {
                float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
                float d = q.x - min(q.w, q.y);
                float e = 1.0e-10;
                return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                fixed4 src = tex2D(_MainTex, i.uv);
                float3 hsv = RgbToHsv(src.rgb);

                // 青キー（虹彩）
                float hueBlue = abs(hsv.x - 2.0 / 3.0);
                float wEye = (1.0 - smoothstep(0.06, 0.1, hueBlue)) * smoothstep(0.4, 0.6, hsv.y);
                // 灰キー（眉）：彩度が低く、明るさが中間
                float wBrow = (1.0 - smoothstep(0.08, 0.16, hsv.y))
                            * smoothstep(0.3, 0.4, hsv.z) * (1.0 - smoothstep(0.62, 0.72, hsv.z));

                fixed3 eye = UNITY_ACCESS_INSTANCED_PROP(Props, _EyeColor).rgb;
                fixed3 hair = UNITY_ACCESS_INSTANCED_PROP(Props, _HairColor).rgb * 0.8;
                fixed3 col = src.rgb;
                col = lerp(col, eye * saturate(hsv.z * 1.1), wEye);
                col = lerp(col, hair * saturate(hsv.z / 0.5), wBrow);

                float3 n = normalize(i.worldNormal);
                float ndl = dot(n, normalize(_WorldSpaceLightPos0.xyz));
                float lit = smoothstep(_ShadowThreshold - _ShadowSoftness, _ShadowThreshold + _ShadowSoftness, ndl);
                fixed3 lighting = lerp(_ShadowColor.rgb, fixed3(1, 1, 1), lit) * _LightColor0.rgb
                                + ShadeSH9(float4(n, 1)) * 0.25;
                return fixed4(col * lighting, src.a);
            }
            ENDCG
        }
    }
    FallBack Off
}
