Shader "SeeThroughAirframe/TargetMask"
{
    Properties
    {
        _MaskAlpha ("Mask Alpha", Float) = 1.0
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

        Blend Off
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            float4x4 _PilotVisionTargetMaskVP;
            float _MaskAlpha;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 worldPosition = mul(
                    unity_ObjectToWorld,
                    float4(input.positionOS.xyz, 1.0));
                output.positionCS = mul(_PilotVisionTargetMaskVP, worldPosition);
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                // R is the per-unit heat/signature fill, G is the full
                // silhouette shape. The feed shader scales the fill by IR
                // strength but keeps a full-strength rim from G.
                return fixed4(saturate(_MaskAlpha), 1.0, 0.0, 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
