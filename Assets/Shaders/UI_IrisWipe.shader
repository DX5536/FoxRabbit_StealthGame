// Full-screen UI cover with a round hole: black everywhere except a circle of _Radius pixels around _Center
// (screen pixels, origin bottom-left). Shrinking the radius to 0 closes the iris; growing it opens it.
Shader "FoxRabbit/UI Iris Wipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (0,0,0,1)
        _Center ("Center (screen px)", Vector) = (960, 540, 0, 0)
        _Radius ("Radius (px)", Float) = 3000
        _Softness ("Edge softness (px)", Float) = 3
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 screen : TEXCOORD0; };

            fixed4 _Color;
            float4 _Center;
            float _Radius, _Softness;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.pos);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 px = i.screen.xy / i.screen.w * _ScreenParams.xy;
                float d = distance(px, _Center.xy);
                float a = saturate((d - _Radius) / max(_Softness, 0.001));
                return fixed4(i.color.rgb, i.color.a * a);
            }
            ENDCG
        }
    }
}
