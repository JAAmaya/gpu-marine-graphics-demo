Shader "PGATR/Marine/Seagull Compute Geometry"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Scale ("Global Scale", Float) = 1
        _WingSpeed ("Wing Speed", Float) = 6
        _WingAmplitude ("Wing Amplitude", Float) = 0.45
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite On

        Pass
        {
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct CreatureState
            {
                float3 position;
                float3 velocity;
                float scale;
                float phase;
                float variation;
            };

            StructuredBuffer<CreatureState> _Creatures;

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Tint;
                float _Scale;
                float _WingSpeed;
                float _WingAmplitude;
            CBUFFER_END

            struct v2g
            {
                float3 worldPos : TEXCOORD0;
                float3 velocity : TEXCOORD1;
                float scale : TEXCOORD2;
                float phase : TEXCOORD3;
                float variation : TEXCOORD4;
            };

            struct g2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            v2g vert(uint vertexID : SV_VertexID)
            {
                CreatureState creature = _Creatures[vertexID];
                v2g o;
                o.worldPos = creature.position;
                o.velocity = creature.velocity;
                o.scale = creature.scale;
                o.phase = creature.phase;
                o.variation = creature.variation;
                return o;
            }

            void EmitVertexWorld(inout TriangleStream<g2f> stream, float3 worldPos, float2 uv, float4 color)
            {
                g2f o;
                o.pos = TransformWorldToHClip(worldPos);
                o.uv = uv * _MainTex_ST.xy + _MainTex_ST.zw;
                o.color = color;
                stream.Append(o);
            }

            void EmitTri(inout TriangleStream<g2f> stream, float3 a, float3 b, float3 c, float2 uva, float2 uvb, float2 uvc, float4 color)
            {
                EmitVertexWorld(stream, a, uva, color);
                EmitVertexWorld(stream, b, uvb, color);
                EmitVertexWorld(stream, c, uvc, color);
                stream.RestartStrip();
            }

            [maxvertexcount(18)]
            void geom(point v2g input[1], inout TriangleStream<g2f> stream)
            {
                float3 center = input[0].worldPos;
                float scale = max(0.05, input[0].scale * _Scale);
                float flap = sin(_Time.y * _WingSpeed + input[0].phase) * _WingAmplitude * scale;

                float3 forward = normalize(input[0].velocity);
                forward.y = 0;
                forward = normalize(forward + float3(0.0001, 0, 0.0001));
                float3 up = float3(0, 1, 0);
                float3 right = normalize(cross(up, forward));

                float bodyHalf = 0.18 * scale;
                float bodyLength = 0.42 * scale;
                float wingSpan = 0.85 * scale;
                float wingDepth = 0.18 * scale;

                float3 nose = center + forward * bodyLength;
                float3 tail = center - forward * bodyLength;
                float3 bodyL = center - right * bodyHalf;
                float3 bodyR = center + right * bodyHalf;

                float3 leftTip = center - right * wingSpan + up * flap - forward * wingDepth;
                float3 rightTip = center + right * wingSpan + up * flap - forward * wingDepth;
                float3 leftBack = center - right * (bodyHalf * 0.45) - forward * wingDepth;
                float3 rightBack = center + right * (bodyHalf * 0.45) - forward * wingDepth;

                float4 color = _Tint;
                color.rgb *= lerp(0.85, 1.15, saturate(input[0].variation));

                EmitTri(stream, nose, bodyL, bodyR, float2(0.5, 1), float2(0.35, 0.45), float2(0.65, 0.45), color);
                EmitTri(stream, tail, bodyR, bodyL, float2(0.5, 0), float2(0.65, 0.45), float2(0.35, 0.45), color);
                EmitTri(stream, bodyL, leftTip, leftBack, float2(0.45, 0.5), float2(0, 0.55), float2(0.35, 0.25), color);
                EmitTri(stream, bodyL, nose, leftTip, float2(0.45, 0.5), float2(0.5, 0.9), float2(0, 0.55), color);
                EmitTri(stream, bodyR, rightBack, rightTip, float2(0.55, 0.5), float2(0.65, 0.25), float2(1, 0.55), color);
                EmitTri(stream, bodyR, rightTip, nose, float2(0.55, 0.5), float2(1, 0.55), float2(0.5, 0.9), color);
            }

            half4 frag(g2f i) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                clip(col.a - 0.08);
                return col;
            }
            ENDHLSL
        }
    }
}
