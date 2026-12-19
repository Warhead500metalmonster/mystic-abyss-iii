// Arazi: 6 katman (çimen, orman, toprak, kaya, kum, kar). Geçişler doku parlaklığına göre piksel piksel keskin kesilir.
Shader "MA/PS1Terrain"
{
    Properties
    {
        _Grass ("Çimen", 2D) = "white" {}
        _Dirt ("Toprak", 2D) = "white" {}
        _Rock ("Kaya", 2D) = "white" {}
        _Sand ("Kum", 2D) = "white" {}
        _Forest ("Orman", 2D) = "white" {}
        _Snow ("Kar", 2D) = "white" {}
        _Cobble ("Taş döşeme", 2D) = "white" {}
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "MA.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Tile;
            CBUFFER_END
            TEXTURE2D(_Grass); SAMPLER(sampler_Grass);
            TEXTURE2D(_Dirt); TEXTURE2D(_Rock); TEXTURE2D(_Sand); TEXTURE2D(_Forest); TEXTURE2D(_Snow); TEXTURE2D(_Cobble); float4 _Grass_TexelSize;

            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; float4 w0 : TEXCOORD0; float3 w1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD6; half3 col : TEXCOORD2; float4 w0 : TEXCOORD3; float3 w1 : TEXCOORD4; half4 fog : TEXCOORD5; };

            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                float3 n = normalize(TransformObjectToWorldNormal(i.n));
                o.cs = TransformWorldToHClip(ws);
                o.uv = ws.xz / _Tile;
                o.ws = ws; o.n = n; o.col = i.col.rgb; o.w0 = i.w0; o.w1 = i.w1;
                o.fog = half4(SunFog(ws), FogK(o.cs.w));
                return o;
            }

            // aynı dokunun iki ölçekte örneği: karo tekrarı göze batmaz
            half3 Two(TEXTURE2D_PARAM(t, sm), float2 uv) { half3 a = SAMPLE_TEXTURE2D(t, sm, uv).rgb; half3 b = SAMPLE_TEXTURE2D(t, sm, float2(uv.y, -uv.x) * 0.217 + 0.37).rgb; return a * (0.55 + 0.9 * saturate(Lum(b) * 1.35)); }

            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n); float2 uv = i.uv;
                half3 g = Two(TEXTURE2D_ARGS(_Grass, sampler_Grass), uv), f = Two(TEXTURE2D_ARGS(_Forest, sampler_Grass), uv), d = Two(TEXTURE2D_ARGS(_Dirt, sampler_Grass), uv), s = Two(TEXTURE2D_ARGS(_Sand, sampler_Grass), uv);
                g *= half3(1.5, 1.42, 1.3); f = lerp(f * 1.5, g, 0.42); d *= 1.12;
                half3 w = SAMPLE_TEXTURE2D(_Snow, sampler_Grass, uv).rgb, b0 = SAMPLE_TEXTURE2D(_Cobble, sampler_Grass, uv * 1.15).rgb;
                // yamaçta doku uzamasın: kaya üç yönden sarılır
                float3 tb = pow(abs(n), 4); tb /= tb.x + tb.y + tb.z; float rs = 0.33;
                half3 r = SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.zy * rs * 0.5).rgb * tb.x + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.xz * rs * 0.5).rgb * tb.y + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.xy * rs * 0.5).rgb * tb.z;
                half3 r2 = SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.zy * 0.037).rgb * tb.x + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.xz * 0.037).rgb * tb.y + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.xy * 0.037).rgb * tb.z; r *= 0.5 + Lum(r2) * 2.2;
                // doku parlaklığı eşiği: yumuşak bulanıklık yerine piksel sınırı
                float k = 0.8;
                float b = i.w0.x + (0.17 - Lum(g)) * k;        half3 c = g; half h = Lum(g);
                float t = i.w0.y + (Lum(f) - 0.16) * k;        if (t > b) { b = t; c = f; h = Lum(f); }
                t = i.w0.z + (Lum(d) - 0.11) * k * 1.4;        if (t > b) { b = t; c = d; h = Lum(d) * 1.6; }
                t = i.w0.w + (Lum(r) - 0.14) * k * 1.5;        if (t > b) { b = t; c = r; h = Lum(r) * 1.6; }
                t = i.w1.x + (Lum(s) - 0.25) * k * 0.6;        if (t > b) { b = t; c = s; h = Lum(s); }
                t = i.w1.y + (Lum(w) - 0.6) * k * 0.5;         if (t > b) { b = t; c = w; h = Lum(w); }
                t = i.w1.z + (Lum(b0) - 0.12) * k * 1.6;       if (t > b) { b = t; c = b0; h = Lum(b0) * 2; }
                float dist = distance(i.ws, _WorldSpaceCameraPos); half fade = saturate(1.3 - dist * 0.035);
                if (fade > 0) { float3 p1 = ddx(i.ws), p2 = ddy(i.ws); float3 c1 = cross(p2, n), c2 = cross(n, p1); float det = dot(p1, c1); float3 gr = sign(det) * (ddx(h) * c1 + ddy(h) * c2); n = normalize(abs(det) * n - gr * 0.055 * fade); }
                // suya yakın yer ıslak ve koyu
                half wet = saturate(1 - abs(i.ws.y - _MA_Water.x - 0.1) * 1.6) * step(0.5, _MA_Water.w); c *= 1 - 0.38 * wet;
                c *= i.col * MALight(i.ws, n, i.cs, 0.06);
                c = lerp(i.fog.rgb, Tone(c), i.fog.a);
                return half4(Quant(c), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex v3
            #pragma fragment f3
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "MA.hlsl"
            float4 v3(float4 p : POSITION, float3 n : NORMAL) : SV_POSITION { return ShadowClip(TransformObjectToWorld(p.xyz), normalize(TransformObjectToWorldNormal(n))); }
            half f3() : SV_Target { return 0; }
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
