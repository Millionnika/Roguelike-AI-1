Shader "SpaceFrontier/BlackHoleVortex2D"
{
    Properties
    {
        _CoreColor ("Photon Ring Color", Color) = (1.0, 0.93, 0.76, 1.0)
        _InnerDiskColor ("Inner Accretion Color", Color) = (1.0, 0.54, 0.16, 1.0)
        _OuterDiskColor ("Outer Disk Color", Color) = (0.48, 0.18, 0.88, 1.0)
        _DiskSpeed ("Swirl Speed", Range(0.2, 4.0)) = 1.45
        _HorizonRadius ("Event Horizon Radius", Range(0.12, 0.35)) = 0.22
        _Intensity ("Intensity", Range(0.5, 3.0)) = 1.50
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    struct Attributes
    {
        float3 positionOS : POSITION;
        float2 uv         : TEXCOORD0;
        half4  color      : COLOR;
    };

    struct Varyings
    {
        float4 positionHCS : SV_POSITION;
        float2 uv          : TEXCOORD0;
        half4  color       : COLOR;
    };

    CBUFFER_START(UnityPerMaterial)
        half4 _CoreColor;
        half4 _InnerDiskColor;
        half4 _OuterDiskColor;
        float _DiskSpeed;
        float _HorizonRadius;
        float _Intensity;
    CBUFFER_END

    Varyings Vert(Attributes input)
    {
        Varyings output;
        output.positionHCS = TransformObjectToHClip(input.positionOS);
        output.uv = input.uv;
        output.color = input.color;
        return output;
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

    half4 Frag(Varyings input) : SV_Target
    {
        float2 p = (input.uv - 0.5) * 2.0;
        float r = length(p);
        if (r >= 0.995) discard;

        float t = _Time.y * _DiskSpeed;
        float hr = _HorizonRadius;

        // Stationary pure black event horizon shadow
        float shadowMask = smoothstep(hr + 0.018, hr - 0.015, r);

        // Razor-thin shimmering photon ring just outside the event horizon
        float pAng = atan2(p.y, p.x);
        float photonPulse = 0.90 + 0.10 * sin(pAng * 4.0 - t * 2.8);
        float photonDist = abs(r - (hr + 0.026));
        float photonRing = exp(-photonDist * 44.0) * 1.48 * photonPulse;

        // Stationary top/bottom gravitational lensing halo with subtle circulating shimmer
        float2 lensP = float2(p.x * 0.92, p.y * 1.25);
        float lensR = length(lensP);
        float lensAng = atan2(lensP.y, lensP.x);
        float lensFlow = 0.85 + 0.15 * sin(lensAng * 5.0 - t * 2.2);
        float lensRing = exp(-abs(lensR - (hr + 0.105)) * 22.0) * (0.35 + 0.65 * abs(p.y / max(0.05, r))) * lensFlow;

        // Stationary tilted accretion disk plane with rotating orbital plasma rings inside
        float2 diskP = float2(p.x * 0.85, p.y * 1.42);
        float dR = length(diskP);
        float dAng = atan2(diskP.y, diskP.x);

        // Keplerian differential orbital angular speed: inner rings swirl faster than outer rings
        float orbitPhase = dAng - t * (0.85 + 0.65 / max(0.20, dR));
        float spiralAngle = orbitPhase + 3.8 / max(0.20, dR);

        float2 ringSampleUv = float2(dR * 9.5, sin(orbitPhase) * 2.1 + cos(orbitPhase) * 2.1);
        float noise = Fbm(ringSampleUv);

        // Distinct orbiting ring lanes + bright plasma arcs swirling around the stationary horizon
        float ringLanes = 0.58 + 0.42 * sin(dR * 38.0 + noise * 3.4 - t * 0.8);
        float arcStreams = 0.48 + 0.52 * sin(spiralAngle * 2.0 + noise * 5.2);
        float innerArcs = 0.65 + 0.35 * cos(orbitPhase * 3.0 - dR * 18.0);

        float diskBand = smoothstep(hr + 0.01, hr + 0.12, dR) * smoothstep(0.95, 0.28, dR);
        float doppler = 0.78 + 0.36 * (-diskP.x / max(0.15, dR));
        float diskEnergy = diskBand * (0.34 + 0.88 * noise * arcStreams * ringLanes * innerArcs) * doppler;

        float outerGlow = exp(-max(0.0, r - hr) * 3.8) * smoothstep(0.98, 0.55, r) * 0.44;

        float radialHeat = saturate(1.0 - (dR - hr) / 0.62);
        float3 diskCol = lerp(_OuterDiskColor.rgb, _InnerDiskColor.rgb, smoothstep(0.15, 0.72, radialHeat));
        diskCol = lerp(diskCol, _CoreColor.rgb, smoothstep(0.70, 0.98, radialHeat));

        float3 rgb = diskCol * diskEnergy * _Intensity
            + _CoreColor.rgb * (photonRing * 1.25 + lensRing * 0.78)
            + _OuterDiskColor.rgb * outerGlow * 0.70;

        rgb = lerp(rgb, float3(0.004, 0.005, 0.012), shadowMask * 0.97);

        float alpha = saturate(max(shadowMask, diskEnergy * 1.15 + photonRing + lensRing * 0.7 + outerGlow)) * smoothstep(1.0, 0.88, r);
        return half4(half3(rgb) * input.color.rgb, half(alpha) * input.color.a);
    }
    ENDHLSL

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "DisableBatching" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Universal2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
