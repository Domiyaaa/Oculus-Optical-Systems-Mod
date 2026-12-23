Shader "SeeThroughAirframe/DepthCopy"
{
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            UNITY_DECLARE_DEPTH_TEXTURE(_PilotVisionSourceDepth);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = UnityObjectToClipPos(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float depth = SAMPLE_DEPTH_TEXTURE(
                    _PilotVisionSourceDepth,
                    input.uv);
                return float4(depth, 0.0, 0.0, 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
