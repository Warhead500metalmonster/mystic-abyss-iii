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

    // kapalı duvar yüzü: 2 metrelik iki taş karo, uçta yarım sütun; bazen dökülmüş taşlar
    void WallTrim(MB mb, Vector3 p, Vector3 dir, bool stair, float tint)
    {
        float H2 = CELL / 2; var q = Quaternion.LookRotation(-dir); var side = Vector3.Cross(Vector3.up, dir); var c = p + dir * H2; var k = new Color(0.8f, 0.79f, 0.82f) * tint * A(0.95f, 1.1f); var s = new Vector3(1, WALL_H / 4, 1);
        foreach (int i in new[] { -1, 1 }) mb.Part("ext", ar.NextDouble() < 0.16 ? "dw_deco" : ar.NextDouble() < 0.2 ? "dw_wall2" : "dw_wall", c + side * i + dir * 0.62f, q, s, k);
        if (stair) return; mb.Part("ext", "dw_pilaster", c + side * H2 - dir * 0.06f, q, new Vector3(0.8f, WALL_H / 4.57f, 0.8f), k);
        if (ar.NextDouble() < 0.2) { var b = c - dir * 0.75f + side * A(-1.2f, 1.2f); for (int i = 0; i < 6; i++) mb.Part("rubble", b + new Vector3(A(-0.5f, 0.5f), -0.04f, A(-0.35f, 0.35f)), A(0, 360), A(0.12f, 0.36f), Color.white * A(0.75f, 1)); }
    }

    // 2 metrelik zemin / tavan karoları (indirilen labirent paketi)
    void Tiles(MB mb, Vector3 p, System.Random rng, string n, Color c, bool down)
    {
        foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) mb.Part("ext", n, p + new Vector3(x, 0, z), Quaternion.Euler(down ? 180 : 0, rng.Next(4) * 90, 0), Vector3.one, c * A(0.94f, 1.06f));
    }
    // merdiven boşluğunda üst sıra duvar
    void WallTop(MB mb, Vector3 p, Vector3 dir, float tint)
    {
        var side = Vector3.Cross(Vector3.up, dir); var k = new Color(0.8f, 0.79f, 0.82f) * tint; foreach (int i in new[] { -1, 1 }) mb.Part("ext", "dw_wall", p + dir * (CELL / 2 + 0.62f) + side * i, Quaternion.LookRotation(-dir), new Vector3(1, WALL_H / 4, 1), k);
        foreach (int i in new[] { -1, 1 }) mb.Part("ext", "dw_pilaster", p + dir * (CELL / 2 - 0.06f) + side * (i * CELL / 2), Quaternion.LookRotation(-dir), new Vector3(0.8f, WALL_H / 4.57f, 0.8f), k);
    }

    // dar geçitte taş kemer: aynı karo sırt sırta
    void Arch(MB mb, Vector3 p, Vector3 across)
    {
        var fw = Vector3.Cross(across, Vector3.up); foreach (int s in new[] { -1, 1 }) mb.Part("ext", "dw_arch", p + fw * s * 0.2f, Quaternion.LookRotation(fw * s), new Vector3(1, WALL_H / 4, 0.24f), Color.white * 1.05f);
    }

    void Chain(MB mb, Vector3 top, float len, bool cage)
    {
        int n = Mathf.CeilToInt(len / 0.19f); for (int i = 0; i < n; i++) mb.Part("link", top + Vector3.down * (i + 1.1f) * 0.19f, i % 2 * 90, 0.24f); if (cage) mb.Part("cage", top + Vector3.down * (len + 1.35f), A(0, 90), 1.4f);
    }

    // ------------------------------------------------------------------ Uçurumun Kalbi
    Material veinM;
    void Heart()
    {
        var h = new GameObject("Heart").transform; h.SetParent(transform, false); h.position = heartPos + new Vector3(0, 0, 1f); var hr = new System.Random(30); float HR(float a, float b) => a + (float)hr.NextDouble() * (b - a);
        var flesh = Gfx.DM("flesh", new Color(1.25f, 0.95f, 1.1f)); veinM = new Material(Gfx.DM("flesh", new Color(1.5f, 0.8f, 1f))) { name = "HeartFlesh" };
        heartCore = new GameObject("HeartCore").transform; heartCore.SetParent(h, false); heartCore.localPosition = new Vector3(0, 2.55f, 0); heartCore.localRotation = Quaternion.Euler(-8, 0, 10);
        var g = Ext.Make("heart", heartCore, Vector3.zero, 180, 4.6f); var gb = Ext.Size("heart"); g.transform.localPosition = -(g.transform.localRotation * gb.center) * g.transform.localScale.x; g.GetComponent<Renderer>().sharedMaterial = veinM;
        // yerden kıvrılıp kalbi saran et kökleri
        var roots = new MB(flesh); for (int i = 0; i < 15; i++)
        {
            float a = Mathf.PI * 2 * i / 15 + HR(-0.15f, 0.15f), rr = HR(1.3f, 3.4f); var rp = new Vector3(Mathf.Cos(a) * rr, -0.25f, Mathf.Sin(a) * rr); if (rp.z < -1.6f && Mathf.Abs(rp.x) < 1.1f) continue; string tn = i % 2 == 0 ? "tentacle1" : "tentacle2";
            roots.Part("ext", tn, rp, Quaternion.Euler(HR(-8, 8), -a * Mathf.Rad2Deg + HR(60, 120), HR(8, 34)), Vector3.one * (HR(1.5f, 3.4f) / Ext.Size(tn).size.y), Color.white * HR(0.75f, 1), flesh);
        }
        Gfx.MeshObj(h, roots, "Roots");
        // tavandan geren zincirler
        var chn = new MB(); foreach (var (x, z) in new[] { (-3.2f, 1.6f), (3.4f, 1.2f), (0.4f, 3.4f) }) { Vector3 a = new(x, WALL_H, z), b = new Vector3(x * 0.3f, 2.9f, z * 0.3f), dr = (b - a).normalized; int n = Mathf.CeilToInt((a - b).magnitude / 0.19f); var q0 = Quaternion.FromToRotation(Vector3.down, dr); for (int i = 0; i < n; i++) chn.Part("ext", "link", a + dr * 0.19f * (i + 1.1f), q0 * Quaternion.Euler(0, i % 2 * 90, 0), Vector3.one, Color.white); }
        Gfx.MeshObj(h, chn, "Chains");
        Sfx.Loop3D(h.gameObject, "heart", 22); heartLight = Gfx.PointLight(h, new Vector3(0.2f, 2.3f, -3f), new Color(1f, 0.1f, 0.16f), 2, 17, false, 0);
        var col = new GameObject("HeartCollider"); col.transform.SetParent(h, false); var sc = col.AddComponent<SphereCollider>(); sc.radius = 2.4f; sc.center = new Vector3(0, 0.8f, 0);
        var pr = Prop.Make(h, h.position + new Vector3(0, 0, -2.6f), new Vector3(5, 3, 1.5f), "use", "[E] İncele: Uçurumun Kalbi", () => Main.I.story.ExamineHeart()); pr.once = false;
    }

    // nabız: damarlar közlenir, gövde hafifçe kasılır
    void HeartBeat(float b)
    {
        heartCore.localScale = new Vector3(1 + b * 0.035f, 1 - b * 0.02f, 1 + b * 0.045f); veinM.SetColor("_Emission", new Color(0.11f, 0.008f, 0.045f) * (0.35f + b * 2.4f) + new Color(0.16f, 0.035f, 0.004f) * b);
    }
}
