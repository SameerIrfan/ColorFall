// Porcelain / brass / glazed surfaces for the "Luminous Ceramic" style.
// Soft wrap lighting, glossy highlight, rim, vertex-colour AO and the restoration desaturation.
Shader "Colorfall/Ceramic"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.94, 0.93, 0.90, 1)
        _Gloss ("Gloss (spec power)", Range(2, 256)) = 48
        _Spec ("Specular", Range(0, 2)) = 0.45
        _Metal ("Metal (brass)", Range(0, 1)) = 0
        _Rim ("Rim", Range(0, 1)) = 0.25
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.45
        _Restorable ("Restorable (pale until restored)", Range(0, 1)) = 0
        _Emission ("Emission", Range(0, 4)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Gloss;
            float _Spec;
            float _Metal;
            float _Rim;
            float _Wrap;
            float _Restorable;
            float _Emission;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CFCommon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : COLOR;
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
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 albedo = _BaseColor.rgb * i.color.rgb;
                float ao = i.color.a;

                if (_Restorable > 0.5)
                {
                    float r = CF_RestoreMask(i.positionWS);
                    albedo = lerp(CF_Pale(albedo), albedo, r);
                }

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                float atten = light.shadowAttenuation * light.distanceAttenuation;
                float ndl = dot(n, light.direction);
                float wrap = saturate((ndl + _Wrap) / (1.0 + _Wrap));
                wrap = wrap * wrap * (3.0 - 2.0 * wrap); // soft porcelain falloff
                float shadow = lerp(0.55, 1.0, atten);
                float3 diffuse = albedo * light.color * wrap * shadow;

                float3 ambient = albedo * CF_Ambient(n) * lerp(0.55, 1.0, ao);

                float3 h = normalize(light.direction + viewDir);
                float spec = pow(saturate(dot(n, h)), _Gloss) * _Spec * atten;
                float3 specColor = lerp(float3(1, 1, 1), albedo * 1.6, _Metal);

                // Fake environment reflection for brass: warm sky / dark ground gradient
                float3 refl = reflect(-viewDir, n);
                float3 env = lerp(float3(0.20, 0.15, 0.10), float3(1.0, 0.92, 0.75), saturate(refl.y * 0.6 + 0.5));
                float3 metalEnv = albedo * env * _Metal * 0.9;

                float fres = pow(1.0 - saturate(dot(n, viewDir)), 3.0);
                float3 rim = fres * _Rim * CF_Ambient(float3(0, 1, 0)) * lerp(1.0, 0.6, _Metal);

                float3 col = lerp(diffuse + ambient, diffuse * 0.35 + ambient * 0.5 + metalEnv, _Metal);
                col += spec * specColor + rim;
                col += albedo * _Emission;
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float3 nws = TransformObjectToWorldNormal(v.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs;
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); return o; }
            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
