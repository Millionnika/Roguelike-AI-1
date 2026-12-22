Shader "SpaceFrontier/WarpPortal2D"
{
    Properties
    {
        _CoreColor ("Photon Threshold Color", Color) = (0.72, 0.96, 1.0, 1.0)
        _InnerDiskColor ("Inner Vortex Color", Color) = (0.16, 0.76, 1.0, 1.0)
        _OuterDiskColor ("Outer Rift Color", Color) = (0.36, 0.22, 0.92, 1.0)
        _VoidColor ("Hyperspace Core Color", Color) = (0.03, 0.09, 0.24, 1.0)
        _DiskSpeed ("Swirl Speed", Range(0.2, 4.0)) = 1.65
        _HorizonRadius ("Aperture Radius", Range(0.14, 0.38)) = 0.25
        _Intensity ("Intensity", Range(0.5, 3.0)) = 1.45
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
        half4 _VoidColor;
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
            p = p * 2.05 + float2(11.3, 5.9);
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

        // Tilted portal aperture geometry stays stationary while rings circulate inside
        float2 diskP = float2(p.x * 0.88, p.y * 1.32);
        float dR = length(diskP);
        float dAng = atan2(diskP.y, diskP.x);

        // Smooth elliptical aperture horizon
        float apertureMask = smoothstep(hr + 0.024, hr - 0.015, dR);

        // Hyperspace depth inside portal: deep cosmic shimmer + inward-drifting star dust
        float coreSwirl = dAng - t * (1.2 + 0.8 / max(0.08, dR));
        float innerNebula = Fbm(float2(dR * 8.0 - t * 0.6, sin(coreSwirl) * 1.7 + cos(coreSwirl) * 1.7));
        float warpSpark = pow(ValueNoise(float2(dR * 18.0 + t * 1.4, coreSwirl * 3.0)), 6.0) * 1.3;
        float3 apertureCol = _VoidColor.rgb + _InnerDiskColor.rgb * (innerNebula * 0.42 + warpSpark * 0.75);

        // Razor-sharp photonic threshold ring around portal mouth
        float ringDist = abs(dR - (hr + 0.024));
        float photonPulse = 0.88 + 0.12 * sin(dAng * 5.0 - t * 3.0);
        float photonRing = exp(-ringDist * 40.0) * 1.42 * photonPulse;

        // Lensing top/bottom energy arcs
        float2 lensP = float2(p.x * 0.92, p.y * 1.18);
        float lensR = length(lensP);
        float lensRing = exp(-abs(lensR - (hr + 0.09)) * 22.0) * (0.35 + 0.65 * abs(p.y / max(0.05, r)));

        // Orbiting vortex rings around the stationary gate aperture
        float orbitPhase = dAng - t * (0.95 + 0.62 / max(0.20, dR));
        float spiralAngle = orbitPhase + 3.6 / max(0.20, dR);
        float noise = Fbm(float2(dR * 9.0, sin(orbitPhase) * 2.0 + cos(orbitPhase) * 2.0));
        float ringLanes = 0.56 + 0.44 * sin(dR * 36.0 + noise * 3.0 - t * 1.1);
        float arcStreams = 0.46 + 0.54 * sin(spiralAngle * 2.0 + noise * 4.8);
        float innerStreams = 0.64 + 0.36 * cos(orbitPhase * 3.0 - dR * 16.0);

        float diskBand = smoothstep(hr + 0.005, hr + 0.11, dR) * smoothstep(0.96, 0.28, dR);
        float doppler = 0.82 + 0.28 * (-diskP.x / max(0.15, dR));
        float diskEnergy = diskBand * (0.34 + 0.86 * noise * arcStreams * ringLanes * innerStreams) * doppler;

        float outerGlow = exp(-max(0.0, dR - hr) * 3.6) * smoothstep(0.98, 0.52, r) * 0.45;

        float radialHeat = saturate(1.0 - (dR - hr) / 0.60);
        float3 diskCol = lerp(_OuterDiskColor.rgb, _InnerDiskColor.rgb, smoothstep(0.15, 0.72, radialHeat));
        diskCol = lerp(diskCol, _CoreColor.rgb, smoothstep(0.72, 0.98, radialHeat));

        float3 rgb = diskCol * diskEnergy * _Intensity
            + _CoreColor.rgb * (photonRing * 1.22 + lensRing * 0.72)
            + _OuterDiskColor.rgb * outerGlow * 0.65;

        rgb = lerp(rgb, apertureCol, apertureMask * 0.92);

        float alpha = saturate(max(apertureMask * 0.92, diskEnergy * 1.15 + photonRing + lensRing * 0.68 + outerGlow)) * smoothstep(1.0, 0.88, r);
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
