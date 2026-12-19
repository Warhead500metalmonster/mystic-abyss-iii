// PS1 / Daggerfall görünümü: ızgaraya oturan titrek köşeler, affine (perspektifsiz) doku, köşe başına ışık,
// 15-bit renk + Bayer dither, sis, köşe rengi, alfa kesme ve yarı saydamlık.
Shader "MA/PS1"
{
    Properties
    {
        _BaseMap ("Doku", 2D) = "white" {}
        _BaseColor ("Renk", Color) = (1,1,1,1)
        _Emission ("Işıma", Color) = (0,0,0,0)
        _UseVC ("Köşe rengi", Float) = 0
        _Affine ("Affine", Range(0,1)) = 0.3
        _Cutoff ("Alfa kesme", Range(0,1)) = 0
        _Unlit ("Işıksız", Float) = 0
        _NoFog ("Sissiz", Float) = 0
        _Billboard ("Kameraya dönen sprite", Float) = 0
        _Sway ("Rüzgâr", Float) = 0
        _Far ("Seyrelme uzaklığı", Float) = 0
        _Scroll ("Kayma", Vector) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 0
        _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _Emission;
            float4 _Scroll;
            float _UseVC, _Affine, _Cutoff, _Unlit, _NoFog, _Billboard, _Sway, _Far;
        CBUFFER_END
        float4 _MA_Ambient;   // C# tarafından ayarlanır
        float4 _MA_Player;
        float4 _MA_SnapRes;   // xy: titreme ızgarası (piksel)

        // kameraya dönen sprite; _Sway: rüzgâr + oyuncunun bastığı otlar yana yatar; _Far: uzakta tek tek kaybolur
        float3 Sprite(float3 ws, float ox, float top, out float hide)
        {
            hide = 0; float2 b = ws.xz; float2 d = b - _WorldSpaceCameraPos.xz; float L = length(d); d /= max(0.001, L);
            if (_Far > 0) { float h = frac(sin(dot(floor(b * 8), float2(12.9898, 78.233))) * 43758.5453); hide = L > _Far * (0.45 + 0.55 * h) ? 1 : 0; }
            if (_Sway > 0 && top > 0.5)
            {
                ws.x += sin(_Time.y * 1.7 + b.x * 0.35 + b.y * 0.21) * _Sway + sin(_Time.y * 3.9 + b.y * 1.3) * _Sway * 0.3;
                float2 p = b - _MA_Player.xz; float pl = length(p); float k = saturate(1 - pl / 0.95); ws.xz += p / max(0.05, pl) * k * 0.5; ws.y -= k * 0.22;
            }
            ws.xz += float2(d.y, -d.x) * ox; return ws;
        }

        float4 Snap(float4 cs)
        {
            float2 g = _MA_SnapRes.xy > 0 ? _MA_SnapRes.xy : float2(320, 180);
            float2 ndc = cs.xy / cs.w;
            ndc = floor(ndc * g * 0.5 + 0.5) / (g * 0.5);
            cs.xy = ndc * cs.w;
            return cs;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 off : TEXCOORD1; half4 col : COLOR; };
            struct V
            {
                float4 cs : SV_POSITION;
                float2 uvP : TEXCOORD0;
                noperspective float2 uvA : TEXCOORD1;
                half4 light : TEXCOORD2;
                half4 col : TEXCOORD3;
                float fog : TEXCOORD4;
            };

            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                float hide = 0; if (_Billboard > 0.5) ws = Sprite(ws, i.off.x, i.uv.y, hide);
                float3 n = normalize(TransformObjectToWorldNormal(i.n));
                o.cs = hide > 0.5 ? float4(2, 2, 2, 1) : Snap(TransformWorldToHClip(ws));
                float2 uv = TRANSFORM_TEX(i.uv, _BaseMap);
                uv += frac(_Scroll.xy * _Time.y);
                o.uvP = uv; o.uvA = uv;
                // köşe başına (Gouraud) ışık
                half3 lit = _MA_Ambient.rgb;
                Light ml = GetMainLight();
                lit += ml.color * saturate(dot(n, ml.direction) * 0.8 + 0.2);
                uint cnt = GetAdditionalLightsCount();
                for (uint li = 0; li < cnt; li++)
                {
                    Light l = GetAdditionalLight(li, ws);
                    lit += l.color * l.distanceAttenuation * saturate(dot(n, l.direction) * 0.6 + 0.4);
                }
                o.light = half4(lerp(lit, 1, _Unlit), 1);
                o.col = lerp(half4(1,1,1,1), i.col, _UseVC);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float2 uv = lerp(i.uvP, i.uvA, _Affine);
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor * i.col;
                clip(t.a - _Cutoff);
                half3 c = t.rgb * i.light.rgb + _Emission.rgb;
                if (_NoFog < 0.5) c = MixFog(c, i.fog);
                // hafif renk derinliği azaltma, algısal (gama) uzayda: koyu tonlar ezilmez
                c = sqrt(saturate(c)); c = floor(c * 63.0 + 0.5) / 63.0; c *= c;
                return half4(c, t.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex v2
            #pragma fragment f2
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float2 off : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V v2(A i) { V o; float3 ws = TransformObjectToWorld(i.pos.xyz); float hide = 0; if (_Billboard > 0.5) ws = Sprite(ws, i.off.x, i.uv.y, hide); o.cs = hide > 0.5 ? float4(2, 2, 2, 1) : Snap(TransformWorldToHClip(ws)); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); return o; }
            half f2(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff); return 0; }
            ENDHLSL
        }
    }
}
