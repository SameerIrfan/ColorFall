// Liquid inside glass.
//  Tube mode: an arm mesh with uv.x = 0 at the hub and 1 at the port edge. _Fill reveals it
//             from the port inward (_Inward = 1) or from the hub outward (_Inward = 0).
//  Volume mode (_Volume = 1): clipped by an object-space level; back faces draw the liquid
//             surface so a convex container looks filled.
Shader "Colorfall/Liquid"
{
    Properties
    {
        _Color ("Color", Color) = (0.15, 0.86, 0.88, 1)
        _Fill ("Fill", Range(0, 1)) = 1
        _Inward ("Inward", Float) = 1
        _Volume ("Volume mode", Float) = 0
        _Level ("Volume level (object Y)", Float) = 0
        _Wobble ("Wobble", Float) = 0
        _FlowSpeed ("Flow speed", Float) = 1.6
        _Glow ("Glow", Range(0, 3)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CFCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Fill;
                float _Inward;
                float _Volume;
                float _Level;
                float _Wobble;
                float _FlowSpeed;
                float _Glow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float t = _Time.y;
                float3 c = _Color.rgb;
                float front01 = 1;

                if (_Volume > 0.5)
                {
                    float wob = sin(t * 5.0 + i.positionOS.x * 9.0) * _Wobble + cos(t * 4.1 + i.positionOS.z * 8.0) * _Wobble;
                    clip(_Level + wob - i.positionOS.y);
                    if (!front)
                    {
                        // Liquid surface seen through the cut: bright, slightly lighter disc
                        return half4(c * 1.25 + 0.08 + c * _Glow, 1);
                    }
                }
                else
                {
                    if (!front) discard;
                    float x = i.uv.x;
                    float edge = _Inward > 0.5 ? (1.0 - _Fill) : _Fill;
                    if (_Fill <= 0.001) discard;
                    if (_Inward > 0.5) clip(x - edge + 0.0001); else clip(edge - x + 0.0001);
                    // distance from the moving front (meniscus glow)
                    float d = _Inward > 0.5 ? (x - edge) : (edge - x);
                    front01 = saturate(d * 14.0);
                }

                float3 n = normalize(i.normalWS);
                if (!front) n = -n;
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light light = GetMainLight();
                float ndl = saturate(dot(n, light.direction) * 0.5 + 0.5);

                // Flow streaks travel along the arm
                float dir = _Inward > 0.5 ? 1.0 : -1.0;
                float streak = sin((i.uv.x * 18.0 + dir * t * _FlowSpeed * 6.0)) * 0.5 + 0.5;
                streak = smoothstep(0.65, 1.0, streak) * (1.0 - _Volume) * 0.18;

                float3 h = normalize(light.direction + v);
                float spec = pow(saturate(dot(n, h)), 90.0) * 1.2;
                float fres = pow(1.0 - saturate(dot(n, v)), 2.5);

                float3 col = c * (0.55 + 0.55 * ndl) + c * _Glow + streak + spec + fres * (c * 0.6 + 0.15);
                col += (1.0 - front01) * (c * 0.8 + 0.25); // glowing leading edge
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
