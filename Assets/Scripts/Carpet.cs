using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Yakın çim halısı: oyuncunun çevresindeki 16 metrelik kareler sık çimle dolar, uzaklaşınca bırakılır.
// Kareler ayrı iş parçacığında kurulur; renk ve gölge zeminle aynıdır, uzakta tek tek kaybolur.
public partial class World
{
    const float CC = 16; const int PER = 8;   // parça başına 8x8 kare
    class Tuft { public Task<MB> task; public GameObject go; }
    readonly Dictionary<Vector2Int, Tuft> carpet = new(); readonly List<Vector2Int> carpetBuf = new(); Material[] lawnMats; float carpetT;
    static float CarpetR => Mathf.Lerp(20, 44, Mathf.InverseLerp(30, 120, Cfg.Get("grassd")));

    void UpdateCarpet(Vector3 pp)
    {
        if (lawnMats == null)
        {
            lawnMats = new Material[3]; for (int i = 0; i < 3; i++) { var m = new Material(Gfx.MatTex(Gfx.Tex("lawn_" + (i + 1)), Color.white, 0, true, 0.45f)); m.SetFloat("_Billboard", 2); m.SetFloat("_Leaf", 1); m.SetFloat("_Sway", 0.035f); m.SetFloat("_Affine", 0); lawnMats[i] = m; }
            CarpetRange();
        }
        // biten karelerden kare başına ikisi sahneye girer
        int add = 0; foreach (var t in carpet.Values) if (t.task != null && t.task.IsCompleted) { if (t.task.IsFaulted) Debug.LogException(t.task.Exception); else if (t.task.Result.Count > 0) { t.go = Gfx.MeshObj(transform, t.task.Result, "Lawn"); t.go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } t.task = null; if (++add >= 2) break; }
        if ((carpetT -= Time.deltaTime) > 0) return; carpetT = 0.15f;
        float R = Cfg.grass > 0.02f ? CarpetR : 0; var pc = new Vector2Int(Mathf.FloorToInt(pp.x / CC), Mathf.FloorToInt(pp.z / CC)); int rr = Mathf.CeilToInt(R / CC), busy = 0; foreach (var t in carpet.Values) if (t.task != null) busy++;
        for (int ring = 0; ring <= rr && busy < 6; ring++) for (int dz = -ring; dz <= ring; dz++) for (int dx = -ring; dx <= ring; dx++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != ring || busy >= 6) continue; var k = new Vector2Int(pc.x + dx, pc.y + dz); if (carpet.ContainsKey(k)) continue;
                    if (CellDist(k, pp) > R) continue; var ck = new Vector2Int(Mathf.FloorToInt(k.x / (float)PER), Mathf.FloorToInt(k.y / (float)PER)); if (!chunks.TryGetValue(ck, out var ch) || ch.data.plants == null) continue;
                    var d = ch.data; carpet[k] = new Tuft { task = Task.Run(() => Lawn(d, k)) }; busy++;
                }
        carpetBuf.Clear(); foreach (var kv in carpet) if (kv.Value.task == null && CellDist(kv.Key, pp) > R + 10) carpetBuf.Add(kv.Key); foreach (var k in carpetBuf) DropTuft(k);
    }
    static float CellDist(Vector2Int k, Vector3 p) { float dx = Mathf.Max(k.x * CC - p.x, 0, p.x - (k.x + 1) * CC), dz = Mathf.Max(k.y * CC - p.z, 0, p.z - (k.y + 1) * CC); return Mathf.Sqrt(dx * dx + dz * dz); }
    void DropTuft(Vector2Int k) { var t = carpet[k]; carpet.Remove(k); if (t.go) { Destroy(t.go.GetComponent<MeshFilter>().sharedMesh); Destroy(t.go); } }
    void CarpetRange() { Trees.SetSmall(Mathf.Max(6, CarpetR - 5), Cfg.Get("grassd")); if (lawnMats != null) foreach (var m in lawnMats) m.SetFloat("_Far", CarpetR); }
    public void RefreshCarpet() { CarpetRange(); foreach (var k in new List<Vector2Int>(carpet.Keys)) if (carpet[k].task == null) DropTuft(k); }

    MB Lawn(ChunkData d, Vector2Int k)
    {
        float step = CH / N, ox = d.k.x * CH, oz = d.k.y * CH; int V = N + 1; var hs = d.hs; var rng = new System.Random(k.x * 7349 + k.y * 911 + 5); float Rn() => (float)rng.NextDouble(); var mb = new MB(); int n = (int)(1250 * Cfg.grass);
        for (int i = 0; i < n; i++)
        {
            float wx = (k.x + Rn()) * CC, wz = (k.y + Rn()) * CC, a = Rn(), b = Rn(), tn = Rn(); float fx = Mathf.Clamp((wx - ox) / step, 0, N - 0.001f), fz = Mathf.Clamp((wz - oz) / step, 0, N - 0.001f); int ix = (int)fx, iz = (int)fz;
            int gi = Mathf.RoundToInt(fz) * V + Mathf.RoundToInt(fx); var w = d.w0[gi]; float g = w.x + w.y * 0.75f; if (g < 0.35f + a * 0.5f) continue;
            fx -= ix; fz -= iz; float h = Mathf.Lerp(Mathf.Lerp(hs[ix + 1, iz + 1], hs[ix + 2, iz + 1], fx), Mathf.Lerp(hs[ix + 1, iz + 2], hs[ix + 2, iz + 2], fx), fz);
            float lush = Fbm(wx * 0.05f - 70, wz * 0.05f + 40, 2), dry = Fbm(wx * 0.02f + 9, wz * 0.02f, 2); bool forest = w.y > w.x; int kind = forest ? 2 : b < 0.22f + dry ? 1 : b < 0.55f ? 2 : 0;
            float H = (kind == 1 ? 0.36f : 0.29f) * (0.75f + tn * 0.55f + lush * 1.1f) * Mathf.Lerp(0.6f, 1, g), tint = (0.86f + tn * 0.28f) * (forest ? 0.82f : 1); H = Mathf.Max(0.12f, H);
            var c = d.c[gi]; mb.Sprite(new Vector3(wx, h - 0.03f, wz), H * (1.9f + b * 0.5f), H, lawnMats[kind], new Color(tint * (1 + dry * 0.5f) * c.r, tint * c.g, tint * 0.95f * c.b), 0.72f, 2);
        }
        // aynı karenin 3B ot, eğrelti ve çiçekleri (uzakta yerlerini kendi resimleri alır)
        foreach (var (pk, p, rot, H, tint) in d.plants[(k.y - d.k.y * PER) * PER + k.x - d.k.x * PER]) mb.Tree(Trees.all[pk], p, rot, H, tint);
        return mb;
    }
}
