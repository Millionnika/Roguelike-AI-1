Shader "SpaceFrontier/WarpTunnel2D"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Fade ("Fade", Range(0.0, 1.0)) = 1.0
        _Speed ("Speed", Range(0.2, 6.0)) = 2.4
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

    float EvalRadialLayer(float angle01, float dist, float spokes, float timeOffset, float widthScale, out float colorSeed)
    {
        float sector = floor(angle01 * spokes);
        float fracAng = frac(angle01 * spokes) - 0.5;
        float rnd = Hash12(float2(sector, spokes * 1.37));
        colorSeed = Hash12(float2(sector + 7.1, spokes * 2.91));

        // Perspective logarithmic radial travel (slow near vanishing point, blistering fast at screen edges)
        float logR = log(max(dist, 0.008));
        float streakCoord = logR * 1.65 - timeOffset * (0.8 + rnd * 0.75) + rnd * 6.0;
        float tile = floor(streakCoord);
        float f = frac(streakCoord);
        float active = step(0.32, Hash12(float2(sector, tile)));

        // Tapered streak: thin sharp head, long soft tail stretching toward vanishing point
        float lenMask = smoothstep(0.0, 0.25, f) * (1.0 - smoothstep(0.68, 0.98, f));
        float angWidth = (0.045 + rnd * 0.055) * widthScale;
        float lineMask = exp(-pow(fracAng / max(0.005, angWidth), 2.0));

        // Smooth fade out right at the vanishing center so it doesn't pinch noisily
        float radialFade = smoothstep(0.03, 0.22, dist) * (0.65 + 0.55 * saturate(dist));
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

        // 3 radial depth layers for No Man's Sky / SpaceCraft immersion
        float seed0, seed1, seed2;
        float s0 = EvalRadialLayer(angle01, dist, 64.0, t * 1.35, 1.0, seed0);
        float s1 = EvalRadialLayer(angle01 + 0.008, dist, 112.0, t * 2.05, 0.72, seed1);
        float s2 = EvalRadialLayer(angle01 - 0.005, dist, 168.0, t * 2.85, 0.50, seed2);

        // Multi-colored hyperspace palette: electric blue, cyan, white, gold/amber, faint violet
        half3 colBlue   = half3(0.18h, 0.52h, 1.00h);
        half3 colCyan   = half3(0.24h, 0.94h, 1.00h);
        half3 colGold   = half3(1.00h, 0.80h, 0.42h);
        half3 colViolet = half3(0.64h, 0.42h, 1.00h);
        half3 colWhite  = half3(0.95h, 0.98h, 1.00h);

        half3 c0 = lerp(colBlue, colCyan, step(0.35, seed0));
        c0 = lerp(c0, colGold, step(0.84, seed0));
        half3 c1 = lerp(colCyan, colWhite, step(0.50, seed1));
        c1 = lerp(c1, colViolet, step(0.86, seed1));
        half3 c2 = lerp(colWhite, colCyan, step(0.45, seed2));

        // Ambient deep-space blue tunnel glow & bright vanishing core ahead of ship
        half coreFlash = (half)exp(-dist * dist * 16.0) * 0.95h;
        half coreHalo  = (half)exp(-dist * 2.6) * 0.48h;
        half outerTunnel = saturate((half)(dist * 0.42)) * 0.24h;

        half3 rgb = c0 * (half)(s0 * 1.15)
                  + c1 * (half)(s1 * 0.95)
                  + c2 * (half)(s2 * 0.72)
                  + lerp(colBlue, colViolet, (half)saturate(dist * 0.55)) * outerTunnel
                  + lerp(colCyan, colWhite, coreFlash) * (coreFlash + coreHalo);

        half alpha = saturate((half)(s0 * 0.85 + s1 * 0.75 + s2 * 0.65) + coreFlash * 0.95h + coreHalo * 0.60h + outerTunnel * 0.85h) * _Fade * IN.color.a;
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
