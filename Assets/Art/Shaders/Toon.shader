// Area 404 cartoon look: flat light/shade bands with a soft edge, a cool-tinted shade color,
// a small crisp highlight, a rim light, an ink outline (inverted hull), and optional world-space
// tiles (checker + grout) for floors and walls - no textures needed.
Shader "Area404/Toon"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Texture", 2D) = "white" {}
        _ShadeColor ("Shade Tint (multiplies the color in shade)", Color) = (0.62, 0.64, 0.86, 1)
        _ShadeStep ("Shade Edge", Range(-1, 1)) = 0.05
        _ShadeSoftness ("Shade Softness", Range(0.001, 0.5)) = 0.05
        _AmbientStrength ("Ambient Strength", Range(0, 1)) = 0.35
        _SpecSize ("Highlight Size (0 = none)", Range(0, 1)) = 0
        _SpecStrength ("Highlight Strength", Range(0, 1)) = 0.6
        _RimColor ("Rim Color", Color) = (1, 1, 1, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.25
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _OutlineColor ("Outline Color", Color) = (0.13, 0.13, 0.22, 1)
        _OutlineWidth ("Outline Width (screen)", Range(0, 0.02)) = 0.0035
        [Toggle(_TILES)] _Tiles ("World Tiles", Float) = 0
        _TileSize ("Tile Size (m)", Float) = 1
        _TileColor2 ("Tile Checker Color", Color) = (1, 1, 1, 1)
        _GroutColor ("Grout Color", Color) = (0.8, 0.85, 0.9, 1)
        _GroutWidth ("Grout Width (fraction)", Range(0, 0.3)) = 0.05
        _PlateBevel ("Plate Edge Bevel (metal plates)", Range(0, 0.4)) = 0
        _RivetSize ("Rivet Size (0 = none)", Range(0, 0.1)) = 0
        _RivetInset ("Rivet Inset", Range(0, 0.3)) = 0.08
        _RivetColor ("Rivet Color", Color) = (0.8, 0.84, 0.9, 1)
        _TileAspect ("Tile Length (times the size, along X)", Float) = 1
        _TileStagger ("Tile Row Offset", Range(0, 1)) = 0
        _ClipPlane ("Clip Plane (world: xyz normal, w offset; 0 = off)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadeColor;
            half _ShadeStep;
            half _ShadeSoftness;
            half _AmbientStrength;
            half _SpecSize;
            half _SpecStrength;
            half4 _RimColor;
            half _RimStrength;
            half4 _EmissionColor;
            half4 _OutlineColor;
            float _OutlineWidth;
            float _TileSize;
            half4 _TileColor2;
            half4 _GroutColor;
            half _GroutWidth;
            half _PlateBevel;
            half _RivetSize;
            half _RivetInset;
            half4 _RivetColor;
            float _TileAspect;
            half _TileStagger;
            float4 _ClipPlane;
        CBUFFER_END

        // Everything past the clip plane is cut away (a shelf sliding into a wall). Off when the plane is 0.
        void ClipByPlane(float3 posWS) { clip(-(dot(_ClipPlane.xyz, posWS) + _ClipPlane.w)); }
        ENDHLSL

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _TILES

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half Band(half x) { return smoothstep(_ShadeStep - _ShadeSoftness, _ShadeStep + _ShadeSoftness, x); }

            half3 Tiles(half3 baseCol, float3 posWS, float3 n)
            {
                // Pick the plane the surface mostly faces, so floors and walls both get tiles.
                float3 a = abs(n);
                float2 uv = a.y > max(a.x, a.z) ? posWS.xz : (a.x > a.z ? posWS.zy : posWS.xy);
                uv /= max(_TileSize, 0.01);
                uv.x /= max(_TileAspect, 0.01);
                uv.x += floor(uv.y) * _TileStagger;
                float checker = fmod(abs(floor(uv.x) + floor(uv.y)), 2.0);
                half3 c = lerp(baseCol, _TileColor2.rgb, checker);
                float2 f = frac(uv);
                float g = min(min(f.x, 1 - f.x), min(f.y, 1 - f.y));
                float w = max(fwidth(uv.x) + fwidth(uv.y), 1e-3);
                float grout = 1 - smoothstep(_GroutWidth * 0.5, _GroutWidth * 0.5 + w, g);
                // Far away the grout lines get thinner than a pixel: fade them into an average color
                // instead of flickering.
                float fade = saturate((w - 0.15) / 0.3);
                c = lerp(c, (baseCol + _TileColor2.rgb) * 0.5, fade);
                grout *= 1 - fade * 0.6;

                // Metal plates: a lit bevel on two edges and a shaded one on the other two,
                // plus a rivet near each corner.
                if (_PlateBevel > 0)
                {
                    float gw = _GroutWidth * 0.5;
                    float hi = 1 - smoothstep(gw, gw + _PlateBevel * 0.25 + w, min(1 - f.y, f.x));
                    float lo = 1 - smoothstep(gw, gw + _PlateBevel * 0.25 + w, min(f.y, 1 - f.x));
                    c *= 1 + hi * 0.22 - lo * 0.18;
                }
                if (_RivetSize > 0)
                {
                    float2 q = abs(f - 0.5) - (0.5 - _RivetInset);
                    float d = length(q);
                    float rivet = 1 - smoothstep(_RivetSize, _RivetSize + w, d);
                    float shadow = 1 - smoothstep(_RivetSize, _RivetSize * 1.6 + w, length(q + float2(-0.012, 0.012)));
                    c *= 1 - shadow * 0.25 * (1 - rivet);
                    c = lerp(c, _RivetColor.rgb, rivet * (1 - fade));
                }
                return lerp(c, _GroutColor.rgb, grout);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                ClipByPlane(i.positionWS);
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                #if defined(_TILES)
                    albedo = Tiles(albedo, i.positionWS, n);
                #endif

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = dot(n, mainLight.direction);
                half shadow = smoothstep(0.35, 0.65, mainLight.shadowAttenuation);
                half lit = Band(ndl) * shadow;
                half3 lightCol = mainLight.color;

                half3 col = albedo * lerp(_ShadeColor.rgb, 1.0.xxx, lit) * lightCol;
                // Flat ambient color (the room's ambient setting). Not the light probe: it can hold stale
                // values right after a room loads, which tinted things oddly.
                col += albedo * max(unity_AmbientSky.rgb, 0) * _AmbientStrength;

                // Crisp highlight.
                if (_SpecSize > 0)
                {
                    float3 h = normalize(mainLight.direction + v);
                    half s = smoothstep(1 - _SpecSize * 0.12, 1 - _SpecSize * 0.12 + 0.01, dot(n, h));
                    col += s * lit * _SpecStrength * lightCol;
                }

                // Other lights (fire, alarm): also in bands.
                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalWS = n;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    #if USE_CLUSTER_LIGHT_LOOP
                    for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                    {
                        Light l = GetAdditionalLight(li, i.positionWS, half4(1, 1, 1, 1));
                        col += albedo * l.color * Band(dot(n, l.direction)) * l.distanceAttenuation * l.shadowAttenuation;
                    }
                    #endif
                    LIGHT_LOOP_BEGIN(count)
                        Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                        half atten = l.distanceAttenuation * l.shadowAttenuation;
                        col += albedo * l.color * Band(dot(n, l.direction)) * saturate(atten * 2);
                    LIGHT_LOOP_END
                }
                #endif

                // Rim light on the edges facing away from the camera.
                half rim = smoothstep(0.62, 0.72, 1 - saturate(dot(n, v)));
                col += rim * _RimStrength * _RimColor.rgb * (0.4 + 0.6 * lit);

                col += _EmissionColor.rgb;
                col = max(col, 0);
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        // Ink outline: the back faces pushed out along the normal, a fixed width on screen.
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fog : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float4 pos = TransformObjectToHClip(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                float2 nCS = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                float len = length(nCS);
                if (len > 1e-5)
                {
                    float2 dir = nCS / len;
                    float aspect = _ScreenParams.y / _ScreenParams.x;
                    dir.x *= aspect;
                    pos.xy += dir * _OutlineWidth * 2 * pos.w;
                }
                o.positionCS = pos;
                o.fog = ComputeFogFactor(pos.z);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_OutlineWidth <= 0) discard;
                ClipByPlane(i.positionWS);
                return half4(MixFog(_OutlineColor.rgb, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 dir = normalize(_LightPosition - posWS);
                #else
                    float3 dir = _LightDirection;
                #endif
                float4 pos = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, dir));
                #if UNITY_REVERSED_Z
                    pos.z = min(pos.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    pos.z = max(pos.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = pos;
                o.positionWS = posWS;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { ClipByPlane(i.positionWS); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            half4 Frag(Varyings i) : SV_Target { ClipByPlane(i.positionWS); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { ClipByPlane(i.positionWS); return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
