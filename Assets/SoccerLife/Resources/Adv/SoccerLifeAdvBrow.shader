// soccer_life 劇（ADV）用の眉の板（adv_brow）。髪のあと（Geometry+30）に2パスで描く。
// 1パス目（ZTest LEqual）：前髪に隠れていない部分を不透明度 100% で描く。
// 2パス目（ZTest Greater）：前髪に隠れた部分だけを不透明度 70% で透かして描く。
// 色は灰色テクスチャに対し「灰色 / 127.5 × (髪色 × 0.65)」で着色する。
Shader "SoccerLife/AdvBrow"
{
    Properties
    {
        _MainTex ("Brow Texture", 2D) = "white" {}
        _BrowColor ("Brow Color (Hair * 0.65)", Color) = (0.40, 0.27, 0.20, 1)
        _HiddenAlpha ("Hidden Alpha", Range(0, 1)) = 0.7
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Geometry+30" }

        Pass
        {
            Name "BROW_VISIBLE"
            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _BrowColor;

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
                fixed4 tex = tex2D(_MainTex, i.uv);
                // 灰色（0..1）を 255/127.5 = 2.0 倍して _BrowColor（髪色 × 0.65）を掛ける
                // 眉の絵は合成のときに色へアルファが掛かっている。もう一度掛けるとふちが黒くにごるので、そのまま足す
                fixed3 rgb = min(tex.rgb * 2.0 * _BrowColor.rgb, tex.aaa);
                return fixed4(rgb, tex.a);
            }
            ENDCG
        }

        Pass
        {
            Name "BROW_BEHIND_HAIR"
            Cull Back
            ZWrite Off
            ZTest Greater
            Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _BrowColor;
            float _HiddenAlpha;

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
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed3 rgb = min(tex.rgb * 2.0 * _BrowColor.rgb, tex.aaa);
                return fixed4(rgb, tex.a) * _HiddenAlpha;
            }
            ENDCG
        }
    }
}
