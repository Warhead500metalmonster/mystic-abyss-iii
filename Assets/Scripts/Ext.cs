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
    // bir dünya eşyasının modeli: yerde de envanterde de aynısı durur
    public static GameObject Item(string id)
    {
        Data.ITEMS.TryGetValue(id, out var it); GameObject M(string n, float h = 0, Color? c = null, float e = 0, string rig = "ext") => Make(n, null, Vector3.zero, 0, h, c, e, rig);
        if (id.StartsWith("tome")) return M("book", 0.1f, id == "tome_frost" ? new Color(0.5f, 0.85f, 1.5f) : new Color(1.1f, 0.6f, 1.5f), 0.15f);
        if (id.StartsWith("note")) return id == "note_hermit" ? M("book", 0.08f, null, 0.1f) : M("note", 0, null, 0.1f);
        switch (id)
        {
            case "bread": case "apple": case "stick": case "bone": case "lockpick": case "pelt": case "meat": return M(id);
            case "herb_leaf": return M("crops_leafsStageB", 0.22f, new Color(0.75f, 1.1f, 0.6f)); case "herb_clover": return M("crops_leafsStageB", 0.16f, new Color(0.45f, 1.2f, 0.45f)); case "mush_red": return M("mushroom_redGroup", 0.22f); case "mush_pale": return M("mushroom_tanGroup", 0.22f, new Color(1.2f, 1.2f, 1.35f));
            case "berry_dark": return M("apple", 0.07f, new Color(0.35f, 0.2f, 0.45f)); case "feather": return M("stick", 0.04f, new Color(0.15f, 0.15f, 0.18f)); case "wolf_fang": return M("bone", 0.05f, new Color(1.2f, 1.15f, 1)); case "shell_dark": return M("rubble", 0.12f, new Color(0.35f, 0.3f, 0.4f)); case "salt_blue": return M("crystal_blue", 0.16f, null, 0.4f);
            case "ore_iron": return M("rubble", 0.2f, new Color(0.75f, 0.5f, 0.4f)); case "ingot_iron": return M("rubble", 0.1f, new Color(0.85f, 0.88f, 0.95f));
            case "gem_ruby": return M("gem", 0, null, 0.35f); case "abyss_shard": return M("crystal_pink", 0.34f, new Color(1.5f, 1f, 1.9f), 1.6f); case "arrows": return M("quiver_arrow_1", 0, null, 0, "weapons");
            case "firebolt": return M("crystal", 0.4f, new Color(2.2f, 0.7f, 0.15f), 0.25f); case "frost": return M("crystal", 0.4f, new Color(0.5f, 1.1f, 2f), 0.25f); case "spark": return M("crystal", 0.4f, new Color(0.9f, 0.8f, 2.2f), 0.4f); case "smite": return M("crystal", 0.4f, new Color(2f, 1.7f, 0.6f), 0.25f); case "heal": return M("crystal", 0.4f, new Color(0.5f, 1.8f, 0.7f), 0.25f);
            case "gold": return M("coin"); case "map": return M("scroll", 0.1f); case "fist": return M("glove"); case "eye": return M("crystal_pink", 0.4f, null, 1);
        }
        if (it != null && it.type == "potion") return M(it.heal > 0 && it.stam == 0 ? "potion_red" : it.mana > 0 ? "potion_blue" : it.stam > 0 ? "potion_green" : "potion_violet", 0.27f, null, 0.18f);
        return M("sack_2", 0.26f, null, 0, "tavern");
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
    public static readonly HashSet<string> SOLID = new() { "house_a", "house_b", "house_c", "house_d", "house_e", "house_f", "keep", "gatehouse", "cliff_cave_rock", "stone-wall", "stone-wall-damaged", "ruin-arch", "tent", "tent_detailedOpen", "stall-red", "stall-green", "fountain-round", "crypt-small", "windmill", "carriage", "jetty", "statue_guard", "statue_knight", "statue_sitting", "tree_stump", "log_stackLarge", "woodtower", "rock_largeA", "rock_largeB", "rock_tallB", "rock_tallC", "pillar-obelisk" };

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
        var p = RigData.Load(rig).parts[part]; var ms = Ext.Mats(p); if (p.pv == null) { p.pv = p.mesh.vertices; p.pn = p.mesh.normals; p.pu = p.mesh.uv; p.pt = new int[p.tex.Length][]; for (int i = 0; i < p.pt.Length; i++) p.pt[i] = p.mesh.GetTriangles(i); if (Hi.On && System.Array.IndexOf(World.ROCKS, part) >= 0) { var h = Hi.Split(new Hi.Src { v = p.pv, n = p.pn, uv = p.pu, t = p.pt }); p.pn = h.n; p.pu = h.uv; p.pt = h.t; p.pv = h.v; } }
        int b = v.Count; if (off.Count > 0) while (off.Count < b) off.Add(Vector2.zero); bool uo = off.Count > 0; var root = new Vector2(pos.x, pos.z); tint.a = 1; var inv = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
        for (int i = 0; i < p.pv.Length; i++) { v.Add(pos + rot * Vector3.Scale(p.pv[i], scale)); n.Add((rot * Vector3.Scale(p.pn[i], inv)).normalized); c.Add(tint); uv.Add(p.pu[i]); if (uo) off.Add(root); }
        for (int s = 0; s < p.pt.Length; s++) { var t = Tris(over ? over : ms[s]); foreach (int i in p.pt[s]) t.Add(b + i); }
    }
    public void Part(string part, Vector3 pos, float yaw, float h, Color? tint = null, string rig = "ext") => Part(rig, part, pos, Quaternion.Euler(0, yaw, 0), Vector3.one * (h / Ext.Size(part, rig).size.y), tint ?? Color.white);
}
