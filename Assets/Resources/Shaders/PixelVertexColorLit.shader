Shader "KazGame/PixelVertexColorLit"
{
    // 頂点カラー × メインライト(Lambert) + 環境光(SH) の URP 用 不透明シェーダー。影は受けない。
    // ReliefTileMesh（レンガ壁）用。段差の側面に陰影が付き、凸凹が見える。
    Properties
    {
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float4 color : COLOR;
                float3 positionWS : TEXCOORD1;
            };

            float _KazDrowned; // 0=通常、1=水没遺跡（DungeonTheme が設定）
            float _KazLava;    // 0=通常、1=溶岩の鍛冶遺跡（DungeonTheme が設定）

            float KazHash(float3 p)
            {
                p = frac(p * 0.3183099 + float3(0.11, 0.17, 0.13));
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float KazNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(KazHash(i + float3(0, 0, 0)), KazHash(i + float3(1, 0, 0)), f.x),
                         lerp(KazHash(i + float3(0, 1, 0)), KazHash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(KazHash(i + float3(0, 0, 1)), KazHash(i + float3(1, 0, 1)), f.x),
                         lerp(KazHash(i + float3(0, 1, 1)), KazHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            // 暗い赤茶の色調 + ドット状の溶岩の発光筋。色だけを変え、形状は変えない
            half3 KazLavaColor(half3 rgb, float3 positionWS)
            {
                float3 p = floor(positionWS * 8.0 + 0.37) / 8.0; // 12.5cm のドット
                float vein = 1.0 - step(0.035, abs(KazNoise(p * 0.9) - 0.5));
                float area = step(0.56, KazNoise(p * 0.22 + 7.3)); // 一部の領域だけ光らせる
                float glow = vein * area;
                float pulse = 0.82 + 0.18 * sin(_Time.y * 2.0 + KazNoise(p * 0.5) * 6.28);

                half3 rock = rgb * half3(0.78h, 0.42h, 0.30h) + half3(0.025h, 0.004h, 0.0h);
                float fog = saturate((distance(positionWS, _WorldSpaceCameraPos) - 6.0) / 34.0) * 0.75;
                rock = lerp(rock, half3(0.16h, 0.05h, 0.02h), fog);
                half3 lava = half3(1.0h, 0.42h, 0.05h) * pulse;
                return lerp(rock, lava, glow * (1.0 - fog * 0.5));
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                half3 diffuse = mainLight.color * saturate(dot(normalWS, mainLight.direction));
                half3 ambient = max(SampleSH(normalWS), half3(0.1h, 0.1h, 0.1h));
                half3 rgb = input.color.rgb * (diffuse + ambient);
                if (_KazLava > 0.5)
                    return half4(KazLavaColor(rgb, input.positionWS), 1.0h);
                half3 wet = rgb * half3(0.45h, 0.85h, 0.9h);
                half fog = saturate((distance(input.positionWS, _WorldSpaceCameraPos) - 6.0) / 34.0) * 0.75;
                wet = lerp(wet, half3(0.03h, 0.14h, 0.15h), fog);
                return half4(lerp(rgb, wet, _KazDrowned), 1.0h);
            }
            ENDHLSL
        }
    }
}
