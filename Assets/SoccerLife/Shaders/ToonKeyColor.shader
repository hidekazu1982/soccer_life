// soccer_life: アニメ調トゥーン＋キー色の色替え（Built-in Render Pipeline 用）
// テクスチャのキー色（赤=シャツ、緑=パンツ・ソックス、青=襟・袖口・脇パネル、黄=金のライン・エンブレム、
// マゼンタ=スパイク、灰色=髪）を、マテリアルまたは MaterialPropertyBlock の色に置き換える。
Shader "SoccerLife/ToonKeyColor"
{
    Properties
    {
        _MainTex ("Texture (key colors)", 2D) = "white" {}

        [Header(Team Colors)]
        _ShirtColor ("Shirt (red key)", Color) = (0.95, 0.95, 0.97, 1)
        _ShortsColor ("Shorts and Socks (green key)", Color) = (0.16, 0.24, 0.47, 1)
        _TrimColor ("Trim (blue key)", Color) = (0.82, 0.19, 0.19, 1)
        _GoldColor ("Piping and Emblem (yellow key)", Color) = (0.85, 0.69, 0.25, 1)
        _CleatColor ("Cleats (magenta key)", Color) = (0.13, 0.13, 0.16, 1)
        _HairColor ("Hair (gray key)", Color) = (0.75, 0.29, 0.23, 1)

        [Header(Key Detection)]
        _SatThreshold ("Saturation threshold for uniform keys", Range(0, 1)) = 0.45
        _HueRange ("Hue full-weight range", Range(0.01, 0.12)) = 0.06
        _HueSoftness ("Hue blend width", Range(0.005, 0.1)) = 0.05
        _HairSatMax ("Hair max saturation", Range(0, 0.3)) = 0.12
        _HairValueMin ("Hair min value", Range(0, 1)) = 0.25
        _HairValueMax ("Hair max value", Range(0, 1)) = 0.78
        _HairAll ("Whole mesh is hair (hair parts)", Range(0, 1)) = 0

        [Header(Toon Shading)]
        _ShadowColor ("Shadow tint", Color) = (0.72, 0.66, 0.78, 1)
        _ShadowThreshold ("Shadow threshold", Range(-1, 1)) = 0.1
        _ShadowSoftness ("Shadow edge softness", Range(0.001, 0.5)) = 0.04
        _RimColor ("Rim light", Color) = (1, 1, 1, 0.25)
        _RimPower ("Rim power", Range(0.5, 8)) = 3

        [Header(Outline)]
        _OutlineColor ("Outline color", Color) = (0.25, 0.2, 0.22, 1)
        _OutlineWidth ("Outline width", Range(0, 0.02)) = 0.004
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        float4 _MainTex_ST;

        float3 RgbToHsv(float3 c)
        {
            float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
            float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
            float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
            float d = q.x - min(q.w, q.y);
            float e = 1.0e-10;
            return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
        }

        // 色相の距離（0〜0.5、色相環の端をまたぐ場合も考慮）
        float HueDist(float a, float b)
        {
            float d = abs(a - b);
            return min(d, 1.0 - d);
        }
        ENDCG

        // ---- 本体（トゥーン＋色替え） ----
        Pass
        {
            Name "FORWARD"
            Tags { "LightMode" = "ForwardBase" }
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_instancing
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _ShirtColor)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _ShortsColor)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _TrimColor)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _GoldColor)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _CleatColor)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _HairColor)
            UNITY_INSTANCING_BUFFER_END(Props)

            float _SatThreshold, _HueRange, _HueSoftness, _HairSatMax, _HairValueMin, _HairValueMax, _HairAll;
            fixed4 _ShadowColor, _RimColor;
            float _ShadowThreshold, _ShadowSoftness, _RimPower;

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
                float3 worldPos : TEXCOORD2;
                SHADOW_COORDS(3)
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
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                TRANSFER_SHADOW(o);
                return o;
            }

            // キー色1つ分の重み。色相の差が _HueRange 以内なら1、そこから _HueSoftness かけて0へ。
            // （前は中心から離れるとすぐ重みが下がり、元のキー色が残って混ざっていた）
            float KeyWeight(float3 hsv, float keyHue)
            {
                float w = 1.0 - smoothstep(_HueRange, _HueRange + _HueSoftness, HueDist(hsv.x, keyHue));
                float s = smoothstep(_SatThreshold - 0.1, _SatThreshold + 0.1, hsv.y);
                return w * s;
            }

            fixed3 Recolor(fixed3 src)
            {
                float3 hsv = RgbToHsv(src);
                // 明るさ：キー色の明るい面（V=1）と影（V=0.5）をそのまま陰影として使う
                float shade = saturate(hsv.z);

                float wRed = KeyWeight(hsv, 0.0);
                float wYellow = KeyWeight(hsv, 1.0 / 6.0);
                float wGreen = KeyWeight(hsv, 2.0 / 6.0);
                float wBlue = KeyWeight(hsv, 4.0 / 6.0);
                float wMagenta = KeyWeight(hsv, 5.0 / 6.0);

                float hairSat = 1.0 - smoothstep(_HairSatMax - 0.04, _HairSatMax + 0.04, hsv.y);
                float hairVal = smoothstep(_HairValueMin - 0.05, _HairValueMin + 0.05, hsv.z)
                              * (1.0 - smoothstep(_HairValueMax - 0.05, _HairValueMax + 0.05, hsv.z));
                float wHair = hairSat * hairVal;

                // 髪パーツ（HairAttach25 が _HairAll=1 を渡す）は、色味に関係なく全体を髪色で塗る
                float notHair = 1.0 - _HairAll;
                wRed *= notHair; wYellow *= notHair; wGreen *= notHair; wBlue *= notHair; wMagenta *= notHair;
                wHair = lerp(wHair, 1.0, _HairAll);

                fixed3 shirt = UNITY_ACCESS_INSTANCED_PROP(Props, _ShirtColor).rgb;
                fixed3 shorts = UNITY_ACCESS_INSTANCED_PROP(Props, _ShortsColor).rgb;
                fixed3 trim = UNITY_ACCESS_INSTANCED_PROP(Props, _TrimColor).rgb;
                fixed3 gold = UNITY_ACCESS_INSTANCED_PROP(Props, _GoldColor).rgb;
                fixed3 cleat = UNITY_ACCESS_INSTANCED_PROP(Props, _CleatColor).rgb;
                fixed3 hair = UNITY_ACCESS_INSTANCED_PROP(Props, _HairColor).rgb;

                float wSum = wRed + wYellow + wGreen + wBlue + wMagenta + wHair;
                fixed3 keyed = (shirt * wRed + gold * wYellow + shorts * wGreen
                              + trim * wBlue + cleat * wMagenta) * shade
                             + hair * wHair * saturate(hsv.z / 0.56);
                keyed /= max(wSum, 1e-4);

                // キー色でない部分（肌など）は元の色のまま
                return lerp(src, keyed, saturate(wSum));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                fixed3 albedo = Recolor(tex2D(_MainTex, i.uv).rgb);

                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.worldPos);

                float atten = SHADOW_ATTENUATION(i);
                float ndl = dot(n, l) * atten;
                float lit = smoothstep(_ShadowThreshold - _ShadowSoftness, _ShadowThreshold + _ShadowSoftness, ndl);
                fixed3 col = albedo * lerp(_ShadowColor.rgb, fixed3(1, 1, 1), lit) * _LightColor0.rgb;
                col += albedo * ShadeSH9(float4(n, 1)) * 0.25;

                float rim = pow(1.0 - saturate(dot(n, v)), _RimPower) * lit;
                col += _RimColor.rgb * _RimColor.a * rim;

                return fixed4(col, 1);
            }
            ENDCG
        }

        // ---- 輪郭線（背面法） ----
        Pass
        {
            Name "OUTLINE"
            Tags { "LightMode" = "Always" }
            Cull Front
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            fixed4 _OutlineColor;
            float _OutlineWidth;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4 clip = UnityObjectToClipPos(v.vertex);
                float3 viewNormal = mul((float3x3)UNITY_MATRIX_IT_MV, v.normal);
                float2 offset = normalize(TransformViewToProjection(viewNormal.xy));
                // 画面上の太さを距離によらず一定にする
                clip.xy += offset * _OutlineWidth * clip.w;
                o.pos = clip;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDCG
        }

        // 影を落とす
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }

    FallBack "Diffuse"
}
