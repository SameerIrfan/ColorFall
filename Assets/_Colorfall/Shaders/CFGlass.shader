// Stylised transparent glass: fresnel-tinted edges, sharp highlight, fake sky reflection.
// No refraction / grab pass (mobile-friendly, GDD 9.4).
Shader "Colorfall/Glass"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.85, 0.95, 1.0, 1)
        _Alpha ("Face alpha", Range(0, 1)) = 0.12
        _EdgeAlpha ("Edge alpha", Range(0, 1)) = 0.75
        _EdgePower ("Edge power", Range(0.5, 8)) = 2.2
        _Gloss ("Gloss", Range(8, 512)) = 160
        _Spec ("Specular", Range(0, 4)) = 1.6
        _Glow ("Glow (HDR boost)", Range(0, 4)) = 0
        _EdgeTint ("Edge tint", Color) = (0.36, 0.52, 0.62, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CFCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Alpha;
                float _EdgeAlpha;
                float _EdgePower;
                float _Gloss;
                float _Spec;
                float _Glow;
                float4 _EdgeTint;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light light = GetMainLight();
                float ndv = saturate(dot(n, v));
                float fres = pow(1.0 - ndv, _EdgePower);
                float alpha = saturate(lerp(_Alpha, _EdgeAlpha, fres));

                float3 refl = reflect(-v, n);
                float3 sky = CF_Ambient(float3(0, 1, 0));
                float3 env = lerp(float3(0.55, 0.52, 0.50), sky * 1.25, saturate(refl.y * 0.7 + 0.45));
                float3 body = lerp(_Tint.rgb * env, _EdgeTint.rgb, saturate(fres * 1.3));

                float3 h = normalize(light.direction + v);
                float spec = pow(saturate(dot(n, h)), _Gloss) * _Spec;
                // A second, softer "window" highlight sells the glass
                float spec2 = pow(saturate(dot(n, normalize(float3(-0.4, 0.8, 0.45) + v))), _Gloss * 0.25) * _Spec * 0.25;

                float3 col = body * alpha + (spec + spec2) * light.color + _Tint.rgb * _Glow * alpha;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
