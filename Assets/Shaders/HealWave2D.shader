Shader "SpaceFrontier/HealWave2D"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Wave Color", Color) = (0.14, 0.96, 0.44, 1.0)
        _Progress ("Wave Progress", Range(0.0, 1.0)) = 0.0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    struct Attributes
    {
        float3 positionOS : POSITION;
        float4 color      : COLOR;
        float2 uv         : TEXCOORD0;
    };

    struct Varyings
    {
        float4 positionHCS : SV_POSITION;
        half4  color       : COLOR;
        float2 uv          : TEXCOORD0;
    };

    CBUFFER_START(UnityPerMaterial)
        half4 _Color;
        half  _Progress;
    CBUFFER_END

    half Hash21(half2 p)
    {
        p = frac(p * half2(123.34h, 456.21h));
        p += dot(p, p + 45.32h);
        return frac(p.x * p.y);
    }

    // Soft floating healing '+' crosses
    half HealCrossField(half2 uv, half progress)
    {
        half2 cell = uv * 11.0h;
        half2 id = floor(cell);
        half2 f = frac(cell) - 0.5h;
        half rnd = Hash21(id);
        if (rnd < 0.78h) return 0.0h;
        f.y -= (progress * 0.22h + (rnd - 0.78h) * 0.35h);
        half2 af = abs(f);
        half barH = smoothstep(0.20h, 0.14h, af.x) * smoothstep(0.055h, 0.025h, af.y);
        half barV = smoothstep(0.20h, 0.14h, af.y) * smoothstep(0.055h, 0.025h, af.x);
        return saturate(barH + barV);
    }

    Varyings Vert(Attributes IN)
    {
        Varyings OUT;
        OUT.positionHCS = TransformObjectToHClip(IN.positionOS);
        OUT.uv = IN.uv;
        OUT.color = half4(IN.color);
        return OUT;
    }

    half4 Frag(Varyings IN) : SV_Target
    {
        half2 p = (half2(IN.uv) - 0.5h) * 2.0h;
        half r = length(p);
        if (r > 1.0h) discard;

        // Delicate, silky-smooth thin emerald healing wave (renders BELOW ships & projectiles)
        half front = lerp(0.06h, 0.94h, _Progress);
        half distToFront = r - front;

        half thinRing = exp(-pow(distToFront * 42.0h, 2.0h));
        half softRim = exp(-pow(distToFront * 14.0h, 2.0h)) * 0.32h;
        half innerGlow = smoothstep(front - 0.28h, front - 0.01h, r) * (1.0h - smoothstep(front - 0.01h, front + 0.02h, r)) * 0.18h;

        // Subtle green healing '+' crosses drifting up just behind the wave front
        half crossBand = smoothstep(front - 0.32h, front - 0.08h, r) * (1.0h - smoothstep(front - 0.02h, front + 0.04h, r));
        half crosses = HealCrossField(half2(IN.uv), _Progress) * crossBand * 0.78h;

        half fade = (1.0h - _Progress * _Progress) * smoothstep(0.0h, 0.06h, _Progress + 0.06h);
        half alpha = (thinRing * 0.78h + softRim + innerGlow + crosses) * fade * smoothstep(1.0h, 0.94h, r);

        half3 greenBase = half3(0.14h, 0.94h, 0.40h);
        half3 greenBright = half3(0.62h, 1.0h, 0.72h);
        half3 rgb = lerp(greenBase, greenBright, saturate(thinRing * 0.55h + crosses * 0.65h));
        return half4(rgb, saturate(alpha * _Color.a * IN.color.a));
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
            "DisableBatching" = "True"
        }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha One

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
