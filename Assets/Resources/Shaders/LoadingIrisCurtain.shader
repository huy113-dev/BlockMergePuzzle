Shader "Custom/LoadingIrisCurtain"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TileScale ("Tile Scale XY", Vector) = (3, 5.333, 0, 0)
        _ScrollOffset ("Scroll Offset XY", Vector) = (0, 0, 0, 0)
        _Radius ("Disc Radius", Range(0, 3.5)) = 3.5
        _EdgeSoftness ("Edge Softness", Range(0.001, 0.15)) = 0.024
        _RimWidth ("Rim Width", Range(0, 0.25)) = 0.085
        _RimColor ("Rim Color", Color) = (0.78, 0.68, 1.0, 0.62)
        _Aspect ("Screen Aspect (W/H)", Float) = 0.5625

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _TileScale;
            float4 _ScrollOffset;
            float _Radius;
            float _EdgeSoftness;
            float _RimWidth;
            fixed4 _RimColor;
            float _Aspect;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 tiledUv = IN.texcoord * _TileScale.xy + _ScrollOffset.xy;
                fixed4 col = tex2D(_MainTex, tiledUv) * IN.color;

                if (_Radius <= 0.0001)
                {
                    return fixed4(col.rgb, 0.0);
                }

                if (_Radius < 3.4)
                {
                    float2 centered = (IN.texcoord - 0.5) * 2.0;
                    centered.y /= max(_Aspect, 0.1);
                    float dist = length(centered);

                    float effSoft = min(_EdgeSoftness, max(0.002, _Radius * 0.5));
                    float mask = 1.0 - smoothstep(_Radius - effSoft, _Radius + effSoft, dist);
                    mask *= smoothstep(0.0, 0.035, _Radius);

                    float effRim = min(_RimWidth, _Radius);
                    float rim = smoothstep(_Radius - effRim, _Radius - effSoft * 0.35, dist) * mask;
                    col.rgb = lerp(col.rgb, _RimColor.rgb, rim * _RimColor.a);
                    col.a *= mask;
                }

                return col;
            }
            ENDCG
        }
    }
}
