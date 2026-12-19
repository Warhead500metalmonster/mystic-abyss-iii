using System;
using System.Collections.Generic;
using UnityEngine;

// Halkalardan yumuşak gölgeli, kemik ağırlıklı, dokulu gövde mesh'i kurar (PS1 tarzı düşük çokgen).
public class Loft
{
    public struct Rg { public float y, x, f, b, cx, cz, v; public BoneWeight w; }

    readonly List<Vector3> v = new(), n = new();
    readonly List<Vector2> uv = new();
    readonly List<int> tr = new();
    readonly List<BoneWeight> bw = new();

    public static BoneWeight W(int a, int b = 0, float wb = 0)
    {
        if (wb > 0.5f) (a, b, wb) = (b, a, 1 - wb);
        return new BoneWeight { boneIndex0 = a, weight0 = 1 - wb, boneIndex1 = b, weight1 = wb };
    }

    // y: yükseklik, x: yan yarıçap, f: ön, b: arka yarıçap
    public static Rg R(float y, float x, float f, float b, BoneWeight w, float cz = 0, float v = -1) => new() { y = y, x = x, f = f, b = b, w = w, cz = cz, v = v };

    // önde daha çok piksel: ön yarım daire dokunun %75'i
    public static float U(float a, bool front) => !front ? 0.5f + a / 360f : Mathf.Abs(a) <= 90 ? 0.5f + a / 90f * 0.375f : 0.5f + Mathf.Sign(a) * (0.375f + (Mathf.Abs(a) - 90) / 90f * 0.125f);
    public static float InvU(float u) { float d = u - 0.5f; return Mathf.Abs(d) <= 0.375f ? d / 0.375f * 90 : Mathf.Sign(d) * (90 + (Mathf.Abs(d) - 0.375f) / 0.125f * 90); }
    static Vector2 In(Rect r, float u, float w) => new(r.x + r.width * Mathf.Clamp(u, 0.01f, 0.99f), r.y + r.height * Mathf.Clamp(w, 0.01f, 0.99f));

    // cols x rows ızgara; satırlar aşağıdan yukarı, sütunlar artan açı
    void Grid(Vector3[] p, Vector2[] t, BoneWeight[] w, int cols, int rows, bool closed, bool flip)
    {
        int b = v.Count; var nn = new Vector3[p.Length];
        void T(int i, int j, int k)
        {
            if (flip) (j, k) = (k, j);
            var c = Vector3.Cross(p[j] - p[i], p[k] - p[i]); if (c.sqrMagnitude < 1e-14f) return;
            nn[i] += c; nn[j] += c; nn[k] += c; tr.Add(b + i); tr.Add(b + j); tr.Add(b + k);
        }
        for (int r = 0; r < rows - 1; r++) for (int c = 0; c < cols - 1; c++)
            {
                int i = r * cols + c; T(i, i + 1, i + cols + 1); T(i, i + cols + 1, i + cols);
            }
        if (closed) for (int r = 0; r < rows; r++) { int i = r * cols, j = i + cols - 1; nn[i] = nn[j] = nn[i] + nn[j]; }
        // tek noktaya toplanan uç halkalar ortak normal alır
        foreach (int r in new[] { 0, rows - 1 })
            if ((p[r * cols] - p[r * cols + cols / 2]).sqrMagnitude < 1e-8f) { var s = Vector3.zero; for (int c = 0; c < cols; c++) s += nn[r * cols + c]; for (int c = 0; c < cols; c++) nn[r * cols + c] = s; }
        for (int i = 0; i < p.Length; i++) { v.Add(p[i]); n.Add(nn[i].sqrMagnitude > 0 ? nn[i].normalized : Vector3.up); uv.Add(t[i]); bw.Add(w[i]); }
    }

    public void Tube(IList<Rg> rs, int sides, Rect reg, Vector3 org = default, Quaternion? rot = null, bool capLo = false, bool capHi = false, bool front = false, Func<Vector3, BoneWeight> wf = null, float sq = 1, float y0 = float.NaN, float y1 = float.NaN)
    {
        var q = rot ?? Quaternion.identity;
        var l = new List<Rg>(rs);
        if (float.IsNaN(y0)) y0 = l[0].y;
        if (float.IsNaN(y1)) y1 = l[^1].y;
        if (capLo) { var c = l[0]; c.x = c.f = c.b = 0; l.Insert(0, c); }
        if (capHi) { var c = l[^1]; c.x = c.f = c.b = 0; l.Add(c); }
        int cols = sides + 1, rows = l.Count;
        var p = new Vector3[cols * rows]; var t = new Vector2[p.Length]; var w = new BoneWeight[p.Length];
        for (int r = 0; r < rows; r++) for (int i = 0; i < cols; i++)
            {
                float a = -180 + 360f * i / sides, s = Mathf.Sin(a * Mathf.Deg2Rad), c = Mathf.Cos(a * Mathf.Deg2Rad);
                if (sq != 1) { s = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), sq); c = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), sq); }
                var g = l[r]; int k = r * cols + i;
                p[k] = org + q * new Vector3(g.cx + g.x * s, g.y, g.cz + (c >= 0 ? g.f : g.b) * c);
                t[k] = In(reg, U(a, front), g.v >= 0 ? g.v : Mathf.InverseLerp(y0, y1, g.y)); w[k] = wf != null ? wf(p[k]) : g.w;
            }
        Grid(p, t, w, cols, rows, true, false);
    }

    public void Ell(Vector3 c, Vector3 r, Rect reg, BoneWeight w, Quaternion? rot = null, int sides = 6, int rows = 4)
    {
        var l = new List<Rg>();
        for (int i = 0; i <= rows; i++) { float a = Mathf.PI * (i / (float)rows - 0.5f), k = Mathf.Cos(a); if (i == 0 || i == rows) k = 0; l.Add(R(Mathf.Sin(a) * r.y, r.x * k, r.z * k, r.z * k, w)); }
        Tube(l, sides, reg, c, rot);
    }

    // noktalar boyunca boru: parmak, kaburga, kuyruk, kemik
    public void Path(IList<Vector3> pts, Func<float, float> rad, int sides, Rect reg, Func<float, BoneWeight> w, Vector3? upHint = null)
    {
        int cols = sides + 1, rows = pts.Count + 2; var p = new Vector3[cols * rows]; var t = new Vector2[p.Length]; var bws = new BoneWeight[p.Length];
        var up = upHint ?? Vector3.up;
        for (int r = 0; r < rows; r++)
        {
            int j = Mathf.Clamp(r - 1, 0, pts.Count - 1); float f = j / (float)(pts.Count - 1), k = r == 0 || r == rows - 1 ? 0 : rad(f);
            var tan = (pts[Mathf.Min(j + 1, pts.Count - 1)] - pts[Mathf.Max(j - 1, 0)]).normalized;
            if (Mathf.Abs(Vector3.Dot(tan, up)) > 0.98f) up = Mathf.Abs(tan.z) < 0.9f ? Vector3.forward : Vector3.right;
            var q = Quaternion.LookRotation(tan, up);
            for (int i = 0; i < cols; i++)
            {
                float a = 360f * i / sides * Mathf.Deg2Rad; int m = r * cols + i;
                p[m] = pts[j] + q * new Vector3(Mathf.Sin(a) * k, Mathf.Cos(a) * k, 0);
                t[m] = In(reg, i / (float)sides, f); bws[m] = w(f);
            }
        }
        Grid(p, t, bws, cols, rows, true, true);
    }

    // bir yüzeyi (açı, yükseklik, şişme) saran kabuk: saç, miğfer, kapüşon, sakal
    public void Shell(Func<float, float, float, Vector3> surf, Func<float, float> low, Func<float, float> high, float k, int cols, int rows, Rect reg, BoneWeight w, float aMin = -180, float aMax = 180)
    {
        bool closed = aMax - aMin > 359; int C = cols + 1, R0 = rows + 2; // en alt satır içe kıvrılır
        bool open = !closed;
        if (open) R0++;
        var p = new Vector3[C * R0]; var t = new Vector2[p.Length]; var bws = new BoneWeight[p.Length];
        for (int r = 0; r < R0; r++) for (int c = 0; c < C; c++)
            {
                float a = Mathf.Lerp(aMin, aMax, c / (float)cols), lo = low(a), hi = high(a);
                float f = Mathf.Clamp01((r - 1) / (float)rows); bool lip = r == 0 || open && (r == R0 - 1 || c == 0 || c == cols);
                int m = r * C + c;
                p[m] = surf(a, Mathf.Lerp(lo, hi, f), lip ? 0.97f : k); t[m] = In(reg, c / (float)cols, f); bws[m] = w;
            }
        Grid(p, t, bws, C, R0, closed, false);
    }

    public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 uvp, BoneWeight w)
    {
        var nr = Vector3.Cross(b - a, c - a).normalized; int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c); for (int k = 0; k < 3; k++) { n.Add(nr); uv.Add(uvp); bw.Add(w); tr.Add(i + k); }
    }

    public Mesh Build(bool skin)
    {
        var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
        if (skin) m.boneWeights = bw.ToArray();
        m.RecalculateBounds(); return m;
    }
}

// Karakter dokusu: 128x160 piksellik tek sayfa; yüz, gövde, kol, bacak, etek ve küçük malzeme kareleri.
public class Skin
{
    public const int WD = 128, HT = 160;
    public static readonly RectInt HEAD = new(0, 0, 64, 64), TORSO = new(64, 0, 64, 64), ARM = new(0, 64, 32, 48), LEG = new(32, 64, 32, 48), SKIRT = new(64, 64, 64, 48),
        HAIR = new(0, 112, 32, 32), METAL = new(32, 112, 32, 32), LEATHER = new(64, 112, 32, 32), CLOTH = new(96, 112, 32, 32), FLESH = new(0, 144, 32, 16), MAIL = new(32, 144, 32, 16), TRIM = new(64, 144, 32, 16), DARK = new(96, 144, 32, 16);
    public static Rect Uv(RectInt r) => new(r.x / (float)WD, r.y / (float)HT, r.width / (float)WD, r.height / (float)HT);

    readonly Color[] px = new Color[WD * HT];
    readonly int seed;
    public Skin(int seed) { this.seed = seed; }

    public static float H(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
    public float N(float x, float y)
    {
        int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(y); float u = x - a, w = y - b; u = u * u * (3 - 2 * u); w = w * w * (3 - 2 * w);
        return Mathf.Lerp(Mathf.Lerp(H(a, b, seed), H(a + 1, b, seed), u), Mathf.Lerp(H(a, b + 1, seed), H(a + 1, b + 1, seed), u), w);
    }
    public static Color K(Color c, float k) => new(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1);

    // f(x, y): bölge içi piksel
    public void Fill(RectInt r, Func<int, int, Color> f) { for (int y = 0; y < r.height; y++) for (int x = 0; x < r.width; x++) { var c = f(x, y); c.a = 1; px[(r.y + y) * WD + r.x + x] = c; } }

    static float Step(float v, int n) => Mathf.Floor(v * n) / (n - 1);
    public Color Cloth(Color c, int x, int y, float fold = 1)
    {
        float f = N(x * 0.32f, y * 0.05f + 7) * 0.65f + N(x * 0.2f + 30, y * 0.22f) * 0.35f;
        return K(c, 1 - 0.3f * fold * (1 - Step(Mathf.Clamp01(f * 1.25f - 0.1f), 5)) + (H(x, y, seed + 3) - 0.5f) * 0.09f);
    }
    public Color Leather(Color c, int x, int y) => K(c, 0.78f + 0.36f * Step(N(x * 0.25f, y * 0.25f), 5) + (H(x, y, seed + 4) - 0.5f) * 0.1f);
    public Color Metal(Color c, int x, int y) => K(c, 0.72f + 0.45f * Step(N(x * 0.18f + 9, y * 0.3f), 6) + (H(x, y, seed + 5) > 0.95f ? -0.22f : 0));
    public Color Mail(Color c, int x, int y) { int k = (x + (y / 2 % 2) * 2) % 4; return K(c, (y % 2 == 0 ? 0.62f : 1f) * (k == 0 ? 0.6f : k == 2 ? 1.12f : 0.86f) * (0.85f + 0.25f * N(x * 0.15f, y * 0.15f))); }
    public Color Flesh(Color c, int x, int y) => K(c, 0.93f + 0.1f * Step(N(x * 0.3f, y * 0.3f), 4) + (H(x, y, seed + 6) - 0.5f) * 0.03f);

    public Texture2D Done(string name)
    {
        var t = new Texture2D(WD, HT, TextureFormat.RGBA32, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, anisoLevel = 0 };
        t.SetPixels(px); t.Apply(true, true); return t;
    }
}
