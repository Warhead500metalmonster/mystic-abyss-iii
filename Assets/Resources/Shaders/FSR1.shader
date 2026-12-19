// AMD FidelityFX Super Resolution 1 (MIT): 0) algısal uzaya çevir  1) EASU büyütme  2) RCAS keskinleştirme
Shader "MA/FSR1"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D_X(_FsrIn);
        #define FSR_INPUT_TEXTURE _FsrIn
        #define FSR_INPUT_SAMPLER sampler_LinearClamp
        #include "Packages/com.unity.render-pipelines.core/Runtime/PostProcessing/Shaders/FSRCommon.hlsl"
        float4 vert(uint id : SV_VertexID) : SV_POSITION { return GetFullScreenTriangleVertexPosition(id); }
        ENDHLSL
        Pass { HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(float4 p : SV_POSITION) : SV_Target { return half4(sqrt(saturate(LOAD_TEXTURE2D_X(_FsrIn, uint2(p.xy)).rgb)), 1); }
            ENDHLSL }
        Pass { HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(float4 p : SV_POSITION) : SV_Target { return half4(ApplyEASU(uint2(p.xy)), 1); }
            ENDHLSL }
        Pass { HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(float4 p : SV_POSITION) : SV_Target { float3 c = ApplyRCAS(uint2(p.xy)); return half4(c * c, 1); }
            ENDHLSL }
    }
}
