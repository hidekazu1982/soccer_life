// soccer_life 劇（ADV）用の顔の板（adv_face）と、1024×1024 顔パーツ合成用シェーダー。
// 光は受けず、絵の色をそのまま出力する。アルファブレンド時に RenderTexture のアルファが薄まらないよう Separate Blend を使用。
Shader "SoccerLife/AdvFace"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BottomFade ("Bottom Fade (UV, face board only)", Range(0, 0.2)) = 0
        _BottomStart ("Bottom Fade Start (UV, face board only)", Range(0, 0.2)) = 0
        _DepthPush ("View Push (m, face board only)", Float) = 0
        // 部品の合成は SrcAlpha（5）のまま。合成した絵（色にアルファが掛かっている）を板に貼るときだけ One（1）にする
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend (parts = SrcAlpha, face board = One)", Float) = 5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Geometry+10" }

        Pass
        {
            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend [_SrcBlend] OneMinusSrcAlpha, One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _BottomFade;
            float _BottomStart;
            float _DepthPush;
            float _SrcBlend;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                if (_DepthPush > 0.0)
                {
                    // 体のモデルには口のくぼみがあり、その縁の輪郭線が顔の板より手前に出て、口の中に細い線が見えていた。
                    // 板だけをカメラのほうへずらして隠す（見た目の位置は変わらない。奥行きは書かないので髪の前後にも影響しない）。
                    float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                    w += normalize(_WorldSpaceCameraPos.xyz - w) * _DepthPush;
                    o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                }
                else
                {
                    // 顔の部品の合成（RenderTexture への描画）では 0 のまま
                    o.pos = UnityObjectToClipPos(v.vertex);
                }
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                // 顔の板は UV の下端（v < 0）まで面があり、絵の最下段の薄い肌色が引き伸ばされて服の首元に重なる。
                // 板に貼るときだけ下端を透明にする（部品の合成では 0 のまま）。
                if (_BottomFade > 0.0)
                {
                    fixed fade = smoothstep(_BottomStart, _BottomFade, i.uv.y);
                    c.a *= fade;
                    // One で貼るときは色にもアルファが掛かっているので、色も同じだけ薄くする
                    if (_SrcBlend < 1.5) c.rgb *= fade;
                }
                return c;
            }
            ENDCG
        }
    }
}
