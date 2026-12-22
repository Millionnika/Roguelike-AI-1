Shader "SpaceFrontier/RescueZone2D"
{
    Properties
    {
        _BaseColor ("Perimeter Color", Color) = (0.18, 0.95, 0.62, 1.0)
        _WarningColor ("Outside Warning Color", Color) = (1.0, 0.64, 0.18, 1.0)
        _ProgressColor ("Capture Ring Color", Color) = (0.32, 0.96, 1.0, 1.0)
        _Progress ("Capture Progress", Range(0.0, 1.0)) = 0.0
        _Inside ("Player Inside", Range(0.0, 1.0)) = 0.0
        _Completed ("Completed", Range(0.0, 1.0)) = 0.0
        _RadiusWorld ("World Radius", Float) = 48.0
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
        half4 _BaseColor;
        half4 _WarningColor;
        half4 _ProgressColor;
        float _Progress;
        float _Inside;
        float _Completed;
        float _RadiusWorld;
    CBUFFER_END

    Varyings Vert(Attributes input)
    {
        Varyings output;
        output.positionHCS = TransformObjectToHClip(input.positionOS);
        output.uv = input.uv;
        output.color = input.color;
        return output;
    }

    half4 Frag(Varyings input) : SV_Target
    {
        float2 p = (input.uv - 0.5) * 2.0;
        float r = length(p);
        if (r >= 0.998) discard;

        // Width scales gently so lines look razor-sharp even on radius 48..60 zones
        float aa = max(0.0028, 0.085 / max(6.0, _RadiusWorld));
        float t = _Time.y;

        half3 activeCol = lerp(_WarningColor.rgb, _BaseColor.rgb, saturate(_Inside));
        activeCol = lerp(activeCol, _ProgressColor.rgb, saturate(_Completed));

        // 1. Crisp outer perimeter ring
        float outerRing = exp(-pow((r - 0.985) / (aa * 1.45), 2.0));

        // 2. Tactical segmented tick marks along outer rim (24 sectors)
        float angCw = atan2(p.x, p.y); // 0 at top, +clockwise
        if (angCw < 0.0) angCw += 6.2831853;
        float normAng = angCw / 6.2831853;

        float tickWave = smoothstep(0.65, 0.92, cos(angCw * 24.0));
        float tickRing = exp(-pow((r - 0.962) / (aa * 1.6), 2.0)) * tickWave * 0.72;

        // 3. Clockwise radial Capture Progress Arc at r ~ 0.925 (0..1)
        float progMask = step(normAng, saturate(_Progress));
        float arcTrack = exp(-pow((r - 0.922) / (aa * 2.2), 2.0)) * 0.16;
        float arcFill = exp(-pow((r - 0.922) / (aa * 2.8), 2.0)) * progMask * (0.95 + 0.15 * sin(t * 4.0));

        // Bright leading spark head on progress arc tip
        float tipDelta = abs(normAng - saturate(_Progress));
        tipDelta = min(tipDelta, 1.0 - tipDelta);
        float tipDot = exp(-tipDelta * 180.0) * exp(-pow((r - 0.922) / (aa * 4.2), 2.0)) * step(0.005, _Progress) * step(_Progress, 0.995);

        // 4. Inner radar pulse wave sweeping softly toward perimeter
        float pulseR = frac(t * 0.28);
        float sonarWave = exp(-pow((r - pulseR * 0.96) / (aa * 5.0), 2.0)) * (1.0 - pulseR) * 0.24 * (0.35 + 0.65 * _Inside);

        // 5. Subtle radial tint inside zone + faint concentric guide ring at 50% radius
        float midGuide = exp(-pow((r - 0.50) / (aa * 1.1), 2.0)) * 0.12;
        float interiorFill = smoothstep(0.985, 0.25, r) * (0.045 + 0.035 * _Inside);
        float edgeGlow = pow(saturate(r), 4.0) * smoothstep(0.995, 0.96, r) * (0.09 + 0.06 * _Inside);

        half3 rgb = activeCol * (outerRing + tickRing + arcTrack + sonarWave + midGuide + interiorFill + edgeGlow)
            + _ProgressColor.rgb * (arcFill * 1.25)
            + half3(0.92h, 1.0h, 1.0h) * (tipDot * 1.45);

        float alpha = saturate(
            outerRing * 0.90 +
            tickRing * 0.65 +
            arcTrack +
            arcFill * 0.92 +
            tipDot +
            sonarWave +
            midGuide +
            interiorFill +
            edgeGlow);

        return half4(rgb, half(alpha));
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
