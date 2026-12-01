Shader "EachOneCoin/Arena Paper Ink"
{
    Properties
    {
        [MainTexture] _BaseMap("Paper fibers", 2D) = "white" {}
        [MainColor] _BaseColor("Ink", Color) = (1, 1, 1, 1)
        _InkStrength("Ink strength", Range(0, 1)) = 0.68
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _InkStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 distanceToEdge = min(input.uv, 1.0 - input.uv);
                float edge = min(distanceToEdge.x, distanceToEdge.y);
                float antialias = max(fwidth(edge), 0.001);
                half coverage = smoothstep(0.03 - antialias, 0.03 + antialias, edge);
                half border = 1.0 - smoothstep(0.053 - antialias, 0.053 + antialias, edge);
                half grain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(input.uv, _BaseMap)).r;
                half opacity = _BaseColor.a * lerp(_InkStrength, 0.96, border) * coverage;
                return half4(_BaseColor.rgb * lerp(0.81, 1.0, grain), opacity);
            }
            ENDHLSL
        }
    }
}
