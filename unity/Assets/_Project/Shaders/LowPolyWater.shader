// Mặt nước low-poly:
// - Sóng tính trong vertex shader bằng tổng 3 hàm sin (tham số toàn cục _FP_Wave do WaterSurface.cs đặt,
//   C# dùng CÙNG công thức để phao/lá sen/thuyền nổi đúng mặt sóng).
// - Pháp tuyến phẳng -> mặt nước gãy khúc lấp lánh.
// - Màu nông/sâu + bọt trắng ở mép bờ dựa vào Depth Texture (bật trong URP Asset: Depth Texture = On).
// - Vòng gợn sóng (phao rơi, cá cắn, cá nhảy) lấy từ mảng toàn cục _FP_Ripples (WaterRipples.cs).
Shader "FishingPOV/LowPolyWater"
{
    Properties
    {
        _ShallowColor ("Shallow", Color) = (0.36, 0.78, 0.76, 0.65)
        _DeepColor ("Deep", Color) = (0.06, 0.32, 0.44, 0.94)
        _FoamColor ("Foam", Color) = (0.95, 0.98, 1, 1)
        _DepthRange ("Depth Range", Float) = 3
        _FoamDistance ("Foam Distance", Float) = 0.35
        _Specular ("Specular", Range(0, 2)) = 0.8
        _Gloss ("Gloss", Range(4, 256)) = 90
        _FresnelColor ("Fresnel (sky)", Color) = (0.7, 0.85, 0.95, 1)
        _Smooth ("Smooth Look (0 = flat low-poly)", Range(0, 1)) = 1
        _NormalNoise ("Ripple Normal Strength", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Water"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _DepthRange;
                float _FoamDistance;
                half _Specular;
                half _Gloss;
                half4 _FresnelColor;
                half _Smooth;
                half _NormalNoise;
            CBUFFER_END

            half4 _FP_Ambient;
            float4 _FP_Wave;          // x = biên độ, y = bước sóng, z = tốc độ, w = thời gian (giây)
            float4 _FP_Ripples[4];    // xyz = vị trí, w = thời điểm bắt đầu (cùng đồng hồ với _FP_Wave.w)

            // PHẢI giống WaterSurface.HeightAt() bên C#
            float WaveHeight(float2 p, float t)
            {
                float k = 6.2831853 / max(0.1, _FP_Wave.y);
                float s = _FP_Wave.z;
                float h = sin(p.x * k + t * s)
                        + sin(p.y * k * 0.8 + t * s * 1.3)
                        + sin((p.x + p.y) * k * 0.6 + t * s * 0.7);
                return h * (_FP_Wave.x / 3.0);
            }

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                ws.y += WaveHeight(ws.xz, _FP_Wave.w);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float wh3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float wn3(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(wh3(i), wh3(i + float3(1,0,0)), f.x), lerp(wh3(i + float3(0,1,0)), wh3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(wh3(i + float3(0,0,1)), wh3(i + float3(1,0,1)), f.x), lerp(wh3(i + float3(0,1,1)), wh3(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float wfbm(float3 p) { return wn3(p) * 0.55 + wn3(p * 2.03) * 0.28 + wn3(p * 4.1) * 0.17; }

            half4 frag(Varyings i) : SV_Target
            {
                float3 nFlat = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));
                if (nFlat.y < 0) nFlat = -nFlat;
                // Bản mịn: pháp tuyến gần như thẳng đứng + gợn nhỏ bằng nhiễu trôi theo thời gian
                float tt = _FP_Wave.w;
                float2 pw = i.positionWS.xz;
                float3 nSmooth = normalize(lerp(float3(0, 1, 0), nFlat, 0.35) + float3(wfbm(float3(pw * 0.9, tt * 0.4)) - 0.5, 0,
                                                                                     wfbm(float3(pw.yx * 0.9, tt * 0.4 + 5)) - 0.5) * _NormalNoise);
                float3 n = normalize(lerp(nFlat, nSmooth, _Smooth));
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));

                // Độ sâu nước = khoảng cách từ mặt nước tới vật bên dưới
                float2 uv = i.screenPos.xy / i.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float depthDiff = sceneEye - i.screenPos.w;
                half t = saturate(depthDiff / _DepthRange);

                half4 col = lerp(_ShallowColor, _DeepColor, t);

                // Bọt mép bờ (dạng dải cứng cho hợp low-poly)
                half foamHard = step(depthDiff, _FoamDistance * (1 + 0.5 * sin(_FP_Wave.w * 2 + i.positionWS.x)));
                // bọt mềm, loang lổ theo nhiễu, dập dềnh theo thời gian
                half foamSoft = smoothstep(_FoamDistance * 1.6, _FoamDistance * 0.2, depthDiff + 0.12 * sin(tt * 1.5 + pw.x * 0.7 + pw.y * 0.4))
                              * smoothstep(0.3, 0.6, wfbm(float3(pw * 1.8, tt * 0.3)) + 0.25 * step(depthDiff, _FoamDistance * 0.4));
                half foam = lerp(foamHard, foamSoft, _Smooth);

                // Vòng gợn sóng
                [unroll]
                for (int k = 0; k < 4; k++)
                {
                    float4 r = _FP_Ripples[k];
                    float age = _FP_Wave.w - r.w;
                    if (age >= 0 && age < 2.5)
                    {
                        float d = distance(i.positionWS.xz, r.xz);
                        float radius = 0.15 + age * 1.1;
                        float width = 0.07 + age * 0.04;
                        float ring = step(abs(d - radius), width) + step(abs(d - radius * 0.55), width * 0.7) * step(0.4, age);
                        foam = max(foam, saturate(ring) * step(age / 2.5, 0.85));
                    }
                }

                // Ánh sáng
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light sun = GetMainLight(shadowCoord);
                half ndl = saturate(dot(n, sun.direction)) * lerp(0.6, 1, sun.shadowAttenuation);
                half3 ambient = _FP_Ambient.rgb;
                if (dot(ambient, ambient) < 1e-4) ambient = half3(0.45, 0.5, 0.6);

                half fresnel = pow(1 - saturate(dot(n, viewDir)), 4);
                half3 rgb = col.rgb * (ambient + sun.color * ndl * 0.7);
                rgb = lerp(rgb, _FresnelColor.rgb * (ambient + sun.color * 0.5), fresnel * 0.6);

                float3 h = normalize(sun.direction + viewDir);
                half spec = pow(saturate(dot(n, h)), _Gloss) * _Specular * sun.shadowAttenuation;
                half sparkle = pow(saturate(dot(reflect(-sun.direction, n), viewDir)), 220) * 2.2 * sun.shadowAttenuation;
                rgb += sun.color * lerp(step(0.25, spec) * spec, spec * 0.4 + sparkle, _Smooth); // phẳng: mảng; mịn: lấp lánh

                half a = saturate(col.a + fresnel * 0.3);
                rgb = lerp(rgb, _FoamColor.rgb * (ambient + sun.color * 0.6), foam);
                a = lerp(a, 1, foam);

                rgb = MixFog(rgb, i.fogFactor);
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }
}
