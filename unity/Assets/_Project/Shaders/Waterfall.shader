// Thác nước low-poly: dải màu xanh nhạt / trắng chạy xuống theo thời gian, mép hai bên trắng bọt.
// Không cần texture. Màu sáng/tối theo giờ trong ngày nhờ _FP_Ambient.
Shader "FishingPOV/Waterfall"
{
    Properties
    {
        _WaterColor ("Water", Color) = (0.55, 0.85, 0.9, 0.85)
        _FoamColor ("Foam", Color) = (0.96, 0.99, 1, 0.95)
        _Speed ("Fall Speed", Float) = 1.6
        _BandScale ("Band Scale", Float) = 0.55
        _FoamAmount ("Foam Amount", Range(0, 1)) = 0.42
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+1" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Waterfall"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _WaterColor;
                half4 _FoamColor;
                float _Speed;
                float _BandScale;
                half _FoamAmount;
            CBUFFER_END

            half4 _FP_Ambient;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fogFactor : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                // các dải rơi lệch nhau theo phương ngang -> trông như nhiều dòng nước
                float lane = floor((p.x + p.z) * 1.3);
                float offset = frac(sin(lane * 12.9898) * 43758.5453);
                float band = frac(p.y * _BandScale + _Time.y * _Speed * (0.8 + offset * 0.5) + offset);
                half foam = step(1 - _FoamAmount, band);

                half3 ambient = _FP_Ambient.rgb;
                if (dot(ambient, ambient) < 1e-4) ambient = half3(0.6, 0.65, 0.7);
                Light sun = GetMainLight();
                half3 lightCol = ambient + sun.color * 0.45;

                half4 col = lerp(_WaterColor, _FoamColor, foam);
                col.rgb *= lightCol;
                col.rgb = MixFog(col.rgb, i.fogFactor);
                return col;
            }
            ENDHLSL
        }
    }
}
