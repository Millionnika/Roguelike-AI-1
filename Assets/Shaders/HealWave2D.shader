Shader "SpaceFrontier/HealWave2D"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Wave Color", Color) = (0.18, 0.96, 0.62, 1.0)
        _Progress ("Wave Progress", Range(0.0, 1.0)) = 0.0
        _HexScale ("Hex Scale", Range(4.0, 32.0)) = 15.0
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
        half  _HexScale;
    CBUFFER_END

    half HexGrid(half2 p)
    {
        const half2 s = half2(1.0h, 1.73205h);
        half2 a = fmod(abs(p), s) - s * 0.5h;
        half2 b = fmod(abs(p + s * 0.5h), s) - s * 0.5h;
        half2 gv = dot(a, a) < dot(b, b) ? a : b;
        half edge = max(abs(gv.x), dot(abs(gv), normalize(s)));
        return smoothstep(0.39h, 0.49h, edge);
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

        // Flat expanding shield-style energy wave (transparent center, hex-lit leading ring!)
        half front = lerp(0.08h, 0.96h, _Progress);
        half distToFront = r - front;

        // Sharp glowing leading ring
        half leadingRing = exp(-pow(distToFront * 18.0h, 2.0h));
        // Soft trailing hex wave band strictly behind the front
        half trailBand = smoothstep(front - 0.34h, front - 0.02h, r) * (1.0h - smoothstep(front - 0.01h, front + 0.03h, r));
        half hex = HexGrid(p * _HexScale);

        half fade = (1.0h - _Progress * _Progress) * smoothstep(0.0h, 0.08h, _Progress + 0.08h);
        half alpha = (leadingRing * 0.92h + trailBand * (0.14h + hex * 0.58h)) * fade * smoothstep(1.0h, 0.94h, r);

        half3 rgb = lerp(_Color.rgb, half3(0.75h, 1.0h, 0.92h), saturate(leadingRing * 0.55h));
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
