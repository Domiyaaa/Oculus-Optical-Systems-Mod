Shader "SeeThroughAirframe/TargetMask"
{
    Properties
    {
        // Capability marker read by the C# renderer. Its presence means the
        // bundle was built with the instanced mask shader.
        _PilotVisionInstancingVersion ("Instancing Version", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Overlay"
            "RenderType" = "Opaque"
            "IgnoreProjector" = "True"
            "DisableBatching" = "True"
        }

        // Pass 0: mask-local depth prepass. This depth buffer belongs to
        // the mask target and is never prefilled from scene depth, so
        // terrain and buildings still cannot occlude the mask. Writing
        // only the nearest exterior surface keeps internal bays, nozzles,
        // and gear from painting through the hull.
        Pass
        {
            ColorMask 0
            ZWrite On
            ZTest LEqual
            Cull Off

            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            float4x4 _PilotVisionTargetMaskVP;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float4 worldPosition = mul(
                    unity_ObjectToWorld,
                    float4(input.positionOS.xyz, 1.0));
                output.positionCS = mul(_PilotVisionTargetMaskVP, worldPosition);
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                return fixed4(0.0, 0.0, 0.0, 0.0);
            }
            ENDCG
        }

        // Pass 1: exterior-only fill. ZTest LEqual against the prepass
        // depth keeps only fragments that match the visible outer hull.
        Pass
        {
            Blend Off
            ZWrite Off
            ZTest LEqual
            Cull Off

            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            float4x4 _PilotVisionTargetMaskVP;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float4 worldPosition = mul(
                    unity_ObjectToWorld,
                    float4(input.positionOS.xyz, 1.0));
                output.positionCS = mul(_PilotVisionTargetMaskVP, worldPosition);
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                return fixed4(1.0, 1.0, 1.0, 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
