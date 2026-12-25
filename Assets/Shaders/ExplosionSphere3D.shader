Shader "SpaceFrontier/ExplosionSphere3D"
{
    Properties
    {
        _HotColor ("Hot Core Color", Color) = (1.0, 0.94, 0.62, 1.0)
        _FireColor ("Fire Color", Color) = (1.0, 0.36, 0.04, 1.0)
        _CrustColor ("Cooling Crust Color", Color) = (0.18, 0.05, 0.02, 1.0)
        _Progress ("Explosion Progress", Range(0,1)) = 0.0
        _Intensity ("Intensity", Float) = 1.85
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
                float life = saturate(i.color.a);
                float prog = 1.0 - life;

                float radius = 0.88;
                if (r > 1.0) return half4(0,0,0,0);

                float2 sp = p / max(0.01, radius);
                float r2 = dot(sp, sp);
                float z = sqrt(max(0.0, 1.0 - saturate(r2)));
                float3 n = normalize(float3(sp.x, sp.y, z + 0.001));

                float ang = _Time.y * 1.4;
                float3 rotN = float3(n.x * cos(ang) - n.z * sin(ang), n.y, n.x * sin(ang) + n.z * cos(ang));
                float t1 = noise3D(rotN * 3.8 + float3(0, prog * 2.5, 0));
                float t2 = noise3D(rotN * 7.6 - float3(prog * 3.2, 0, prog * 2.1));
                float turb = t1 * 0.62 + t2 * 0.38;

                // Displaced fiery silhouette edge
                float mask = smoothstep(radius + 0.06, radius - 0.16 - turb * 0.18, r);
                float heat = saturate(turb * 1.35 * (1.0 - prog * 0.58) + pow(n.z, 2.0) * (1.0 - prog) * 0.65);

                float3 col = lerp(_CrustColor.rgb, _FireColor.rgb, smoothstep(0.18, 0.56, heat));
                col = lerp(col, _HotColor.rgb, smoothstep(0.62, 0.94, heat));

                // Fiery orange Fresnel corona rim
                float fresnel = pow(1.0 - saturate(n.z), 2.4) * (1.0 - prog * 0.7);
                col += _FireColor.rgb * fresnel * 0.9;

                float alpha = mask * smoothstep(0.0, 0.25, life);
                return half4(col * _Intensity * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
