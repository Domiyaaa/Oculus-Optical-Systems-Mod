Shader "SeeThroughAirframe/ThermalEffectMask"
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
        BlendOp Max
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

            float4x4 _PilotVisionEffectMaskVP;
            sampler2D _ParticleMaskTex;
            float _ParticleMaskAlpha;
            float _ParticleMaskCold;
            float _ParticleMaskVertexColor;
            float _ParticleMaskShapeMode;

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
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 worldPosition = mul(
                    unity_ObjectToWorld,
                    float4(input.positionOS.xyz, 1.0));
                output.positionCS = mul(
                    _PilotVisionEffectMaskVP,
                    worldPosition);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float4 tex = tex2D(_ParticleMaskTex, input.uv);
                float rgbShape = max(tex.r, max(tex.g, tex.b));
                float alphaShape = tex.a;
                float shape;
                if (_ParticleMaskShapeMode > 0.5)
                {
                    // Additive flame/motor textures store their shape in RGB.
                    shape = rgbShape;
                }
                else
                {
                    // Alpha-blended smoke keeps its soft alpha silhouette.
                    // Do not multiply by RGB: dark smoke RGB would hollow
                    // out the center of the puff.
                    shape = alphaShape;
                    if (shape > 0.999)
                    {
                        shape = rgbShape;
                    }
                }

                float vertexAlpha = lerp(
                    1.0,
                    saturate(input.color.a),
                    saturate(_ParticleMaskVertexColor));
                float alpha = saturate(shape * vertexAlpha) *
                    saturate(_ParticleMaskAlpha);
                float cold = saturate(_ParticleMaskCold);
                return fixed4(
                    alpha * (1.0 - cold),
                    alpha * cold,
                    alpha,
                    1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
