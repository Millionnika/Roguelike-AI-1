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

        _LightDir ("Key Light World Dir", Vector) = (0.68, 0.58, 0.45, 0)
        _KeyColor ("Key Starlight Color", Color) = (1.12, 1.00, 0.84, 1)
        _FillDir ("Fill Nebula World Dir", Vector) = (-0.65, -0.52, 0.55, 0)
        _FillColor ("Fill Nebula Color", Color) = (0.28, 0.48, 0.78, 1)
        _AmbientColor ("Ambient Lift Color", Color) = (0.38, 0.44, 0.56, 1)

        _SpecularPower ("Specular Gloss", Range(2, 48)) = 14
        _SpecularStrength ("Specular Intensity", Range(0, 1.5)) = 0.42
        _RimColor ("Rim Fresnel Color", Color) = (0.55, 0.82, 1.0, 1)
        _RimStrength ("Rim Intensity", Range(0, 1.5)) = 0.36
        _BrightnessBoost ("Overall Brightness", Range(0.5, 2.0)) = 1.15
        _SelfIllumThreshold ("Emissive Luma Threshold", Range(0.5, 1.2)) = 0.86
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex     : SV_POSITION;
                fixed4 color      : COLOR;
                float2 texcoord   : TEXCOORD0;
                float2 worldRight : TEXCOORD1;
                float2 worldUp    : TEXCOORD2;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D _BumpMap;
            float _UseBumpMap;

            fixed4 _Color;
            float _BumpStrength;
            float _EdgeBevel;
            float _SphereMode;

            float4 _LightDir;
            fixed4 _KeyColor;
            float4 _FillDir;
            fixed4 _FillColor;
            fixed4 _AmbientColor;

            float _SpecularPower;
            float _SpecularStrength;
            fixed4 _RimColor;
            float _RimStrength;
            float _BrightnessBoost;
            float _SelfIllumThreshold;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;

                // Extract normalized 2D world axes so sprite rotation tilts the bump normals in world space
                float2 wr = mul((float2x2)unity_ObjectToWorld, float2(1.0, 0.0));
                float2 wu = mul((float2x2)unity_ObjectToWorld, float2(0.0, 1.0));
                OUT.worldRight = normalize(wr + float2(1e-5, 0.0));
                OUT.worldUp = normalize(wu + float2(0.0, 1e-5));
                return OUT;
            }

            float SampleReliefHeight(float2 uv)
            {
                fixed4 s = tex2D(_MainTex, uv);
                float luma = dot(s.rgb, float3(0.299, 0.587, 0.114));
                return luma * s.a + s.a * _EdgeBevel;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 baseSample = tex2D(_MainTex, IN.texcoord);
                fixed4 col = baseSample * IN.color;
                if (col.a <= 0.002)
                {
                    discard;
                }

                // Procedural Sobel normal from sprite luminance & alpha silhouette
                float2 stepUv = _MainTex_TexelSize.xy * 1.45;
                float hL = SampleReliefHeight(IN.texcoord - float2(stepUv.x, 0.0));
                float hR = SampleReliefHeight(IN.texcoord + float2(stepUv.x, 0.0));
                float hD = SampleReliefHeight(IN.texcoord - float2(0.0, stepUv.y));
                float hU = SampleReliefHeight(IN.texcoord + float2(0.0, stepUv.y));

                float3 localNormal = normalize(float3(
                    (hL - hR) * _BumpStrength,
                    (hD - hU) * _BumpStrength,
                    1.0));

                if (_UseBumpMap > 0.5)
                {
                    float3 extNormal = UnpackNormal(tex2D(_BumpMap, IN.texcoord));
                    localNormal = normalize(lerp(localNormal, extNormal, _UseBumpMap));
                }

                if (_SphereMode > 0.01)
                {
                    float2 centered = (IN.texcoord - 0.5) * 2.0;
                    float r2 = dot(centered, centered);
                    float sz = sqrt(max(0.05, 1.0 - min(0.95, r2)));
                    float3 sphereNormal = normalize(float3(centered.x * 1.15, centered.y * 1.15, sz));
                    localNormal = normalize(lerp(localNormal, normalize(sphereNormal + float3(localNormal.xy * 0.35, 0.0)), _SphereMode));
                }

                // Transform local XY normal into world space using sprite rotation
                float2 worldXY = IN.worldRight * localNormal.x + IN.worldUp * localNormal.y;
                float3 worldNormal = normalize(float3(worldXY.x, worldXY.y, localNormal.z));

                float3 keyDir = normalize(_LightDir.xyz);
                float3 fillDir = normalize(_FillDir.xyz);
                float3 viewDir = float3(0.0, 0.0, 1.0);

                // Soft half-Lambert key + nebula fill with balanced gain (no HDR white blowout)
                float ndotlKey = dot(worldNormal, keyDir);
                float keyTerm = saturate(ndotlKey * 0.62 + 0.38);
                keyTerm = pow(keyTerm, 1.15);

                float fillTerm = saturate(dot(worldNormal, fillDir) * 0.55 + 0.45);

                // Blinn-Phong metallic specular highlight
                float3 halfVec = normalize(keyDir + viewDir);
                float spec = pow(saturate(dot(worldNormal, halfVec)), _SpecularPower) * _SpecularStrength;

                // Grazing rim light along sprite hull bevel / planet horizon
                float edgeMask = saturate(1.0 - abs(localNormal.z));
                float rimKey = saturate(dot(float3(worldNormal.xy, 0.0), float3(keyDir.xy, 0.0)) * 0.55 + 0.50);
                float rim = pow(edgeMask, 0.80) * rimKey * _RimStrength;

                // Preserve glowing details subtly
                float baseLuma = dot(baseSample.rgb, float3(0.299, 0.587, 0.114));
                float selfEmissive = smoothstep(_SelfIllumThreshold, 1.0, baseLuma) * 0.18;

                float3 litFactor = _AmbientColor.rgb
                    + _KeyColor.rgb * keyTerm
                    + _FillColor.rgb * (fillTerm * 0.42);
                // Soft shoulder compression above 1.05 so white sprites keep crisp detail instead of blooming out
                float maxLit = max(litFactor.r, max(litFactor.g, litFactor.b));
                if (maxLit > 1.05)
                {
                    litFactor *= (1.05 + (maxLit - 1.05) * 0.25) / maxLit;
                }

                float3 finalRgb = col.rgb * litFactor * _BrightnessBoost
                    + col.rgb * selfEmissive
                    + _KeyColor.rgb * (spec * (0.25 + baseLuma * 0.55))
                    + _RimColor.rgb * rim;

                // Clamp non-flash output safely below HDR bloom blowout while keeping crisp relief
                finalRgb = min(finalRgb, float3(1.04, 1.04, 1.04));

                // Preserve hit flash tint cleanly when SpriteRenderer.color shifts strongly red/white
                float colorBoost = max(IN.color.r, max(IN.color.g, IN.color.b));
                finalRgb = lerp(finalRgb, col.rgb * 1.08, saturate(colorBoost - 1.0));

                return fixed4(finalRgb, col.a);
            }
            ENDCG
        }
    }
}
