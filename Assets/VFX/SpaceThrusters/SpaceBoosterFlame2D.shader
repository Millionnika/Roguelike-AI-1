Shader "SpaceFrontier/SpaceBoosterFlame2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Flame Mask", 2D) = "white" {}
        _Color ("Flame Color (HDR)", Color) = (1.0, 0.45, 0.12, 1.0)
        _CoreColor ("Core Color (HDR)", Color) = (1.0, 0.92, 0.72, 1.0)
        _intensity ("Intensity", Float) = 1.0
        _intensity_base_value ("Base Intensity", Float) = 0.18
        _squash ("Squash / Length", Float) = 1.0
        _bend ("Bend", Float) = 0.0
        _flameSpeed ("Flame Speed", Float) = 7.5
        _vertical_stream_intensity ("Stream Intensity", Float) = 0.65
        _vertical_stream_scale ("Stream Scale", Float) = 8.5
        _Alpha ("Opacity", Range(0.05, 1.0)) = 0.78
        _TipSharpness ("Tail Taper", Range(0.6, 3.0)) = 1.65
        _RingCount ("Mach Ring Count", Range(0.0, 8.0)) = 2.5
        _RingStrength ("Mach Ring Strength", Range(0.0, 1.0)) = 0.28
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _CoreColor;
                float _intensity;
                float _intensity_base_value;
                float _squash;
                float _bend;
                float _flameSpeed;
                float _vertical_stream_intensity;
                float _vertical_stream_scale;
                float _Alpha;
                float _TipSharpness;
                float _RingCount;
                float _RingStrength;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // uv.y = 1.0 is at the nozzle (top of sprite), uv.y = 0.0 is the far tail tip
                float vFromNozzle = saturate(1.0 - IN.uv.y);

                // Squash controls plume length smoothly inside UV space (no abrupt box clipping)
                float lengthScale = clamp(_squash, 0.35, 1.85);
                float tailCoord = saturate(vFromNozzle / max(0.28, lerp(0.55, 1.0, saturate(lengthScale * 0.55))));

                // Smooth lateral bend along the plume
                float bendOffset = _bend * 0.38 * (tailCoord * tailCoord);
                float uCentered = (IN.uv.x - 0.5) - bendOffset;

                // Conical space-plume width envelope: wide at nozzle, smoothly tapering to a soft point
                float halfWidth = lerp(0.36, 0.015, pow(tailCoord, _TipSharpness));
                float radialDist = abs(uCentered) / max(0.01, halfWidth);

                // Soft radial & axial fade (eliminates any rectangular/flat cutoff on all 4 edges)
                float radialMask = 1.0 - smoothstep(0.32, 1.0, radialDist);
                float nozzleFade = smoothstep(0.0, 0.09, vFromNozzle);
                float tailFade = 1.0 - smoothstep(0.42, 0.98, tailCoord);
                float edgeGuard = smoothstep(0.0, 0.06, IN.uv.x) * smoothstep(1.0, 0.94, IN.uv.x) *
                                  smoothstep(0.0, 0.04, IN.uv.y) * smoothstep(1.0, 0.96, IN.uv.y);

                // Animated plasma streams flowing away from nozzle
                float t = _Time.y * _flameSpeed;
                float n1 = valueNoise(float2(uCentered * _vertical_stream_scale, tailCoord * 4.5 - t));
                float n2 = valueNoise(float2(uCentered * (_vertical_stream_scale * 1.9), tailCoord * 8.5 - t * 1.45));
                float streams = lerp(1.0, 0.55 + 0.65 * (n1 * 0.65 + n2 * 0.35), _vertical_stream_intensity);

                // Optional subtle ion/Mach shock rings near the nozzle
                float ringWave = sin(tailCoord * _RingCount * 6.2831853 - t * 0.55) * 0.5 + 0.5;
                float ringMask = (1.0 - smoothstep(0.08, 0.72, tailCoord)) * ringWave * _RingStrength;

                // Sample optional sprite mask softly without sharp edge artifacts
                float2 warpedUv = float2(saturate(0.5 + uCentered), saturate(1.0 - tailCoord));
                float texMask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, warpedUv).r;
                float softTex = lerp(1.0, smoothstep(0.05, 0.85, texMask), 0.45);

                float bodyShape = radialMask * nozzleFade * tailFade * edgeGuard * softTex;
                float power = max(_intensity_base_value, _intensity);

                float coreFactor = (1.0 - smoothstep(0.0, 0.58, radialDist)) * (1.0 - smoothstep(0.05, 0.62, tailCoord));
                half3 outerCol = _Color.rgb * streams;
                half3 innerCol = _CoreColor.rgb * (1.0 + ringMask * 0.85);
                half3 finalRgb = lerp(outerCol, innerCol, coreFactor) * (0.65 + power * 0.75) * IN.color.rgb;
                finalRgb += _CoreColor.rgb * ringMask * radialMask * 0.6;

                float alpha = saturate(bodyShape * (0.45 + power * 0.55) * _Alpha * IN.color.a);
                return half4(finalRgb, alpha);
            }
            ENDHLSL
        }
    }
}
