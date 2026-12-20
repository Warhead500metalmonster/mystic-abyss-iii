using System.Collections.Generic;
using UnityEngine;

// Kılıcın gerçekten geçtiği yüzeyi izleyen şerit: kabza-uç çiftleri arası yumuşatılır, arkaya doğru söner.
[DefaultExecutionOrder(200)]
public class SwordTrail : MonoBehaviour
{
    CharModel cm; Mesh mesh; Color col; bool on; readonly List<(Vector3 a, Vector3 b, float t)> pts = new(); readonly List<Vector3> v = new(); readonly List<Color> c = new(); readonly List<Vector2> uv = new(); readonly List<int> ix = new(); GameObject g; const float LIFE = 0.17f; static Material mat;
    static Material Mat()
    {
        if (mat) return mat; const int N = 32; var t = new Texture2D(4, N, TextureFormat.RGBA32, false, true) { name = "kilic_izi", wrapMode = TextureWrapMode.Clamp };
        // uçta parlak keskin kenar, kabzaya doğru yumuşak sönüş
        for (int y = 0; y < N; y++) { float k = y / (N - 1f), q = Mathf.Pow(k, 2.2f) * 0.55f + Mathf.Exp(-Mathf.Pow((k - 0.9f) / 0.07f, 2)) * 0.8f; if (k > 0.97f) q *= 0.3f; for (int x = 0; x < 4; x++) t.SetPixel(x, y, new Color(q, q, q, 1)); } t.Apply(); return mat = HaloFx.Add(t);
    }
    public static SwordTrail For(CharModel m, Color c) { var s = m.GetComponent<SwordTrail>(); if (!s) { s = m.gameObject.AddComponent<SwordTrail>(); s.cm = m; } s.col = c; return s; }
    public void Set(bool o) { on = o; }
    void LateUpdate()
    {
        float now = Time.time; if (on && cm && cm.weapon && cm.hold <= 0) { cm.Blade(out var a, out var b); pts.Add((Vector3.Lerp(a, b, 0.28f), b + (b - a) * 0.04f, now)); } pts.RemoveAll(p => now - p.t > LIFE);
        if (pts.Count < 2) { if (g && g.activeSelf) g.SetActive(false); if (!on) pts.Clear(); return; }
        if (!g) { g = new GameObject("Trail"); mesh = new Mesh(); mesh.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mat(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        g.SetActive(true); v.Clear(); c.Clear(); uv.Clear(); ix.Clear(); const int K = 5; int n = pts.Count; Vector3 Cr(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t) => 0.5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t * t * t);
        for (int i = 0; i < n - 1; i++) for (int k = 0; k < K + (i == n - 2 ? 1 : 0); k++)
            {
                float t = k / (float)K; var p0 = pts[Mathf.Max(0, i - 1)]; var p1 = pts[i]; var p2 = pts[i + 1]; var p3 = pts[Mathf.Min(n - 1, i + 2)]; v.Add(Cr(p0.a, p1.a, p2.a, p3.a, t)); v.Add(Cr(p0.b, p1.b, p2.b, p3.b, t)); float age = Mathf.Clamp01(1 - (now - Mathf.Lerp(p1.t, p2.t, t)) / LIFE); age *= age; var q = col * age; q.a = 1; c.Add(q); c.Add(q); uv.Add(Vector2.zero); uv.Add(Vector2.up); int m = v.Count; if (m >= 4) { ix.Add(m - 4); ix.Add(m - 3); ix.Add(m - 1); ix.Add(m - 4); ix.Add(m - 1); ix.Add(m - 2); }
            }
        mesh.Clear(); mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(ix, 0); mesh.RecalculateBounds();
    }
    void OnDisable() { if (g) Destroy(g); if (mesh) Destroy(mesh); g = null; pts.Clear(); }
}
