Shader "PGATR/Marine/Ocean Tessellation"
{
    Properties
    {
        [Header(Tessellation)]
        _TessellationNear ("Tessellation Near", Range(1, 64)) = 16
        _TessellationFar ("Tessellation Far", Range(1, 16)) = 3
        _TessellationNearDistance ("Near Distance", Float) = 12
        _TessellationFarDistance ("Far Distance", Float) = 70

        [Header(Wireframe)]
        [Toggle] _WireframeEnabled ("Wireframe Enabled", Float) = 0
        _WireThickness ("Wire Thickness", Range(0.002, 0.08)) = 0.018
        _WireColor ("Wire Color", Color) = (0.02, 0.95, 1, 1)

        [Header(Displacement Waves)]
        _DisplacementTex ("Displacement", 2D) = "gray" {}
        _WaveSpeed ("Wave Speed", Float) = 0.08
        _WaveScale ("Wave Scale", Float) = 0.08
        _WaveHeight ("Wave Height", Float) = 1.2

        [Header(Water Appearance)]
        _WaterColor ("Water Color", Color) = (0.03, 0.33, 0.55, 1)
        _Alpha ("Alpha", Range(0, 1)) = 0.84
        _BrightnessMin ("Brightness Min", Float) = 0.72
        _BrightnessMax ("Brightness Max", Float) = 1.18

        [Header(Foam)]
        _FoamColor ("Foam Color", Color) = (0.75, 0.95, 1, 1)
        _FoamStart ("Foam Start", Range(0, 1)) = 0.67
        _FoamEnd ("Foam End", Range(0, 1)) = 0.95
        _FoamIntensity ("Foam Intensity", Range(0, 2)) = 1

        [Header(Lighting)]
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 4
        _FresnelIntensity ("Fresnel Intensity", Range(0, 2)) = 0.45
        _SpecularIntensity ("Specular Intensity", Range(0, 2)) = 0.35
        _Smoothness ("Specular Smoothness", Range(8, 128)) = 48
        _NormalSampleDistance ("Normal Sample Distance", Range(0.05, 2)) = 0.35

        [Header(Depth Shore)]
        _DepthFadeDistance ("Depth Fade Distance", Range(0.01, 10)) = 1.5
        _DepthFadeMinAlpha ("Depth Fade Min Alpha", Range(0, 1)) = 0.15
        _ShoreFoamDistance ("Shore Foam Distance", Range(0.01, 10)) = 2.5
        _ShoreFoamIntensity ("Shore Foam Intensity", Range(0, 2)) = 1
        _ShoreFoamColor ("Shore Foam Color", Color) = (0.85, 0.97, 1, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma hull hull
            #pragma domain domain
            #pragma geometry geom
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_DisplacementTex);
            SAMPLER(sampler_DisplacementTex);

            CBUFFER_START(UnityPerMaterial)
                float _TessellationNear;
                float _TessellationFar;
                float _TessellationNearDistance;
                float _TessellationFarDistance;
                float _WireframeEnabled;
                float _WireThickness;
                float4 _WireColor;
                float4 _DisplacementTex_ST;
                float _WaveSpeed;
                float _WaveScale;
                float _WaveHeight;
                float4 _WaterColor;
                float _Alpha;
                float _BrightnessMin;
                float _BrightnessMax;
                float4 _FoamColor;
                float _FoamStart;
                float _FoamEnd;
                float _FoamIntensity;
                float _FresnelPower;
                float _FresnelIntensity;
                float _SpecularIntensity;
                float _Smoothness;
                float _NormalSampleDistance;
                float _DepthFadeDistance;
                float _DepthFadeMinAlpha;
                float _ShoreFoamDistance;
                float _ShoreFoamIntensity;
                float4 _ShoreFoamColor;
            CBUFFER_END

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct control_point
            {
                float4 vertex : INTERNALTESSPOS;
                float3 worldPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            struct patch_constants
            {
                float edge[3] : SV_TessFactor;
                float inside : SV_InsideTessFactor;
            };

            struct d2g
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float height01 : TEXCOORD2;
            };

            struct g2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float height01 : TEXCOORD2;
                float3 bary : TEXCOORD3;
            };

            control_point vert(appdata v)
            {
                control_point o;
                o.vertex = v.vertex;
                o.worldPos = TransformObjectToWorld(v.vertex.xyz);
                o.uv = v.uv * _DisplacementTex_ST.xy + _DisplacementTex_ST.zw;
                return o;
            }

            float TessellationForPoint(float3 worldPos)
            {
                float distanceToCamera = distance(worldPos, GetCameraPositionWS());
                float t = saturate((distanceToCamera - _TessellationNearDistance) / max(0.01, _TessellationFarDistance - _TessellationNearDistance));
                return lerp(_TessellationNear, _TessellationFar, t);
            }

            patch_constants PatchConstant(InputPatch<control_point, 3> patch)
            {
                float t0 = TessellationForPoint(patch[0].worldPos);
                float t1 = TessellationForPoint(patch[1].worldPos);
                float t2 = TessellationForPoint(patch[2].worldPos);

                patch_constants o;
                o.edge[0] = 0.5 * (t1 + t2);
                o.edge[1] = 0.5 * (t2 + t0);
                o.edge[2] = 0.5 * (t0 + t1);
                o.inside = (t0 + t1 + t2) / 3.0;
                return o;
            }

            [domain("tri")]
            [partitioning("fractional_odd")]
            [outputtopology("triangle_cw")]
            [patchconstantfunc("PatchConstant")]
            [outputcontrolpoints(3)]
            control_point hull(InputPatch<control_point, 3> patch, uint id : SV_OutputControlPointID)
            {
                return patch[id];
            }

            float SampleWave(float2 worldXZ)
            {
                float2 waveCoord = worldXZ * _DisplacementTex_ST.xy + _DisplacementTex_ST.zw;
                float2 uvA = waveCoord * _WaveScale + float2(_Time.y * _WaveSpeed, _Time.y * _WaveSpeed * 0.37);
                float2 uvB = waveCoord * (_WaveScale * 1.83) + float2(-_Time.y * _WaveSpeed * 0.43, _Time.y * _WaveSpeed * 0.71);
                float a = SAMPLE_TEXTURE2D_LOD(_DisplacementTex, sampler_DisplacementTex, uvA, 0).r;
                float b = SAMPLE_TEXTURE2D_LOD(_DisplacementTex, sampler_DisplacementTex, uvB, 0).r;
                float sine = sin((waveCoord.x + waveCoord.y) * 0.12 + _Time.y * 1.5) * 0.5 + 0.5;
                return saturate(a * 0.55 + b * 0.35 + sine * 0.10);
            }

            float3 ComputeSurfaceNormalWS(float3 worldPos)
            {
                float sampleDistance = max(0.01, _NormalSampleDistance);
                float2 sampleX = float2(sampleDistance, 0.0);
                float2 sampleZ = float2(0.0, sampleDistance);

                float heightL = (SampleWave(worldPos.xz - sampleX) - 0.5) * _WaveHeight;
                float heightR = (SampleWave(worldPos.xz + sampleX) - 0.5) * _WaveHeight;
                float heightD = (SampleWave(worldPos.xz - sampleZ) - 0.5) * _WaveHeight;
                float heightU = (SampleWave(worldPos.xz + sampleZ) - 0.5) * _WaveHeight;

                float3 tangentX = float3(sampleDistance * 2.0, heightR - heightL, 0.0);
                float3 tangentZ = float3(0.0, heightU - heightD, sampleDistance * 2.0);
                return normalize(cross(tangentZ, tangentX));
            }

            [domain("tri")]
            d2g domain(patch_constants constants, const OutputPatch<control_point, 3> patch, float3 bary : SV_DomainLocation)
            {
                float3 baseWorldPos = patch[0].worldPos * bary.x + patch[1].worldPos * bary.y + patch[2].worldPos * bary.z;
                float2 uv = patch[0].uv * bary.x + patch[1].uv * bary.y + patch[2].uv * bary.z;

                // Ocean displacement is authored in world space so object rotation and Y scale do not tilt or scale wave height.
                float height01 = SampleWave(baseWorldPos.xz);
                float displacement = (height01 - 0.5) * _WaveHeight;

                d2g o;
                o.worldPos = baseWorldPos + float3(0.0, displacement, 0.0);
                o.pos = TransformWorldToHClip(o.worldPos);
                o.uv = uv;
                o.height01 = height01;
                return o;
            }

            [maxvertexcount(3)]
            void geom(triangle d2g input[3], inout TriangleStream<g2f> stream)
            {
                g2f o;

                o.pos = input[0].pos;
                o.worldPos = input[0].worldPos;
                o.uv = input[0].uv;
                o.height01 = input[0].height01;
                o.bary = float3(1, 0, 0);
                stream.Append(o);

                o.pos = input[1].pos;
                o.worldPos = input[1].worldPos;
                o.uv = input[1].uv;
                o.height01 = input[1].height01;
                o.bary = float3(0, 1, 0);
                stream.Append(o);

                o.pos = input[2].pos;
                o.worldPos = input[2].worldPos;
                o.uv = input[2].uv;
                o.height01 = input[2].height01;
                o.bary = float3(0, 0, 1);
                stream.Append(o);
            }

            half4 frag(g2f i) : SV_Target
            {
                float foamEnd = max(_FoamStart + 0.001, _FoamEnd);
                float foam = smoothstep(_FoamStart, foamEnd, i.height01) * _FoamIntensity;
                float3 color = lerp(_WaterColor.rgb, _FoamColor.rgb, saturate(foam));
                color *= lerp(_BrightnessMin, _BrightnessMax, i.height01);

                float3 normalWS = ComputeSurfaceNormalWS(i.worldPos);
                float3 viewDirWS = normalize(GetCameraPositionWS() - i.worldPos);
                float4 shadowCoord = TransformWorldToShadowCoord(i.worldPos);
                Light mainLight = GetMainLight(shadowCoord);
                float lightAttenuation = mainLight.distanceAttenuation * mainLight.shadowAttenuation;

                float nDotL = saturate(dot(normalWS, mainLight.direction));
                float3 diffuse = lerp(float3(0.45, 0.45, 0.45), float3(1.0, 1.0, 1.0), nDotL * lightAttenuation) * mainLight.color;
                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                float specular = pow(saturate(dot(normalWS, halfDir)), max(1.0, _Smoothness)) * _SpecularIntensity * lightAttenuation;
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _FresnelPower) * _FresnelIntensity;
                color = color * diffuse + mainLight.color * specular + _FoamColor.rgb * fresnel;

                float2 screenUV = GetNormalizedScreenSpaceUV(i.pos);
                float sceneRawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = unity_OrthoParams.w == 0.0 ? LinearEyeDepth(sceneRawDepth, _ZBufferParams) : LinearDepthToEyeDepth(sceneRawDepth);
                float waterEyeDepth = LinearEyeDepth(i.worldPos, GetWorldToViewMatrix());
                float depthDelta = max(0.0, sceneEyeDepth - waterEyeDepth);
                float intersectionFade = saturate(depthDelta / max(0.001, _DepthFadeDistance));
                float shoreFoam = (1.0 - saturate(depthDelta / max(0.001, _ShoreFoamDistance))) * _ShoreFoamIntensity;
                color = lerp(color, _ShoreFoamColor.rgb, saturate(shoreFoam));

                float edge = min(i.bary.x, min(i.bary.y, i.bary.z));
                float wire = 1.0 - smoothstep(_WireThickness, _WireThickness * 1.8, edge);
                color = lerp(color, _WireColor.rgb, wire * saturate(_WireframeEnabled));

                float alpha = lerp(_DepthFadeMinAlpha, _Alpha, intersectionFade);
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
