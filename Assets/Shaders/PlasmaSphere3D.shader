Shader "SpaceFrontier/PlasmaSphere3D"
{
    Properties
    {
        _CoreColor ("Core Color", Color) = (0.92, 0.98, 1.0, 1.0)
        _MidColor ("Plasma Color", Color) = (0.14, 0.78, 1.0, 1.0)
        _RimColor ("Corona Rim Color", Color) = (0.36, 0.22, 1.0, 1.0)
        _SpinSpeed ("3D Spin Speed", Float) = 3.2
        _Intensity ("Intensity", Float) = 1.65
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            float4 _CoreColor;
            float4 _MidColor;
            float4 _RimColor;
            float _SpinSpeed;
            float _Intensity;

            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(hash31(i + float3(0,0,0)), hash31(i + float3(1,0,0)), f.x),
                         lerp(hash31(i + float3(0,1,0)), hash31(i + float3(1,1,0)), f.x), f.y),
                    lerp(lerp(hash31(i + float3(0,0,1)), hash31(i + float3(1,0,1)), f.x),
                         lerp(hash31(i + float3(0,1,1)), hash31(i + float3(1,1,1)), f.x), f.y),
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
                float r2 = dot(p, p);
                float r = sqrt(r2);

                // Soft outer volumetric corona halo
                float halo = exp(-r * 3.1) * 0.72;
                float3 col = _RimColor.rgb * halo;

                if (r < 0.72)
                {
                    float2 sp = p / 0.72;
                    float z = sqrt(max(0.0, 1.0 - dot(sp, sp)));
                    float3 n = normalize(float3(sp.x, sp.y, z));

                    // Rotate normal in 3D space for swirling spherical plasma turbulence!
                    float ang = _Time.y * _SpinSpeed;
                    float ca = cos(ang), sa = sin(ang);
                    float3 rotN = float3(n.x * ca - n.z * sa, n.y, n.x * sa + n.z * ca);

                    float turb = noise3D(rotN * 3.4 + float3(0, _Time.y * 2.1, 0)) * 0.65
                               + noise3D(rotN * 6.8 - float3(_Time.y * 1.4, 0, _Time.y * 1.8)) * 0.35;

                    float fresnel = pow(1.0 - saturate(n.z), 2.2);
                    float core = pow(saturate(n.z), 1.7) * (0.65 + turb * 0.7);
                    float3 lightDir = normalize(float3(-0.45, 0.62, 0.65));
                    float spec = pow(saturate(dot(reflect(-lightDir, n), float3(0, 0, 1))), 14.0);

                    float3 sphereCol = lerp(_MidColor.rgb, _CoreColor.rgb, saturate(core * 1.15))
                                     + _RimColor.rgb * fresnel * (0.85 + turb * 0.65)
                                     + _CoreColor.rgb * spec * 0.9;
                    float edgeFade = smoothstep(0.72, 0.56, r);
                    col += sphereCol * edgeFade;
                }

                float alpha = saturate(max(halo, smoothstep(0.76, 0.45, r)));
                return half4(col * i.color.rgb * _Intensity * i.color.a, alpha);
            }
            ENDHLSL
        }
    }
}
