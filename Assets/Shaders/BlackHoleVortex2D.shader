Shader "SpaceFrontier/BlackHoleVortex2D"
{
    Properties
    {
        _CoreColor ("Photon Ring Color", Color) = (1.0, 0.92, 0.72, 1.0)
        _InnerDiskColor ("Inner Accretion Color", Color) = (1.0, 0.52, 0.14, 1.0)
        _OuterDiskColor ("Outer Disk Color", Color) = (0.45, 0.18, 0.85, 1.0)
        _DiskSpeed ("Swirl Speed", Range(0.2, 4.0)) = 1.35
        _HorizonRadius ("Event Horizon Radius", Range(0.12, 0.35)) = 0.22
        _Intensity ("Intensity", Range(0.5, 3.0)) = 1.45
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 texcoord : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            fixed4 _CoreColor;
            fixed4 _InnerDiskColor;
            fixed4 _OuterDiskColor;
            float _DiskSpeed;
            float _HorizonRadius;
            float _Intensity;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.texcoord;
                OUT.color = IN.color;
                return OUT;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int k = 0; k < 3; k++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.05 + float2(13.1, 7.7);
                    a *= 0.5;
                }
                return v;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 p = (IN.uv - 0.5) * 2.0;
                float r = length(p);
                if (r >= 0.995) discard;

                float angle = atan2(p.y, p.x);
                float t = _Time.y * _DiskSpeed;
                float hr = _HorizonRadius;

                // Pure black shadow of the event horizon
                float shadowMask = smoothstep(hr + 0.018, hr - 0.015, r);

                // Razor-thin glowing photon ring right outside event horizon
                float photonDist = abs(r - (hr + 0.028));
                float photonRing = exp(-photonDist * 42.0) * 1.45;

                // Gravitational lensing halo arcs top/bottom (Interstellar Gargantua vibe)
                float2 lensP = float2(p.x * 0.92, p.y * 1.25);
                float lensR = length(lensP);
                float lensRing = exp(-abs(lensR - (hr + 0.10)) * 22.0) * (0.35 + 0.65 * abs(p.y / max(0.05, r)));

                // Tilted elliptical accretion disk swirl
                float2 diskP = float2(p.x * 0.85, p.y * 1.42);
                float dR = length(diskP);
                float dAng = atan2(diskP.y, diskP.x);
                float spiralPhase = dAng + 4.2 / max(0.18, dR) - t * (1.2 + 0.45 / max(0.2, dR));
                float noise = Fbm(float2(dR * 7.5, sin(spiralPhase) * 1.8 + cos(spiralPhase) * 1.8));
                float streak = 0.55 + 0.45 * sin(spiralPhase * 3.0 + noise * 4.5);

                float diskBand = smoothstep(hr + 0.01, hr + 0.13, dR) * smoothstep(0.95, 0.30, dR);
                // Doppler beaming: approaching side brighter/warmer
                float doppler = 0.78 + 0.35 * (-diskP.x / max(0.15, dR));
                float diskEnergy = diskBand * (0.45 + 0.75 * noise * streak) * doppler;

                // Subtle outer purple-blue gravitational haze
                float outerGlow = exp(-max(0.0, r - hr) * 3.8) * smoothstep(0.98, 0.55, r) * 0.45;

                float radialHeat = saturate(1.0 - (dR - hr) / 0.62);
                float3 diskCol = lerp(_OuterDiskColor.rgb, _InnerDiskColor.rgb, smoothstep(0.15, 0.72, radialHeat));
                diskCol = lerp(diskCol, _CoreColor.rgb, smoothstep(0.70, 0.98, radialHeat));

                float3 rgb = diskCol * diskEnergy * _Intensity
                    + _CoreColor.rgb * (photonRing * 1.25 + lensRing * 0.75)
                    + _OuterDiskColor.rgb * outerGlow * 0.70;

                // Carve deep pitch-black center inside horizon while keeping a soft inner rim gleam
                rgb = lerp(rgb, float3(0.004, 0.005, 0.012), shadowMask * 0.96);

                float alpha = saturate(max(shadowMask, diskEnergy * 1.15 + photonRing + lensRing * 0.7 + outerGlow)) * smoothstep(1.0, 0.88, r);
                return fixed4(rgb * IN.color.rgb, alpha * IN.color.a);
            }
            ENDCG
        }
    }
}
