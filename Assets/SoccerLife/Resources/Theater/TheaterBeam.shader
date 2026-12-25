// soccer_life 3D劇のスポットライトの光のすじ（Built-in、光を足すだけ）。StageBeams が使う。
// Resources/Theater に置き、ビルドでシェーダーが抜けるのを防ぐ。
Shader "SoccerLife/TheaterBeam"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Strength ("Strength", Range(0, 1)) = 0.4
        _Round ("Round Glow (1) / Beam (0)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend One One, Zero One

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Strength;
            float _Round;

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
                float2 p = i.uv * 2.0 - 1.0;
                float a;
                if (_Round > 0.5)
                {
                    a = pow(saturate(1.0 - length(p)), 1.6);
                }
                else
                {
                    // 左右のふちと先ほど、うすく
                    a = smoothstep(0.0, 1.0, 1.0 - abs(p.x)) * (1.0 - 0.80 * i.uv.y) * (1.0 - smoothstep(0.78, 1.0, i.uv.y));
                }
                return fixed4(_Color.rgb * (a * _Strength), 0.0);
            }
            ENDCG
        }
    }
}
