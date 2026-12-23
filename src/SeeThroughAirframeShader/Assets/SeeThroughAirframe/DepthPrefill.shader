Shader "SeeThroughAirframe/DepthPrefill"
{
    SubShader
    {
        Cull Off
        ZWrite On
        ZTest Always
        ColorMask 0

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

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
                // Full-screen quad vertices are supplied in clip space.
                output.positionCS = float4(
                    input.positionOS.xy,
                    0.0,
                    1.0);
                output.uv = input.uv;
#if UNITY_UV_STARTS_AT_TOP
                // The mask geometry is projected with the D3D/Vulkan
                // render-to-texture VP. Match its vertical orientation
                // when writing the prefilled scene depth.
                output.uv.y = 1.0 - output.uv.y;
#endif
                return output;
            }

            float4 Frag(
                Varyings input,
                out float fragmentDepth : SV_Depth) : SV_Target
            {
                fragmentDepth = tex2D(_MainTex, input.uv).r;
                return 0.0;
            }
            ENDCG
        }
    }

    Fallback Off
}
