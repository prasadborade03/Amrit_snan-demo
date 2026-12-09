Shader "Snan/Water"
{
    Properties
    {
        _ShallowColor("Shallow Color", Color) = (0.18, 0.44, 0.45, 0.72)
        _DeepColor("Deep Color", Color) = (0.07, 0.24, 0.28, 0.90)
        _UndersideColor("Underside Color", Color) = (0.10, 0.34, 0.38, 0.65)
        _FoamColor("Foam Color", Color) = (0.94, 0.96, 0.97, 0.85)
        [NoScaleOffset] _NormalMapA("Normal Map A", 2D) = "bump" {}
        [NoScaleOffset] _NormalMapB("Normal Map B", 2D) = "bump" {}
        _FlowDir("Flow Dir (XY = dir*speed)", Vector) = (0.25, 0.0, 0.0, 0.0)
        _NormalScale("Normal Tiling", Float) = 0.22
        _NormalStrength("Normal Strength", Range(0.0, 1.5)) = 0.45
        _FresnelPower("Fresnel Power", Range(0.5, 8.0)) = 3.2
        _ReflectionStrength("Reflection Strength", Range(0.0, 1.0)) = 0.45
        _SpecularPower("Specular Power", Range(4.0, 128.0)) = 48.0
        _SpecularStrength("Specular Strength", Range(0.0, 2.0)) = 0.45
        _OpacityMin("Min Opacity", Range(0.1, 1.0)) = 0.58
        _OpacityMax("Max Opacity", Range(0.1, 1.0)) = 0.94
        _WaveAmp("Wave Amplitude", Range(0.0, 0.1)) = 0.01
        _WaveFreq("Wave Frequency", Float) = 1.6
        _FoamStrength("Foam Strength", Range(0.0, 1.0)) = 0.55
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"

            TEXTURE2D(_NormalMapA);
            SAMPLER(sampler_NormalMapA);
            TEXTURE2D(_NormalMapB);
            SAMPLER(sampler_NormalMapB);

            half4 _ShallowColor;
            half4 _DeepColor;
            half4 _UndersideColor;
            half4 _FoamColor;
            float4 _FlowDir;
            float _NormalScale;
            half _NormalStrength;
            half _FresnelPower;
            half _ReflectionStrength;
            half _SpecularPower;
            half _SpecularStrength;
            half _OpacityMin;
            half _OpacityMax;
            float _WaveAmp;
            float _WaveFreq;
            half _FoamStrength;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float fogCoord : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float wave = sin(posWS.x * 1.1 + posWS.z * 0.8 + _Time.y * _WaveFreq) * _WaveAmp;
                posWS.y += wave;

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.fogCoord = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input, FRONT_FACE_TYPE isFrontFace : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 flow = _FlowDir.xy;
                float2 uvA = input.positionWS.xz * _NormalScale + flow * _Time.y;
                float2 uvB = input.positionWS.xz * (_NormalScale * 1.73) - float2(flow.y, -flow.x) * (_Time.y * 0.72) + flow * (_Time.y * 0.35);

                half3 nA = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMapA, sampler_NormalMapA, uvA), _NormalStrength);
                half3 nB = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMapB, sampler_NormalMapB, uvB), _NormalStrength * 0.85h);
                half3 tangentN = normalize(half3(nA.xy + nB.xy, 1.0h));

                // Plane normal perturbation in world XZ (assuming mostly horizontal water plane)
                half3 baseN = normalize(input.normalWS);
                half3 worldN = normalize(half3(baseN.x + tangentN.x, baseN.y, baseN.z + tangentN.y));

                half frontSign = IS_FRONT_VFACE(isFrontFace, 1.0h, -1.0h);
                worldN *= frontSign;

                half3 viewDirWS = normalize(_WorldSpaceCameraPos - input.positionWS);
                half ndotv = saturate(dot(worldN, viewDirWS));
                half fresnel = pow(1.0h - ndotv, _FresnelPower);

                Light mainLight = GetMainLight();
                half3 halfVec = normalize(mainLight.direction + viewDirWS);
                half spec = pow(saturate(dot(worldN, halfVec)), _SpecularPower) * _SpecularStrength;
                half3 specColor = mainLight.color * spec;

                half depthFactor = saturate(input.color.r);
                half foamMask = saturate(input.color.g) * _FoamStrength;

                half4 topWater = lerp(_ShallowColor, _DeepColor, depthFactor);
                half3 reflectDir = reflect(-viewDirWS, worldN);
                half4 encodedEnv = half4(SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, reflectDir, 1.0));
                half3 skyRefl = DecodeHDREnvironment(encodedEnv, unity_SpecCube0_HDR);

                half3 topRgb = lerp(topWater.rgb, skyRefl, fresnel * _ReflectionStrength) + specColor;
                topRgb = lerp(topRgb, _FoamColor.rgb, foamMask);
                half topAlpha = saturate(lerp(_OpacityMin, _OpacityMax, max(fresnel, depthFactor * 0.7h)) + foamMask * 0.35h);

                half3 underRgb = lerp(_UndersideColor.rgb, skyRefl * 0.45h + _UndersideColor.rgb * 0.55h, fresnel * 0.5h) + specColor * 0.35h;
                half underAlpha = saturate(lerp(_UndersideColor.a * 0.65h, _UndersideColor.a, fresnel));

                half3 finalRgb = IS_FRONT_VFACE(isFrontFace, topRgb, underRgb);
                half finalAlpha = IS_FRONT_VFACE(isFrontFace, topAlpha, underAlpha);

                finalRgb = MixFog(finalRgb, input.fogCoord);
                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
}
