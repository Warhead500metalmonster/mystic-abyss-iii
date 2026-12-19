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
            var c = Ext.Size("wooden_log", "props"); float r = 0.2f, sx = r / c.size.x, sz = len / c.size.z;
            for (int y = 0; y < n; y++) for (int i = 0; i < n + 1 - y; i++) { var a = p + q * new Vector3((i - (n - y) / 2f) * r * 0.98f, y * r * 0.87f, R(-0.05f, 0.05f)); mb.Part("props", "wooden_log", a - q * new Vector3(c.center.x * sx, c.min.y * sx, c.center.z * sz), q, new Vector3(sx, sx, sz), W(R(0.8f, 1.1f))); }
        }
        void Garden(Vector3 p, Quaternion q, float len)
        {
            var tb = Ext.Size("trough_wood", "props").size; var ts = new Vector3(len / tb.x, 0.36f / tb.y, 0.62f / tb.z); mb.Part("props", "trough_wood", p - Vector3.up * 0.04f, q, ts, W(0.95f)); mb.Grid(p + q * new Vector3(-len * 0.47f, 0.24f, -0.24f), p + q * new Vector3(len * 0.47f, 0.24f, -0.24f), p + q * new Vector3(len * 0.47f, 0.24f, 0.24f), p + q * new Vector3(-len * 0.47f, 0.24f, 0.24f), 1, 1, W(0.6f), dirt);
            for (float x = -len / 2 + 0.25f; x < len / 2; x += 0.32f) Pl(Trees.PINK + rng.Next(5), p + q * new Vector3(x, 0.24f, R(-0.15f, 0.15f)), R(0.42f, 0.62f));
        }
        string[] VINES = { "vine1", "vine2", "vine4" };
        void Ivy(Vector3 p, Vector3 outN, float w, float h)
        {
            var r = Vector3.Cross(outN, Vector3.up); var q = Quaternion.LookRotation(outN); int n = Mathf.Max(1, Mathf.RoundToInt(w / 1.1f));
            for (int i = 0; i < n; i++) { string vn = VINES[rng.Next(3)]; var b = Ext.Size(vn); float s = h / b.size.y * R(0.8f, 1.1f); mb.Part("ext", vn, p + r * ((i + 0.5f) / n - 0.5f) * w - Vector3.up * b.min.y * s + outN * 0.06f, q, Vector3.one * s, W(R(0.85f, 1.1f)) * new Color(0.75f, 1.05f, 0.6f)); }
        }
        void Pole(Vector3 p, float h)
        {
            mb.Part("post", p - Vector3.up * 0.15f, R(0, 90), h + 0.15f);
            Solid(p + Vector3.up * h / 2, new Vector3(0.3f, h, 0.3f));
        }
        // iki direk arasında sarkan ip; mor, köz ve keten rengi flamalar (Uçurum'un renkleri)
        Color[] flag = { new(1.1f, 1, 1.15f), new(2.1f, 1.5f, 0.35f), new(1.7f, 1.9f, 1f) };
        void Bunting(Vector3 a, Vector3 c)
        {
            Vector3 P(float t) => Vector3.Lerp(a, c, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * (a - c).magnitude * 0.07f; int n = Mathf.Max(3, Mathf.RoundToInt((a - c).magnitude / 1.5f));
            for (int i = 0; i < n; i++)
            {
                Vector3 p = P(i / (float)n), q = P((i + 1f) / n), dr = q - p; var lk = Quaternion.LookRotation(dr) * Quaternion.Euler(0, -90, 0); mb.Part("ext", "rope", p, lk, new Vector3(dr.magnitude, 0.6f, 0.6f), W(0.9f));
                mb.Part("ext", "flag", (p + q) / 2 - Vector3.up * 0.05f, lk, new Vector3(0.24f, 0.2f, 0.24f), flag[i % 3]);
            }
        }
        void Haystack(Vector3 p, float s)
        {
            var hb = Ext.Size("hay").size; float y0 = R(0, 180); for (int y = 0; y < 3; y++) for (int i = 0; i < 3 - y; i++) { var q = Quaternion.Euler(0, y0 + R(-5, 5), 0); mb.Part("ext", "hay", p + q * new Vector3((i - (2 - y) / 2f) * hb.x * 1.02f * s, y * hb.y * 0.97f * s, R(-0.1f, 0.1f)), q, Vector3.one * s, W(R(0.9f, 1.1f))); }
            Solid(p + Vector3.up * s * 1.1f, new Vector3(2.4f * s, 2.3f * s, 1.6f * s), y0);
        }
        void Tree(Vector3 p, int k, float h)
        {
            k = Mathf.Min(k, Trees.all.Count - 1); if (Physics.CheckSphere(p + Vector3.up * 2, 1.4f, 1, QueryTriggerInteraction.Ignore)) return; var tc = W(R(0.9f, 1.05f));
            mb.Tree(Trees.all[k], p - Vector3.up * 0.1f, R(0, 6), h, tc); mb.Sprite(p - Vector3.up * 0.1f, h * Trees.all[k].radius * 2, h, Trees.all[k].sprite, tc, 0.9f, 2); Solid(p + Vector3.up * 2, new Vector3(0.6f, 4, 0.6f));
            for (int i = 0; i < 7; i++) { float a = i * 0.9f; mb.Part("rubble", p + new Vector3(Mathf.Cos(a) * 0.95f, -0.08f, Mathf.Sin(a) * 0.95f), R(0, 360), 0.3f * R(0.8f, 1.2f), W(0.95f)); }
        }
        void Tufts(float r0, float r1, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = R(0, 6.283f), r = R(r0, r1); var p = G(Mathf.Cos(a) * r, Mathf.Sin(a) * r); if (Physics.CheckSphere(p + Vector3.up * 1.2f, 0.7f, 1, QueryTriggerInteraction.Ignore)) continue;
                int g = rng.Next(10); if (g == 0) Pl(rng.Next(2) == 0 ? Trees.BUSH : Trees.BERRY, p, R(0.7f, 1.2f)); else if (g < 4) Pl(Trees.FERN + g % 2, p, R(0.35f, 0.6f)); else if (g == 4) Pl(Trees.NETTLE, p, R(0.6f, 1)); else Pl(Trees.TALL, p, R(0.4f, 0.75f));
            }
        }
        void Rubble(float r0, float r1, int n) { for (int i = 0; i < n; i++) { float a = R(0, 6.28f), r = R(r0, r1); mb.Part(rng.Next(4) == 0 ? "rock_tallB" : "rubble", G(Mathf.Cos(a) * r, Mathf.Sin(a) * r) - Vector3.up * 0.1f, R(0, 360), R(0.2f, 0.6f), W(R(0.85f, 1.05f))); } }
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
                    mb.Part("banner-red", G(x, -14.2f) - Vector3.up * 0.1f, 0, 4.2f, new Color(1.5f, 0.8f, 0.7f));
                }
                Tufts(9, 22, 110); break;
            case "tower": Rubble(3.5f, 17, 26); Tufts(3, 22, 190); break;
            case "shrine":
                for (int i = 0; i < 12; i++) { float a = i * 0.5236f; mb.Part("rubble", G(Mathf.Cos(a) * 3.8f, Mathf.Sin(a) * 3.8f) - Vector3.up * 0.08f, R(0, 360), 0.42f * R(0.8f, 1.25f), W(0.95f)); if (i % 2 == 0) Pl(i % 4 == 0 ? Trees.PURPLE : Trees.WHITE, G(Mathf.Cos(a + 0.2f) * 3.3f, Mathf.Sin(a + 0.2f) * 3.3f), 0.6f); }
                Tufts(4, 11, 60); break;
            case "ruin": Rubble(4, 13, 22); Tufts(3, 16, 130); break;
        }
        yield return null; if (root && mb.Count > 0) Gfx.MeshObj(root, mb, "Dress").transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    }
}
