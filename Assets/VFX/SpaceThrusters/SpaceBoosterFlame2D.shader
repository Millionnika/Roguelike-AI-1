Shader "SpaceFrontier/SpaceBoosterFlame2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Flame Mask", 2D) = "white" {}
        _Color ("Outer Plasma Color (HDR)", Color) = (0.14, 0.74, 1.05, 1.0)
        _CoreColor ("Inner Core Color (HDR)", Color) = (0.85, 0.98, 1.35, 1.0)
        _intensity ("Intensity", Float) = 0.25
        _intensity_base_value ("Base Intensity", Float) = 0.16
        _squash ("Squash (Smaller = Longer)", Float) = 0.9
        _bend ("Bend", Float) = 0.0
        _flameSpeed ("Flame Speed", Float) = 10.0
        _vertical_stream_intensity ("Stream Intensity", Float) = 0.72
        _vertical_stream_scale ("Stream Scale", Float) = 11.0
        _Alpha ("Opacity", Range(0.05, 1.0)) = 0.72
        _TipSharpness ("Tail Taper", Range(0.6, 3.0)) = 1.45
        _RingCount ("Mach Diamond Count", Range(0.0, 8.0)) = 3.5
        _RingStrength ("Mach Diamond Strength", Range(0.0, 1.0)) = 0.45
        _NozzleWidth ("Nozzle Exit Width", Range(0.15, 0.48)) = 0.34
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
                float _NozzleWidth;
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
                // uv.y = 1.0 is PINNED tightly to the nozzle lip; uv.y = 0.0 is the far tail tip.
                float vFromNozzle = saturate(1.0 - IN.uv.y);

                // Match BoosterFlameController conventions:
                // - Forward thrust drives _squash DOWN (from ~0.9 toward ~0.04) and _intensity UP (0 -> ~0.40+).
                // - Combine both so stationary ships show a sleek compact glowing idle core right at the nozzle,
                //   while moving ships unleash a long, high-velocity tapered space-engine plume.
                float squashThrust = saturate(1.0 - clamp(_squash, 0.04, 1.6) / 1.15);
                float intensityThrust = saturate((_intensity - 0.02) / 0.38);
                float thrust01 = saturate(max(intensityThrust, squashThrust * 0.85));

                float plumeLength = lerp(0.30, 0.98, thrust01);
                float tNorm = vFromNozzle / max(0.08, plumeLength);

                // Slight micro-flutter along the tail only (never detaches nozzle lip!)
                float speedTime = _Time.y * _flameSpeed;
                float tipFlutter = (valueNoise(float2(0.5, speedTime * 0.65)) - 0.5) * 0.04 * (tNorm * tNorm);

                // Smooth quadratic bend on turns (anchored at tNorm = 0 -> zero offset at nozzle!)
                float bendOffset = (_bend * 0.24 * (tNorm * tNorm)) + tipFlutter;
                float uCentered = (IN.uv.x - 0.5) - bendOffset;

                // Futuristic bell-to-needle exhaust profile:
                // Hugs the full nozzle width at exit, subtly pinches slightly, then tapers cleanly to a whisper.
                float widthAtExit = lerp(_NozzleWidth * 0.88, _NozzleWidth, thrust01);
                float pinchWave = 1.0 - 0.14 * sin(saturate(tNorm) * 6.2831853 * _RingCount * 0.5) * (1.0 - saturate(tNorm)) * _RingStrength;
                float outerHalfW = max(0.008, widthAtExit * pinchWave * pow(saturate(1.0 - tNorm), _TipSharpness * 0.62));
                float rOuter = abs(uCentered) / outerHalfW;

                // Inner focused plasma core
                float coreHalfW = outerHalfW * lerp(0.46, 0.56, thrust01);
                float rCore = abs(uCentered) / max(0.005, coreHalfW);

                // Zero gap at the nozzle lip! Only softly anti-alias the top 1.5% edge.
                float nozzlePin = 1.0 - smoothstep(0.985, 1.0, IN.uv.y);
                float sideGuard = smoothstep(0.0, 0.035, IN.uv.x) * smoothstep(1.0, 0.965, IN.uv.x);
                float tailFade = (1.0 - smoothstep(0.0, 1.0, tNorm));
                float tailAlpha = pow(max(0.0, tailFade), 1.35);

                // Outer translucent plasma envelope + hot inner filament
                float outerMask = (1.0 - smoothstep(0.18, 1.0, rOuter)) * tailAlpha * nozzlePin * sideGuard;
                float innerMask = (1.0 - smoothstep(0.0, 0.92, rCore)) * pow(max(0.0, 1.0 - saturate(tNorm * 1.15)), 1.05);

                // Animated high-speed ion streaks flowing backward from nozzle
                float s1 = valueNoise(float2(uCentered * _vertical_stream_scale, tNorm * 5.2 - speedTime * 1.15));
                float s2 = valueNoise(float2(uCentered * (_vertical_stream_scale * 2.1), tNorm * 10.5 - speedTime * 1.75));
                float streaks = lerp(1.0, 0.60 + 0.72 * (s1 * 0.6 + s2 * 0.4), _vertical_stream_intensity);

                // Standing shock diamonds (Mach diamonds) inside the plasma core
                float diamondPos = frac(tNorm * _RingCount - speedTime * 0.12);
                float diamondWave = pow(max(0.0, 1.0 - abs(diamondPos - 0.5) * 2.2), 3.0);
                float diamondGate = (1.0 - smoothstep(0.02, 0.78, tNorm)) * smoothstep(0.01, 0.09, tNorm);
                float shockDiamonds = diamondWave * diamondGate * (1.0 - smoothstep(0.0, 0.85, rCore)) * _RingStrength * lerp(0.35, 1.25, thrust01);

                // Glowing incandescent collar hugging the metal nozzle lip (eliminates floating look!)
                float nozzleCollar = exp(-vFromNozzle * 18.0) * (1.0 - smoothstep(0.45, 1.0, abs(uCentered) / max(0.02, widthAtExit)));

                // Combine colors
                float brightness = lerp(0.68, 1.28, thrust01) * max(0.65, 0.85 + _intensity_base_value);
                half3 outerRgb = _Color.rgb * streaks * (0.78 + 0.35 * outerMask);
                half3 coreRgb = _CoreColor.rgb * (1.0 + shockDiamonds * 1.3 + nozzleCollar * 0.75);
                half3 finalRgb = lerp(outerRgb, coreRgb, saturate(innerMask * 0.88 + nozzleCollar * 0.65));
                finalRgb += _CoreColor.rgb * shockDiamonds * 0.55;
                finalRgb *= brightness * IN.color.rgb;

                float alpha = saturate((outerMask * 0.78 + innerMask * 0.58 + nozzleCollar * 0.52 + shockDiamonds * 0.32) * _Alpha * IN.color.a);
                // Hard-cutoff zero past normalized tail so no stray box edge ever renders
                alpha *= step(tNorm, 1.02);
                return half4(finalRgb, alpha);
            }
            ENDHLSL
        }
    }
}
