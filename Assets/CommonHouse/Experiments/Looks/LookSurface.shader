// Two looks for comparing art directions on the current house. Like CommonHouse/Retro, unlit as far as
// HDRP knows: it reads the lamps, ambient colour and fog that RetroLighting sends.
//   _Cel 0: "cleaner retro". Full-size, smoothly filtered textures, and light worked out for each pixel.
//   _Cel 1: "anime". Flattened colour. Rooms get one soft, airbrushed fall of light; people get two hard tones.
Shader "CommonHouse/Looks/Surface"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        _Color("Colour", Color) = (1, 1, 1, 1)
        _Cutoff("Alpha cutoff", Range(0, 1)) = 0
        [Toggle] _WorldUV("World-space box mapping", Float) = 0
        _WorldUVScale("World-space texture repeats per metre", Float) = 0.625
        [Toggle] _PixelArt("Keep square texels, with smooth edges", Float) = 0
        [Toggle] _Cel("Anime", Float) = 0
        [Toggle] _Person("Hard two-tone light", Float) = 0
        _Flatten("Mip level used to flatten texture detail", Range(0, 12)) = 0
        _Saturation("Saturation", Range(0, 2)) = 1
        _ShadowTint("Shadow tone", Color) = (0.5, 0.5, 0.72, 1)
        _Glow("Lit from inside", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2

    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

    TEXTURE2D(_MainTex);
    SAMPLER(sampler_trilinear_repeat_aniso8);
    SAMPLER(sampler_linear_repeat);

    CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST;
        float4 _MainTex_TexelSize;
        float4 _Color;
        float4 _ShadowTint;
        float _Cutoff;
        float _WorldUV;
        float _WorldUVScale;
        float _PixelArt;
        float _Cel;
        float _Person;
        float _Flatten;
        float _Saturation;
        float _Glow;
        float _Cull;
    CBUFFER_END

    float4 _RetroLightPositions[16];
    float4 _RetroLightColors[16];
    int _RetroLightCount;
    float4 _RetroAmbient;
    float4 _RetroFogColor;
    float4 _RetroFog;

    struct Attributes
    {
        float3 positionOS : POSITION;
        float3 normalOS : NORMAL;
        float2 uv : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float2 uv : TEXCOORD0;
        float3 positionRWS : TEXCOORD1;
        float3 normalWS : TEXCOORD2;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings Vert(Attributes input)
    {
        Varyings output;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
        output.positionRWS = TransformObjectToWorld(input.positionOS);
        output.positionCS = TransformWorldToHClip(output.positionRWS);
        output.normalWS = SafeNormalize(TransformObjectToWorldNormal(input.normalOS, false));
        output.uv = input.uv;
        return output;
    }

    float2 SurfaceUV(Varyings input, float3 normalWS)
    {
        if (_WorldUV > 0.5)
        {
            float3 n = abs(normalWS);
            float3 p = GetAbsolutePositionWS(input.positionRWS);
            return (n.y > max(n.x, n.z) ? p.xz : (n.x > n.z ? p.zy : p.xy)) * _WorldUVScale;
        }
        return TRANSFORM_TEX(input.uv, _MainTex);
    }

    float4 Texel(float2 uv)
    {
        if (_Flatten > 0.01) return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_linear_repeat, uv, _Flatten);
        if (_PixelArt > 0.5)
        {
            // Bilinear only within the last screen pixel of each texel, so blocks keep clean edges.
            float2 position = uv * _MainTex_TexelSize.zw;
            float2 seam = floor(position + 0.5);
            position = seam + clamp((position - seam) / max(fwidth(position), 0.0001), -0.5, 0.5);
            return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_linear_repeat, position * _MainTex_TexelSize.xy, 0);
        }
        return SAMPLE_TEXTURE2D(_MainTex, sampler_trilinear_repeat_aniso8, uv);
    }

    float4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
    {
        float3 normalWS = SafeNormalize(input.normalWS) * (front ? 1.0 : -1.0);
        float4 texel = Texel(SurfaceUV(input, normalWS)) * _Color;
        clip(texel.a - _Cutoff);
        float3 base = texel.rgb;
        base = max(lerp(Luminance(base).xxx, base, _Saturation), 0.0);

        float3 positionAWS = GetAbsolutePositionWS(input.positionRWS);
        float3 light = _RetroAmbient.rgb;   // what the surface receives
        float3 around = 0.0;                // what reaches this point from every side
        for (int i = 0; i < _RetroLightCount; i++)
        {
            float3 toLight = _RetroLightPositions[i].xyz - positionAWS;
            float distance = length(toLight);
            float falloff = saturate(1.0 - distance / max(_RetroLightPositions[i].w, 0.001));
            float3 strength = _RetroLightColors[i].rgb * falloff * falloff;
            light += strength * saturate(dot(normalWS, toLight / max(distance, 0.0001)));
            around += strength;
        }

        float3 color;
        if (_Cel > 0.5)
        {
            float amount = Luminance(light);
            float3 warmth = lerp(1.0.xxx, light / max(amount, 0.0001), 0.4);
            float tone;
            if (_Person > 0.5)
            {
                // Which way the surface faces decides the tone, not how far the lamp is.
                float facing = (amount - Luminance(_RetroAmbient.rgb)) / max(Luminance(around), 0.02);
                tone = smoothstep(0.26, 0.29, facing);
                warmth = lerp(1.0.xxx, warmth, 0.6) * lerp(0.85, 1.04, saturate(Luminance(around) * 1.3));
            }
            else
            {
                // Airbrushed: one wide, even fall from lamplight into the shadow tone.
                tone = smoothstep(0.12, 0.95, amount * 1.15);
            }
            color = base * lerp(_ShadowTint.rgb, 1.0.xxx, tone) * warmth;
        }
        else color = base * light;
        color = lerp(color, base, _Glow);
        float fog = saturate((length(input.positionRWS) - _RetroFog.x) / max(_RetroFog.y - _RetroFog.x, 0.001));
        return float4(lerp(color, _RetroFogColor.rgb, fog * (1.0 - 0.6 * _Glow)), 1.0);
    }

    float4 DepthFrag(Varyings input) : SV_Target
    {
        clip(Texel(SurfaceUV(input, SafeNormalize(input.normalWS))).a * _Color.a - _Cutoff);
        return 0;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "DepthForwardOnly"
            Tags { "LightMode" = "DepthForwardOnly" }
            Cull [_Cull]
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            ENDHLSL
        }

        Pass
        {
            Name "SRPDefaultUnlit"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull [_Cull]
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
    Fallback Off
}
