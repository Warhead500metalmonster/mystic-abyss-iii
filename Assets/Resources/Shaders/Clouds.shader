// Gökyüzü örtüsü: katmanlı gürültüden yumuşak kümeler, güneşe bakan yanı parlak, altı gölgeli
Shader "MA/Clouds"
{
    Properties { _BaseColor ("Renk", Color) = (1,1,1,1) _Cover ("Kapalılık", Range(0,1)) = 0.5 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float _Cover;
            CBUFFER_END
            float4 _MA_SunDir, _MA_SunGlow;
            struct A { float4 pos : POSITION; half4 col : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half a : TEXCOORD1; float3 dir : TEXCOORD2; };
            V vert(A i) { V o; float3 ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(ws); o.uv = i.uv; o.a = i.col.a; o.dir = ws - _WorldSpaceCameraPos; return o; }
            float H(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + 1), f.x), f.y); }
            float F(float2 p, int oct) { float s = 0, a = 0.5; for (int k = 0; k < oct; k++) { s += N(p) * a; p = float2(p.x * 1.6 + p.y * 1.2, p.y * 1.6 - p.x * 1.2) + 3.1; a *= 0.5; } return s; }
            float D(float2 p, int oct) { float w = N(p * 0.45 + 7.3); return F(p + w * 0.8, oct) * (0.72 + w * 0.5); }
            half4 frag(V i) : SV_Target
            {
                float2 p = i.uv * 5.2 + _Time.y * float2(0.011, 0.005); float d = D(p, 6); float th = lerp(0.62, 0.3, _Cover);
                float a = smoothstep(th, th + 0.2, d); float2 sd = _MA_SunDir.xz / max(0.25, length(_MA_SunDir.xz)) * 0.16;
                float lit = saturate(0.62 + (d - D(p + sd, 4)) * 3.4 - saturate(d - th - 0.16) * 1.5);
                float3 dir = normalize(i.dir); float s = saturate(dot(dir, _MA_SunDir.xyz));
                half3 c = _BaseColor.rgb * lerp(half3(0.56, 0.6, 0.7), half3(1.02, 1.0, 0.97), lit); c += _MA_SunGlow.rgb * (pow(s, 10) * 2.4 * (1 - a * 0.7) + pow(s, 3) * 0.5);
                return half4(saturate(c), a * i.a * _BaseColor.a * 0.96);
            }
            ENDHLSL
        }
    }
}
