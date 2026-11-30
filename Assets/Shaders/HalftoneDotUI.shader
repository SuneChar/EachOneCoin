Shader "Custom/UI/HalftoneDotUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Main Color", Color) = (0.8784314, 0.1960784, 0.2745098, 1)
        _DotColor ("Dot Color", Color) = (1, 0.9098039, 0.9254902, 0.16)
        _DotSpacing ("Dot Spacing", Float) = 11.0
        _DotRadius ("Dot Radius", Float) = 1.35
        _AngleDeg ("Angle Degrees", Float) = 24.0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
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
            Name "HalftoneDotUI"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex    : SV_POSITION;
                fixed4 color     : COLOR;
                float2 texcoord  : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float4 mask      : TEXCOORD2;
                float2 rotSinCos : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _TextureSampleAdd;
            fixed4 _Color;
            fixed4 _DotColor;
            float _DotSpacing;
            float _DotRadius;
            float _AngleDeg;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float4 vPosition = UnityObjectToClipPos(v.vertex);
                OUT.vertex = vPosition;
                OUT.texcoord = v.texcoord;
                OUT.screenPos = ComputeScreenPos(vPosition);
                OUT.color = v.color * _Color;

                float2 pixelSize = vPosition.w;
                pixelSize /= float2(1.0, 1.0) * abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                OUT.mask = float4(
                    v.vertex.xy * 2.0 - clampedRect.xy - clampedRect.zw,
                    0.25 / (0.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize.xy))
                );
                float rad = radians(_AngleDeg);
                OUT.rotSinCos = float2(sin(rad), cos(rad));

                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 texSample = tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd;
                fixed4 baseCol = texSample * IN.color;

                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 1e-5);
                float2 pixelPos = (screenUV - 0.5) * _ScreenParams.xy;

                float s = IN.rotSinCos.x;
                float c = IN.rotSinCos.y;
                float2 rotPos = float2(c * pixelPos.x - s * pixelPos.y, s * pixelPos.x + c * pixelPos.y);

                float spacing = max(_DotSpacing, 1.0);
                float2 cell = (frac(rotPos / spacing) - 0.5) * spacing;
                float dist = length(cell);

                float aa = clamp(fwidth(dist) * 0.55, 0.35, 1.0);
                float dotMask = 1.0 - smoothstep(_DotRadius - aa, _DotRadius + aa, dist);

                fixed3 finalRGB = lerp(baseCol.rgb, _DotColor.rgb, saturate(dotMask * _DotColor.a));
                fixed4 color = fixed4(finalRGB, baseCol.a);

                #ifdef UNITY_UI_CLIP_RECT
                half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(IN.mask.xy)) * IN.mask.zw);
                color.a *= m.x * m.y;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}