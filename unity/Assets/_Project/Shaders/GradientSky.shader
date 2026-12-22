// Skybox gradient 3 màu + mặt trời / mặt trăng dạng đĩa phẳng + sao kiểu ô vuông (hợp low-poly).
// Màu được DayNightCycle.cs cập nhật theo giờ trong ngày.
Shader "FishingPOV/GradientSky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.25, 0.55, 0.9, 1)
        _HorizonColor ("Horizon", Color) = (0.85, 0.9, 0.95, 1)
        _BottomColor ("Bottom", Color) = (0.55, 0.62, 0.7, 1)
        _SunColor ("Sun", Color) = (1, 0.95, 0.8, 1)
        _MoonColor ("Moon", Color) = (0.85, 0.9, 1, 1)
        _SunSize ("Sun Size", Range(0.001, 0.1)) = 0.012
        _GlowStrength ("Glow", Range(0, 2)) = 0.6
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half4 _SunColor;
                half4 _MoonColor;
                half _SunSize;
                half _GlowStrength;
            CBUFFER_END

            float4 _FP_SunDir;   // hướng TỚI thiên thể đang chiếu sáng (mặt trời ban ngày, mặt trăng ban đêm)
            float _FP_Night;     // 0 = ngày, 1 = đêm

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                half3 col = y > 0
                    ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(y), 0.55))
                    : lerp(_HorizonColor.rgb, _BottomColor.rgb, saturate(-y * 5));

                float3 s = normalize(_FP_SunDir.xyz + float3(0, 1e-4, 0));
                float sd = dot(d, s);
                half3 discCol = lerp(_SunColor.rgb, _MoonColor.rgb, _FP_Night);
                half glow = pow(saturate(sd), 48) * _GlowStrength * (1 - _FP_Night * 0.6);
                col += discCol * glow;
                half disc = step(1 - _SunSize * lerp(1, 0.7, _FP_Night), sd);
                col = lerp(col, discCol, disc);

                // Sao: chia bầu trời thành ô, vài ô sáng, nhấp nháy nhẹ
                float3 cell = floor(d * 140);
                float h = Hash(cell);
                half twinkle = 0.6 + 0.4 * sin(_Time.y * 2 + h * 50);
                half star = step(0.9965, h) * saturate(y * 4) * _FP_Night * twinkle;
                col += star * (1 - disc);

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
