Shader "Vale/MapWater"
{
    Properties
    {
        _Detail ("Ripples", Float) = 1
        _Wave ("Flow normals", 2D) = "gray" {}
        _WaterDepth ("Water depth (R, linear 0..1)", 2D) = "black" {}
        _MapSize ("Map size", Float) = 256
        _FogActive ("Fog active", Float) = 0
        _FogOfWarTex ("Fog of war", 2D) = "black" {}
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            sampler2D _Wave, _WaterDepth, _FogOfWarTex;
            half4 _ValleyAmbientSky, _ValleyAmbientGround;
            CBUFFER_START(UnityPerMaterial)
                float _Detail, _MapSize, _FogActive;
            CBUFFER_END
            float4 _FogOfWarParams, _AerialFogColor, _AerialFogParams;
            float2 _CameraFocusXZ;
            float4 _CameraFogDir, _CloudParams, _CloudParams2, _CloudDirection;

            struct Attributes { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; };

            float hash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }
            float valueNoise(float2 uv)
            {
                float2 i = floor(uv), f = frac(uv);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1,0)), f.x),
                    lerp(hash21(i + float2(0,1)), hash21(i + float2(1,1)), f.x), f.y);
            }
            float cloudNoise(float2 p)
            {
                return valueNoise(p) * 0.5 + valueNoise(p * 2.03) * 0.25
                    + valueNoise(p * 4.01) * 0.125 + valueNoise(p * 8.05) * 0.0625;
            }
            float sampleClouds(float2 worldXZ)
            {
                float2 wind = _CloudDirection.xy * _Time.y * _CloudParams.y * _CloudParams.x;
                float2 uv = worldXZ * _CloudParams.x + wind;
                float n = cloudNoise(uv);
                float coverage = _CloudParams.w;
                float softness = max(_CloudParams2.x, 0.01);
                return 1.0 - smoothstep(coverage - softness, coverage + softness, n);
            }

            V vert(Attributes input)
            {
                V o;
                float3 p = input.p.xyz;
                // Small vertical ripple; the camera is orthographic so this mainly
                // animates the silhouette against banks and rocks.
                p.y += (0.022 * sin(p.x * 4.0 + _Time.y * 2.0) + 0.014 * sin(p.z * 3.1 - _Time.y * 1.4)) * saturate(_Detail);
                o.pos = TransformObjectToHClip(p);
                o.w = p;
                o.uv = input.uv;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float2 wpos = i.w.xz;
                float depth = tex2D(_WaterDepth, wpos / _MapSize).r;
                if (depth < 0.002) discard;
                depth = saturate(depth);
                float colourDepth = saturate((depth - 0.055) / 0.16);

                float t = _Time.y * (0.11 + 0.15 * saturate(_Detail));
                float2 p = wpos * 0.5;
                half3 a = tex2D(_Wave, p + float2(0.03, t * 0.4)).rgb;
                half3 b = tex2D(_Wave, p * float2(1.32, 1.61) + float2(t * 0.11, t * 0.82) + a.rg * 0.18).rgb;
                half2 normal = a.rg + b.gr - 1.0;

                half3 col = lerp(half3(0.035, 0.34, 0.40), half3(0.004, 0.045, 0.085), saturate(colourDepth * 0.95 + a.b * 0.15));
                col += half3(0.02, 0.05, 0.05) * (b.b - 0.42);
                col += half3(0.05, 0.10, 0.13) * smoothstep(0.25, 0.60, normal.y + normal.x * 0.56);

                // Soft shore foam: broken into drifting ribbons instead of a ring.
                half shoal = 1.0 - smoothstep(0.015, 0.20, depth);
                half wave = smoothstep(0.38, 0.72, b.b + 0.13 * normal.x);
                half foam = shoal * (0.16 + 0.45 * wave);
                float2 drift = p * float2(1.48, 2.52) + float2(0.036 * sin(p.y), t * 1.07);
                half fleck = tex2D(_Wave, drift + normal * 0.093).b;
                half thread = 1.0 - smoothstep(0.017, 0.079, abs(fleck - 0.54));
                foam *= 0.22 + 1.14 * thread;
                foam *= smoothstep(0.21, 0.72, b.b + normal.g * 0.38);
                half2 fine = tex2D(_Wave, p * float2(1.7, 3.9) + float2(t * 0.15, t * 1.4)).rg;
                half glint = smoothstep(0.66, 0.88, fine.y + normal.x * 0.4);
                col += glint * half3(0.76, 0.90, 0.93) * 0.12;

                // Cloud reflection, masked by a smooth ripple field.
                float cloud = sampleClouds(wpos + normal * 3.0);
                half3 skyReflect = lerp(half3(0.50, 0.62, 0.70), half3(0.86, 0.92, 0.97), cloud);
                col = lerp(col, skyReflect, cloud * (0.035 + 0.08 * _CloudParams2.y));

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.w));
                half NdotL = saturate(sun.direction.y);
                half shadow = sun.shadowAttenuation;
                half3 ambient = lerp(_ValleyAmbientGround.rgb, _ValleyAmbientSky.rgb, 0.82);
                // Keep the water's own teal hue. Multiplying the base by the warm
                // sun colour (as land does) turns shallow water grey-green; a scalar
                // brightness plus a cool fill keeps lakes readable from RTS height.
                half light = 0.70 + 0.45 * NdotL * lerp(1.0, shadow, 0.35);
                col = col * light + ambient * 0.10;

                float spec = pow(saturate(normal.y), 24.0) * 0.16;
                col += sun.color * spec * (0.6 + 0.4 * cloud);

                // Aerial perspective (uses the game-wide AtmosphereController globals).
                float2 deltaXZ = wpos - _CameraFocusXZ;
                float dirDist = dot(deltaXZ, _CameraFogDir.xy);
                float radialDist = length(deltaXZ);
                float dist = max(dirDist, radialDist * _AerialFogParams.w);
                float aerialFog = saturate((dist - _AerialFogParams.x) * _AerialFogParams.y) * _AerialFogParams.z;
                col = lerp(col, _AerialFogColor.rgb, aerialFog);

                half opacity = saturate(0.22 + 0.78 * smoothstep(0.015, 0.20, depth) + foam * 0.30);
                if (_FogActive > 0.5)
                {
                    float2 fogUV = wpos / _FogOfWarParams.xy;
                    half fogAlpha = tex2D(_FogOfWarTex, fogUV).a;
                    col = lerp(col, half3(0, 0, 0), fogAlpha);
                    opacity = lerp(opacity, 1.0, fogAlpha);
                }
                return half4(lerp(col, half3(0.76, 0.90, 0.93), saturate(foam)), opacity);
            }
            ENDHLSL
        }
    }
}
