// soccer_life の 3D 用トゥーン（Built-in）。明暗 2 段階（影は青紫寄り）と、裏返しの外形線。
// 3D 敷地の負荷テスト（Main3DLoadTest）が Shader.Find("SoccerLife/Toon") で使う。
// Resources に置いてあるのはビルドに必ず入れるため。
Shader "SoccerLife/Toon"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _ShadeColor ("Shade Color", Color) = (0.70, 0.68, 0.86, 1)
        _Threshold ("Shade Threshold", Range(-1, 1)) = 0.05
        _OutlineColor ("Outline Color", Color) = (0.27, 0.19, 0.14, 1)
        _OutlineWidth ("Outline Width (world)", Float) = 0
        _KeyColorOn ("Key Color Recolor", Range(0, 1)) = 0
        _ShirtColor ("Shirt (red key)", Color) = (0.95, 0.95, 0.97, 1)
        _ShortsColor ("Shorts and Socks (green key)", Color) = (0.16, 0.24, 0.47, 1)
        _TrimColor ("Trim (blue key)", Color) = (1, 1, 1, 1)
        _CleatColor ("Cleats (magenta key)", Color) = (0.13, 0.13, 0.16, 1)
        _SatThreshold ("Saturation threshold for uniform keys", Range(0, 1)) = 0.45
        _HueRange ("Hue full-weight range", Range(0.01, 0.12)) = 0.06
        _HueSoftness ("Hue blend width", Range(0.005, 0.1)) = 0.05
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _ShadeColor;
            float _Threshold;
            float _KeyColorOn;
            fixed4 _ShirtColor;
            fixed4 _ShortsColor;
            fixed4 _TrimColor;
            fixed4 _CleatColor;
            float _SatThreshold;
            float _HueRange;
            float _HueSoftness;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; };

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

            fixed3 Recolor(fixed3 src)
            {
                float3 hsv = RgbToHsv(src);
                float shade = saturate(hsv.z);

                float wRed = KeyWeight(hsv, 0.0);
                float wGreen = KeyWeight(hsv, 2.0 / 6.0);
                float wBlue = KeyWeight(hsv, 4.0 / 6.0);
                float wMagenta = KeyWeight(hsv, 5.0 / 6.0);

                float wSum = wRed + wGreen + wBlue + wMagenta;
                fixed3 keyed = (_ShirtColor.rgb * wRed + _ShortsColor.rgb * wGreen
                              + _TrimColor.rgb * wBlue + _CleatColor.rgb * wMagenta) * shade;
                keyed /= max(wSum, 1e-4);

                return lerp(src, keyed, saturate(wSum));
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.n = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                if (_KeyColorOn > 0.5) tex.rgb = Recolor(tex.rgb);
                fixed4 c = tex * _Color;
                float ndl = dot(normalize(i.n), normalize(_WorldSpaceLightPos0.xyz));
                float lit = smoothstep(_Threshold - 0.03, _Threshold + 0.03, ndl);
                c.rgb *= lerp(_ShadeColor.rgb, fixed3(1, 1, 1), lit);
                c.a = 1;
                return c;
            }
            ENDCG
        }

        Pass
        {
            Name "OUTLINE"
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            float _OutlineWidth;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 n = normalize(UnityObjectToWorldNormal(v.normal));
                w += n * _OutlineWidth;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                // 幅 0 のマテリアル（地面・顔）は線を描かない
                if (_OutlineWidth <= 0) o.pos = float4(0, 0, -2, 1);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target { return _OutlineColor; }
            ENDCG
        }
        // キャラの影を地面に落とす（ジオラマ調の背景で使う）
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
