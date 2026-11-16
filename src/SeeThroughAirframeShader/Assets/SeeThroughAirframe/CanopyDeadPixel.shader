Shader "SeeThroughAirframe/CanopyDeadPixel"
{
    Properties
    {
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+10"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "DisableBatching" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _PilotVisionSensorDeadPixelActive;
            float _PilotVisionSensorDeadPixelSize;
            float _PilotVisionSensorDeadPixelOpacity;
            float4 _PilotVisionSensorDeadPixelColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 clip = UnityObjectToClipPos(v.vertex);
                float totalPixels = max(
                    _PilotVisionSensorDeadPixelSize,
                    1.0);
                float2 offset =
                    v.uv * totalPixels * 2.0 / _ScreenParams.xy;
                clip.xy += offset * clip.w;
                o.pos = clip;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (_PilotVisionSensorDeadPixelActive < 0.5)
                {
                    discard;
                }

                float3 color = _PilotVisionSensorDeadPixelColor.rgb;
                float alpha =
                    _PilotVisionSensorDeadPixelColor.a *
                    saturate(_PilotVisionSensorDeadPixelOpacity);
                return fixed4(color, alpha);
            }
            ENDCG
        }
    }
}
