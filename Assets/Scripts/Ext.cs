using System.Collections.Generic;
using UnityEngine;

// İndirilen CC0 modeller: Rig/ext.bytes (_tools/pack.py üretir). Kaynaklar ve lisanslar: ThirdParty/Licenses/Models_CC0.txt
public static class Ext
{
    public static bool Has(string n) => RigData.Load("ext").parts.ContainsKey(n);
    public static Bounds Size(string n, string rig = "ext") => RigData.Load(rig).parts[n].mesh.bounds;

    // h: istenen boy (0 = kendi boyu), taban y=0
    public static GameObject Make(string n, Transform parent, Vector3 pos, float yaw = 0, float h = 0, Color? tint = null, float emit = 0, string rig = "ext")
    {
        var g = RigData.Static(rig, n, tint, emit); g.transform.SetParent(parent, false); float s = h > 0 ? h / Size(n, rig).size.y : rig == "ext" ? 1 : 0.443f;
        g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * s; return g;
    }
    public static void Solid(GameObject g) { g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; }

    // iş parçacığında kullanılacak parçaların köşeleri ana iş parçacığında okunur
    public static void Warm(string rig, params string[] ns) { var mb = new MB(); foreach (var n in ns) mb.Part(rig, n, Vector3.zero, Quaternion.identity, Vector3.one, Color.white); }

    // büyük parçaların çarpışma ağı önceden pişirilir: ilk yaklaşmada takılma olmaz
    public static void Bake()
    {
        var ids = new List<EntityId>(); foreach (var n in SOLID) if (Has(n)) ids.Add(RigData.Load("ext").parts[n].mesh.GetEntityId());
        System.Threading.Tasks.Task.Run(() => { foreach (var i in ids) Physics.BakeMesh(i, false); });
    }
    public static readonly HashSet<string> SOLID = new() { "house_a", "house_b", "house_c", "house_d", "house_e", "house_f", "keep", "gatehouse", "cliff_cave_rock", "stone-wall", "stone-wall-damaged", "ruin-arch", "tent", "tent_detailedOpen", "stall-red", "stall-green", "fountain-round", "crypt-small", "rock_largeA", "rock_largeB", "rock_tallB", "rock_tallC", "pillar-obelisk" };

    // köşe renkli malzemeler (toplu çizim için)
    static readonly Dictionary<RigData.Part, Material[]> mats = new();
    public static Material[] Mats(RigData.Part p)
    {
        if (mats.TryGetValue(p, out var m) && m.Length > 0 && m[0]) return m; m = new Material[p.tex.Length];
        for (int i = 0; i < m.Length; i++) m[i] = p.tex[i] == "" ? Gfx.MatTex(null, p.col[i], 0, true) : Gfx.MatTex(RigData.PTex(p.tex[i]), Color.white, 0, true, 0.4f);
        return mats[p] = m;
    }
}

public partial class MB
{
    // hazır modeli bu ağa ekler
    public void Part(string rig, string part, Vector3 pos, Quaternion rot, Vector3 scale, Color tint, Material over = null)
    {
        var p = RigData.Load(rig).parts[part]; var ms = Ext.Mats(p); if (p.pv == null) { p.pv = p.mesh.vertices; p.pn = p.mesh.normals; p.pu = p.mesh.uv; p.pt = new int[p.tex.Length][]; for (int i = 0; i < p.pt.Length; i++) p.pt[i] = p.mesh.GetTriangles(i); }
        int b = v.Count; if (off.Count > 0) while (off.Count < b) off.Add(Vector2.zero); bool uo = off.Count > 0; var root = new Vector2(pos.x, pos.z); tint.a = 1; var inv = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
        for (int i = 0; i < p.pv.Length; i++) { v.Add(pos + rot * Vector3.Scale(p.pv[i], scale)); n.Add((rot * Vector3.Scale(p.pn[i], inv)).normalized); c.Add(tint); uv.Add(p.pu[i]); if (uo) off.Add(root); }
        for (int s = 0; s < p.pt.Length; s++) { var t = Tris(over ? over : ms[s]); foreach (int i in p.pt[s]) t.Add(b + i); }
    }
    public void Part(string part, Vector3 pos, float yaw, float h, Color? tint = null, string rig = "ext") => Part(rig, part, pos, Quaternion.Euler(0, yaw, 0), Vector3.one * (h / Ext.Size(part, rig).size.y), tint ?? Color.white);
}
