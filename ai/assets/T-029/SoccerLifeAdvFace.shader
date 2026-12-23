// soccer_life 劇（ADV）用の顔の板（adv_face）と、1024×1024 顔パーツ合成用シェーダー。
// 光は受けず、絵の色をそのまま出力する。アルファブレンド時に RenderTexture のアルファが薄まらないよう Separate Blend を使用。
Shader "SoccerLife/AdvFace"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BottomFade ("Bottom Fade (UV, face board only)", Range(0, 0.2)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Geometry+10" }

        Pass
        {
            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _BottomFade;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                // 顔の板は UV の下端（v < 0）まで面があり、絵の最下段の薄い肌色が引き伸ばされて服の首元に重なる。
                // 板に貼るときだけ下端を透明にする（部品の合成では 0 のまま）。
                if (_BottomFade > 0.0) c.a *= smoothstep(0.0, _BottomFade, i.uv.y);
                return c;
            }
            ENDCG
        }
    }
}
