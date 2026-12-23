Shader "SeeThroughAirframe/ExplosionMask"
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
        ColorMask RGBA

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            float4x4 _PilotVisionExplosionVP;
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _HasTexture;
            float _Channel;
            float _Intensity;
            float _Mode;
            float _RingInner;
            float _RingOuter;
            float _Softness;
            float _Turbulence;
            float _AlphaOnly;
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
                    _PilotVisionExplosionVP,
                    worldPosition);
                output.uv = input.uv;
                output.color = input.color;
                output.screenPos = ComputeScreenPos(output.positionCS);
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float radialDistance = length(p);
                float radial = saturate(1.0 - radialDistance);
                radial *= radial;

                float2 uv = input.uv;
                if (_Turbulence > 0.0001)
                {
                    float2 warp = float2(
                        sin(uv.y * 14.0 + _Time.y * 2.3),
                        cos(uv.x * 12.0 - _Time.y * 1.9));
                    uv += warp * _Turbulence * 0.04;
                }

                float tex = 0.0;
                if (_HasTexture > 0.5)
                {
                    fixed4 sampleColor = tex2D(_MainTex, uv);
                    if (_AlphaOnly > 0.5)
                    {
                        // Smoke/dust shape lives in alpha; RGB luma is
                        // often white and would fill the whole quad.
                        // Soften the source alpha so halftone/dithered
                        // particle textures do not read as hard dots.
                        float2 maskTexel =
                            _MainTex_TexelSize.xy * 1.5;
                        float softAlpha = sampleColor.a;
                        softAlpha += tex2D(
                            _MainTex,
                            uv + float2(maskTexel.x, 0.0)).a;
                        softAlpha += tex2D(
                            _MainTex,
                            uv - float2(maskTexel.x, 0.0)).a;
                        softAlpha += tex2D(
                            _MainTex,
                            uv + float2(0.0, maskTexel.y)).a;
                        softAlpha += tex2D(
                            _MainTex,
                            uv - float2(0.0, maskTexel.y)).a;
                        softAlpha *= 0.2;
                        tex = smoothstep(
                            0.02,
                            0.72,
                            softAlpha);
                    }
                    else
                    {
                        float luma = max(
                            sampleColor.r,
                            max(sampleColor.g, sampleColor.b));
                        tex = saturate(max(sampleColor.a, luma) * 1.5);
                    }
                }

                float mask;
                if (_Mode < 0.5)
                {
                    // Soft particle/fireball puff.
                    mask = radial * tex;
                }
                else if (_Mode < 1.5)
                {
                    // Expanding shockwave ring.
                    float inner = max(_RingInner, 0.0);
                    float outer = max(_RingOuter, inner + 0.01);
                    float soft = max(_Softness, 0.001);
                    float ring = smoothstep(
                        inner - soft,
                        inner + soft,
                        radialDistance);
                    ring *= 1.0 - smoothstep(
                        outer - soft,
                        outer + soft,
                        radialDistance);
                    mask = ring * lerp(1.0, tex, 0.5);
                }
                else if (_Mode < 2.5)
                {
                    // Flash / clipped core.
                    mask = saturate(1.0 - radialDistance);
                    mask *= mask;
                    mask *= lerp(1.0, tex, 0.35);
                }
                else if (_Mode < 3.5)
                {
                    // Hot debris streak.
                    float across = saturate(1.0 - abs(p.x));
                    mask = across * across * tex;
                    mask *= saturate(1.0 - uv.y * 0.35);
                }
                else
                {
                    // Real prefab particle: keep the sprite silhouette.
                    mask = tex;
                }

                mask *= saturate(input.color.a) * _Intensity;
                float4 output = float4(0.0, 0.0, 0.0, 0.0);
                if (_Channel < 0.5)
                {
                    output.r = mask;
                }
                else if (_Channel < 1.5)
                {
                    output.g = mask;
                }
                else if (_Channel < 2.5)
                {
                    output.b = mask;
                }
                else
                {
                    output.a = mask;
                }

                return output;
            }
            ENDCG
        }
    }

    Fallback Off
}
