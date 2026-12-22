Shader "SpaceFrontier/VolumetricSprite2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BumpMap ("Optional Normal Map", 2D) = "bump" {}
        _UseBumpMap ("Use External Normal Map", Range(0,1)) = 0

        _BumpStrength ("Procedural Normal Relief", Range(0, 6)) = 2.4
        _EdgeBevel ("Edge Normal Bevel", Range(0, 2)) = 0.85
        _SphereMode ("Spherical Planet Mode", Range(0, 1)) = 0
        _TexLodBias ("Texture Mip LOD", Range(0, 3)) = 0

        _LightDir ("Key Light World Dir", Vector) = (-0.64, 0.62, 0.46, 0)
        _KeyColor ("Key Starlight Color", Color) = (1.04, 0.95, 0.84, 1)
        _FillDir ("Fill Nebula World Dir", Vector) = (0.62, -0.54, 0.56, 0)
        _FillColor ("Fill Nebula Color", Color) = (0.42, 0.64, 0.94, 1)
        _AmbientColor ("Ambient Lift Color", Color) = (0.62, 0.68, 0.80, 1)

        _SpecularPower ("Specular Gloss", Range(2, 48)) = 15
        _SpecularStrength ("Specular Intensity", Range(0, 1.5)) = 0.36
        _RimColor ("Rim Fresnel Color", Color) = (0.56, 0.84, 1.0, 1)
        _RimStrength ("Rim Intensity", Range(0, 1.5)) = 0.32
        _BrightnessBoost ("Overall Brightness", Range(0.5, 2.0)) = 1.16
        _SelfIllumThreshold ("Emissive Luma Threshold", Range(0.5, 1.2)) = 0.86
        _DistanceHazeColor ("Distance Depth Haze Color", Color) = (0.05, 0.11, 0.22, 1)
        _DistanceHaze ("Distance Depth Haze", Range(0, 0.75)) = 0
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
        float2 worldRight  : TEXCOORD1;
        float2 worldUp     : TEXCOORD2;
    };

    TEXTURE2D(_MainTex);
    SAMPLER(sampler_MainTex);
    TEXTURE2D(_BumpMap);
    SAMPLER(sampler_BumpMap);

    CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_TexelSize;
        half4  _Color;
        half   _UseBumpMap;
        half   _BumpStrength;
        half   _EdgeBevel;
        half   _SphereMode;
        float  _TexLodBias;
        float4 _LightDir;
        half4  _KeyColor;
        float4 _FillDir;
        half4  _FillColor;
        half4  _AmbientColor;
        half   _SpecularPower;
        half   _SpecularStrength;
        half4  _RimColor;
        half   _RimStrength;
        half   _BrightnessBoost;
        half   _SelfIllumThreshold;
        half4  _DistanceHazeColor;
        half   _DistanceHaze;
    CBUFFER_END

    Varyings Vert(Attributes input)
    {
        Varyings output;
        output.positionHCS = TransformObjectToHClip(input.positionOS);
        output.uv = input.uv;
        output.color = half4(input.color) * _Color;

        float4x4 m = GetObjectToWorldMatrix();
        float2 wr = float2(m[0][0], m[1][0]);
        float2 wu = float2(m[0][1], m[1][1]);
        output.worldRight = normalize(wr + float2(1e-5, 0.0));
        output.worldUp = normalize(wu + float2(0.0, 1e-5));
        return output;
    }

    half SampleReliefHeight(float2 uv)
    {
        half4 s = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0.0);
        half luma = dot(s.rgb, half3(0.299h, 0.587h, 0.114h));
        return luma * s.a + s.a * _EdgeBevel;
    }

    half4 Frag(Varyings input) : SV_Target
    {
        half4 baseSample = _TexLodBias > 0.01
            ? SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv, _TexLodBias)
            : SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv, 0.0);
        half4 col = baseSample * input.color;
        if (col.a <= 0.002h)
        {
            discard;
        }

        // Fallback safe texel step in case sprite atlas texel size is small/unpopulated
        float2 texel = _MainTex_TexelSize.xy;
        if (texel.x <= 0.00001 || texel.y <= 0.00001)
        {
            texel = float2(0.002, 0.002);
        }
        float2 stepUv = texel * 1.45;

        half hL = SampleReliefHeight(input.uv - float2(stepUv.x, 0.0));
        half hR = SampleReliefHeight(input.uv + float2(stepUv.x, 0.0));
        half hD = SampleReliefHeight(input.uv - float2(0.0, stepUv.y));
        half hU = SampleReliefHeight(input.uv + float2(0.0, stepUv.y));

        half3 localNormal = normalize(half3(
            (hL - hR) * _BumpStrength,
            (hD - hU) * _BumpStrength,
            1.0h));

        if (_UseBumpMap > 0.5h)
        {
            half3 extNormal = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv));
            localNormal = normalize(lerp(localNormal, extNormal, _UseBumpMap));
        }

        if (_SphereMode > 0.01h)
        {
            half2 centered = half2((input.uv - 0.5) * 2.0);
            half r2 = dot(centered, centered);
            half sz = sqrt(max(0.08h, 1.0h - min(0.94h, r2)));
            half3 sphereNormal = normalize(half3(centered.x * 1.15h, centered.y * 1.15h, sz));
            localNormal = normalize(lerp(localNormal, normalize(sphereNormal + half3(localNormal.xy * 0.25h, 0.0h)), _SphereMode));
        }

        float2 worldXY = input.worldRight * float(localNormal.x) + input.worldUp * float(localNormal.y);
        half3 worldNormal = normalize(half3(half(worldXY.x), half(worldXY.y), localNormal.z));

        half3 keyDir = normalize(half3(_LightDir.xyz));
        half3 fillDir = normalize(half3(_FillDir.xyz));
        half3 viewDir = half3(0.0h, 0.0h, 1.0h);

        half ndotlKey = dot(worldNormal, keyDir);
        half keyTerm = saturate(ndotlKey * 0.52h + 0.48h);
        keyTerm = pow(keyTerm, 1.05h);

        half fillTerm = saturate(dot(worldNormal, fillDir) * 0.50h + 0.50h);

        half3 halfVec = normalize(keyDir + viewDir);
        half spec = pow(saturate(dot(worldNormal, halfVec)), _SpecularPower) * _SpecularStrength;

        half edgeMask = saturate(1.0h - abs(localNormal.z));
        half rimKey = saturate(dot(half3(worldNormal.xy, 0.0h), half3(keyDir.xy, 0.0h)) * 0.50h + 0.55h);
        half rim = pow(edgeMask, 0.78h) * rimKey * _RimStrength;

        half baseLuma = dot(baseSample.rgb, half3(0.299h, 0.587h, 0.114h));
        half selfEmissive = smoothstep(_SelfIllumThreshold, 1.0h, baseLuma) * 0.22h;

        half3 litFactor = _AmbientColor.rgb
            + _KeyColor.rgb * keyTerm
            + _FillColor.rgb * (fillTerm * 0.46h);
        half maxLit = max(litFactor.r, max(litFactor.g, litFactor.b));
        if (maxLit > 1.15h)
        {
            litFactor *= (1.15h + (maxLit - 1.15h) * 0.22h) / maxLit;
        }

        half3 finalRgb = col.rgb * litFactor * _BrightnessBoost
            + col.rgb * selfEmissive
            + _KeyColor.rgb * (spec * (0.28h + baseLuma * 0.55h))
            + _RimColor.rgb * rim;

        if (_DistanceHaze > 0.001h)
        {
            half hazeMask = saturate(_DistanceHaze * (0.45h + (1.0h - keyTerm) * 0.55h));
            finalRgb = lerp(finalRgb, _DistanceHazeColor.rgb, hazeMask);
        }

        finalRgb = min(finalRgb, half3(1.06h, 1.06h, 1.06h));

        half colorBoost = max(input.color.r, max(input.color.g, input.color.b));
        finalRgb = lerp(finalRgb, col.rgb * 1.10h, saturate(colorBoost - 1.0h));

        return half4(finalRgb, col.a);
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
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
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
