#ifndef MATERRAIN_INCLUDED
#define MATERRAIN_INCLUDED
// Arazi mozaiklemesi: ayağın çevresindeki 2 metrelik üçgenler 16 kata kadar bölünür, köşeler doku yüksekliğine göre iner.
// Yalnız aşağı iner (en çok ~8 cm): çarpışma ağı taşların üstüyle aynı hizada kalır, ayaklar gömülmez.
CBUFFER_START(UnityPerMaterial)
    float _Tile;
CBUFFER_END
TEXTURE2D(_Grass); SAMPLER(sampler_Grass); TEXTURE2D(_Dirt); TEXTURE2D(_Rock); TEXTURE2D(_Sand); TEXTURE2D(_Forest); TEXTURE2D(_Snow); TEXTURE2D(_Cobble); float4 _Grass_TexelSize;
struct A { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; float4 w0 : TEXCOORD0; float3 w1 : TEXCOORD1; };
struct C { float3 ws : INTERNALTESSPOS; float3 n : NORMAL; half3 col : COLOR; float4 w0 : TEXCOORD0; float3 w1 : TEXCOORD1; };
struct F { float e[3] : SV_TessFactor; float i : SV_InsideTessFactor; };
struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD6; half3 col : TEXCOORD2; float4 w0 : TEXCOORD3; float3 w1 : TEXCOORD4; half4 fog : TEXCOORD5; };
C vtess(A i) { C o; o.ws = TransformObjectToWorld(i.pos.xyz); o.n = TransformObjectToWorldNormal(i.n); o.col = i.col.rgb; o.w0 = i.w0; o.w1 = i.w1; return o; }
float Near(float3 p) { return saturate((30 - distance(p, _WorldSpaceCameraPos)) / 22); }
// komşu üçgenler aynı kenardan aynı sayıyı bulur: yarık açılmaz
float Edge(float3 a, float3 b) { float k = Near((a + b) * 0.5); return _MA_Fx.z > 0.01 ? lerp(1, 16, k * k) : 1; }
F patch3(InputPatch<C, 3> p) { F f; f.e[0] = Edge(p[1].ws, p[2].ws); f.e[1] = Edge(p[2].ws, p[0].ws); f.e[2] = Edge(p[0].ws, p[1].ws); f.i = (f.e[0] + f.e[1] + f.e[2]) / 3; return f; }
[domain("tri")] [partitioning("fractional_odd")] [outputtopology("triangle_cw")] [patchconstantfunc("patch3")] [outputcontrolpoints(3)]
C hull(InputPatch<C, 3> p, uint i : SV_OutputControlPointID) { return p[i]; }
float LumL(TEXTURE2D_PARAM(t, sm), float2 uv, float k) { return 1 - saturate(dot(SAMPLE_TEXTURE2D_LOD(t, sm, uv, 1.5).rgb, float3(0.3, 0.59, 0.11)) * k); }
[domain("tri")]
V dom(F f, const OutputPatch<C, 3> p, float3 b : SV_DomainLocation)
{
    #define MIX(q) (p[0].q * b.x + p[1].q * b.y + p[2].q * b.z)
    V o; float3 ws = MIX(ws), n = normalize(MIX(n)); float2 uv = ws.xz / _Tile; float4 w0 = MIX(w0); float3 w1 = MIX(w1); float k = Near(ws);
    if (k > 0 && _MA_Fx.z > 0.01)
    {
        float d = 0.03 * w0.x * LumL(TEXTURE2D_ARGS(_Grass, sampler_Grass), uv, 3.4) + 0.05 * w0.y * LumL(TEXTURE2D_ARGS(_Forest, sampler_Grass), uv, 3.6) + 0.055 * w0.z * LumL(TEXTURE2D_ARGS(_Dirt, sampler_Grass), uv, 4.2) + 0.03 * w1.x * LumL(TEXTURE2D_ARGS(_Sand, sampler_Grass), uv, 2.2) + 0.075 * w1.z * LumL(TEXTURE2D_ARGS(_Cobble, sampler_Grass), uv * 1.15, 4);
        if (w0.w > 0.02) d += 0.13 * w0.w * LumL(TEXTURE2D_ARGS(_Rock, sampler_Grass), (abs(n.x) > abs(n.z) ? ws.zy : ws.xy) * 0.165 * saturate(1.7 - n.y * 1.7) + ws.xz * 0.165 * saturate(n.y * 1.7 - 0.7), 3.4);
        ws -= n * (d * k * _MA_Fx.z);
    }
    o.cs = TransformWorldToHClip(ws); o.uv = uv; o.ws = ws; o.n = n; o.col = MIX(col); o.w0 = w0; o.w1 = w1; o.fog = half4(SunFog(ws), FogK(o.cs.w)); return o;
}
#endif
