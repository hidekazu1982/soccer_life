// キャラの詳細の「動く姿」用（AdvLiveStand）。透明な背景に描いた絵の、ふちの色を元に戻しながら写す。
// ふちの点は透明な黒と混ざって暗くなっているので、色を透明度で割る。写真の AdvPortraitStudio.CleanEdges と同じ計算。
Shader "Hidden/SoccerLife/AdvUnmix"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            float4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                // 透明度が 1/255 より小さい所は何も描かれていない
                c.rgb = c.a > 0.002 ? saturate(c.rgb / c.a) : float3(0.0, 0.0, 0.0);
                return c;
            }
            ENDCG
        }
    }
}
