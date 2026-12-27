Shader "SpaceFrontier/ExplosionSphere3D"
{
    Properties
    {
        _HotColor ("Hot Core Color", Color) = (1.0, 0.96, 0.74, 1.0)
        _FireColor ("Fire Color", Color) = (1.0, 0.44, 0.05, 1.0)
        _CrustColor ("Cooling Crust Color", Color) = (0.34, 0.06, 0.01, 1.0)
        _Progress ("Explosion Progress", Range(0,1)) = 0.0
        _Intensity ("Intensity", Float) = 2.05
    }
    SubShader
    {
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Blend One One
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

            float4 _HotColor, _FireColor, _CrustColor;
            float _Progress, _Intensity;

            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }
            float noise3D(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(hash31(i), hash31(i+float3(1,0,0)), f.x), lerp(hash31(i+float3(0,1,0)), hash31(i+float3(1,1,0)), f.x), f.y),
                    lerp(lerp(hash31(i+float3(0,0,1)), hash31(i+float3(1,0,1)), f.x), lerp(hash31(i+float3(0,1,1)), hash31(i+float3(1,1,1)), f.x), f.y),
                    f.z);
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

                float life = saturate(i.color.a);
                float prog = 1.0 - life;

                float radius = 0.86;
                float2 sp = p / max(0.01, radius);
                float z = sqrt(max(0.0, 1.0 - saturate(dot(sp, sp))));
                float3 n = normalize(float3(sp.x, sp.y, z + 0.001));

                // Multi-octave turbulent fireball billowing lobes
                float ang = _Time.y * 1.15;
                float cA = cos(ang), sA = sin(ang);
                float3 rotN = float3(n.x * cA - n.z * sA, n.y, n.x * sA + n.z * cA);
                float t1 = noise3D(rotN * 3.2 + float3(0, prog * 2.2, 0));
                float t2 = noise3D(rotN * 6.8 - float3(prog * 3.0, 0, prog * 1.9));
                float t3 = noise3D(rotN * 12.0 + float3(prog * 2.4, -prog * 1.5, 0));
                float turb = t1 * 0.52 + t2 * 0.32 + t3 * 0.16;

                // Displaced organic fiery silhouette
                float edgeR = r - (turb - 0.45) * 0.24;
                float mask = smoothstep(radius + 0.06, radius - 0.22, edgeR);

                // Sharp high-contrast heat map: incandescent cream-gold heart -> vivid amber-orange -> crimson crust
                float coreHeat = pow(saturate(1.0 - r / radius), 1.45) * (1.18 - prog * 0.65);
                float heat = saturate(turb * 1.18 * (1.05 - prog * 0.55) + coreHeat * 0.92);

                float3 col = lerp(_CrustColor.rgb, _FireColor.rgb, smoothstep(0.16, 0.50, heat));
                col = lerp(col, _HotColor.rgb, smoothstep(0.60, 0.92, heat));

                // Brief bright white-gold ignition flash
                float flash = pow(saturate(life - 0.55) / 0.45, 2.0) * exp(-r * r * 5.2);
                col += _HotColor.rgb * flash * 1.35;

                // Fiery orange outer corona rim
                float corona = pow(1.0 - saturate(n.z), 2.1) * mask * (1.0 - prog * 0.65);
                col += _FireColor.rgb * corona * 0.72;

                float alpha = mask * smoothstep(0.0, 0.30, life);
                return half4(col * _Intensity * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
