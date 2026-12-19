// Son görüntü: parıltı, güneş ışınları, parlaklık/karşıtlık ve hafif retro ekran (tarama çizgisi, sıcak ton, kenar kararması).
Shader "MA/RetroScreen"
{
    Properties { _MainTex ("Tex", 2D) = "white" {} _GlowTex ("Parıltı", 2D) = "black" {} _Amount ("Miktar", Range(0,1)) = 1 _Lines ("Satır", Float) = 360 _Bright ("Parlaklık", Float) = 1 _Contrast ("Karşıtlık", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; Texture2D _GlowTex; SamplerState sampler_trilinear_clamp;
            float4 _GlowTex_TexelSize;
            float _Amount, _Lines, _Bloom, _Thr, _Bright, _Contrast;
            float4 _Sun, _SunCol;   // xy: ekrandaki yeri, z: güç, w: en/boy
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(appdata_img i) { V o; o.p = UnityObjectToClipPos(i.vertex); o.uv = i.texcoord; return o; }
            float3 G(float2 uv, float m) { return _GlowTex.SampleLevel(sampler_trilinear_clamp, uv, m).rgb; }
            float3 Blur(float2 uv, float m) { float2 o = _GlowTex_TexelSize.xy * exp2(m) * 0.6; return (G(uv + o, m) + G(uv - o, m) + G(uv + float2(o.x, -o.y), m) + G(uv + float2(-o.x, o.y), m)) * 0.25; }
            float3 Over(float3 c, float t) { float l = max(c.r, max(c.g, c.b)); return c * saturate((l - t) / max(0.001, l)); }
            fixed4 frag(V i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
                if (_Bloom > 0.01) c += (Over(Blur(i.uv, 2), _Thr) * 0.34 + Over(Blur(i.uv, 3), _Thr * 0.75) * 0.4 + Over(Blur(i.uv, 4.5), _Thr * 0.5) * 0.5) * _Bloom;
                if (_Sun.z > 0.01)
                {
                    // güneşe doğru yürü: aradaki dallar ve tepeler gölge, boşluklar ışın bırakır
                    float2 d = (_Sun.xy - i.uv) / 18; float2 px = floor(i.uv * float2(_Lines * _Sun.w, _Lines)); float2 p = i.uv + d * frac(dot(px, float2(0.7549, 0.5698))); float3 s = 0; float k = 1;
                    for (int n = 0; n < 18; n++) { float2 q = p - _Sun.xy; q.x *= _Sun.w; float3 g = G(p, 1); s += smoothstep(0.34, 0.8, dot(g, float3(0.3, 0.5, 0.2))) * exp(-dot(q, q) * 7) * k; k *= 0.965; p += d; }
                    c += s / 18 * _SunCol.rgb * _Sun.z;
                }
                c = pow(max(c, 0), 1 / _Bright); c = max(0, (c - 0.2) * _Contrast + 0.2);
                float scan = lerp(1.0, 0.93, step(0.5, frac(i.uv.y * _Lines)));
                float2 q2 = i.uv - 0.5; float vig = 1 - dot(q2, q2) * 0.5;
                float3 w = c * float3(1.035, 1.0, 0.94);
                w = lerp(dot(w, float3(0.3, 0.59, 0.11)).xxx, w, 1.06);
                return fixed4(lerp(c, w * scan * vig, _Amount), 1);
            }
            ENDHLSL
        }
    }
}
