Shader "SeeThroughAirframe/ThermalPlume"
{
    SubShader
    {
        Tags
        {
            "Queue" = "Overlay"
            "RenderType" = "Opaque"
            "IgnoreProjector" = "True"
            "DisableBatching" = "True"
        }

        Blend One One
        ZWrite Off
        ZTest LEqual
        Cull Off
        ColorMask R

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            float4x4 _PilotVisionPlumeVP;
            float _PilotVisionPlumeOpacity;
            float _PilotVisionPlumeTurbulence;
            sampler2D _PilotVisionSceneDepth;
            float4 _PilotVisionSceneZBufferParams;
            float4 _PilotVisionMaskSize;
            float _PilotVisionSceneDepthValid;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float4 screenPos : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 worldPosition = mul(
                    unity_ObjectToWorld,
                    float4(input.positionOS.xyz, 1.0));
                output.positionCS = mul(
                    _PilotVisionPlumeVP,
                    worldPosition);
                output.uv = input.uv;
                output.color = input.color;
                output.screenPos = ComputeScreenPos(output.positionCS);
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) *
                            43758.5453);
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float across = abs(input.uv.x * 2.0 - 1.0);
                float edge = saturate(1.0 - across);
                edge *= edge;

                float turbulence = _PilotVisionPlumeTurbulence;
                float2 p = input.uv * float2(8.0, 18.0);
                p.y -= _Time.y * 3.0;
                float noise =
                    Hash(floor(p)) * 0.55 +
                    Hash(floor(p * 2.0) + 7.0) * 0.30 +
                    Hash(floor(p * 4.0) + 19.0) * 0.15;
                noise = lerp(0.65, noise, turbulence);

                float along = input.uv.y;
                float core = saturate(1.0 - along * 1.15);
                core *= core;
                float tail = smoothstep(0.35, 1.0, along);
                float heat = edge *
                    (core * 0.75 + 0.25) *
                    noise *
                    (1.0 - tail * 0.55) *
                    saturate(input.color.a) *
                    _PilotVisionPlumeOpacity;
                return fixed4(saturate(heat), 0.0, 0.0, 0.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
