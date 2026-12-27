Shader "SpaceFrontier/SmokeCloud3D"
{
    Properties
    {
        _BaseColor ("Smoke Shadow Color", Color) = (0.09, 0.07, 0.07, 0.88)
        _LitColor ("Top Lit Smoke Color", Color) = (0.38, 0.31, 0.27, 0.86)
        _EmberColor ("Inner Ember Color", Color) = (1.0, 0.46, 0.08, 1.0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+15" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            float4 _BaseColor, _LitColor, _EmberColor;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
            float noise2D(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i+float2(1,0)), f.x),
                            lerp(hash21(i+float2(0,1)), hash21(i+float2(1,1)), f.x), f.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                if (r > 1.0) return half4(0,0,0,0);

                float z = sqrt(max(0.0, 1.0 - r * r));
                float3 n = normalize(float3(p.x, p.y, z));
                float puff = noise2D(p * 2.4 + float2(_Time.y * 0.22, -_Time.y * 0.16)) * 0.56
                           + noise2D(p * 5.1 - float2(_Time.y * 0.30, 0.0)) * 0.30
                           + noise2D(p * 9.5 + float2(0.0, _Time.y * 0.24)) * 0.14;

                // Soft volumetric directional lighting + warm fiery under-glow scattered from blast heart
                float ndl = saturate(dot(n, normalize(float3(-0.42, 0.64, 0.64))));
                float3 col = lerp(_BaseColor.rgb, _LitColor.rgb, ndl * 0.80 + puff * 0.22);
                float ember = pow(saturate(1.0 - r * 1.12), 1.9) * pow(saturate(i.color.a), 1.35);
                col += _EmberColor.rgb * ember * (0.65 + 0.55 * puff);

                float alpha = smoothstep(0.96, 0.32 - puff * 0.24, r) * i.color.a;
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
