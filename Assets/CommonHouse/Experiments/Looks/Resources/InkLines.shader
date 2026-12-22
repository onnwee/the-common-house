Shader "Hidden/CommonHouse/InkLines"
{
    Properties { _MainTex("Main Texture", 2DArray) = "grey" {} }

    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/PostProcessing/Shaders/RTUpscale.hlsl"

    struct Attributes { uint vertexID : SV_VertexID; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct Varyings { float4 positionCS : SV_POSITION; float2 texcoord : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

    Varyings Vert(Attributes input)
    {
        Varyings output;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
        output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
        output.texcoord = GetFullScreenTriangleTexCoord(input.vertexID);
        return output;
    }

    float _Width;
    float _Occlusion;
    float4 _Ink;
    float4 _OcclusionTint;
    TEXTURE2D_X(_MainTex);

    float Raw(int2 pixel) { return LoadCameraDepth((uint2)clamp(pixel, 0, (int2)_ScreenSize.xy - 1)); }
    float Eye(int2 pixel) { return LinearEyeDepth(Raw(pixel), _ZBufferParams); }

    float3 Position(int2 pixel)
    {
        pixel = clamp(pixel, 0, (int2)_ScreenSize.xy - 1);
        return ComputeWorldSpacePosition((pixel + 0.5) * _ScreenSize.zw, Raw(pixel), UNITY_MATRIX_I_VP);
    }

    // The surface direction at a pixel, taken from whichever neighbours lie on the same surface.
    float3 Normal(int2 pixel)
    {
        float3 centre = Position(pixel);
        float3 right = Position(pixel + int2(1, 0)) - centre, left = centre - Position(pixel - int2(1, 0));
        float3 up = Position(pixel + int2(0, 1)) - centre, down = centre - Position(pixel - int2(0, 1));
        float3 across = dot(right, right) < dot(left, left) ? right : left;
        float3 along = dot(up, up) < dot(down, down) ? up : down;
        return SafeNormalize(cross(across, along));
    }

    float4 Frag(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        int2 pixel = (int2)input.positionCS.xy;
        float3 color = LOAD_TEXTURE2D_X(_MainTex, pixel).rgb;
        float eye = Eye(pixel);
        int reach = max(1, (int)round(_Width * _ScreenSize.y / 1080.0));

        // One over the distance changes evenly across a flat surface at any angle, so its bend marks an outline.
        float here = 1.0 / eye;
        float bend = max(abs(1.0 / Eye(pixel + int2(reach, 0)) + 1.0 / Eye(pixel - int2(reach, 0)) - 2.0 * here),
                         abs(1.0 / Eye(pixel + int2(0, reach)) + 1.0 / Eye(pixel - int2(0, reach)) - 2.0 * here)) * eye;
        float outline = smoothstep(0.012, 0.03, bend);
        // A sharp turn between two faces is a drawn crease.
        float turn = max(1.0 - dot(Normal(pixel + int2(reach, 0)), Normal(pixel - int2(reach, 0))),
                         1.0 - dot(Normal(pixel + int2(0, reach)), Normal(pixel - int2(0, reach))));
        float crease = smoothstep(0.35, 0.6, turn) * saturate(1.4 - eye / 22.0);

        if (_Occlusion > 0.0 && eye < 60.0)
        {
            // Darkens corners and the floor under things, as a painter would.
            float3 centre = Position(pixel), normal = Normal(pixel);
            float hidden = 0.0;
            float pixels = 0.35 / eye * _ScreenSize.y * 0.83;
            for (int i = 0; i < 24; i++)
            {
                float turnBy = i * 2.39996, radius = sqrt((i + 0.5) / 24.0) * pixels;
                float3 other = Position(pixel + (int2)(float2(cos(turnBy), sin(turnBy)) * radius)) - centre;
                float distance = length(other);
                hidden += saturate(dot(normal, other / max(distance, 0.0001)) - 0.15) * saturate(1.3 - distance / 0.45);
            }
            hidden = smoothstep(0.08, 0.42, hidden / 24.0 * 2.2);
            color *= lerp(1.0.xxx, _OcclusionTint.rgb, hidden * _Occlusion);
        }
        float ink = saturate(max(outline, crease)) * _Ink.a * saturate(1.5 - eye / 60.0);
        return float4(lerp(color, _Ink.rgb, ink), 1);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            Name "InkLines"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
                #pragma fragment Frag
                #pragma vertex Vert
            ENDHLSL
        }
    }
    Fallback Off
}
