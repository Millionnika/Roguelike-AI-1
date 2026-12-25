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

        // Subtle speed variance per lane (single unified direction: -h, into ship nose)
        float scrollX = lp.x * 0.52 + t * speedMul * (0.78 + rnd * 0.44) + rnd * 13.7;
        float cell = floor(scrollX);
        float f = frac(scrollX);
        float active = step(threshold, Hash12(float2(laneId * 3.1 + 7.0, cell * 1.7 + 11.0)));

        // Sleek tapered streak (soft fading tail, crisp leading edge, zero flicker)
        float lenMask = smoothstep(0.02, 0.22, f) * (1.0 - smoothstep(0.45, 0.94, f));
        float lineMask = exp(-pow(laneF / max(0.012, width), 2.0));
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
        // Rotate UV coordinates into the ship's 2D flight plane so streaks rush straight INTO the pilot's face.
        // Normalize screen radius so lane density stays equally sparse at EVERY flight heading (horizontal or vertical).
        float2 p = (IN.uv - 0.5) * 2.0;
        p.x *= _Aspect;
        float normScale = 1.0 / max(1.0, _Aspect);
        p *= normScale;

        float2 h = _Heading.xy;
        float hLen = length(h);
        h = hLen > 0.001 ? h / hLen : float2(0.0, 1.0);
        float2 perp = float2(-h.y, h.x);
        float2 lp = float2(dot(p, h), dot(p, perp));

        float t = _Time.y * _Speed;

        // Only 2 ultra-clean, sparse, varied-width layers (~8-14 streaks total across the whole screen)
        float seed0, seed1;
        float s0 = EvalStreamLayer(lp, 4.5, 1.35, 0.045, 0.87, t, seed0);
        float s1 = EvalStreamLayer(lp + float2(0.31, 0.09), 7.5, 2.05, 0.022, 0.92, t, seed1);

        half3 colBlue   = half3(0.18h, 0.58h, 1.00h);
        half3 colCyan   = half3(0.26h, 0.94h, 1.00h);
        half3 colGold   = half3(1.00h, 0.82h, 0.44h);
        half3 colWhite  = half3(0.92h, 0.97h, 1.00h);

        half3 c0 = lerp(colBlue, colCyan, step(0.35, seed0));
        c0 = lerp(c0, colGold, step(0.84, seed0));
        half3 c1 = lerp(colCyan, colWhite, step(0.45, seed1));

        // Gentle slipstream tint around bow only
        half bowGlow = (half)exp(-dot(lp - float2(0.12, 0.0), lp - float2(0.12, 0.0)) * 7.5) * 0.10h;

        half3 rgb = c0 * (half)(s0 * 0.92)
                  + c1 * (half)(s1 * 0.68)
                  + colCyan * bowGlow;

        half alpha = saturate((half)(s0 * 0.72 + s1 * 0.55) + bowGlow * 0.45h) * _Fade * IN.color.a;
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
