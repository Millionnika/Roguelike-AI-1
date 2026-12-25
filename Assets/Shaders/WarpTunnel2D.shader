Shader "SpaceFrontier/WarpTunnel2D"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Fade ("Fade", Range(0.0, 1.0)) = 1.0
        _Speed ("Speed", Range(0.2, 6.0)) = 1.9
        _Aspect ("Aspect Ratio", Float) = 1.777
        _VanishOffset ("Vanish Point Offset", Vector) = (0.0, 0.14, 0.0, 0.0)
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
        half   _Fade;
        half   _Speed;
        float  _Aspect;
        float4 _VanishOffset;
    CBUFFER_END

    float Hash12(float2 p)
    {
        float3 p3 = frac(float3(p.xyx) * 0.1031);
        p3 += dot(p3, p3.yzx + 33.33);
        return frac((p3.x + p3.y) * p3.z);
    }

    float EvalRadialLayer(float angle01, float dist, float spokes, float timeOffset, float widthScale, float threshold, out float colorSeed)
    {
        float sector = floor(angle01 * spokes);
        float fracAng = frac(angle01 * spokes) - 0.5;
        float rnd = Hash12(float2(sector, spokes * 1.37));
        colorSeed = Hash12(float2(sector + 7.1, spokes * 2.91));

        float logR = log(max(dist, 0.01));
        float streakCoord = logR * 1.45 - timeOffset * (0.75 + rnd * 0.65) + rnd * 6.0;
        float tile = floor(streakCoord);
        float f = frac(streakCoord);
        // Sparse clean 2D hyperspace streaks (~80% fewer lines than 3D overload)
        float active = step(threshold, Hash12(float2(sector, tile)));

        float lenMask = smoothstep(0.0, 0.22, f) * (1.0 - smoothstep(0.60, 0.96, f));
        float angWidth = (0.028 + rnd * 0.032) * widthScale;
        float lineMask = exp(-pow(fracAng / max(0.004, angWidth), 2.0));

        float radialFade = smoothstep(0.08, 0.34, dist) * (0.60 + 0.45 * saturate(dist));
        return active * lenMask * lineMask * radialFade;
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
        float2 p = (IN.uv - 0.5) * 2.0;
        p.x *= _Aspect;
        p -= _VanishOffset.xy;

        float dist = length(p);
        float angle01 = (atan2(p.y, p.x) / 6.2831853) + 0.5;
        float t = _Time.y * _Speed;

        // 2 sparse, crisp 2D depth layers for immersive yet uncluttered hyperspace feel
        float seed0, seed1;
        float s0 = EvalRadialLayer(angle01, dist, 52.0, t * 1.25, 1.0, 0.80, seed0);
        float s1 = EvalRadialLayer(angle01 + 0.011, dist, 84.0, t * 1.85, 0.72, 0.86, seed1);

        half3 colBlue   = half3(0.18h, 0.56h, 1.00h);
        half3 colCyan   = half3(0.24h, 0.92h, 1.00h);
        half3 colGold   = half3(1.00h, 0.80h, 0.42h);
        half3 colViolet = half3(0.62h, 0.42h, 1.00h);
        half3 colWhite  = half3(0.92h, 0.97h, 1.00h);

        half3 c0 = lerp(colBlue, colCyan, step(0.38, seed0));
        c0 = lerp(c0, colGold, step(0.86, seed0));
        half3 c1 = lerp(colCyan, colWhite, step(0.55, seed1));
        c1 = lerp(c1, colViolet, step(0.88, seed1));

        // Subtle, refined vanishing glow (never blows out the ship!)
        half coreFlash = (half)exp(-dist * dist * 22.0) * 0.34h;
        half coreHalo  = (half)exp(-dist * 3.2) * 0.16h;
        half outerTunnel = saturate((half)(dist * 0.30)) * 0.10h;

        half3 rgb = c0 * (half)(s0 * 0.92)
                  + c1 * (half)(s1 * 0.75)
                  + lerp(colBlue, colViolet, (half)saturate(dist * 0.5)) * outerTunnel
                  + lerp(colCyan, colWhite, coreFlash) * (coreFlash + coreHalo);

        half alpha = saturate((half)(s0 * 0.78 + s1 * 0.65) + coreFlash * 0.65h + coreHalo * 0.35h + outerTunnel * 0.45h) * _Fade * IN.color.a;
        return half4(rgb * _Fade, alpha);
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
