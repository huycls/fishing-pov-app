// Shader dùng cho MỌI vật thể đặc (đất, cây, đá, nhà, tay, cần...). Bản 2: "low-poly mịn".
// - Màu lấy từ vertex color -> 1 material cho cả cảnh, batch tốt.
// - Pháp tuyến lấy từ mesh: mesh MỊN (SmoothBuilder) có pháp tuyến mượt -> đổ bóng mềm;
//   mesh PHẲNG (MeshBuilder) có pháp tuyến từng mặt -> vẫn ra chất low-poly gãy cạnh như cũ.
// - UV0.x = mã chất liệu (SurfaceKind): shader vẽ thêm vân gỗ, vân lá, vân đá + rêu, ngói, tường khúc gỗ,
//   lấm tấm cỏ trên đất - toàn bằng nhiễu thủ tục, không tốn texture.
// - Ánh sáng: bán cầu trời/đất + "wrap" mềm + viền sáng ngược nắng cho lá/cỏ + bóng đổ của mặt trời.
// - Vertex color alpha = độ đung đưa theo gió. Nhận _FP_Ambient / _FP_Night từ DayNightCycle.
Shader "FishingPOV/LowPoly"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _WindStrength ("Wind Strength", Range(0, 1)) = 0.25
        _WindSpeed ("Wind Speed", Range(0, 5)) = 1.4
        _ShadowTint ("Shadow Tint", Color) = (0.62, 0.68, 0.82, 1)
        _RimStrength ("Rim Light", Range(0, 1)) = 0.15
        _GroundTint ("Hemisphere Ground", Color) = (0.72, 0.66, 0.55, 1)
        _Wrap ("Light Wrap", Range(0, 1)) = 0.3
        _Detail ("Surface Detail", Range(0, 1)) = 1
        _DetailFade ("Detail Fade Distance", Float) = 60
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off // lá cây, cỏ hiển thị 2 mặt; mặt sau được lật pháp tuyến bằng VFACE

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _WindStrength;
                half _WindSpeed;
                half4 _ShadowTint;
                half _RimStrength;
                half4 _GroundTint;
                half _Wrap;
                half _Detail;
                float _DetailFade;
            CBUFFER_END

            half4 _FP_Ambient;
            half _FP_Night;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half fogFactor : TEXCOORD2;
                nointerpolation float kind : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y * _WindSpeed;
                float2 sway = float2(sin(t + ws.x * 0.25 + ws.z * 0.1), cos(t * 0.8 + ws.z * 0.25)) * 0.15;
                sway += sin(t * 3.1 + ws.x + ws.y) * 0.03;
                ws.xz += sway * _WindStrength * v.color.a;
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.kind = round(v.uv.x);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // ---- nhiễu giá trị 3D ----
            float h3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float n3(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float fbm(float3 p) { return n3(p) * 0.55 + n3(p * 2.03) * 0.28 + n3(p * 4.1) * 0.17; }

            // Mã chất liệu: khớp SurfaceKind trong SmoothBuilder.cs
            #define K_CLOUD 2
            #define K_WOOD 3
            #define K_LEAF 4
            #define K_ROCK 5
            #define K_ROOF 6
            #define K_LOGWALL 7
            #define K_GRASS 9
            #define K_FLOWER 10
            #define K_TERRAIN 11

            half4 frag(Varyings i, half facing : VFACE) : SV_Target
            {
                float3 p = i.positionWS;
                float3 n = normalize(i.normalWS) * (facing > 0 ? 1 : -1);
                float3 V = normalize(GetWorldSpaceViewDir(p));
                float dist = length(GetCameraPositionWS() - p);
                int k = (int)i.kind;

                half3 a = i.color.rgb * _Tint.rgb;
                half spec = 0, gloss = 32, rim = _RimStrength;
                // vân bề mặt mờ dần theo khoảng cách (đỡ nhấp nháy + đỡ tốn ở xa)
                half dAmt = _Detail * (1 - smoothstep(_DetailFade, _DetailFade * 3, dist));

                if (k == K_TERRAIN)
                {
                    half3 b = a * (0.88 + 0.24 * fbm(p * float3(1.4, 1, 1.4)));
                    b = lerp(b, b * half3(1.08, 1.1, 0.85), smoothstep(0.55, 0.8, n3(p * 0.35)));
                    b *= 0.94 + 0.12 * step(0.82, h3(floor(p * 6))) * (1 - smoothstep(10, 40, dist)); // lấm tấm cỏ
                    a = lerp(a, b, dAmt);
                }
                else if (k == K_WOOD)
                    a = lerp(a, a * (0.78 + 0.3 * fbm(float3(p.x * 6 + p.z * 6, p.y * 0.8, 0))), dAmt);
                else if (k == K_LEAF)
                {
                    half3 b = a * (0.72 + 0.45 * fbm(p * 2.6));
                    b = lerp(b, b * half3(1.1, 1.12, 0.8), smoothstep(0.62, 0.8, fbm(p * 1.1 + 3)));
                    a = lerp(a, b, dAmt);
                    rim = 0.35;
                }
                else if (k == K_ROCK)
                {
                    half st = sin(p.y * 3.2 + fbm(p * 0.8) * 4) * 0.5 + 0.5;
                    half3 b = a * (0.92 + 0.12 * st) * (0.94 + 0.16 * fbm(p * 1.7));
                    b = lerp(b, half3(0.42, 0.6, 0.3), smoothstep(0.72, 0.92, n.y) * smoothstep(0.4, 0.65, fbm(p * 0.9 + 7)) * 0.75); // rêu
                    a = lerp(a, b, dAmt);
                    spec = 0.12; gloss = 18;
                }
                else if (k == K_ROOF)
                {
                    float row = p.y * 5.5;
                    float off = step(0.5, frac(row * 0.5)) * 0.5;
                    float u = (p.x + p.z) * 2.2 + off;
                    float col = frac(u), fr = frac(row);
                    half3 b = a * (0.72 + 0.28 * smoothstep(0, 0.25, fr) * (0.85 + 0.15 * smoothstep(0, 0.08, col) * smoothstep(1, 0.92, col)));
                    b *= 0.9 + 0.15 * h3(floor(float3(row, u, 0)));
                    a = lerp(a, b, dAmt);
                }
                else if (k == K_LOGWALL)
                    a = lerp(a, a * (0.86 + 0.22 * fbm(float3((p.x + p.z) * 3, p.y * 12, 0))), dAmt);
                else if (k == K_GRASS || k == K_FLOWER)
                    rim = 0.3;

                float4 shadowCoord = TransformWorldToShadowCoord(p);
                Light sun = GetMainLight(shadowCoord);
                float3 L = sun.direction;
                half ndl = dot(n, L);
                half wrap = saturate((ndl + _Wrap) / (1 + _Wrap));
                half lightAmt = wrap * sun.shadowAttenuation;

                half3 ambient = _FP_Ambient.rgb;
                if (dot(ambient, ambient) < 1e-4) ambient = half3(0.45, 0.5, 0.6); // chưa có DayNightCycle
                half3 hemi = ambient * lerp(_GroundTint.rgb, half3(1.12, 1.12, 1.15), n.y * 0.5 + 0.5);

                half3 shade = lerp(_ShadowTint.rgb, half3(1, 1, 1), lightAmt);
                half3 c = a * (hemi + sun.color * lightAmt) * shade;

                // viền sáng khi nhìn ngược nắng (lá, cỏ) + viền nhẹ cho mọi vật
                half fres = pow(1 - saturate(dot(n, V)), 2.5);
                c += a * rim * fres * sun.color * saturate(dot(-V, L) + 0.3) * 1.5;
                c += _RimStrength * 0.4 * fres * sun.color * (1 - _FP_Night);

                if (spec > 0) c += spec * pow(saturate(dot(normalize(L + V), n)), gloss) * sun.color * sun.shadowAttenuation;
                if (k == K_CLOUD) c = a * (ambient * 1.25 + sun.color * (0.25 + 0.35 * wrap));

                c = MixFog(c, i.fogFactor);
                return half4(c, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }

    FallBack "Universal Render Pipeline/Lit"
}
