Shader "SpaceFrontier/DockHoloField2D"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Holo Color", Color) = (0.08, 0.86, 1.0, 0.34)
        _EdgeColor ("Edge Glow Color", Color) = (0.28, 0.96, 1.0, 0.72)
        _ScanSpeed ("Scan Speed", Range(0.1, 4.0)) = 1.15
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
        half4 _EdgeColor;
        half  _ScanSpeed;
    CBUFFER_END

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
        float2 p = IN.uv * 2.0 - 1.0;
        // Rounded rectangle SDF matching the inner dock bay shape
        float2 b = float2(0.84, 0.88);
        float r = 0.14;
        float2 q = abs(p) - b;
        float dist = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
        half mask = (half)(1.0 - smoothstep(-0.02, 0.04, dist));
        if (mask <= 0.002h) discard;

        // Soft glowing inner rim along the bay frame
        half edgeGlow = (half)exp(-pow(max(0.0, -dist) * 8.5, 1.6));
        half outerLine = (half)(smoothstep(-0.055, -0.015, dist) * (1.0 - smoothstep(-0.015, 0.02, dist)));

        // Subtle animated horizontal scanlines + faint holo grid
        half scan = 0.5h + 0.5h * (half)sin(IN.uv.y * 54.0 - _Time.y * _ScanSpeed * 4.0);
        half sweep = (half)exp(-pow(frac(IN.uv.y * 0.65 - _Time.y * _ScanSpeed * 0.22) - 0.5, 2.0) * 90.0);

        float2 g = abs(frac(IN.uv * float2(10.0, 18.0) - 0.5) - 0.5);
        half grid = (half)(1.0 - smoothstep(0.0, 0.06, min(g.x, g.y)));

        // Center-soft breathing floor glow (no white cross/hotspots!)
        half breath = 0.84h + 0.16h * (half)sin(_Time.y * 1.9);
        half centerFill = (half)(0.30 + 0.25 * (1.0 - length(p) * 0.55));

        half alpha = (centerFill * 0.58h + scan * 0.06h + sweep * 0.22h + grid * 0.10h + edgeGlow * 0.58h + outerLine * 0.42h) * breath;
        half3 rgb = lerp(_Color.rgb, _EdgeColor.rgb, saturate(edgeGlow * 0.72h + outerLine * 0.85h + sweep * 0.45h));

        return half4(rgb, saturate(alpha * _Color.a * IN.color.a * 1.45h) * mask);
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
