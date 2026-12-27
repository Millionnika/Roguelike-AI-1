Shader "SpaceMMO/EnergyShield2D"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Shield Color", Color) = (0.22, 0.84, 1.0, 1.0)
        _HitColor ("Hit Ripple Color", Color) = (0.80, 0.97, 1.0, 1.0)
        _RimPower ("Fresnel Rim Power", Range(1.0, 6.0)) = 2.6
        _IdleAlpha ("Idle Alpha", Range(0.0, 0.5)) = 0.14
        _CenterAlpha ("Center Transparency Retention", Range(0.0, 1.0)) = 1.0
        _HexScale ("Hex Scale", Range(2.0, 30.0)) = 9.5
        _ShieldFraction ("Shield Fraction", Range(0.0, 1.0)) = 1.0
        _BreakFlash ("Break Flash", Range(0.0, 1.0)) = 0.0
        _PhaseOffset ("Phase Offset", Float) = 0.0
        _HitDir0 ("Hit Dir 0", Vector) = (0, 0, 1, 0)
        _HitData0 ("Hit Data 0 (age, strength)", Vector) = (1, 0, 0, 0)
        _HitDir1 ("Hit Dir 1", Vector) = (0, 0, -1, 0)
        _HitData1 ("Hit Data 1 (age, strength)", Vector) = (1, 0, 0, 0)
        _HitDir2 ("Hit Dir 2", Vector) = (1, 0, 0, 0)
        _HitData2 ("Hit Data 2 (age, strength)", Vector) = (1, 0, 0, 0)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    struct Attributes
    {
        float4 positionOS : POSITION;
        float2 uv : TEXCOORD0;
        half4 color : COLOR;
    };

    struct Varyings
    {
        float4 positionHCS : SV_POSITION;
        float2 uv : TEXCOORD0;
        half4 color : COLOR;
    };

    CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST;
        half4 _Color;
        half4 _HitColor;
        half _RimPower;
        half _IdleAlpha;
        half _CenterAlpha;
        half _HexScale;
        half _ShieldFraction;
        half _BreakFlash;
        half _PhaseOffset;
        half4 _HitDir0;
        half4 _HitData0;
        half4 _HitDir1;
        half4 _HitData1;
        half4 _HitDir2;
        half4 _HitData2;
    CBUFFER_END

    half HexGrid(half2 p)
    {
        const half2 s = half2(1.0h, 1.73205h);
        half2 a = fmod(abs(p), s) - s * 0.5h;
        half2 b = fmod(abs(p + s * 0.5h), s) - s * 0.5h;
        half2 gv = dot(a, a) < dot(b, b) ? a : b;
        half edge = max(abs(gv.x), dot(abs(gv), normalize(s)));
        return smoothstep(0.41h, 0.495h, edge);
    }

    half TriHex(half3 dirOS, half scale)
    {
        half3 w = abs(dirOS);
        w = pow(w, 3.0h);
        w /= max(dot(w, half3(1.0h, 1.0h, 1.0h)), 0.001h);
        half hx = HexGrid(dirOS.yz * scale);
        half hy = HexGrid(dirOS.xz * scale);
        half hz = HexGrid(dirOS.xy * scale);
        return hx * w.x + hy * w.y + hz * w.z;
    }

    half EvalImpact(half3 dirOS, half3 hitDir, half age, half strength)
    {
        if (strength <= 0.001h || age >= 1.0h) return 0.0h;
        half lenSq = dot(hitDir, hitDir);
        half3 nHit = lenSq > 0.0001h ? hitDir * rsqrt(lenSq) : half3(0.0h, 0.0h, 1.0h);
        half cosAng = dot(dirOS, nHit);
        half arcDist = saturate((1.0h - cosAng) * 0.5h);
        // Localized ripple size scaled directly by impact damage (strength 0.24..1.0):
        // light hits hug the exact impact spot; heavy hits send a wider shockwave!
        half maxRad = lerp(0.18h, 0.58h, saturate(strength));
        half radius = age * maxRad;
        half widthScale = lerp(18.0h, 11.5h, saturate(strength));
        half ring = exp(-pow((arcDist - radius) * widthScale, 2.0h));
        half ringEcho = exp(-pow((arcDist - max(0.0h, radius - 0.09h)) * (widthScale + 4.0h), 2.0h)) * 0.42h * saturate(1.0h - age * 0.9h);
        half spot = exp(-arcDist * lerp(18.0h, 9.5h, saturate(strength))) * saturate(1.0h - age * 1.65h);
        half fade = (1.0h - age) * (1.0h - age * 0.35h);
        return (ring * 1.38h + ringEcho + spot * 0.85h) * fade * (0.55h + 0.65h * strength);
    }

    Varyings ShieldVert(Attributes input)
    {
        Varyings output;
        output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
        output.uv = input.uv;
        output.color = input.color;
        return output;
    }

    half4 ShieldFrag(Varyings input) : SV_Target
    {
        half2 p = (half2(input.uv) - 0.5h) * 2.0h;
        half r2 = dot(p, p);
        if (r2 >= 1.0h) discard;

        half r = sqrt(r2);
        half circleMask = smoothstep(1.0h, 0.955h, r);

        // Reconstruct 3D hemisphere normal & direction for top-down 2D view
        half z = sqrt(saturate(1.0h - r2));
        half3 dirOS = half3(p.x, p.y, z);
        half fresnel = pow(1.0h - z, _RimPower);
        half hex = TriHex(dirOS, _HexScale);

        half wave = 0.85h + 0.15h * sin(_Time.y * 2.4h + _PhaseOffset + dirOS.y * 5.0h + dirOS.x * 3.0h);
        half i0 = EvalImpact(dirOS, _HitDir0.xyz, _HitData0.x, _HitData0.y);
        half i1 = EvalImpact(dirOS, _HitDir1.xyz, _HitData1.x, _HitData1.y);
        half i2 = EvalImpact(dirOS, _HitDir2.xyz, _HitData2.x, _HitData2.y);
        half maxI = max(i0, max(i1, i2));
        half impact = saturate(maxI + (i0 + i1 + i2 - maxI) * 0.22h);

        half centerMask = lerp(pow(fresnel, 1.4h), 1.0h, _CenterAlpha);
        // Crisp faceted sapphire-blue outer barrier rim (matches reference while keeping ship hull ultra-readable!)
        half crispRim = exp(-pow((r - 0.935h) * 26.0h, 2.0h));
        half rimGlow = exp(-pow((r - 0.92h) * 10.5h, 2.0h));
        half segPulse = 0.78h + 0.22h * sin(atan2(p.y, p.x) * 8.0h + _Time.y * 1.6h + _PhaseOffset);
        half idle = _IdleAlpha * (0.14h + 0.52h * fresnel) * (0.35h + 1.05h * hex) * wave * centerMask * saturate(0.25h + 0.75h * _ShieldFraction);
        half idleRim = (crispRim * (0.32h + 0.44h * hex) + rimGlow * 0.16h) * segPulse * saturate(0.30h + 0.70h * _ShieldFraction);
        half hitBoost = impact * (0.28h + 0.92h * hex + 0.36h * fresnel + crispRim * 0.42h) * lerp(0.35h + 0.65h * fresnel, 1.0h, _CenterAlpha);
        half breakBoost = _BreakFlash * (0.12h + 0.85h * fresnel + 0.62h * hex + crispRim * 0.55h);

        half alpha = min(0.84h, saturate(idle + idleRim + hitBoost + breakBoost)) * circleMask;
        half3 baseCol = _Color.rgb * input.color.rgb;
        half3 col = lerp(baseCol, _HitColor.rgb, saturate(impact * 0.62h + _BreakFlash * 0.45h + crispRim * 0.28h));
        col *= (1.0h + impact * 0.38h + _BreakFlash * 0.38h + crispRim * 0.26h);
        return half4(col, alpha * _Color.a * input.color.a);
    }
    ENDHLSL

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "False"
        }
        LOD 150
        Cull Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            Name "EnergyShield2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex ShieldVert
            #pragma fragment ShieldFrag
            ENDHLSL
        }

        Pass
        {
            Name "EnergyShieldForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex ShieldVert
            #pragma fragment ShieldFrag
            ENDHLSL
        }
    }
}
