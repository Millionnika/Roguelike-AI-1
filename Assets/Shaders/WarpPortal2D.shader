Shader "SpaceFrontier/WarpPortal2D"
{
    Properties
    {
        _CoreColor ("Rim Specular Color", Color) = (0.86, 0.96, 1.0, 1.0)
        _InnerDiskColor ("Lensing Cyan Color", Color) = (0.24, 0.68, 1.0, 1.0)
        _OuterDiskColor ("Deep Void Blue", Color) = (0.08, 0.28, 0.72, 1.0)
        _VoidColor ("Interior Space Tint", Color) = (0.01, 0.03, 0.08, 1.0)
        _DiskSpeed ("Swirl Speed", Range(0.2, 4.0)) = 0.75
        _HorizonRadius ("Bubble Radius", Range(0.35, 0.85)) = 0.68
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
        p = frac(p * float2(127.1, 311.7));
        p += dot(p, p + 34.23);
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
        float a = 0.55;
        for (int k = 0; k < 3; k++)
        {
            v += a * ValueNoise(p);
            p = p * 2.08 + float2(7.3, 13.7);
            a *= 0.45;
        }
        return v;
    }

    half4 Frag(Varyings input) : SV_Target
    {
        float2 p = (input.uv - 0.5) * 2.0;
        float r = length(p);
        if (r >= 0.995) discard;

        float t = _Time.y * _DiskSpeed;
        float hr = max(0.35, _HorizonRadius);
        float ang = atan2(p.y, p.x);

        // Seamless periodic angular vector for distortion-free circular wisps
        float2 angDir = float2(cos(ang), sin(ang));
        float2 swirlDir = float2(cos(ang - t * 0.45 - r * 2.4), sin(ang - t * 0.45 - r * 2.4));

        // Subtle animated ripple along bubble horizon (gravitational lensing wobble)
        float wobble = (ValueNoise(angDir * 2.2 + float2(t * 0.35, -t * 0.28)) - 0.5) * 0.018;
        float edgeDist = r - (hr + wobble);

        // Transparent deep-space glass interior (very faint dark lens tint so background stays readable)
        float interiorMask = smoothstep(hr + 0.01, hr - 0.02, r);
        float z = sqrt(saturate(1.0 - pow(r / hr, 2.0)));
        float innerFresnel = pow(1.0 - z, 3.2) * interiorMask;

        // Silky tangential internal plasma wisps concentrated near the curved rim
        float wispN1 = Fbm(swirlDir * 2.6 + p * 2.2 + float2(t * 0.22, -t * 0.16));
        float wispN2 = Fbm(float2(cos(ang + t * 0.32 + r * 3.8), sin(ang + t * 0.32 + r * 3.8)) * 3.1 - p * 1.4);
        float wispRibbon = smoothstep(0.46, 0.84, wispN1 * 0.65 + wispN2 * 0.35);
        float innerBand = interiorMask * smoothstep(hr * 0.18, hr * 0.96, r) * (0.28 + 0.72 * pow(1.0 - z, 1.8));
        float curvedWisps = wispRibbon * innerBand;

        // Grazing specular crescent modulation (two bright icy lensing arcs on opposite sides)
        float crescentA = pow(saturate(dot(normalize(p + 1e-4), normalize(float2(-0.82, 0.36)))), 3.0);
        float crescentB = pow(saturate(dot(normalize(p + 1e-4), normalize(float2(0.84, -0.28)))), 3.0);
        float crescentMod = 0.42 + 0.95 * max(crescentA, crescentB);

        // Razor-sharp outer glass lensing rim (exact spatial-bubble look!)
        float sharpRim = exp(-abs(edgeDist) * 58.0) * (0.72 + 0.78 * crescentMod);
        float softRim = exp(-abs(edgeDist) * 16.0) * (0.34 + 0.48 * crescentMod);
        float innerArc = exp(-abs(edgeDist + 0.055 + wispN1 * 0.03) * 26.0) * interiorMask * (0.35 + 0.65 * wispN2);

        // Soft outer gravitational bloom fading smoothly inside quad edges
        float outerHalo = exp(-max(0.0, edgeDist) * 7.8) * smoothstep(0.99, 0.76, r) * 0.32;

        // 3 delicate bright horizon spark glints skating along the bubble perimeter
        float g1 = exp(-length(p - float2(cos(t * 0.42 + 0.4), sin(t * 0.42 + 0.4)) * hr) * 26.0);
        float g2 = exp(-length(p - float2(cos(t * 0.42 + 2.6), sin(t * 0.42 + 2.6)) * hr) * 30.0);
        float g3 = exp(-length(p - float2(cos(-t * 0.34 + 4.5), sin(-t * 0.34 + 4.5)) * hr) * 28.0);
        float glints = (g1 + g2 * 0.85 + g3 * 0.9) * (0.78 + 0.22 * sin(t * 6.0));

        // Subtle warped center sheen (keeps void dark & glassy!)
        float3 col = _VoidColor.rgb * interiorMask * 0.55;
        col += _OuterDiskColor.rgb * (outerHalo + innerFresnel * 0.65);
        col += _InnerDiskColor.rgb * (curvedWisps * 0.78 + softRim * 0.92 + innerArc * 0.85 + innerFresnel * 0.42);
        col += _CoreColor.rgb * (sharpRim * 1.35 + glints * 1.55 + curvedWisps * 0.28);

        col *= _Intensity;

        float alpha = saturate(
            interiorMask * 0.14
            + innerFresnel * 0.36
            + curvedWisps * 0.58
            + innerArc * 0.52
            + softRim * 0.64
            + sharpRim * 0.98
            + outerHalo * 0.48
            + glints * 0.95
        ) * smoothstep(1.0, 0.90, r);

        return half4(half3(col) * input.color.rgb, half(alpha) * input.color.a);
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
