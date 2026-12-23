Shader "SeeThroughAirframe/ThermalBodyMask"
{
    Properties
    {
        // Capability marker read by the C# renderer. Its presence means the
        // bundle was built with the instanced thermal mask shader.
        _PilotVisionThermalInstancingVersion ("Thermal Instancing Version", Float) = 1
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

        // Pass 0: mask-local depth prepass. The depth buffer belongs to the
        // mask and is never prefilled from scene depth, so terrain and
        // buildings still cannot occlude the mask. It only keeps the
        // nearest exterior surface, which stops internal bays, nozzles,
        // and gear from painting through the hull.
        Pass
        {
            Blend Off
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
                output.positionCS = mul(
                    _PilotVisionTargetMaskVP,
                    worldPosition);
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                return fixed4(0.0, 0.0, 0.0, 0.0);
            }
            ENDCG
        }

        // Pass 1: exterior body fill. ZTest LEqual accepts only fragments
        // at the nearest prepass depth, so hidden interior geometry is
        // rejected while visibly open bay surfaces remain.
        Pass
        {
            Blend Off
            ZWrite Off
            ZTest LEqual
            Cull Off

            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ STA_INSTANCED_HEAT
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            float4x4 _PilotVisionTargetMaskVP;
            float _PilotVisionThermalMaskHeatOnly;

            // In the STA_INSTANCED_HEAT variant the heat is read from the
            // MaterialPropertyBlock per-instance array. The fallback variant
            // keeps the original plain global float used by DrawRenderer.
#ifdef STA_INSTANCED_HEAT
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _PilotVisionThermalMaskIntensity)
            UNITY_INSTANCING_BUFFER_END(Props)
#else
            float _PilotVisionThermalMaskIntensity;
#endif

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float4 worldPosition = mul(
                    unity_ObjectToWorld,
                    float4(input.positionOS.xyz, 1.0));
                output.positionCS = mul(
                    _PilotVisionTargetMaskVP,
                    worldPosition);
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
#ifdef STA_INSTANCED_HEAT
                float intensity = saturate(
                    UNITY_ACCESS_INSTANCED_PROP(
                        Props,
                        _PilotVisionThermalMaskIntensity));
#else
                float intensity = saturate(
                    _PilotVisionThermalMaskIntensity);
#endif
                if (_PilotVisionThermalMaskHeatOnly > 0.5)
                {
                    return fixed4(intensity, 0.0, 0.0, 1.0);
                }

                return fixed4(1.0, intensity, 0.0, 1.0);
            }
            ENDCG
        }

        // Pass 2: hot exhaust. Drawn only from rear/side views so a visible
        // nozzle or afterburner flame can beat the surrounding nacelle
        // without painting through the aircraft from the front.
        Pass
        {
            Blend Off
            ZWrite Off
            ZTest Always
            Offset -1, -1
            Cull Off

            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ STA_INSTANCED_HEAT
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            float4x4 _PilotVisionTargetMaskVP;
            float _PilotVisionThermalMaskHeatOnly;

#ifdef STA_INSTANCED_HEAT
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _PilotVisionThermalMaskIntensity)
            UNITY_INSTANCING_BUFFER_END(Props)
#else
            float _PilotVisionThermalMaskIntensity;
#endif

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float4 worldPosition = mul(
                    unity_ObjectToWorld,
                    float4(input.positionOS.xyz, 1.0));
                output.positionCS = mul(
                    _PilotVisionTargetMaskVP,
                    worldPosition);
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
#ifdef STA_INSTANCED_HEAT
                float intensity = saturate(
                    UNITY_ACCESS_INSTANCED_PROP(
                        Props,
                        _PilotVisionThermalMaskIntensity));
#else
                float intensity = saturate(
                    _PilotVisionThermalMaskIntensity);
#endif
                if (_PilotVisionThermalMaskHeatOnly > 0.5)
                {
                    return fixed4(intensity, 0.0, 0.0, 1.0);
                }

                return fixed4(1.0, intensity, 0.0, 1.0);
            }
            ENDCG
        }

        // Pass 3: aircraft afterburner plume. R carries IR heat and G
        // marks aircraft-only coverage, so missiles never join the hull
        // silhouette. ZTest LEqual rejects plume fragments hidden by the
        // exterior hull prepass.
        Pass
        {
            Blend Off
            ZWrite Off
            ZTest LEqual
            Cull Off

            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            float4x4 _PilotVisionTargetMaskVP;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 worldPosition = mul(
                    unity_ObjectToWorld,
                    float4(input.positionOS.xyz, 1.0));
                output.positionCS = mul(
                    _PilotVisionTargetMaskVP,
                    worldPosition);
                output.color = input.color;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                return fixed4(
                    saturate(input.color.g),
                    saturate(input.color.r),
                    0.0,
                    1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
