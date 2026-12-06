// 版 2.10：タイトルロゴの動画のグリーンバック（#52AF5B）を抜いて、裏のメイン画面を見せる。
// 色差（Cb・Cr）と明るさの差でキーの色からの距離を測り、_Near〜_Far で透明→不透明にする。
// 縁に残る緑のかぶりは、緑を赤・青の大きいほうまで下げて消す。数値は 0〜255 の色で考える。
Shader "SoccerClub/TitleChromaKey"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Key ("Key color (0-255, sRGB)", Vector) = (82, 175, 91, 0)
        _Near ("Transparent below", Float) = 12
        _Far ("Opaque above", Float) = 26
        _LumaWeight ("Luma weight", Float) = 0.6
        _Alpha ("Alpha", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Key;
            float _Near;
            float _Far;
            float _LumaWeight;
            float _Alpha;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            float3 ToYcc(float3 c)
            {
                return float3(
                    dot(c, float3(0.299, 0.587, 0.114)),
                    dot(c, float3(-0.168736, -0.331264, 0.5)),
                    dot(c, float3(0.5, -0.418688, -0.081312)));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
            #if !defined(UNITY_COLORSPACE_GAMMA)
                c = LinearToGammaSpace(c);
            #endif
                float3 a = ToYcc(c * 255.0);
                float3 k = ToYcc(_Key.rgb);
                float2 chroma = a.yz - k.yz;
                float luma = _LumaWeight * (a.x - k.x);
                float d = sqrt(dot(chroma, chroma) + luma * luma);
                float alpha = smoothstep(_Near, _Far, d);

                float limit = max(c.r, c.b);
                if (c.g > limit)
                    c.g -= (c.g - limit) * saturate((1.0 - alpha) * 1.5);
            #if !defined(UNITY_COLORSPACE_GAMMA)
                c = GammaToLinearSpace(c);
            #endif
                return fixed4(c, alpha * _Alpha);
            }
            ENDCG
        }
    }

    Fallback Off
}
