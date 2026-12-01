Shader "EachOneCoin/Hazard Outline"
{
    Properties
    {
        _OutlineColor("Outline color", Color) = (1, 0.08, 0.05, 1)
        _OutlineWidthPixels("Outline width (pixels)", Range(1, 8)) = 3
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        // Draw visible hazard fragments into the mask, rejecting opaque occluders.
        Pass
        {
            Cull Back ZWrite Off ZTest Always
            Blend One One
            BlendOp Max
            HLSLPROGRAM
            #pragma vertex VertMask
            #pragma fragment FragMask
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float _HazardOpacity;
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings VertMask(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            half4 FragMask(Varyings input) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float sceneDepth = SampleSceneDepth(uv);
                // Compare device depth directly so perspective and orthographic cameras both work.
                #if UNITY_REVERSED_Z
                    clip(input.positionCS.z - sceneDepth + 0.00001);
                #else
                    clip(sceneDepth - input.positionCS.z + 0.00001);
                #endif
                return _HazardOpacity.xxxx;
            }
            ENDHLSL
        }
        // Two separable max filters bound the cost independently of outline area.
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_HazardOutlineMask); SAMPLER(sampler_HazardOutlineMask);
            float4 _HazardOutlineTexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidthPixels;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input) { Varyings o; o.positionCS = TransformObjectToHClip(input.positionOS.xyz); o.uv = input.uv; return o; }
            half4 Frag(Varyings input) : SV_Target
            {
                half value = 0;
                int radius = clamp((int)round(_OutlineWidthPixels), 1, 8);
                [loop] for (int x = -radius; x <= radius; x++)
                    value = max(value, SAMPLE_TEXTURE2D(_HazardOutlineMask, sampler_HazardOutlineMask, input.uv + float2(x * _HazardOutlineTexelSize.x, 0)).r);
                return value.xxxx;
            }
            ENDHLSL
        }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_HazardOutlineHorizontal); SAMPLER(sampler_HazardOutlineHorizontal);
            TEXTURE2D(_HazardOutlineMask); SAMPLER(sampler_HazardOutlineMask);
            float4 _HazardOutlineTexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidthPixels;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input) { Varyings o; o.positionCS = TransformObjectToHClip(input.positionOS.xyz); o.uv = input.uv; return o; }
            half4 Frag(Varyings input) : SV_Target
            {
                half value = 0;
                int radius = clamp((int)round(_OutlineWidthPixels), 1, 8);
                [loop] for (int y = -radius; y <= radius; y++)
                    value = max(value, SAMPLE_TEXTURE2D(_HazardOutlineHorizontal, sampler_HazardOutlineHorizontal, input.uv + float2(0, y * _HazardOutlineTexelSize.y)).r);
                half center = SAMPLE_TEXTURE2D(_HazardOutlineMask, sampler_HazardOutlineMask, input.uv).r;
                return half4(_OutlineColor.rgb, _OutlineColor.a * value * (1 - step(0.001, center)));
            }
            ENDHLSL
        }
    }
}
