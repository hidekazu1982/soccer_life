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

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; };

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
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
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
