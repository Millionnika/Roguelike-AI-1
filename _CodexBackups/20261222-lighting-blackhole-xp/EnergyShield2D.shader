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
        half radius = age * 0.85h;
        half ring = exp(-pow((arcDist - radius) * 8.5h, 2.0h));
        half spot = exp(-arcDist * 8.5h) * saturate(1.0h - age * 1.75h);
        half fade = (1.0h - age) * (1.0h - age * 0.45h);
        return (ring * 0.95h + spot * 0.68h) * fade * strength;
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
        half idle = _IdleAlpha * (0.24h + 0.76h * fresnel) * (0.45h + 0.90h * hex) * wave * centerMask * saturate(0.25h + 0.75h * _ShieldFraction);
        half hitBoost = impact * (0.26h + 0.82h * hex + 0.28h * fresnel) * lerp(0.35h + 0.65h * fresnel, 1.0h, _CenterAlpha);
        half breakBoost = _BreakFlash * (0.55h + 0.95h * fresnel + 0.75h * hex);

        half alpha = min(0.84h, saturate(idle + hitBoost + breakBoost)) * circleMask;
        half3 baseCol = _Color.rgb * input.color.rgb;
        half3 col = lerp(baseCol, _HitColor.rgb, saturate(impact * 0.68h + _BreakFlash * 0.65h));
        col *= (1.0h + impact * 0.42h + _BreakFlash * 0.95h);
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
