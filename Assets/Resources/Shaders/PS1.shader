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
        _Lod ("3B/resim geçişi (+3B, -resim)", Float) = 0
        _Scroll ("Kayma", Vector) = (0,0,0,0)
        _Bump ("Kabartma", Float) = 0
        _Wrap ("Yumuşak ışık", Range(0,1)) = 0.16
        _Leaf ("Yaprak ışığı", Range(0,1)) = 0
        _Rim ("Kenar ışığı", Range(0,2)) = 0
        _Rough ("Pürüz", Range(0,1)) = 0.82
        _Metal ("Metal", Range(0,1)) = 0
        _NMap ("Yüzey haritası", 2D) = "gray" {}
        _HasN ("Harita var", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 0
        _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "MA.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseMap_TexelSize;
            half4 _BaseColor;
            half4 _Emission;
            float4 _Scroll;
            float _UseVC, _Affine, _Cutoff, _Unlit, _NoFog, _Billboard, _Sway, _Far, _Lod, _Bump, _Wrap, _Rim, _Leaf, _Rough, _Metal, _HasN;
        CBUFFER_END
        // kameraya dönen sprite; _Sway: rüzgâr + oyuncunun bastığı otlar yana yatar; _Far: uzakta tek tek kaybolur
        // _Billboard 2: yerinde duran bitki (dönmez); TEXCOORD1 kökün yeridir
        float3 Sprite(float3 ws, float2 off, float top, out float hide)
        {
            float ox = _Billboard > 1.5 ? 0 : off.x; hide = 0; float2 b = _Billboard > 1.5 ? off : ws.xz; float2 d = b - _WorldSpaceCameraPos.xz; float L = length(d); d /= max(0.001, L);
            if (_Far > 0) { float h = frac(sin(dot(floor(b * 8), float2(12.9898, 78.233))) * 43758.5453); hide = L > _Far * (0.45 + 0.55 * h) ? 1 : 0; }
            if (_Sway > 0 && top > 0.5)
            {
                float g = Gust(b) * _MA_Fx.w; ws.xz += WINDD * (_Sway * (g * g * 2.4 + sin(_Time.y * 1.7 + b.x * 0.35 + b.y * 0.21) * 0.55 * _MA_Fx.w)); ws.y -= g * g * _Sway * 0.5;
                ws.x += sin(_Time.y * 5.3 + b.y * 1.3 + b.x) * _Sway * 0.35 * g;
                float2 p = b - _MA_Player.xz; float pl = length(p); float k = saturate(1 - pl / 0.95); ws.xz += p / max(0.05, pl) * k * 0.5; ws.y -= k * 0.22;
            }
            ws.xz += float2(d.y, -d.x) * ox; return ws;
        }

        // 3B ağaç: kök uzaklığı TEXCOORD1'de; uzaktaysa gizlenir, resmi onun yerini alır
        float LodHide(float2 root) { float L = distance(root, _WorldSpaceCameraPos.xz); return _Lod > 0 ? step(_Lod, L) : _Lod < 0 ? step(L, -_Lod) : 0; }
        float3 TreeSway(float3 ws, float2 root) 
        {
            float g = Gust(root) * _MA_Fx.w, t = _Time.y; ws.xz += float2(sin(t * 1.1 + root.x + ws.y * 0.3), cos(t * 0.9 + root.y + ws.y * 0.4)) * _Sway * (0.35 * _MA_Fx.w + g * 0.9) + WINDD * (_Sway * g * g * 1.6);
            ws.y += sin(t * 6.1 + ws.x * 2.3 + ws.z * 1.9) * _Sway * 0.35 * g; return ws;   // yaprak titremesi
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_NMap); SAMPLER(sampler_NMap);

            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 off : TEXCOORD1; half4 col : COLOR; };
            struct V
            {
                float4 cs : SV_POSITION;
                float2 uvP : TEXCOORD0;
                noperspective float2 uvA : TEXCOORD1;
                float3 ws : TEXCOORD2;
                float3 n : TEXCOORD5;
                half4 col : TEXCOORD3;
                half4 fog : TEXCOORD4;
            };

            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                float hide = 0; if (_Lod != 0) hide = LodHide(_Lod > 0 || _Billboard > 1.5 ? i.off : ws.xz); if (_Lod > 0) ws = TreeSway(ws, i.off);
                if (_Billboard > 0.5) { float h2; ws = Sprite(ws, i.off, i.uv.y, h2); hide = max(hide, h2); }
                float3 n = normalize(TransformObjectToWorldNormal(i.n));
                o.cs = hide > 0.5 ? float4(2, 2, 2, 1) : Snap(TransformWorldToHClip(ws));
                float2 uv = TRANSFORM_TEX(i.uv, _BaseMap);
                uv += frac(_Scroll.xy * _Time.y);
                o.uvP = uv; o.uvA = uv;
                o.ws = ws; o.n = n;
                o.col = lerp(half4(1,1,1,1), i.col, _UseVC);
                o.fog = half4(SunFog(ws), FogK(o.cs.w));
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float2 uv = lerp(i.uvP, i.uvA, _Affine);
                float rel = _Bump > 0 && _MA_Fx.z > 0.01 ? saturate(1.5 - distance(i.ws, _WorldSpaceCameraPos) * 0.09) : 0; [branch] if (rel > 0) { float2 ru; float dp = 0.055 * _MA_Fx.z * rel; if (_HasN > 0.5) ru = Relief(TEXTURE2D_ARGS(_NMap, sampler_NMap), i.uvP, i.ws, normalize(i.n), dp, true); else ru = Relief(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), i.uvP, i.ws, normalize(i.n), dp, false); uv = lerp(uv, ru, rel); }
                bool hasN = _HasN > 0.5 && _MA_Fx.y > 0.01; half4 nm = hasN ? SAMPLE_TEXTURE2D_GRAD(_NMap, sampler_NMap, uv, ddx(i.uvP), ddy(i.uvP)) : half4(0.5, 0.5, 1, 1);
                half4 t = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv, ddx(i.uvP), ddy(i.uvP)) * _BaseColor * i.col;
                clip(t.a - _Cutoff);
                half3 c = t.rgb;
                if (_Unlit < 0.99)
                {
                    half3 n = normalize(i.n); if (_Leaf < 0.5 && dot(n, normalize(_WorldSpaceCameraPos - i.ws)) < -0.12) n = -n;   // üçgen sırasına güvenilmez: indirilen modellerin çoğu aynalı if (_Leaf > 0.5) n = normalize(half3(n.x * 0.45, abs(n.y) * 0.5 + 0.6, n.z * 0.45));   // yaprak: iki yüz aynı ışığı alır
                    if (hasN) { half nf = saturate(1.8 - distance(i.ws, _WorldSpaceCameraPos) * 0.03); n = NormalMap(n, i.ws, i.uvP, (nm.rg * 2 - 1) * nf * 1.3); c *= lerp(1, 0.58 + 0.5 * smoothstep(0, 0.6, nm.b), nf); }   // derin yer tozlu ve koyu
                    else if (_Bump > 0)
                    {
                        half fade = saturate(1.4 - distance(i.ws, _WorldSpaceCameraPos) * 0.05);
                        if (fade > 0) { half h = Lum(t.rgb); float2 tx = _BaseMap_TexelSize.xy; half2 dh = half2(Lum(SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv + float2(tx.x, 0), 0).rgb) - h, Lum(SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv + float2(0, tx.y), 0).rgb) - h); n = Bump(n, i.ws, uv, dh * _Bump * fade); }
                    }
                    // metal: karışık dokuda gri pikseller çelik, renkli pikseller deri ve tahtadır
                    half mx = max(c.r, max(c.g, c.b)), sat = (mx - min(c.r, min(c.g, c.b))) / max(mx, 0.1), met = _Metal * smoothstep(0.42, 0.2, sat); half rg = lerp(hasN ? saturate(nm.a * 0.92) : saturate(_Rough + (0.3 - mx) * 0.3), 0.31, met); half3 sp;
                    half3 lit = MALightS(i.ws, n, i.cs, _Leaf > 0.5 ? 0.55 : _Wrap, _Leaf > 0.5 ? -1 : rg, lerp(0.04, saturate(c * 1.15 + 0.015), met), sp); lit *= 1 - met * 0.4 * saturate(_MA_Fx.y); if (_Leaf > 0.5) lit = LeafLight(lit, i.ws); if (_Rim > 0) { half fr = 1 - saturate(dot(n, normalize(_WorldSpaceCameraPos - i.ws))); lit += (lit * 0.8 + _MA_Ambient.rgb) * fr * fr * fr * _Rim; }
                    c = c * lerp(lit, 1, _Unlit) + sp * (1 - _Unlit);
                }
                c += _Emission.rgb;
                c = Tone(c); if (_NoFog < 0.5) c = lerp(i.fog.rgb, c, i.fog.a);
                return half4(Quant(c), t.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex v3
            #pragma fragment f3
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 off : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V v3(A i) { V o; float3 ws = TransformObjectToWorld(i.pos.xyz); float hide = _Unlit > 0.5 ? 1 : 0; if (_Lod != 0) hide = max(hide, LodHide(_Lod > 0 || _Billboard > 1.5 ? i.off : ws.xz)); if (_Lod > 0) ws = TreeSway(ws, i.off); if (_Billboard > 0.5) { float h2; ws = Sprite(ws, i.off, i.uv.y, h2); hide = max(hide, h2); } o.cs = hide > 0.5 ? float4(2, 2, 2, 1) : ShadowClip(ws, normalize(TransformObjectToWorldNormal(i.n))); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); return o; }
            half f3(V i) : SV_Target { if (_Cutoff > 0) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff); return 0; }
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
            V v2(A i) { V o; float3 ws = TransformObjectToWorld(i.pos.xyz); float hide = 0; if (_Lod != 0) hide = LodHide(_Lod > 0 || _Billboard > 1.5 ? i.off : ws.xz); if (_Lod > 0) ws = TreeSway(ws, i.off); if (_Billboard > 0.5) { float h2; ws = Sprite(ws, i.off, i.uv.y, h2); hide = max(hide, h2); } o.cs = hide > 0.5 ? float4(2, 2, 2, 1) : Snap(TransformWorldToHClip(ws)); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); return o; }
            half f2(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff); return 0; }
            ENDHLSL
        }
    }
}
