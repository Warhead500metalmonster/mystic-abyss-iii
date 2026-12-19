using System.Collections.Generic;
using UnityEngine;

// Yerleşimlerin süsü: bahçeler, odun yığınları, sarmaşık, flama ipleri, çamaşır, ağaçlar, saman...
// Tek MB'ye toplanır (yer başına birkaç çizim). Oyun nesnesi üretmez, kayıtlara dokunmaz.
public partial class World
{
    class HouseAt { public Transform t; public float w, d; }
    readonly List<HouseAt> houseList = new();

    System.Collections.IEnumerator Dress(Transform root, string kind, HouseAt[] houses)
    {
        if (kind == "abyss") yield break; var sw = System.Diagnostics.Stopwatch.StartNew(); bool Due() { if (sw.Elapsed.TotalMilliseconds < 2.5) return false; sw.Restart(); return true; }
        Physics.SyncTransforms();
        var rng = new System.Random(StableHash(kind) + 9); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var mb = new MB { texel = 1.2f }; var o = root.position; Vector3 G(float x, float z) => Ground(o + new Vector3(x, 0, z)); Color W(float k) => new(k, k, k);
        Material beam = Gfx.DM("wood", Color.white), plank = Gfx.DM("planks", Color.white), stone = Gfx.DM("wall_stone", Color.white), thatch = Gfx.DM("thatch", Color.white), cloth = Gfx.DM("cloth", Color.white), dirt = Gfx.DM("dirt", Color.white), rock = Gfx.DM("wall_rock", Color.white), plain = Gfx.Mat(Color.white, 0, true);
        Material Spr(string t, Color c) => Gfx.MatTex(Gfx.Tex(t), c, 0, true, 0.45f, false, true);
        var ivy = Spr("thick-leafes", new Color(1.5f, 1.7f, 1.2f)); Trees.Ensure(); void Pl(int k, Vector3 p, float h) => mb.Tree(Trees.all[k], p - Vector3.up * 0.04f, R(0, 6.28f), h, W(R(0.88f, 1.06f)), true);

        void Solid(Vector3 c, Vector3 size, float rot = 0) { var g = new GameObject("Solid"); g.transform.SetParent(root); g.transform.SetPositionAndRotation(c, Quaternion.Euler(0, rot, 0)); g.AddComponent<BoxCollider>().size = size; }
        void Logs(Vector3 p, Quaternion q, int n, float len)
        {
            var end = new Color(1.3f, 1.1f, 0.85f); var z = q * Vector3.forward;
            for (int r = 0; r < n; r++) for (int i = 0; i < n + 2 - r; i++)
                {
                    var a = p + q * new Vector3((i - (n + 1 - r) / 2f) * 0.2f, 0.1f + r * 0.175f, -len / 2 + R(-0.04f, 0.04f)); var b = a + z * len;
                    mb.Tube(a, b, 0.1f, 0.095f, W(R(0.75f, 1.05f)), beam, 7); mb.Tube(b, b + z * 0.005f, 0.095f, 0, end, beam, 7); mb.Tube(a, a - z * 0.005f, 0.1f, 0, end, beam, 7);
                }
        }
        void Garden(Vector3 p, Quaternion q, float len)
        {
            mb.Box(p + Vector3.up * 0.06f, new Vector3(len, 0.22f, 0.7f), W(0.75f), dirt, q); foreach (int s in new[] { -1, 1 }) mb.Box(p + q * new Vector3(0, 0.1f, s * 0.36f), new Vector3(len + 0.1f, 0.22f, 0.06f), W(0.85f), plank, q);
            for (float x = -len / 2 + 0.25f; x < len / 2; x += 0.32f) Pl(Trees.PINK + rng.Next(5), p + q * new Vector3(x, 0.14f, R(-0.15f, 0.15f)), R(0.42f, 0.62f));
        }
        void Ivy(Vector3 p, Vector3 outN, float w, float h)
        {
            var r = Vector3.Cross(outN, Vector3.up); int n = (int)(w * h * 3.2f);
            for (int i = 0; i < n; i++)
            {
                float v = Mathf.Sqrt(R(0, 1)), x = R(-0.5f, 0.5f) * w * (1.1f - (1 - v) * 0.6f); var c = p + r * x + Vector3.up * ((1 - v) * h) + outN * R(0.1f, 0.2f); float s = R(0.35f, 0.6f); var q = Quaternion.AngleAxis(R(-40, 40), outN); Vector3 a = q * r * s / 2, u = q * Vector3.up * s / 2;
                mb.QuadUV(c - a - u, c + a - u, c + a + u, c - a + u, W(R(0.7f, 1.1f)), ivy, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
        }
        void Pole(Vector3 p, float h)
        {
            mb.Box(p + Vector3.up * 0.1f, new Vector3(0.34f, 0.3f, 0.34f), W(0.85f), stone); mb.Tube(p, p + Vector3.up * h, 0.08f, 0.055f, W(0.9f), beam, 7); mb.Tube(p + Vector3.up * h, p + Vector3.up * (h + 0.22f), 0.09f, 0, new Color(0.8f, 0.55f, 0.2f), plain, 6);
            Solid(p + Vector3.up * h / 2, new Vector3(0.3f, h, 0.3f));
        }
        // iki direk arasında sarkan ip; mor, köz ve keten rengi flamalar (Uçurum'un renkleri)
        Color[] flag = { new(0.34f, 0.16f, 0.5f), new(0.85f, 0.4f, 0.12f), new(0.82f, 0.76f, 0.62f) };
        void Bunting(Vector3 a, Vector3 c)
        {
            Vector3 P(float t) => Vector3.Lerp(a, c, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * (a - c).magnitude * 0.07f; int n = Mathf.RoundToInt((a - c).magnitude / 0.62f); var f = Vector3.Cross((c - a).normalized, Vector3.up) * 0.02f;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = P(i / (float)n), q = P((i + 1f) / n); mb.Tube(p, q, 0.012f, 0.012f, new Color(0.35f, 0.3f, 0.22f), plain, 3); Vector3 x = Vector3.Lerp(p, q, 0.12f), y = Vector3.Lerp(p, q, 0.88f), z = (p + q) / 2 + Vector3.down * 0.5f + f * R(-3, 3);
                mb.Tri(x, y, z, flag[i % 3], cloth); mb.Tri(y, x, z, flag[i % 3] * 0.85f, cloth);
            }
        }
        Color[] wash = { new(0.8f, 0.76f, 0.66f), new(0.5f, 0.35f, 0.3f), new(0.45f, 0.5f, 0.6f), new(0.7f, 0.62f, 0.42f) };
        void Laundry(Vector3 p, Quaternion q)
        {
            Vector3 a = p + q * new Vector3(-1.7f, 0, 0), c = p + q * new Vector3(1.7f, 0, 0); foreach (var e in new[] { a, c }) mb.Tube(e, e + Vector3.up * 2f, 0.05f, 0.04f, W(0.9f), beam, 6); mb.Tube(a + Vector3.up * 1.9f, c + Vector3.up * 1.9f, 0.012f, 0.012f, new Color(0.5f, 0.45f, 0.35f), plain, 3);
            for (int i = 0; i < 4; i++)
            {
                float w = R(0.5f, 0.72f), h = R(0.7f, 1.15f), x = -1.25f + i * 0.83f; Vector3 l = p + q * new Vector3(x - w / 2, 1.88f, 0), r = p + q * new Vector3(x + w / 2, 1.88f, 0), d = Vector3.down * h + q * new Vector3(R(-0.06f, 0.06f), 0, R(-0.16f, 0.16f));
                mb.Quad(l + d, r + d, r, l, wash[i], cloth); mb.Quad(r + d, l + d, l, r, wash[i] * 0.85f, cloth);
            }
        }
        void Haystack(Vector3 p, float s)
        {
            mb.Cyl(p - Vector3.up * 0.1f, 1.1f * s, 1.25f * s, 0.8f * s, new Color(1, 0.92f, 0.7f), thatch, 12); mb.Cyl(p + Vector3.up * 0.7f * s, 1.3f * s, 0.55f * s, 0.9f * s, new Color(1.08f, 1, 0.76f), thatch, 12); mb.Cyl(p + Vector3.up * 1.6f * s, 0.55f * s, 0.02f, 0.5f * s, new Color(1.1f, 1, 0.78f), thatch, 12);
            mb.Tube(p + Vector3.up * 1.7f * s, p + Vector3.up * 2.5f * s, 0.05f, 0.04f, W(0.9f), beam, 5); Solid(p + Vector3.up * s, new Vector3(2, 2, 2) * s);
        }
        void Tree(Vector3 p, int k, float h)
        {
            k = Mathf.Min(k, Trees.all.Count - 1); if (Physics.CheckSphere(p + Vector3.up * 2, 1.4f, 1, QueryTriggerInteraction.Ignore)) return; var tc = W(R(0.9f, 1.05f));
            mb.Tree(Trees.all[k], p - Vector3.up * 0.1f, R(0, 6), h, tc); mb.Sprite(p - Vector3.up * 0.1f, h * Trees.all[k].radius * 2, h, Trees.all[k].sprite, tc, 0.9f); Solid(p + Vector3.up * 2, new Vector3(0.6f, 4, 0.6f));
            for (int i = 0; i < 7; i++) { float a = i * 0.9f; mb.Boulder(p + new Vector3(Mathf.Cos(a) * 0.95f, 0.02f, Mathf.Sin(a) * 0.95f), new Vector3(0.24f, 0.17f, 0.2f) * R(0.8f, 1.2f), W(0.95f), rock, rng, 7, 4); }
        }
        void Tufts(float r0, float r1, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = R(0, 6.283f), r = R(r0, r1); var p = G(Mathf.Cos(a) * r, Mathf.Sin(a) * r); if (Physics.CheckSphere(p + Vector3.up * 1.2f, 0.7f, 1, QueryTriggerInteraction.Ignore)) continue;
                int g = rng.Next(10); if (g == 0) Pl(rng.Next(2) == 0 ? Trees.BUSH : Trees.BERRY, p, R(0.7f, 1.2f)); else if (g < 4) Pl(Trees.FERN + g % 2, p, R(0.35f, 0.6f)); else if (g == 4) Pl(Trees.NETTLE, p, R(0.6f, 1)); else Pl(Trees.TALL, p, R(0.4f, 0.75f));
            }
        }
        void Rubble(float r0, float r1, int n) { for (int i = 0; i < n; i++) { float a = R(0, 6.28f), r = R(r0, r1); mb.Boulder(G(Mathf.Cos(a) * r, Mathf.Sin(a) * r), new Vector3(R(0.15f, 0.5f), R(0.1f, 0.35f), R(0.15f, 0.5f)), W(R(0.8f, 1)), rng.Next(2) == 0 ? stone : rock, rng, 8, 5); } }
        void Square(Vector3[] po, float h) { foreach (var p in po) Pole(p, h); for (int i = 0; i < 4; i++) Bunting(po[i] + Vector3.up * (h - 0.1f), po[(i + 1) % 4] + Vector3.up * (h - 0.1f)); }

        // evler: ön bahçe, yan ve arka duvarda sarmaşık, sundurmalı odun yığını, çamaşır
        int hi = 0;
        foreach (var h in houses)
        {
            if (Due()) { yield return null; if (!root) yield break; sw.Restart(); }
            hi++; var q = h.t.rotation; var fw = q * Vector3.forward; var rt = q * Vector3.right; int s = hi % 2 * 2 - 1; Vector3 H(float x, float z) => Ground(h.t.TransformPoint(new Vector3(x, 0, z)));
            float gl = h.w / 2 - 1.3f; foreach (int k in new[] { -1, 1 }) if (rng.NextDouble() < 0.75) Garden(H(k * (1.2f + gl / 2), h.d / 2 + 0.62f), q, gl);
            if (rng.NextDouble() < 0.6) Ivy(H((h.w / 2 + 0.05f) * s, R(-0.2f, 0.2f) * h.d) + Vector3.up * 0.2f, rt * s, h.d * 0.55f, R(2.2f, 3.2f));
            if (rng.NextDouble() < 0.55) Ivy(H(R(-0.3f, 0.3f) * h.w, -h.d / 2 - 0.05f) + Vector3.up * 0.2f, -fw, h.w * 0.45f, R(2f, 3.2f));
            if (rng.NextDouble() < 0.65) { var p = H(-s * (h.w / 2 + 0.8f), -h.d * 0.12f); Logs(p, q * Quaternion.Euler(0, 90, 0), 4, 1.0f); mb.Box(p + Vector3.up * 1.3f + rt * s * 0.1f, new Vector3(1.4f, 0.07f, 1.8f), W(0.85f), plank, q * Quaternion.Euler(0, 0, s * 14)); Solid(p + Vector3.up * 0.4f, new Vector3(1, 0.8f, 1.2f), q.eulerAngles.y); }
            if (rng.NextDouble() < 0.4 && kind != "town") Laundry(H(R(-1, 1), -h.d / 2 - 2.6f), q);
        }
        yield return null; if (!root) yield break; Physics.SyncTransforms();
        switch (kind)
        {
            case "village":
                Square(new[] { G(-11, -1.5f), G(0, 11), G(11.2f, -1.2f), G(0, -13) }, 5.2f);
                foreach (var (x, z, s) in new[] { (44f, -14f, 1.1f), (47.5f, -11.5f, 0.85f), (-44f, -17f, 1f), (-38f, 42f, 1.1f) }) Haystack(G(x, z), s);
                foreach (var (x, z, k, h) in new[] { (-15f, 19f, 2, 8.5f), (15f, 21f, 2, 7.5f), (-31f, 2f, 2, 8f), (32f, 3f, 3, 8.5f), (-4f, -37f, 2, 8f), (20f, -40f, 3, 9f) }) { Tree(G(x, z), k, h); yield return null; if (!root) yield break; }
                Logs(G(-5.2f, -19.4f), Quaternion.Euler(0, 80, 0), 5, 2.2f); Tufts(24, 46, 190); break;
            case "town":
                Square(new[] { G(-9, 4), G(-9, -10), G(9, -10.5f), G(9, 5) }, 5.4f); Bunting(G(-9, 4) + Vector3.up * 5.3f, G(9, -10.5f) + Vector3.up * 5.3f); Haystack(G(-28, -6.5f), 0.9f);
                foreach (var (x, z, k, h) in new[] { (-15f, 22f, 2, 8f), (16f, 30f, 3, 9f), (-30f, -24f, 2, 8f), (28f, -27f, 2, 7.5f), (0f, -41f, 3, 8.5f), (38f, 12f, 2, 8f) }) { Tree(G(x, z), k, h); yield return null; if (!root) yield break; }
                Logs(G(-19.5f, 3.5f), Quaternion.Euler(0, 30, 0), 5, 2f); Tufts(27, 47, 220); break;
            case "camp":
                Logs(G(-5.6f, -1.5f), Quaternion.Euler(0, 20, 0), 4, 1.8f); 
                foreach (float x in new[] { -2.4f, 2.4f })
                {
                    // yırtık kızıl sancak
                    var p = G(x, -14.2f); Pole(p, 3.9f); mb.Tube(p + new Vector3(0, 3.6f, 0), p + new Vector3(Mathf.Sign(x) * 1.05f, 3.68f, 0), 0.035f, 0.025f, W(0.8f), beam, 5);
                    for (int i = 0; i < 5; i++) { float x0 = Mathf.Sign(x) * (0.12f + i * 0.17f), x1 = x0 + Mathf.Sign(x) * 0.165f, l0 = R(1.1f, 1.9f); Vector3 a = p + new Vector3(x0, 3.6f, 0), b = p + new Vector3(x1, 3.61f, 0), c = b + new Vector3(0, -l0, R(-0.1f, 0.1f)), d = a + new Vector3(0, -l0 * R(0.8f, 1.15f), R(-0.1f, 0.1f)); var k = new Color(0.42f, 0.07f, 0.06f) * R(0.8f, 1.15f); mb.Quad(d, c, b, a, k, cloth); mb.Quad(a, b, c, d, k * 0.8f, cloth); }
                }
                Tufts(9, 22, 110); break;
            case "tower": Rubble(3.5f, 17, 26); Tufts(3, 22, 190); break;
            case "shrine":
                for (int i = 0; i < 12; i++) { float a = i * 0.5236f; mb.Boulder(G(Mathf.Cos(a) * 3.8f, Mathf.Sin(a) * 3.8f), new Vector3(0.34f, 0.24f, 0.3f) * R(0.8f, 1.25f), W(0.95f), rock, rng, 8, 5); if (i % 2 == 0) Pl(i % 4 == 0 ? Trees.PURPLE : Trees.WHITE, G(Mathf.Cos(a + 0.2f) * 3.3f, Mathf.Sin(a + 0.2f) * 3.3f), 0.6f); }
                Tufts(4, 11, 60); break;
            case "ruin": Rubble(4, 13, 22); Tufts(3, 16, 130); break;
        }
        yield return null; if (root && mb.Count > 0) Gfx.MeshObj(root, mb, "Dress").transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    }
}
