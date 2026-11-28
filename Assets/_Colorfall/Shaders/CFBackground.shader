// Full-screen painterly gradient backdrop with a soft central glow and fine grain.
Shader "Colorfall/Background"
{
    Properties
    {
        _Top ("Top", Color) = (0.73, 0.83, 0.87, 1)
        _Bottom ("Bottom", Color) = (0.90, 0.86, 0.79, 1)
        _GlowColor ("Glow", Color) = (1.0, 0.97, 0.90, 1)
        _GlowPos ("Glow position (uv)", Vector) = (0.5, 0.58, 0, 0)
        _GlowSize ("Glow size", Float) = 0.75
        _Grain ("Grain", Range(0, 0.1)) = 0.025
        _Saturation ("Saturation", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Background"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Top;
                float4 _Bottom;
                float4 _GlowColor;
                float4 _GlowPos;
                float _GlowSize;
                float _Grain;
                float _Saturation;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                // Full-screen triangle-free quad: positions are already in clip space (-1..1)
                #if UNITY_REVERSED_Z
                float z = 0.00001;
                #else
                float z = 0.99999;
                #endif
                o.positionCS = float4(v.positionOS.xy * 2.0, z, 1.0);
                // Match whatever flip the camera's projection applies when rendering to a texture
                o.positionCS.y *= _ProjectionParams.x;
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float t = smoothstep(0.0, 1.0, uv.y);
                float3 col = lerp(_Bottom.rgb, _Top.rgb, t);
                float2 g = (uv - _GlowPos.xy) * float2(_ScreenParams.x / _ScreenParams.y, 1.0);
                float glow = exp(-dot(g, g) / (_GlowSize * _GlowSize));
                col = lerp(col, _GlowColor.rgb, glow * 0.55);
                // vignette
                float2 vv = uv - 0.5;
                col *= 1.0 - dot(vv, vv) * 0.35;
                float l = dot(col, float3(0.299, 0.587, 0.114));
                col = lerp(l.xxx, col, _Saturation);
                col += (hash(uv * _ScreenParams.xy + frac(_Time.y)) - 0.5) * _Grain;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
