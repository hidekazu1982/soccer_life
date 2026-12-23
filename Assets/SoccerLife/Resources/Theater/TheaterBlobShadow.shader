// soccer_life 3D劇の足もと丸影用シェーダー（Built-in）。
// 距離に応じたソフトな丸影を描画する。深度は書かず、地面やシートの上に自然に馴染ませる。
Shader "SoccerLife/TheaterBlobShadow"
{
    Properties
    {
        _Color ("Shadow Color", Color) = (0.10, 0.14, 0.22, 0.36)
        _Softness ("Edge Softness", Range(0.05, 0.95)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Geometry+5" }

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Softness;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 d = i.uv * 2.0 - 1.0;
                float r = length(d);
                float a = 1.0 - smoothstep(1.0 - _Softness, 1.0, r);
                a = a * a;
                return fixed4(_Color.rgb, _Color.a * a);
            }
            ENDCG
        }
    }
}
