Shader "SpaceFrontier/GravityAnomaly2D"
{
    Properties
    {
        _CoreColor ("Singularity Core Color", Color) = (0.85, 0.97, 1.0, 1.0)
        _WaveColor ("Gravity Wave Color", Color) = (0.18, 0.76, 1.0, 1.0)
        _AccentColor ("Tidal Warning Color", Color) = (1.0, 0.62, 0.18, 1.0)
        _PulseSpeed ("Wave Speed", Range(0.2, 5.0)) = 2.0
        _Intensity ("Intensity", Range(0.5, 3.0)) = 1.35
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
        half4 _WaveColor;
        half4 _AccentColor;
        float _PulseSpeed;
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
        p += dot(p, p + 34.17);
        return frac(p.x * p.y);
    }

    float ValueNoise(float2 p)
    {
        float2 i = floor(p);
        float2 f = frac(p);
        f = f * f * (3.0 - 2.0 * f);
        return lerp(
            lerp(Hash21(i), Hash21(i + float2(1.0, 0.0)), f.x),
            lerp(Hash21(i + float2(0.0, 1.0)), Hash21(i + float2(1.0, 1.0)), f.x),
            f.y);
    }

    half4 Frag(Varyings input) : SV_Target
    {
        float2 p = (input.uv - 0.5) * 2.0;
        float r = length(p);
        if (r >= 0.995) discard;

        float angle = atan2(p.y, p.x);
        float t = _Time.y * _PulseSpeed;

        // Warped gravitational lens distortion coordinates pulled toward center
        float swirl = angle + 1.65 / max(0.14, r) - t * 0.72;
        float n1 = ValueNoise(float2(r * 6.5 + t * 0.55, sin(swirl) * 2.0 + cos(swirl) * 2.0));
        float n2 = ValueNoise(float2(r * 11.0 - t * 0.85, cos(angle * 2.0 + t * 0.4) * 2.2));

        // Central singularity core: sharp radiant energy knot inside dark-indigo gravity well pocket
        float corePocket = exp(-r * r * 18.0);
        float singularitySpark = exp(-r * 24.0) * (1.25 + 0.25 * sin(t * 3.4));
        float innerLensRim = exp(-abs(r - 0.22) * 30.0) * (0.75 + 0.25 * sin(angle * 3.0 - t * 2.5));

        // Crisp inward-sweeping gravitational wavefront rings (standing + collapsing pulses)
        float w1 = pow(saturate(0.5 + 0.5 * sin(r * 28.0 + t * 3.2)), 6.0);
        float w2 = pow(saturate(0.5 + 0.5 * sin(r * 16.0 + t * 2.1 + n1 * 1.6)), 5.0);
        float ringEnvelope = smoothstep(0.14, 0.28, r) * smoothstep(0.96, 0.34, r);
        float gravityWaves = (w1 * 0.72 + w2 * 0.52) * ringEnvelope;

        // Counter-rotating segmented tidal arcs (gives sci-fi gravitational well clarity)
        float arcMaskA = smoothstep(0.15, 0.75, sin(angle * 3.0 - t * 1.4 + n1 * 1.5));
        float arcBandA = exp(-abs(r - 0.46) * 26.0) * arcMaskA;

        float arcMaskB = smoothstep(0.10, 0.80, cos(angle * 4.0 + t * 1.15 - n2 * 1.4));
        float arcBandB = exp(-abs(r - 0.68) * 24.0) * arcMaskB;

        // Radial gravitational infall wisps
        float filaments = pow(saturate(n1 * 0.7 + n2 * 0.5), 2.2) * smoothstep(0.16, 0.36, r) * smoothstep(0.95, 0.28, r);
        float outerHalo = exp(-r * 2.6) * smoothstep(0.98, 0.52, r) * 0.42;

        float3 pocketCol = float3(0.03, 0.08, 0.22);
        float3 rgb = pocketCol * corePocket * 0.9
            + _CoreColor.rgb * (singularitySpark + innerLensRim * 0.92)
            + _WaveColor.rgb * (gravityWaves * 0.85 + filaments * 0.65 + outerHalo + arcBandA * 0.55)
            + _AccentColor.rgb * (arcBandB * 0.78 + arcBandA * 0.48 + w2 * ringEnvelope * 0.24);

        rgb *= _Intensity;

        float alpha = saturate(
            corePocket * 0.78 +
            singularitySpark * 0.95 +
            innerLensRim * 0.82 +
            gravityWaves * 0.68 +
            arcBandA * 0.72 +
            arcBandB * 0.65 +
            filaments * 0.45 +
            outerHalo * 0.55) * smoothstep(1.0, 0.86, r);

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
