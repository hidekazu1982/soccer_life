// soccer_life の 3D 用ジオラマ調（Built-in）。メイン画面の背景（建物・地面・木）に使う。
// 光はやわらかく回り込み（half Lambert を少し締めた形）、影の側は空色寄り。太陽の影（建物とキャラの影）を受ける。線は描かない。
// キャラはトゥーン（SoccerLife/Toon）のまま。3D 敷地の負荷テスト（Main3DLoadTest）が Shader.Find("SoccerLife/Diorama") で使う。
Shader "SoccerLife/Diorama"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _ShadeColor ("Shade Color", Color) = (0.66, 0.72, 0.90, 1)
        _Wrap ("Wrap", Range(0, 1)) = 0.5
        _ShadowStrength ("Cast Shadow Strength", Range(0, 1)) = 0.55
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
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _ShadeColor;
            float _Wrap;
            float _ShadowStrength;
            fixed4 _LightColor0;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; SHADOW_COORDS(2) };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.n = UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                float ndl = dot(normalize(i.n), normalize(_WorldSpaceLightPos0.xyz));
                float lit = saturate((ndl + _Wrap) / (1 + _Wrap));
                lit = lit * lit * (3 - 2 * lit);                    // やわらかい境目
                float sh = lerp(1, SHADOW_ATTENUATION(i), _ShadowStrength);
                lit *= sh;
                fixed3 light = lerp(_ShadeColor.rgb, _LightColor0.rgb, lit) + UNITY_LIGHTMODEL_AMBIENT.rgb * 0.25;
                c.rgb *= light;
                c.a = 1;
                return c;
            }
            ENDCG
        }
        // 影を落とすパス（建物・木の影）
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
