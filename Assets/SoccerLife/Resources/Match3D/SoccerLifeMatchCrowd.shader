// soccer_life 試合（3D）の観客用（Built-in）。1人＝板1枚。
// 服の色（_MaskTex の白い所）をクラブの色で塗り、_Fill で席の埋まり具合、_Cheer で腕を上げて跳ねる人の割合を変える。
// UV2.x＝動きのずれ、UV2.y＝席が埋まる順番（どちらも 0〜1 の乱数、build_stand.py が入れる）。
// _Haze は選手より目立たないように、観客全体を少し霞ませる色と強さ（a）。
Shader "SoccerLife/MatchCrowd"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _MaskTex ("Shirt Mask", 2D) = "black" {}
        _ClubColor ("Club Color", Color) = (0.18, 0.38, 0.79, 1)
        _Haze ("Haze (rgb, a=strength)", Color) = (0.26, 0.32, 0.46, 0.34)
        _Fill ("Fill", Range(0, 1)) = 0.95
        _Cheer ("Cheer", Range(0, 1)) = 0
        _Jump ("Jump Height", Range(0, 1)) = 0.22
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }

        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _MaskTex;
            fixed4 _ClubColor;
            fixed4 _Haze;
            float _Fill;
            float _Cheer;
            float _Jump;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                float cheering = step(frac(v.uv2.x * 7.3), _Cheer) * step(0.001, _Cheer);
                float4 w = mul(unity_ObjectToWorld, v.vertex);
                w.y += abs(sin(_Time.y * 7.0 + v.uv2.x * 6.2832)) * _Jump * cheering;
                o.pos = mul(UNITY_MATRIX_VP, w);
                // 空席：4つの点を同じ場所に集めて消す
                if (v.uv2.y > _Fill) o.pos = float4(2, 2, 2, 1);
                o.uv = float2(v.uv.x, v.uv.y + 0.5 * cheering);   // 絵の上半分が腕を上げた姿
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                clip(c.a - 0.5);
                fixed m = tex2D(_MaskTex, i.uv).r;
                c.rgb *= lerp(fixed3(1, 1, 1), _ClubColor.rgb, m);
                c.rgb = lerp(c.rgb, _Haze.rgb, _Haze.a);
                return fixed4(c.rgb, 1);
            }
            ENDCG
        }
    }
}
