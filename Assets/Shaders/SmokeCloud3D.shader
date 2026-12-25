Shader "SpaceFrontier/SmokeCloud3D"
{
    Properties
    {
        _BaseColor ("Smoke Shadow Color", Color) = (0.14, 0.11, 0.10, 0.85)
        _LitColor ("Top Lit Smoke Color", Color) = (0.46, 0.39, 0.35, 0.85)
        _EmberColor ("Inner Ember Color", Color) = (1.0, 0.38, 0.06, 1.0)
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
                float puff = noise2D(p * 2.6 + float2(_Time.y * 0.25, -_Time.y * 0.18)) * 0.65
                           + noise2D(p * 5.2 - float2(_Time.y * 0.35, 0.0)) * 0.35;

                // Soft volumetric directional lighting from upper-left key + warm ember under-glow!
                float ndl = saturate(dot(n, normalize(float3(-0.45, 0.65, 0.62))));
                float3 col = lerp(_BaseColor.rgb, _LitColor.rgb, ndl * 0.85 + puff * 0.15);
                float ember = pow(saturate(1.0 - r * 1.15), 2.2) * pow(saturate(i.color.a), 1.8);
                col += _EmberColor.rgb * ember * 0.72 * puff;

                float alpha = smoothstep(0.95, 0.35 - puff * 0.2, r) * i.color.a;
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
