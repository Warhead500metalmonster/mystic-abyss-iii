using System;
using System.Collections.Generic;
using UnityEngine;

// İnsan, iskelet ve yaratık gövdeleri (Loft + Skin). Kemik adları eski kutu modelle aynı: animasyon ve silahlar değişmedi.
public static partial class Gfx
{
    public enum Wear { Tunic, Vest, Dress, Robe, Surcoat, Leather, Mail, Rags, Plate }

    public class Look
    {
        public Color skin = new(0.85f, 0.65f, 0.5f), hair = new(0.29f, 0.18f, 0.1f), cloth = new(0.42f, 0.29f, 0.17f), cloth2 = new(0.75f, 0.7f, 0.58f), pants = new(0.27f, 0.22f, 0.17f), boot = new(0.25f, 0.17f, 0.11f), trim = new(0.6f, 0.48f, 0.25f), metal = new(0.6f, 0.62f, 0.66f);
        public int hstyle, beard, sex, hat, seed; // hstyle: 0 kısa 1 uzun 2 topuz/kuyruk 3 kel; hat: 0 yok 1 hasır 2 yazma
        public Wear wear;
        public bool elf, helmet, hood, shortSleeve, old, gloves, undead, skull;
        public float belly;
        public Color? tabard, apron, eyes;
        public string Key => $"{skin}{hair}{cloth}{cloth2}{pants}{boot}{trim}{metal}{hstyle}{beard}{sex}{hat}{seed}{wear}{elf}{helmet}{hood}{shortSleeve}{old}{gloves}{undead}{skull}{belly}{tabard}{apron}{eyes}";
    }

    public static readonly Color[] SKIN = { new(0.93f, 0.77f, 0.64f), new(0.84f, 0.64f, 0.49f), new(0.69f, 0.48f, 0.33f), new(0.5f, 0.33f, 0.22f), new(0.33f, 0.21f, 0.15f), new(0.79f, 0.84f, 0.75f) };
    public static readonly Color[] HAIR = { new(0.13f, 0.1f, 0.09f), new(0.29f, 0.18f, 0.1f), new(0.5f, 0.33f, 0.17f), new(0.74f, 0.57f, 0.29f), new(0.6f, 0.24f, 0.12f), new(0.8f, 0.78f, 0.74f), new(0.24f, 0.25f, 0.35f) };

    static Color K(Color c, float k) { var r = c * k; r.a = 1; return r; }
    static Transform Node(Transform p, string name, Vector3 pos) { var t = new GameObject(name).transform; t.SetParent(p, false); t.localPosition = pos; return t; }

    // ---------------------------------------------------------------- baş biçimi (baş kemiğine göre, çene 0.05, tepe 0.335)
    // birinci şahıs kol: indirilen insan modelinin eldiveni ve yeni. Parmaklar kılıç tutuşundan, kol dümdüz; kabza orijinde +Y, kol -Z'ye uzanır.
    static readonly Dictionary<string, Mesh> armCache = new();
    public static GameObject Arm(Transform parent, string armor, string gloves, string armorTex, bool left)
    {
        var d = RigData.Load("male"); Transform first = null; const string P = "human_male_";
        foreach (var (pn, sleeve) in new[] { (P + gloves, false), (P + armor, true) })
        {
            var part = d.parts[pn]; string key = pn + left; if (!armCache.TryGetValue(key, out var me) || !me) armCache[key] = me = ArmMesh(d, part.mesh, left);
            var g = new GameObject(sleeve ? "Sleeve" : "ArmMesh"); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = me; g.AddComponent<MeshRenderer>().sharedMaterials = RigData.Mats(part, sleeve ? Color.white : new Color(0.9f, 0.79f, 0.74f), 0, sleeve ? armorTex : null); first ??= g.transform;
        }
        return first.gameObject;
    }
    static Mesh ArmMesh(RigData d, Mesh src, bool left)
    {
        int nb = d.bone.Length, pal = d.idx["palm_R"], el = d.idx["arm_lower_R"], up = d.idx["arm_upper_R"], wp = d.idx["wep_pos_R"]; var c = d.clips["human_male_idle_combat_main_hand_melee"]; var g = new Matrix4x4[nb]; var ok = new bool[nb];
        for (int i = 0; i < nb; i++) { bool fin = d.par[i] >= 0 && ok[d.par[i]] && i != el && i != pal; var l = fin && i != up ? Matrix4x4.TRS(c.p[i], c.q[i], Vector3.one) : Matrix4x4.TRS(d.lp[i], d.lr[i], Vector3.one); g[i] = d.par[i] < 0 ? l : g[d.par[i]] * l; ok[i] = i == up || i == el || i == pal || d.par[i] >= 0 && ok[d.par[i]]; }
        Vector3 o = g[wp].GetColumn(3), grip = g[wp].MultiplyVector(Vector3.forward).normalized, arm = (Vector3)(g[pal].GetColumn(3) - g[el].GetColumn(3)); arm = (arm - grip * Vector3.Dot(arm, grip)).normalized;
        var q = Quaternion.Inverse(Quaternion.LookRotation(arm, grip)); const float S = 1 / 2.26f; var bw = src.boneWeights; var v = src.vertices; var n = src.normals; var bp = src.bindposes; var keep = new bool[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var w = bw[i]; float a = 0; var p = Vector3.zero; var m = Vector3.zero; void B(int b, float k) { if (k <= 0) return; var x = g[b] * bp[b]; p += x.MultiplyPoint3x4(v[i]) * k; m += x.MultiplyVector(n[i]) * k; if (ok[b]) a += k; }
            B(w.boneIndex0, w.weight0); B(w.boneIndex1, w.weight1); B(w.boneIndex2, w.weight2); B(w.boneIndex3, w.weight3); keep[i] = a > 0.5f; v[i] = q * (p - o) * S + new Vector3(0, 0.07f, 0); n[i] = q * m; if (left) { v[i].x = -v[i].x; n[i].x = -n[i].x; }
        }
        var me = new Mesh { name = src.name + (left ? "-sol" : "-sag"), vertices = v, normals = n, uv = src.uv, subMeshCount = src.subMeshCount };
        for (int s = 0; s < src.subMeshCount; s++) { var t = src.GetTriangles(s); var r = new List<int>(); for (int i = 0; i < t.Length; i += 3) if (keep[t[i]] && keep[t[i + 1]] && keep[t[i + 2]]) { r.Add(t[i]); r.Add(t[left ? i + 2 : i + 1]); r.Add(t[left ? i + 1 : i + 2]); } me.SetTriangles(r, s); }
        me.RecalculateBounds(); return me;
    }

    // ---------------------------------------------------------------- iskelet: indirilen kemik model, insan iskeletinin eklemlerine oturtulmuş (_tools/rig2.py)
    public static Material BoneMat() => RigData.Mats(RigData.Load("skel").parts["skeleton"], new Color(1.02f, 0.93f, 0.74f))[0];
    public static Mesh BoneMan(RigData d) => RigData.Load("skel").parts["skeleton"].mesh;

    // elf kulağı: indirilen goblin modelinden kesilmiş sivri kulak, kafa kemiğine bağlı
    public static void ElfEars(RigModel r)
    {
        var h = r.Bone("head"); float ey = r.d.parts[r.d.parts.ContainsKey("q_m_eyes") ? "q_m_eyes" : "q_f_eyes"].mesh.bounds.center.y - 0.04f; foreach (int s in new[] { -1, 1 }) { var g = RigData.Static("ext", "ear", new Color(0.95f, 0.79f, 0.66f)); g.transform.SetParent(r.transform, false); g.transform.localPosition = new Vector3(0.175f * s, ey, 0); g.transform.localRotation = Quaternion.Euler(0, 14 * -s, 22 * -s); g.transform.localScale = new Vector3(1.4f * s, 1.15f, 0.95f); g.transform.SetParent(h, true); }
    }

    // ---------------------------------------------------------------- indirilen silahlar: kabza orijinde, kendi ölçüsünde (karakter iskeletiyle aynı birim)
    static string PackName(string k) => k switch { "sword" => "one_handed_sword_1", "dagger" => "dagger_1", "mace" => "one_handed_mace_1", "axe" => "one_handed_axe_1", "staff" => "staff_1", "bow" => "bow_1", "shield" => "shield_1", _ => null };
    public static GameObject PackWeapon(string kind, bool glow) => RigData.Static("weapons", PackName(kind), glow ? new Color(0.75f, 0.5f, 1.3f) : Color.white, glow ? 0.6f : 0);
    static Quaternion PackGrip(string kind) => Quaternion.Euler(-90, 0, 0);

    public static GameObject Creature(string kind, Color c)
    {
        return BeastRig.Make(kind, c);
    }
}
