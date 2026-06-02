Shader "PGATR/Marine/Fish Compute Geometry"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Scale ("Global Scale", Float) = 1
        _TailSpeed ("Tail Speed", Float) = 8
        _TailAmplitude ("Tail Amplitude", Float) = 0.55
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
                float _TailSpeed;
                float _TailAmplitude;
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

                float3 forward = normalize(input[0].velocity);
                forward.y = 0;
                forward = normalize(forward + float3(0.0001, 0, 0.0001));
                float3 right = normalize(cross(float3(0, 1, 0), forward));
                float3 up = float3(0, 1, 0);

                float swim = sin(_Time.y * _TailSpeed + input[0].phase);
                float tailSwing = swim * _TailAmplitude * scale;
                float halfHeight = 0.24 * scale;
                float halfWidth = 0.08 * scale;
                float bodyFront = 0.58 * scale;
                float bodyBack = 0.36 * scale;
                float tailLength = 0.58 * scale;

                float3 nose = center + forward * bodyFront;
                float3 bodyTop = center + up * halfHeight;
                float3 bodyBottom = center - up * halfHeight;
                float3 side = center + right * halfWidth;
                float3 tailRoot = center - forward * bodyBack;
                float3 tailBaseTop = tailRoot + up * (halfHeight * 0.78);
                float3 tailBaseBottom = tailRoot - up * (halfHeight * 0.78);
                float3 tailTip = tailRoot - forward * tailLength + right * tailSwing;

                float4 color = _Tint;
                color.rgb *= lerp(0.8, 1.2, saturate(input[0].variation));

                EmitTri(stream, nose, bodyTop, side, float2(1, 0.5), float2(0.58, 1), float2(0.55, 0.5), color);
                EmitTri(stream, nose, side, bodyBottom, float2(1, 0.5), float2(0.55, 0.5), float2(0.58, 0), color);
                EmitTri(stream, tailBaseTop, side, bodyTop, float2(0.28, 0.82), float2(0.55, 0.5), float2(0.58, 1), color);
                EmitTri(stream, tailBaseBottom, bodyBottom, side, float2(0.28, 0.18), float2(0.58, 0), float2(0.55, 0.5), color);
                EmitTri(stream, tailBaseTop, tailBaseBottom, side, float2(0.28, 0.82), float2(0.28, 0.18), float2(0.55, 0.5), color);
                EmitTri(stream, tailBaseTop, tailTip, tailBaseBottom, float2(0.28, 0.82), float2(0, 0.5), float2(0.28, 0.18), color);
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
