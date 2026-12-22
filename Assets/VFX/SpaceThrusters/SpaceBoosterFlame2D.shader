Shader "SpaceFrontier/SpaceBoosterFlame2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Flame Mask", 2D) = "white" {}
        _Color ("Outer Plasma Color (HDR)", Color) = (4.8, 1.35, 0.22, 1.0)
        _CoreColor ("Inner Core Color (HDR)", Color) = (6.0, 4.4, 2.2, 1.0)
        _HaloColor ("Outer Halo Color (HDR)", Color) = (2.8, 0.55, 0.08, 1.0)
        _Thrust ("Thrust (0=Idle, 1=Full, 1.5=Boost)", Range(0.0, 1.6)) = 0.6
        _Bend ("Inertial Turn Bend", Range(-1.0, 1.0)) = 0.0
        _flameSpeed ("Flame Speed", Float) = 14.0
        _vertical_stream_intensity ("Turbulence Intensity", Float) = 0.82
        _vertical_stream_scale ("Turbulence Scale", Float) = 12.0
        _Alpha ("Opacity", Range(0.05, 1.0)) = 0.85
        _NozzleWidth ("Nozzle Exit Width", Range(0.10, 0.42)) = 0.22
        _NozzleAnchorV ("Nozzle Lip Offset (from top)", Range(0.0, 0.22)) = 0.08
        _RingCount ("Mach Diamond Count", Range(0.0, 8.0)) = 4.0
        _RingStrength ("Mach Diamond Strength", Range(0.0, 1.5)) = 0.72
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

        // Additive glow with alpha control: radiant sci-fi energy over dark space, never muddy
        Blend SrcAlpha One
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
                float4 _HaloColor;
                float _Thrust;
                float _Bend;
                float _flameSpeed;
                float _vertical_stream_intensity;
                float _vertical_stream_scale;
                float _Alpha;
                float _NozzleWidth;
                float _NozzleAnchorV;
                float _RingCount;
                float _RingStrength;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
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
                // uv.y = 1.0 is top (inside engine bell), uv.y = 0.0 is far tail tip behind ship
                float rawV = saturate(1.0 - IN.uv.y);
                float thrust = clamp(_Thrust, 0.0, 1.6);
                float thrust01 = saturate(thrust);
                float boost01 = saturate((thrust - 0.85) / 0.65);

                // Dramatic physical length scaling:
                // Idle = compact glowing reactor bell (0.20), Cruise = strong jet (0.62), Full/Boost = roaring super-thrust (0.98)
                float plumeLength = lerp(0.20, 0.82, thrust01) + boost01 * 0.16;
                float tNorm = rawV / max(0.06, plumeLength);

                // Animated high-velocity plasma flow away from the nozzle
                float flowSpeed = _flameSpeed * lerp(0.45, 1.65, thrust01);
                float t = _Time.y * flowSpeed;

                // Subtle lateral whip at tail only (zero shift at nozzle lip -> always locked to bell!)
                float whip = (valueNoise(float2(1.3, t * 0.45)) - 0.5) * 0.035 * (tNorm * tNorm);
                float bendOffset = (_Bend * 0.22 * (tNorm * tNorm)) + whip;
                float u = (IN.uv.x - 0.5) - bendOffset;

                // Multi-frequency longitudinal plasma streaks & turbulence
                float n1 = valueNoise(float2(u * _vertical_stream_scale, tNorm * 4.2 - t));
                float n2 = valueNoise(float2(u * (_vertical_stream_scale * 2.2), tNorm * 9.5 - t * 1.65));
                float n3 = valueNoise(float2(u * (_vertical_stream_scale * 0.65), tNorm * 2.4 - t * 0.75));
                float turb = (n1 * 0.5 + n2 * 0.3 + n3 * 0.2);
                float edgeJitter = (n1 - 0.5) * 0.08 * smoothstep(0.05, 0.45, tNorm);
                float streakGain = lerp(1.0, 0.65 + 0.85 * turb, _vertical_stream_intensity);

                // Futuristic aerospace bell-to-razor-needle silhouette:
                // Slight expansion right at exit during super-thrust, then graceful tapered tail to zero
                float exitWidth = _NozzleWidth * lerp(0.72, 1.05, thrust01) * (1.0 + boost01 * 0.22);
                float bellSwell = 1.0 + 0.18 * exp(-pow((tNorm - 0.12) * 5.0, 2.0)) * thrust01;
                float taper = pow(saturate(1.0 - tNorm), lerp(1.35, 1.05, thrust01));
                float outerHalfW = max(0.006, exitWidth * bellSwell * taper + edgeJitter * (1.0 - tNorm));

                float rOuter = abs(u) / outerHalfW;
                float rCore = abs(u) / max(0.004, outerHalfW * lerp(0.38, 0.52, thrust01));
                float rHalo = abs(u) / max(0.015, outerHalfW * 1.85);

                // Pin tightly at nozzle, feather cleanly at sides & bottom (zero flat cutoff!)
                float topGuard = smoothstep(0.0, 0.025, rawV);
                float sideGuard = smoothstep(0.0, 0.05, IN.uv.x) * smoothstep(1.0, 0.95, IN.uv.x);
                float tailFade = pow(saturate(1.0 - tNorm), 1.45);
                float tailKill = 1.0 - smoothstep(0.84, 1.0, rawV);

                // Layer 1: Wide soft translucent outer plasma halo (glows against dark space!)
                float haloMask = exp(-rHalo * rHalo * 2.2) * pow(saturate(1.0 - tNorm * 0.92), 1.65) * topGuard * sideGuard * tailKill;

                // Layer 2: Main fiery tapered plasma body with animated flow streaks
                float bodyMask = (1.0 - smoothstep(0.15, 1.0, rOuter)) * tailFade * topGuard * sideGuard * tailKill;

                // Layer 3: Intense white-hot inner spear core
                float coreMask = exp(-rCore * rCore * 2.8) * pow(saturate(1.0 - tNorm * 1.08), 1.2) * topGuard;

                // Layer 4: Crisp standing Mach shock diamonds (visible during cruise & blazing at super-thrust!)
                float dPhase = frac(tNorm * _RingCount - t * 0.14);
                float dWave = pow(max(0.0, 1.0 - abs(dPhase - 0.5) * 2.3), 2.8);
                float dGate = smoothstep(0.03, 0.16, tNorm) * (1.0 - smoothstep(0.25, 0.88, tNorm));
                float machDiamonds = dWave * dGate * exp(-rCore * rCore * 1.9) * _RingStrength * lerp(0.15, 1.25, thrust01);

                // Layer 5: Nozzle exit collar flare hugging the engine bell
                float vLip = rawV - _NozzleAnchorV;
                float collar = exp(-vLip * vLip * 120.0) * exp(-pow(u / max(0.02, exitWidth * 0.95), 2.0) * 2.2);

                // Dynamic energy intensity (quiet pilot glow at idle -> roaring HDR super-thrust at speed!)
                float energy = lerp(0.42, 1.15, thrust01) + boost01 * 0.45;
                float flicker = 0.94 + 0.12 * sin(t * 2.3 + valueNoise(float2(t * 0.5, 2.7)) * 6.283);

                half3 rgb = _HaloColor.rgb * haloMask * 0.48;
                rgb += _Color.rgb * bodyMask * streakGain * 0.85;
                rgb += _CoreColor.rgb * (coreMask * 0.95 + machDiamonds * 1.15 + collar * 0.85);
                rgb *= energy * flicker * IN.color.rgb;

                float alpha = saturate((haloMask * 0.36 + bodyMask * 0.85 + coreMask * 0.95 + machDiamonds * 0.70 + collar * 0.80) * _Alpha * lerp(0.55, 1.0, thrust01) * IN.color.a);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
