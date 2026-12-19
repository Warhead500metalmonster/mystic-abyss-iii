// Arazi: 6 katman (çimen, orman, toprak, kaya, kum, kar). Geçişler doku parlaklığına göre piksel piksel keskin kesilir.
Shader "MA/PS1Terrain"
{
    Properties
    {
        _Grass ("Çimen", 2D) = "white" {}
        _Dirt ("Toprak", 2D) = "white" {}
        _Rock ("Kaya", 2D) = "white" {}
        _Sand ("Kum", 2D) = "white" {}
        _Tile ("Karo (m)", Float) = 3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Tile;
            CBUFFER_END
            float4 _MA_Ambient;
            TEXTURE2D(_Grass); SAMPLER(sampler_Grass);
            TEXTURE2D(_Dirt); TEXTURE2D(_Rock); TEXTURE2D(_Sand);

            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; float4 w0 : TEXCOORD0; float2 w1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half3 light : TEXCOORD1; half3 col : TEXCOORD2; float4 w0 : TEXCOORD3; float2 w1 : TEXCOORD4; float fog : TEXCOORD5; };

            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                float3 n = normalize(TransformObjectToWorldNormal(i.n));
                o.cs = TransformWorldToHClip(ws);
                o.uv = ws.xz / _Tile;
                half3 lit = _MA_Ambient.rgb;
                Light ml = GetMainLight();
                lit += ml.color * saturate(dot(n, ml.direction) * 1.05 - 0.02);
                uint cnt = GetAdditionalLightsCount();
                for (uint li = 0; li < cnt; li++)
                {
                    Light l = GetAdditionalLight(li, ws);
                    lit += l.color * l.distanceAttenuation * saturate(dot(n, l.direction) * 0.6 + 0.4);
                }
                o.light = lit; o.col = i.col.rgb; o.w0 = i.w0; o.w1 = i.w1;
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half3 g = SAMPLE_TEXTURE2D(_Grass, sampler_Grass, i.uv).rgb;
                half3 d = SAMPLE_TEXTURE2D(_Dirt, sampler_Grass, i.uv).rgb;
                half3 r = SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.uv * float2(0.5, 0.25)).rgb;
                half3 s = SAMPLE_TEXTURE2D(_Sand, sampler_Grass, i.uv).rgb;
                half3 cG = g * half3(1.95, 1.34, 0.72), cF = g * half3(1.6, 1.08, 0.58) + d * 0.14;
                half3 cD = d * half3(1.45, 1.32, 1.15), cR = r * half3(2.3, 2.35, 2.5), cS = s * half3(0.86, 0.80, 0.62), cN = s * half3(1.15, 1.25, 1.4);
                // doku parlaklığı eşiği: yumuşak bulanıklık yerine piksel sınırı
                float k = 0.55;
                float b = i.w0.x + (0.22 - g.g) * k * 1.3;      half3 c = cG;
                float t = i.w0.y + (g.g - 0.10) * k;            if (t > b) { b = t; c = cF; }
                t = i.w0.z + (d.g - 0.10) * k * 2.0;            if (t > b) { b = t; c = cD; }
                t = i.w0.w + (r.g - 0.05) * k * 2.0;            if (t > b) { b = t; c = cR; }
                t = i.w1.x + (s.g - 0.45) * k * 0.6;            if (t > b) { b = t; c = cS; }
                t = i.w1.y + (s.g - 0.45) * k * 0.6;            if (t > b) { b = t; c = cN; }
                c *= i.col * i.light;
                c = MixFog(c, i.fog);
                c = sqrt(saturate(c)); c = floor(c * 63.0 + 0.5) / 63.0; c *= c;
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex v2
            #pragma fragment f2
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 v2(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half f2() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
