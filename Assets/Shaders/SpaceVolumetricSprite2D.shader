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

        _LightDir ("Key Light World Dir", Vector) = (-0.56, 0.68, 0.48, 0)
        _KeyColor ("Key Starlight Color", Color) = (1.14, 1.13, 1.10, 1)
        _TopLightDir ("Mirror Top World Dir", Vector) = (0.56, 0.68, 0.52, 0)
        _TopLightColor ("Mirror Top Light Color", Color) = (0.86, 0.94, 1.10, 1)
        _FillDir ("Fill Nebula World Dir", Vector) = (0.58, -0.58, 0.56, 0)
        _FillColor ("Fill Nebula Color", Color) = (0.36, 0.56, 0.88, 1)
        _AmbientColor ("Ambient Lift Color", Color) = (0.38, 0.44, 0.56, 1)

        _SpecularPower ("Specular Gloss", Range(2, 48)) = 18
        _SpecularStrength ("Specular Intensity", Range(0, 1.5)) = 0.58
        _RimColor ("Rim Fresnel Color", Color) = (0.62, 0.88, 1.0, 1)
        _RimStrength ("Rim Intensity", Range(0, 1.5)) = 0.48
        _BrightnessBoost ("Overall Brightness", Range(0.5, 2.0)) = 1.22
        _DetailSharpen ("Hull Detail Sharpen", Range(0, 1.5)) = 0.30
        _SelfIllumThreshold ("Emissive Luma Threshold", Range(0.5, 1.2)) = 0.84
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
        float3 worldPos    : TEXCOORD3;
    };

    TEXTURE2D(_MainTex);
    SAMPLER(sampler_MainTex);
    float4 _MainTex_TexelSize;
    TEXTURE2D(_BumpMap);
    SAMPLER(sampler_BumpMap);

    // Dynamic colored point lights uploaded by SpacePointLight2D (outside UnityPerMaterial)
    float  _SpaceLightCount;
    float4 _SpaceLightPos12[12];
    float4 _SpaceLightColor12[12];

    CBUFFER_START(UnityPerMaterial)
        half4  _Color;
        half   _UseBumpMap;
        half   _BumpStrength;
        half   _EdgeBevel;
        half   _SphereMode;
        float  _TexLodBias;
        float4 _LightDir;
        half4  _KeyColor;
        float4 _TopLightDir;
        half4  _TopLightColor;
        float4 _FillDir;
        half4  _FillColor;
        half4  _AmbientColor;
        half   _SpecularPower;
        half   _SpecularStrength;
        half4  _RimColor;
        half   _RimStrength;
        half   _BrightnessBoost;
        half   _DetailSharpen;
        half   _SelfIllumThreshold;
        half4  _DistanceHazeColor;
        half   _DistanceHaze;
    CBUFFER_END

    Varyings Vert(Attributes input)
    {
        Varyings output;
        output.positionHCS = TransformObjectToHClip(input.positionOS);
        output.worldPos = TransformObjectToWorld(input.positionOS);
        output.uv = input.uv;
        output.color = half4(input.color) * _Color;

        float4x4 m = GetObjectToWorldMatrix();
        float2 wr = float2(m[0][0], m[1][0]);
        float2 wu = float2(m[0][1], m[1][1]);
        output.worldRight = normalize(wr + float2(1e-5, 0.0));
        output.worldUp = normalize(wu + float2(0.0, 1e-5));
        return output;
    }

    half EvalReliefHeight(half4 s)
    {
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
        float2 stepUv = texel * 1.25;

        half4 sL = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv - float2(stepUv.x, 0.0), 0.0);
        half4 sR = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv + float2(stepUv.x, 0.0), 0.0);
        half4 sD = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv - float2(0.0, stepUv.y), 0.0);
        half4 sU = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv + float2(0.0, stepUv.y), 0.0);

        if (_DetailSharpen > 0.001h)
        {
            half opaqueMask = min(min(sL.a, sR.a), min(sD.a, sU.a));
            half3 avgRgb = (sL.rgb + sR.rgb + sD.rgb + sU.rgb) * 0.25h;
            half3 sharpDelta = baseSample.rgb - avgRgb;
            col.rgb = saturate(col.rgb + sharpDelta * input.color.rgb * (_DetailSharpen * opaqueMask));
        }

        half hL = EvalReliefHeight(sL);
        half hR = EvalReliefHeight(sR);
        half hD = EvalReliefHeight(sD);
        half hU = EvalReliefHeight(sU);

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
        half3 mirrorDir = normalize(half3(_TopLightDir.xyz));
        half3 fillDir = normalize(half3(_FillDir.xyz));
        half3 viewDir = half3(0.0h, 0.0h, 1.0h);

        half ndotlKey = dot(worldNormal, keyDir);
        // Stronger Laigter-style directional contrast: crisp lit faces + genuine shadow side across hull bevels
        half keyTerm = pow(saturate(ndotlKey * 0.78h + 0.22h), 1.38h);

        half ndotlMirror = dot(worldNormal, mirrorDir);
        half mirrorTerm = pow(saturate(ndotlMirror * 0.65h + 0.14h), 1.55h);

        half fillTerm = saturate(dot(worldNormal, fillDir) * 0.42h + 0.34h);

        half3 halfVecKey = normalize(keyDir + viewDir);
        half specKey = pow(saturate(dot(worldNormal, halfVecKey)), max(12.0h, _SpecularPower)) * _SpecularStrength;

        half3 halfVecMirror = normalize(mirrorDir + viewDir);
        half specMirror = pow(saturate(dot(worldNormal, halfVecMirror)), max(14.0h, _SpecularPower * 1.2h)) * (_SpecularStrength * 0.55h);

        half edgeMask = saturate(1.0h - abs(localNormal.z));
        half rimKey = saturate(dot(half3(worldNormal.xy, 0.0h), half3(keyDir.xy, 0.0h)) * 0.62h + 0.38h);
        half rimMirror = saturate(dot(half3(worldNormal.xy, 0.0h), half3(mirrorDir.xy, 0.0h)) * 0.52h + 0.28h);
        half rim = pow(edgeMask, 0.78h) * max(rimKey, rimMirror * 0.70h) * _RimStrength;

        half baseLuma = dot(baseSample.rgb, half3(0.299h, 0.587h, 0.114h));
        half selfEmissive = smoothstep(_SelfIllumThreshold, 1.0h, baseLuma) * 0.16h;

        half3 litFactor = _AmbientColor.rgb
            + _KeyColor.rgb * keyTerm
            + _TopLightColor.rgb * (mirrorTerm * 0.40h)
            + _FillColor.rgb * (fillTerm * 0.26h);
        half maxLit = max(litFactor.r, max(litFactor.g, litFactor.b));
        if (maxLit > 1.22h)
        {
            litFactor *= (1.22h + (maxLit - 1.22h) * 0.18h) / maxLit;
        }

        // Dynamic point lights ONLY affect ships/docks/stations (never background planets where _SphereMode > 0.5)
        half3 dynDiffuse = half3(0.0h, 0.0h, 0.0h);
        half3 dynSpec = half3(0.0h, 0.0h, 0.0h);
        half localLightMask = saturate(1.0h - _SphereMode * 2.0h);
        int lightCount = (int)_SpaceLightCount;
        if (localLightMask > 0.01h && lightCount > 0)
        {
            [loop]
            for (int li = 0; li < lightCount; li++)
            {
                float2 dxy = _SpaceLightPos12[li].xy - input.worldPos.xy;
                float distSq = dot(dxy, dxy);
                // Packed on CPU: .z = 1/radius, .w = radius*radius (early reject with zero sqrt/pow!)
                float radSq = _SpaceLightPos12[li].w;
                if (distSq >= radSq) continue;

                float invRad = _SpaceLightPos12[li].z;
                float dist = sqrt(distSq);
                float u = saturate(1.0 - dist * invRad);
                float att = u * u * (0.40 + 0.60 * u);
                if (att > 0.002)
                {
                    float z = max(0.45, (radSq * invRad) * 0.065);
                    half3 lDir = normalize(half3(half(dxy.x), half(dxy.y), half(z)));
                    half lNdotL = saturate(dot(worldNormal, lDir) * 0.96h + 0.04h);
                    lNdotL *= lNdotL;
                    half3 lHalf = normalize(lDir + viewDir);
                    half s = saturate(dot(worldNormal, lHalf));
                    half s2 = s * s;
                    half s4 = s2 * s2;
                    half s8 = s4 * s4;
                    half lSpec = s8 * s8;
                    // Damp fake overhead bullseye when a light sits directly under the hull center (dxy ~ 0).
                    half centerDamp = (half)lerp(0.16, 1.0, saturate(dist * 0.74));
                    half3 lCol = half3(_SpaceLightColor12[li].rgb) * (half)(_SpaceLightColor12[li].a * att);
                    dynDiffuse += lCol * (lNdotL * lerp(0.35h, 1.0h, centerDamp));
                    dynSpec += lCol * (lSpec * 1.45h * centerDamp);
                }
            }
            dynDiffuse = (dynDiffuse / (1.0h + dynDiffuse * 1.35h)) * localLightMask;
            dynSpec = (dynSpec / (1.0h + dynSpec * 1.05h)) * localLightMask;
        }

        half3 finalRgb = col.rgb * litFactor * _BrightnessBoost
            + col.rgb * selfEmissive
            + col.rgb * dynDiffuse * 0.78h
            + dynSpec * (0.68h + baseLuma * 0.32h)
            + _KeyColor.rgb * (specKey * (0.34h + baseLuma * 0.66h))
            + _TopLightColor.rgb * (specMirror * (0.22h + baseLuma * 0.42h))
            + _RimColor.rgb * rim;

        if (_DistanceHaze > 0.001h)
        {
            half hazeMask = saturate(_DistanceHaze * (0.45h + (1.0h - keyTerm) * 0.55h));
            finalRgb = lerp(finalRgb, _DistanceHazeColor.rgb, hazeMask);
        }

        finalRgb = min(finalRgb, half3(1.22h, 1.22h, 1.22h));

        half colorBoost = max(input.color.r, max(input.color.g, input.color.b));
        finalRgb = lerp(finalRgb, col.rgb * 1.12h, saturate(colorBoost - 1.0h));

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
