using System.Collections.Generic;
using UnityEngine;

// Zindanın mimarisi ve Uçurumun Kalbi: süpürgelik, yarım sütun, kemer, zincir, moloz; damarlı büyük kalp
public partial class Dungeon
{
    Material stoneM, trimM, ironM; System.Random ar;
    float A(float a, float b) => a + (float)ar.NextDouble() * (b - a);

    void ArchInit()
    {
        ar = new System.Random(77); stoneM = Gfx.DM("wall_brick_stone_center", new Color(0.98f, 0.92f, 0.9f)); trimM = Gfx.DM("wall_rock", new Color(0.8f, 0.74f, 0.74f)); ironM = Gfx.Mat(Color.white, 0, true);
    }

    // kapalı duvar yüzü: dip taşı, üst silme, uçta yarım sütun; bazen dökülmüş taşlar
    void WallTrim(MB mb, Vector3 p, Vector3 dir, float top)
    {
        float H2 = CELL / 2; var q = Quaternion.LookRotation(dir); var side = Vector3.Cross(Vector3.up, dir); var c = p + dir * H2; var k = Color.white * A(0.86f, 1f);
        mb.Box(c - dir * 0.09f + Vector3.up * 0.17f, new Vector3(CELL, 0.34f, 0.2f), k, trimM, q); mb.Box(c - dir * 0.1f + Vector3.up * (WALL_H - 0.16f), new Vector3(CELL, 0.32f, 0.24f), k, trimM, q);
        var e = c + side * H2; mb.Box(e - dir * 0.14f + Vector3.up * WALL_H / 2, new Vector3(0.62f, WALL_H, 0.32f), k, stoneM, q); mb.Box(e - dir * 0.18f + Vector3.up * 0.25f, new Vector3(0.82f, 0.5f, 0.42f), k * 0.92f, trimM, q); mb.Box(e - dir * 0.2f + Vector3.up * (WALL_H - 0.85f), new Vector3(0.86f, 0.28f, 0.46f), k, trimM, q);
        if (ar.NextDouble() < 0.2) { var b = c - dir * 0.45f + side * A(-1.2f, 1.2f); for (int i = 0; i < 6; i++) mb.Rock(b + new Vector3(A(-0.5f, 0.5f), 0.05f, A(-0.35f, 0.35f)), A(0.09f, 0.26f), Color.white * A(0.7f, 0.95f), i % 3 == 0 ? stoneM : trimM, ar); }
    }

    // dar geçitte iki duvardan yükselen taş kemer
    void Arch(MB mb, Vector3 p, Vector3 across)
    {
        const int S = 9; float H2 = CELL / 2, spring = 3.15f; var fw = Vector3.Cross(across, Vector3.up); Vector3 At(float a) => p + across * (Mathf.Cos(a) * (H2 - 0.12f)) + Vector3.up * (spring + Mathf.Sin(a) * (WALL_H - spring - 0.18f));
        for (int i = 0; i < S; i++)
        {
            Vector3 a = At(Mathf.PI * i / S), b = At(Mathf.PI * (i + 1) / S), d = b - a; mb.Box((a + b) / 2, new Vector3(0.56f, 0.46f, d.magnitude + 0.1f), Color.white * (i == S / 2 ? 1.08f : A(0.84f, 0.98f)), stoneM, Quaternion.LookRotation(d, Vector3.Cross(d, fw)));
        }
        foreach (int s in new[] { -1, 1 }) { var c = p + across * s * (H2 - 0.16f); mb.Box(c + Vector3.up * spring / 2, new Vector3(0.34f, spring, 0.6f), Color.white * 0.92f, stoneM, Quaternion.LookRotation(fw)); mb.Box(c + Vector3.up * spring, new Vector3(0.5f, 0.24f, 0.78f), Color.white, trimM, Quaternion.LookRotation(fw)); }
    }

    void Chain(MB mb, Vector3 top, float len, bool cage)
    {
        var iron = new Color(0.3f, 0.27f, 0.27f); int n = Mathf.CeilToInt(len / 0.17f); for (int i = 0; i < n; i++) mb.Box(top + Vector3.down * (i + 0.5f) * 0.17f, new Vector3(0.1f, 0.2f, 0.035f), iron * (i % 2 == 0 ? 1 : 0.8f), ironM, Quaternion.Euler(0, i % 2 * 90 + 20, 0));
        if (!cage) return; var b = top + Vector3.down * (len + 1.5f); mb.Cyl(b, 0.42f, 0.42f, 0.06f, iron, ironM, 8); mb.Cyl(b + Vector3.up * 1.2f, 0.42f, 0.1f, 0.34f, iron, ironM, 8);
        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; mb.Box(b + new Vector3(Mathf.Cos(a) * 0.4f, 0.63f, Mathf.Sin(a) * 0.4f), new Vector3(0.045f, 1.2f, 0.045f), iron * 0.9f, ironM); }
    }

    // ------------------------------------------------------------------ Uçurumun Kalbi
    Material veinM; readonly List<Transform> beatT = new();
    static float Ns(Vector3 p, float f) { p = p * f + new Vector3(31.7f, 11.3f, 57.1f); return (Mathf.PerlinNoise(p.x, p.y) + Mathf.PerlinNoise(p.y + 9, p.z) + Mathf.PerlinNoise(p.z + 17, p.x)) / 3 - 0.5f; }

    // birim yöne göre kalp yüzeyi: iki karıncık, üstte kulakçıklar, aşağı doğru sivrilen eğik uç
    static Vector3 HeartAt(Vector3 d)
    {
        float y = d.y, r = 1 + Ns(d, 2.3f) * 0.34f + Ns(d, 5.5f) * 0.14f; r += 0.3f * Mathf.Pow(Mathf.Max(0, Vector3.Dot(d, new Vector3(-0.72f, 0.62f, -0.3f).normalized)), 5) + 0.26f * Mathf.Pow(Mathf.Max(0, Vector3.Dot(d, new Vector3(0.78f, 0.6f, 0.1f).normalized)), 5);
        float gro = Mathf.Abs(d.x * 0.86f + d.y * 0.34f + 0.05f); r -= 0.13f * Mathf.Exp(-gro * gro * 90) * (d.z < 0.3f ? 1 : 0.4f);
        var p = d * r; float tp = Mathf.Lerp(0.34f, 1.06f, Mathf.SmoothStep(0, 1, (y + 1) / 1.35f)); p.x *= tp; p.z *= tp * 0.88f; p.y *= 1.12f; p.x += 0.42f * Mathf.Max(0, -p.y) * 0.8f; return p;
    }

    static Mesh HeartMesh()
    {
        const int U = 44, V = 30; var v = new Vector3[(U + 1) * (V + 1)]; var uv = new Vector2[v.Length]; var c = new Color[v.Length]; var t = new List<int>();
        for (int j = 0; j <= V; j++) for (int i = 0; i <= U; i++)
            {
                float a = Mathf.PI * 2 * i / U, b = Mathf.PI * j / V; var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)); int q = j * (U + 1) + i; v[q] = HeartAt(d); uv[q] = new Vector2(i * 6f / U, j * 3.4f / V);
                float m = 0.72f + Ns(d, 4) * 1.5f; c[q] = new Color(m * 1.05f, m * 0.82f, m * 0.95f, 1);
                if (i < U && j < V) { int e = q + U + 1; t.AddRange(new[] { q, q + 1, e, q + 1, e + 1, e }); }
            }
        var me = new Mesh { name = "Heart", vertices = v, uv = uv, colors = c }; me.SetTriangles(t, 0); me.RecalculateNormals(); var n = me.normals; for (int j = 0; j <= V; j++) { int l = j * (U + 1); n[l] = n[l + U] = (n[l] + n[l + U]).normalized; } me.normals = n; me.RecalculateBounds(); return me;
    }

    void Heart()
    {
        var h = new GameObject("Heart").transform; h.SetParent(transform, false); h.position = heartPos + new Vector3(0, 0, 1f); var hr = new System.Random(30); float HR(float a, float b) => a + (float)hr.NextDouble() * (b - a);
        var flesh = Gfx.DM("flesh", new Color(1.25f, 0.95f, 1.1f)); veinM = new Material(Gfx.Mat(new Color(0.2f, 0.05f, 0.12f), 0.01f)); const float S = 1.62f;
        heartCore = new GameObject("HeartCore").transform; heartCore.SetParent(h, false); heartCore.localPosition = new Vector3(0.1f, 2.35f, 0); heartCore.localRotation = Quaternion.Euler(-12, 0, 13);
        var g = new GameObject("Body"); g.transform.SetParent(heartCore, false); g.transform.localScale = Vector3.one * S; g.AddComponent<MeshFilter>().sharedMesh = HeartMesh(); g.AddComponent<MeshRenderer>().sharedMaterial = flesh;
        var vs = new MB(flesh) { texel = 0.8f };
        // ana damarlar: kopuk uçlu kalın borular
        void Pipe(Vector3[] k, float r0, float r1, MB mb, Material m, int sides, int seg)
        {
            Vector3 P(float t) { t *= k.Length - 1; int i = Mathf.Min((int)t, k.Length - 2); float f = t - i; Vector3 a = k[Mathf.Max(0, i - 1)], b = k[i], c = k[i + 1], d = k[Mathf.Min(k.Length - 1, i + 2)]; return 0.5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f); }
            for (int i = 0; i < seg; i++) { float a = i / (float)seg, b = (i + 1f) / seg; mb.Tube(P(a), P(b), Mathf.Lerp(r0, r1, a), Mathf.Lerp(r0, r1, b), Color.white * (0.93f + 0.07f * (i % 2)), m, sides); }
        }
        Pipe(new[] { new Vector3(-0.1f, 1.2f, 0), new Vector3(-0.05f, 2.35f, 0.1f), new Vector3(0.75f, 2.95f, 0.25f), new Vector3(1.6f, 2.5f, 0.45f), new Vector3(1.85f, 1.7f, 0.6f) }, 0.5f, 0.34f, vs, flesh, 9, 14);
        Pipe(new[] { new Vector3(-0.55f, 1.1f, 0.1f), new Vector3(-0.95f, 2.1f, 0.2f), new Vector3(-1.5f, 2.6f, 0.1f) }, 0.4f, 0.27f, vs, flesh, 8, 8); Pipe(new[] { new Vector3(0.5f, 1.1f, -0.35f), new Vector3(0.55f, 1.9f, -0.75f), new Vector3(0.2f, 2.5f, -1.15f) }, 0.34f, 0.2f, vs, flesh, 8, 8);
        Pipe(new[] { new Vector3(0.1f, 2.5f, 0.12f), new Vector3(0.05f, 3.3f, 0), new Vector3(-0.1f, 4.1f, -0.1f) }, 0.24f, 0.13f, vs, flesh, 7, 7);
        // yüzeyde dallanan, için için yanan damarlar
        var gl = new MB(veinM); void Crawl(Vector3 d, Vector3 dir, float r, int n, int depth)
        {
            for (int i = 0; i < n; i++)
            {
                var d2 = (d + dir * 0.11f + new Vector3(HR(-1, 1), HR(-1, 1), HR(-1, 1)) * 0.045f).normalized; dir = ((d2 - d).normalized + Vector3.down * 0.12f).normalized; Vector3 a = HeartAt(d) * S, b = HeartAt(d2) * S; float q = Mathf.Lerp(r, r * 0.35f, i / (float)n);
                gl.Tube(a, b, q, Mathf.Lerp(r, r * 0.35f, (i + 1f) / n), Color.white, veinM, 5); if (depth > 0 && i > 1 && hr.NextDouble() < 0.4) Crawl(d2, Quaternion.AngleAxis(HR(35, 75) * (hr.NextDouble() < 0.5 ? -1 : 1), d2) * dir, q * 0.75f, n - i, depth - 1); d = d2;
            }
        }
        foreach (var (x, y, z) in new[] { (-0.5f, 0.8f, -0.5f), (0.15f, 0.9f, -0.6f), (0.7f, 0.6f, -0.45f), (-0.9f, 0.4f, 0.1f), (0.3f, 0.7f, 0.8f), (-0.4f, 0.7f, 0.75f) }) Crawl(new Vector3(x, y, z).normalized, new Vector3(HR(-0.3f, 0.3f), -1, -0.2f).normalized, 0.06f, 13, 2);
        Gfx.MeshObj(heartCore, vs, "Pipes"); var vg = Gfx.MeshObj(heartCore, gl, "Veins"); vg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // yere yayılan kökler ve et yığını
        var roots = new MB(flesh) { texel = 0.9f }; for (int i = 0; i < 13; i++)
        {
            float a = Mathf.PI * 2 * i / 13 + HR(-0.2f, 0.2f), len = HR(3.5f, 7.5f), cu = HR(-0.7f, 0.7f); Vector3 K(float f, float y) => new(Mathf.Cos(a + cu * f) * (0.8f + f * len), y, Mathf.Sin(a + cu * f) * (0.8f + f * len));
            Pipe(new[] { K(0, 1.25f), K(0.16f, 0.5f), K(0.4f, 0.12f), K(0.7f, 0.16f), K(1, 0) }, HR(0.3f, 0.46f), 0.04f, roots, flesh, 7, 13);
        }
        for (int i = 0; i < 16; i++) { float a = HR(0, 6.28f), rr = HR(0.2f, 1.9f); roots.Rock(new Vector3(Mathf.Cos(a) * rr, HR(0.05f, 0.4f), Mathf.Sin(a) * rr), HR(0.35f, 0.75f), Color.white * HR(0.7f, 1), flesh, hr); }
        Gfx.MeshObj(h, roots, "Roots");
        // tavandan geren zincirler
        var ch = new MB(); foreach (var (x, z) in new[] { (-3.2f, 1.6f), (3.4f, 1.2f), (0.4f, 3.4f) }) { Vector3 a = new(x, WALL_H, z), b = new Vector3(x * 0.3f, 2.9f, z * 0.3f); int n = Mathf.CeilToInt((a - b).magnitude / 0.2f); for (int i = 0; i < n; i++) ch.Box(Vector3.Lerp(a, b, (i + 0.5f) / n), new Vector3(0.14f, 0.05f, 0.25f), new Color(0.32f, 0.28f, 0.28f), ironM, Quaternion.LookRotation(b - a) * Quaternion.Euler(0, 0, i % 2 * 90)); }
        Gfx.MeshObj(h, ch, "Chains");
        Sfx.Loop3D(h.gameObject, "heart", 22); heartLight = Gfx.PointLight(h, new Vector3(0.2f, 2.3f, -3f), new Color(1f, 0.1f, 0.16f), 2, 17, false, 0);
        var col = new GameObject("HeartCollider"); col.transform.SetParent(h, false); var sc = col.AddComponent<SphereCollider>(); sc.radius = 2.4f; sc.center = new Vector3(0, 0.8f, 0);
        var pr = Prop.Make(h, h.position + new Vector3(0, 0, -2.6f), new Vector3(5, 3, 1.5f), "use", "[E] İncele: Uçurumun Kalbi", () => Main.I.story.ExamineHeart()); pr.once = false;
    }

    // nabız: damarlar közlenir, gövde hafifçe kasılır
    void HeartBeat(float b)
    {
        heartCore.localScale = new Vector3(1 + b * 0.035f, 1 - b * 0.02f, 1 + b * 0.045f); veinM.SetColor("_Emission", new Color(0.30f, 0.018f, 0.10f) * (0.35f + b * 2.6f) + new Color(0.5f, 0.12f, 0.01f) * b * 1.4f);
    }
}
