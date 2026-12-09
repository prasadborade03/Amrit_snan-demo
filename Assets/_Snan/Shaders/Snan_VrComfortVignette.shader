Shader "Snan/VrComfortVignette"
{
    Properties
    {
        [MainColor] _Color("Vignette Color", Color) = (0.04, 0.02, 0.08, 1.0)
        _Intensity("Intensity", Range(0.0, 1.0)) = 0.0
        _InnerRadius("Inner Clear Radius", Range(0.1, 0.7)) = 0.28
        _OuterRadius("Outer Dark Radius", Range(0.3, 1.0)) = 0.62
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+120"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "VrComfortVignette"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _Color;
            half _Intensity;
            half _InnerRadius;
            half _OuterRadius;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 centered = input.uv - float2(0.5, 0.5);
                float dist = length(centered) * 1.41421356;
                half innerR = lerp(_InnerRadius, _InnerRadius * 0.65h, saturate(_Intensity));
                half outerR = max(innerR + 0.05h, _OuterRadius);
                half mask = smoothstep(innerR, outerR, (half)dist);
                half alpha = saturate(mask * _Intensity) * _Color.a;
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
