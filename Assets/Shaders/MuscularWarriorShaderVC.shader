Shader "Custom/MuscularWarriorShaderVC"
{
    Properties
    {
        _BaseColor ("Base Color (Skin)", Color) = (0.7,0.45,0.35,1)
        _MuscleDefinitionTex ("Muscle Definition Map (R=Concave, G=Convex)", 2D) = "gray" {}
        _OcclusionMap ("Occlusion Map (AO / Curvature)", 2D) = "white" {}
        _NormalMap ("Normal Map (Optional)", 2D) = "bump" {}
        _MuscleStrength ("Muscle Definition Strength", Range(0,5)) = 1.0
        _VertexColorInfluence ("Vertex Color (R) Influence", Range(0,1)) = 0.5
        _RimColor ("Rim Color", Color) = (0.9,0.85,0.8,1)
        _RimPower ("Rim Power", Range(1,8)) = 3.0
        _ShadowTint ("Shadow Tint", Color) = (0.2,0.12,0.08,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.35
        _SpecularStrength ("Specular Strength", Range(0,2)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PBR.hlsl"

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;  // vertex color
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 tangentWS  : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float3 viewDirWS  : TEXCOORD4;
                float4 color      : TEXCOORD5;  // pass vertex color
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                TEXTURE2D(_MuscleDefinitionTex);
                SAMPLER(sampler_MuscleDefinitionTex);
                TEXTURE2D(_OcclusionMap);
                SAMPLER(sampler_OcclusionMap);
                TEXTURE2D(_NormalMap);
                SAMPLER(sampler_NormalMap);
                float _MuscleStrength;
                float _VertexColorInfluence;
                float4 _RimColor;
                float _RimPower;
                float4 _ShadowTint;
                float _Glossiness;
                float _SpecularStrength;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionWS = posWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
                o.uv = input.uv;
                float4 posCS = TransformWorldToHClip(posWS);
                o.positionCS = posCS;
                float3 viewPosWS = GetWorldSpaceCameraPos();
                o.viewDirWS = normalize(viewPosWS - posWS);
                o.color = input.color;  // pass vertex color
                return o;
            }

            float3 ApplyNormalMap(float3 baseNormalWS, float4 tangentWS, float2 uv)
            {
            #ifdef _NormalMap
                float3 nTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv));
                float3 t = normalize(tangentWS.xyz);
                float3 n = normalize(baseNormalWS);
                float3 b = cross(n, t) * tangentWS.w;
                float3x3 TBN = float3x3(t, b, n);
                return normalize(mul(nTS, TBN));
            #else
                return normalize(baseNormalWS);
            #endif
            }

            void ApplyMuscleAnatomy(float2 uv, inout float3 albedo, float3 normalWS, float3 viewDirWS, float NdotL, float vertexColorR)
            {
                float4 mdef = SAMPLE_TEXTURE2D(_MuscleDefinitionTex, sampler_MuscleDefinitionTex, uv);
                float concave = mdef.r;
                float convex = mdef.g;

                float ao = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, uv).r;

                // modulate muscle strength with vertex color (R channel)
                float muscleStr = _MuscleStrength;
                muscleStr = lerp(muscleStr, muscleStr * vertexColorR, _VertexColorInfluence);

                float muscleEffect = saturate(NdotL) * muscleStr;
                muscleEffect += (1.0 - saturate(NdotL)) * muscleStr * 0.5;

                float3 shadowMix = lerp(albedo, _ShadowTint.rgb, concave * muscleEffect * (0.8 + 0.2 * ao));
                albedo = shadowMix;

                albedo = lerp(albedo, albedo + (_RimColor.rgb * 0.25), convex * muscleEffect * 0.6);

                float rim = 1.0 - saturate(dot(normalize(viewDirWS), normalWS));
                float rimTerm = pow(saturate(rim), _RimPower);
                albedo += _RimColor.rgb * rimTerm * 0.08;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                N = ApplyNormalMap(N, IN.tangentWS, IN.uv);

                Light mainLight = GetMainLight();
                float3 L = -mainLight.direction;
                float NdotL = saturate(dot(N, L));
                float3 V = normalize(IN.viewDirWS);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = _BaseColor.rgb;
                surfaceData.metallic = 0.0;
                surfaceData.smoothness = _Glossiness;
                surfaceData.specular = _SpecularStrength;
                surfaceData.occlusion = 1.0;
                surfaceData.emission = 0.0;
                surfaceData.alpha = 1.0;

                ApplyMuscleAnatomy(IN.uv, surfaceData.albedo, N, V, NdotL, IN.color.r);

                FragmentSurfaceInputs surfInputs;
                surfInputs.normalWS = N;
                surfInputs.viewDirWS = V;
                surfInputs.baseColor = float4(surfaceData.albedo, 1.0);
                surfInputs.metallic = surfaceData.metallic;
                surfInputs.smoothness = surfaceData.smoothness;
                surfInputs.occlusion = surfaceData.occlusion;
                surfInputs.emission = surfaceData.emission;
                surfInputs.alpha = surfaceData.alpha;

                half4 outCol = UniversalFragmentPBR(IN.positionCS, surfInputs, mainLight);
                return outCol;
            }
            ENDHLSL
        }
    }
    Fallback "Standard"
}
