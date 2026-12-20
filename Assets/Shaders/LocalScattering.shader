Shader "ABYSS/Local Scattering"
{
    Properties
    {
        [HDR] _LightColor ("Scattered Light", Color) = (1,1,1,1)
        _Density ("Density", Range(0,2)) = 0.25
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Name "Local in-scattering"
            Tags { "LightMode"="UniversalForward" }
            Cull Front
            ZWrite Off
            ZTest Always
            Blend One One, Zero One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _LightColor;
                half _Density;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 directionWS = normalize(input.positionWS - _WorldSpaceCameraPos);
                float3 originOS = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 directionOS = mul((float3x3)GetWorldToObjectMatrix(), directionWS);

                // A unit cube bounds an ellipsoid with radius 0.5 in each local axis.
                float a = dot(directionOS, directionOS);
                float b = dot(originOS, directionOS);
                float c = dot(originOS, originOS) - 0.25;
                float discriminant = b * b - a * c;
                clip(discriminant);

                float center = -b / a;
                float radius = sqrt(discriminant) / a;
                float sceneDepth = LinearEyeDepth(
                    SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams);
                float sceneDistance = sceneDepth / max(0.001, -TransformWorldToViewDir(directionWS).z);
                float entrance = max(0, center - radius);
                float exit = min(center + radius, sceneDistance);
                float chord = max(2 * radius, 0.0001);
                float lo = saturate((entrance - center) / (chord * 0.5) * 0.5 + 0.5);
                float hi = saturate((exit - center) / (chord * 0.5) * 0.5 + 0.5);

                // Integrate the soft radial density along the visible part of the ray.
                float integrated = max(0, hi * hi * (3 - 2 * hi) - lo * lo * (3 - 2 * lo));
                float edge = saturate(4 * discriminant / a);
                return half4(_LightColor.rgb * (_Density * integrated * edge * sqrt(edge)), 0);
            }
            ENDHLSL
        }
    }
}
