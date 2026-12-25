Shader "SpaceFrontier/WarpTunnel2D"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Fade ("Fade", Range(0.0, 1.0)) = 1.0
        _Speed ("Speed", Range(0.2, 6.0)) = 2.6
        _Heading ("Flight Heading", Vector) = (1.0, 0.0, 0.0, 0.0)
        _Aspect ("Aspect Ratio", Float) = 1.777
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
        float4 _Heading;
        float  _Aspect;
    CBUFFER_END

    float Hash12(float2 p)
    {
        float3 p3 = frac(float3(p.xyx) * 0.1031);
        p3 += dot(p3, p3.yzx + 33.33);
        return frac((p3.x + p3.y) * p3.z);
    }

    // 2D directional hyperspace lane layer scrolling straight into the ship's nose
    float EvalStreamLayer(float2 lp, float lanes, float speedMul, float width, float threshold, float t, out float colorSeed)
    {
        float laneId = floor(lp.y * lanes);
        float laneF = frac(lp.y * lanes) - 0.5;
        float rnd = Hash12(float2(laneId, lanes * 1.17));
        colorSeed = Hash12(float2(laneId + 4.3, lanes * 2.71));

        // Subtle perspective stretch slightly away from ship flight centerline
        float parallax = 0.72 + abs(lp.y) * 0.48;
        float scrollX = lp.x * (0.45 + rnd * 0.35) + t * speedMul * parallax * (0.85 + rnd * 0.65) + rnd * 9.0;
        float cell = floor(scrollX);
        float f = frac(scrollX);
        float active = step(threshold, Hash12(float2(laneId, cell)));

        // Sleek tapered streak (sharp bright front tip, soft fading tail behind ship)
        float lenMask = smoothstep(0.0, 0.18, f) * (1.0 - smoothstep(0.55, 0.96, f));
        float lineMask = exp(-pow(laneF / max(0.008, width), 2.0));
        return active * lenMask * lineMask;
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
        // Rotate UV coordinates into the ship's 2D flight plane so streaks rush straight INTO the pilot's face!
        float2 p = (IN.uv - 0.5) * 2.0;
        p.x *= _Aspect;

        float2 h = _Heading.xy;
        float hLen = length(h);
        h = hLen > 0.001 ? h / hLen : float2(1.0, 0.0);
        float2 perp = float2(-h.y, h.x);
        float2 lp = float2(dot(p, h), dot(p, perp));

        float t = _Time.y * _Speed;

        // 3 much cleaner, sparser, varied-width 2D parallax layers (zero flickering wallpaper!)
        float seed0, seed1, seed2;
        float s0 = EvalStreamLayer(lp, 7.0, 1.15, 0.095, 0.78, t, seed0);
        float s1 = EvalStreamLayer(lp + float2(0.0, 0.04), 11.0, 1.85, 0.055, 0.84, t, seed1);
        float s2 = EvalStreamLayer(lp - float2(0.0, 0.03), 16.0, 2.75, 0.030, 0.90, t, seed2);

        half3 colBlue   = half3(0.18h, 0.56h, 1.00h);
        half3 colCyan   = half3(0.24h, 0.94h, 1.00h);
        half3 colGold   = half3(1.00h, 0.80h, 0.42h);
        half3 colViolet = half3(0.62h, 0.42h, 1.00h);
        half3 colWhite  = half3(0.92h, 0.97h, 1.00h);

        half3 c0 = lerp(colBlue, colCyan, step(0.40, seed0));
        c0 = lerp(c0, colGold, step(0.86, seed0));
        half3 c1 = lerp(colCyan, colWhite, step(0.50, seed1));
        c1 = lerp(c1, colViolet, step(0.87, seed1));
        half3 c2 = lerp(colWhite, colCyan, step(0.42, seed2));

        // Subtle directional slipstream tint ahead/along wings (never blinding white!)
        half edgeDepth = saturate((half)(abs(lp.y) * 0.45)) * 0.14h;
        half bowGlow = (half)exp(-dot(lp - float2(0.18, 0.0), lp - float2(0.18, 0.0)) * 5.2) * 0.14h;

        half3 rgb = c0 * (half)(s0 * 0.95)
                  + c1 * (half)(s1 * 0.88)
                  + c2 * (half)(s2 * 0.72)
                  + lerp(colBlue, colViolet, (half)saturate(abs(lp.y) * 0.6)) * edgeDepth
                  + colCyan * bowGlow;

        half alpha = saturate((half)(s0 * 0.78 + s1 * 0.72 + s2 * 0.60) + edgeDepth * 0.55h + bowGlow * 0.55h) * _Fade * IN.color.a;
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
