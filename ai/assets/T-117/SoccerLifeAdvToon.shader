// soccer_life 劇（ADV）用の細かい2頭身キャラ向けトゥーン（Built-in）。
// 明暗2段階（境は smoothstep ±0.03）・縁の光・キー色塗り替え（体）・線形髪色ティント（髪）・裏返し輪郭線。
// Blender 試作（adv.py）の Linear 空間計算を再現し、Gamma プロジェクトでも同じ発色にする。
Shader "SoccerLife/AdvToon"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color (sRGB)", Color) = (1,1,1,1)
        _ShadeColor ("Shade Color (Linear)", Color) = (0.88, 0.70, 0.74, 1)
        _Threshold ("Shade Threshold", Range(0, 1)) = 0.45
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.10
        _HairTintOn ("Hair Linear Tint On", Range(0, 1)) = 0
        _HairTint ("Hair Tint (Linear)", Vector) = (1, 1, 1, 1)
        _KeyColorOn ("Key Color Recolor", Range(0, 1)) = 0
        _ShirtColor ("Shirt (red key)", Color) = (0.16, 0.30, 0.72, 1)
        _ShortsColor ("Shorts (green key)", Color) = (0.96, 0.96, 0.97, 1)
        _SocksColor ("Socks (blue key)", Color) = (0.16, 0.30, 0.72, 1)
        _CleatColor ("Cleats (magenta key)", Color) = (0.13, 0.13, 0.16, 1)
        _SatThreshold ("Saturation threshold", Range(0, 1)) = 0.45
        _HueRange ("Hue full-weight range", Range(0.01, 0.12)) = 0.06
        _HueSoftness ("Hue blend width", Range(0.005, 0.1)) = 0.05
        _OutlineColor ("Outline Color (sRGB)", Color) = (0.55, 0.40, 0.34, 1)
        _OutlineWidth ("Outline Width", Float) = 0.004
        _OutlineZOffset ("Outline View Z Push (m)", Float) = 0
        _OutlineOuterPush ("Outline Outer Push (m, hair only)", Float) = 0
        _UseSmoothNormal ("Use Smooth Normal (UV3) For Outline", Range(0, 1)) = 0
        _StencilRef ("Stencil Ref (hair = 1)", Float) = 0
        _OutlineStencilRef ("Outline Stencil Ref (hair = 2)", Float) = 0
        _FaceTint ("Face Tint (sRGB, body only)", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Back
            ZWrite On
            ZTest LEqual
            Stencil { Ref [_StencilRef] Comp Always Pass Replace }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float4 _ShadeColor;
            float _Threshold;
            float _RimStrength;
            float _HairTintOn;
            float4 _HairTint;
            float _KeyColorOn;
            fixed4 _ShirtColor;
            fixed4 _ShortsColor;
            fixed4 _SocksColor;
            fixed4 _CleatColor;
            float _SatThreshold;
            float _HueRange;
            float _HueSoftness;
            fixed4 _FaceTint;

            // face.x：1 なら顔の正面（AdvCharacter が体のメッシュに付ける。髪や装飾には無いので 0）
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 face : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 n : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float face : TEXCOORD3;
            };

            float3 RgbToHsv(float3 c)
            {
                float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
                float d = q.x - min(q.w, q.y);
                float e = 1.0e-10;
                return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
            }

            float HueDist(float a, float b)
            {
                float d = abs(a - b);
                return min(d, 1.0 - d);
            }

            float KeyWeight(float3 hsv, float keyHue)
            {
                float w = 1.0 - smoothstep(_HueRange, _HueRange + _HueSoftness, HueDist(hsv.x, keyHue));
                float s = smoothstep(_SatThreshold - 0.1, _SatThreshold + 0.1, hsv.y);
                return w * s;
            }

            float3 Recolor(float3 src)
            {
                float3 hsv = RgbToHsv(src);
                float shade = saturate(hsv.z);

                float wRed = KeyWeight(hsv, 0.0);
                float wGreen = KeyWeight(hsv, 2.0 / 6.0);
                float wBlue = KeyWeight(hsv, 4.0 / 6.0);
                float wMagenta = KeyWeight(hsv, 5.0 / 6.0);

                float wSum = wRed + wGreen + wBlue + wMagenta;
                float3 keyed = (_ShirtColor.rgb * wRed + _ShortsColor.rgb * wGreen
                              + _SocksColor.rgb * wBlue + _CleatColor.rgb * wMagenta) * shade;
                keyed /= max(wSum, 1e-4);

                return lerp(src, keyed, saturate(wSum));
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.face = v.face.x;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 srgb = tex2D(_MainTex, i.uv).rgb;
                if (_KeyColorOn > 0.5) srgb = Recolor(srgb);
                // 顔の絵は眉から下にしか塗りが無い。おでこは体の面が見えるので、顔の絵と同じ色にし、影も付けない
                float face = _KeyColorOn > 0.5 ? saturate(i.face) : 0.0;
                srgb *= lerp(_Color.rgb, _FaceTint.rgb, face);

                // Blender 試作と同じ Linear 空間で髪ティント・明暗2段階・縁の光を計算する
                float3 lin = GammaToLinearSpace(saturate(srgb));
                if (_HairTintOn > 0.5) lin *= _HairTint.rgb;

                float3 n = normalize(i.n);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = saturate(dot(n, l));
                float lit = smoothstep(_Threshold - 0.03, _Threshold + 0.03, ndl);
                lin *= lerp(_ShadeColor.rgb, float3(1.0, 1.0, 1.0), max(lit, face));

                // 縁の光（LayerWeight Facing 相当）
                float3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float facing = 1.0 - pow(saturate(abs(dot(n, v))), 0.22);
                float rimMask = smoothstep(0.50, 0.58, facing);
                lin += float3(_RimStrength, _RimStrength, _RimStrength * 1.05) * rimMask;

                float3 outSrgb = LinearToGammaSpace(saturate(lin));
                return fixed4(outSrgb, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Name "OUTLINE"
            Cull Front
            ZWrite On
            ZTest LEqual
            // 髪の線の所に印（2）を付ける。眉の板が、髪の面（1）と線（2）の上にだけ眉を透かすのに使う
            Stencil { Ref [_OutlineStencilRef] WriteMask 2 Comp Always Pass Replace }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineZOffset;
            float _UseSmoothNormal;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float3 smoothNormal : TEXCOORD3; };
            struct v2f { float4 pos : SV_POSITION; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 n = normalize(UnityObjectToWorldNormal(_UseSmoothNormal > 0.5 ? v.smoothNormal : v.normal));
                w += n * _OutlineWidth;
                if (_OutlineZOffset > 0.0)
                {
                    // 髪の輪郭線をカメラ方向へわずかに（mm単位）手前へずらし、額に隠れて肌色のすき間が出るのを防ぐ
                    w += normalize(_WorldSpaceCameraPos.xyz - w) * _OutlineZOffset;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                if (_OutlineWidth <= 0.0) o.pos = float4(0, 0, -2, 1);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(_OutlineColor.rgb, 1.0);
            }
            ENDCG
        }

        // 髪だけ：髪の面が描かれていない所（ステンシルが 1 でない所）に限り、線を大きめに手前へずらして描く。
        // 前髪の毛先の線が額にめり込んで肌色のすき間が出るのを防ぐ。髪の面の上には描かないので、前髪は塗りつぶされない。
        Pass
        {
            Name "OUTLINE_OUTER"
            Cull Front
            ZWrite On
            ZTest LEqual
            Stencil { Ref 3 ReadMask 1 WriteMask 2 Comp NotEqual Pass Replace } // 比べるのは 1 の印だけ。描いた所に 2 の印を付ける

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineOuterPush;
            float _UseSmoothNormal;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float3 smoothNormal : TEXCOORD3; };
            struct v2f { float4 pos : SV_POSITION; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 n = normalize(UnityObjectToWorldNormal(_UseSmoothNormal > 0.5 ? v.smoothNormal : v.normal));
                w += n * _OutlineWidth;
                w += normalize(_WorldSpaceCameraPos.xyz - w) * _OutlineOuterPush;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                if (_OutlineWidth <= 0.0 || _OutlineOuterPush <= 0.0) o.pos = float4(0, 0, -2, 1);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(_OutlineColor.rgb, 1.0);
            }
            ENDCG
        }
    }
}
