using System.Collections.Generic;
using System.IO;
using UnityEngine;

// İndirilen CC0 modellerin (Blender'dan _tools/export.py ile çevrilmiş .bytes) kemik, parça ve animasyon verisi.
public class RigData
{
    public class Part { public Vector3[] pv, pn; public Vector2[] pu; public int[][] pt; public Mesh mesh; public string[] tex; public Color[] col; }
    public class Clip { public int n; public float len; public Vector3[] p; public Quaternion[] q; }
    public string[] bone; public int[] par; public Vector3[] lp; public Quaternion[] lr; public Matrix4x4[] rest;
    public readonly Dictionary<string, Part> parts = new(); public readonly Dictionary<string, Clip> clips = new(); public readonly Dictionary<string, int> idx = new();
    static readonly Dictionary<string, RigData> cache = new();

    public static RigData Load(string name)
    {
        if (cache.TryGetValue(name, out var d)) { bool ok = true; foreach (var p in d.parts.Values) if (!p.mesh) ok = false; if (ok) return d; }
        d = new RigData(); var ta = Resources.Load<TextAsset>("Rig/" + name); using var r = new BinaryReader(new MemoryStream(ta.bytes)); r.ReadInt32();
        string S() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); Vector3 V() => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        int nb = r.ReadInt32(); d.bone = new string[nb]; d.par = new int[nb]; d.lp = new Vector3[nb]; d.lr = new Quaternion[nb]; d.rest = new Matrix4x4[nb]; var bind = new Matrix4x4[nb];
        for (int i = 0; i < nb; i++) { d.bone[i] = S(); d.idx[d.bone[i]] = i; d.par[i] = r.ReadInt32(); d.lp[i] = V(); d.lr[i] = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); var m = Matrix4x4.TRS(d.lp[i], d.lr[i], Vector3.one); d.rest[i] = d.par[i] < 0 ? m : d.rest[d.par[i]] * m; bind[i] = d.rest[i].inverse; }
        int nm = r.ReadInt32(); bool hi = nb > 0 && name is not ("bug" or "chicken" or "rat" or "raven") || name == "weapons"; var hl = new List<(Mesh, Hi.Src)>();
        for (int i = 0; i < nm; i++)
        {
            string id = S(); int nv = r.ReadInt32(); var v = new Vector3[nv]; var n = new Vector3[nv]; var uv = new Vector2[nv]; var w = new BoneWeight[nv];
            for (int k = 0; k < nv; k++)
            {
                v[k] = V(); n[k] = V(); uv[k] = new Vector2(r.ReadSingle(), r.ReadSingle()); int a = r.ReadByte(), b = r.ReadByte(), c = r.ReadByte(), e = r.ReadByte();
                w[k] = new BoneWeight { boneIndex0 = a, boneIndex1 = b, boneIndex2 = c, boneIndex3 = e, weight0 = r.ReadSingle(), weight1 = r.ReadSingle(), weight2 = r.ReadSingle(), weight3 = r.ReadSingle() };
            }
            int ns = r.ReadInt32(); var pt = new Part { tex = new string[ns], col = new Color[ns] }; var me = new Mesh { name = name + "/" + id }; me.vertices = v; me.normals = n; me.uv = uv; me.subMeshCount = ns; var ht = new int[ns][];
            for (int k = 0; k < ns; k++) { pt.tex[k] = S(); pt.col[k] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); var t = new int[r.ReadInt32()]; for (int j = 0; j < t.Length; j++) t[j] = r.ReadUInt16(); me.SetTriangles(t, k); ht[k] = t; }
            if (nb > 0) { me.boneWeights = w; me.bindposes = bind; }
            me.RecalculateBounds(); pt.mesh = me; d.parts[id] = pt; if (hi) hl.Add((me, new Hi.Src { v = v, n = n, uv = uv, w = nb > 0 ? w : null, t = ht }));
        }
        if (hl.Count > 0) Hi.Queue(hl, nb > 0 ? bind : null);
        int nc = r.ReadInt32();
        for (int i = 0; i < nc; i++)
        {
            string id = S(); var c = new Clip { n = r.ReadInt32(), len = r.ReadSingle() }; c.p = new Vector3[c.n * nb]; c.q = new Quaternion[c.n * nb];
            for (int k = 0; k < c.p.Length; k++) { c.p[k] = V(); c.q[k] = new Quaternion(r.ReadInt16(), r.ReadInt16(), r.ReadInt16(), r.ReadInt16()).normalized; }
            d.clips[id] = c;
        }
        if (name == "ext") foreach (var kv in Load("wild").parts) d.parts[kv.Key] = kv.Value;   // ikinci paket aynı adlarla bulunur
        return cache[name] = d;
    }

    // iskeletsiz kullanım: eşya ve silah
    public static GameObject Static(string rig, string part, Color? tint = null, float emit = 0)
    {
        var p = Load(rig).parts[part]; var g = new GameObject(part); g.AddComponent<MeshFilter>().sharedMesh = Hi.Of(p.mesh); var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterials = Mats(p, tint ?? Color.white, emit); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; return g;
    }
    public static Texture2D PTex(string t) => Gfx.Tex(t[0] == '/' ? t.Substring(1) : "C/" + t);   // '/ad': oyunun kendi doku klasörü
    public static Material[] Mats(Part p, Color tint, float emit = 0, string over = null)
    {
        var m = new Material[p.tex.Length];
        for (int i = 0; i < m.Length; i++) { string t = over != null ? over : p.tex[i]; m[i] = t == "" ? Gfx.MatTex(null, p.col[i] * tint, emit) : Gfx.MatTex(PTex(t), tint, emit, false, 0.4f); if (t.StartsWith("q_") || t.Contains("human") || t.Contains("monk") || t.Contains("robe") || t.Contains("body")) { m[i].SetFloat("_Wrap", 0.34f); m[i].SetFloat("_Rim", 0.55f); } }
        return m;
    }
}

// Sahnedeki bir iskeletli model: parça ekler, klipleri karıştırır.
public class RigModel : MonoBehaviour
{
    public RigData d; public Transform[] b; bool[] upper, finger; Quaternion[] q; Vector3[] p; readonly List<SkinnedMeshRenderer> rs = new();
    Quaternion[] parRest;

    public static RigModel Create(string rig, Transform parent, string upperRoot = null)
    {
        var g = new GameObject("Rig-" + rig); g.transform.SetParent(parent, false); var m = g.AddComponent<RigModel>(); var d = m.d = RigData.Load(rig); int n = d.bone.Length;
        m.b = new Transform[n]; m.upper = new bool[n]; m.finger = new bool[n]; m.q = new Quaternion[n]; m.p = new Vector3[n]; m.parRest = new Quaternion[n];
        for (int i = 0; i < n; i++)
        {
            var t = new GameObject(d.bone[i]).transform; t.SetParent(d.par[i] < 0 ? g.transform : m.b[d.par[i]], false); t.SetLocalPositionAndRotation(d.lp[i], d.lr[i]); m.b[i] = t; m.p[i] = d.lp[i]; m.q[i] = d.lr[i];
            m.upper[i] = d.bone[i] == upperRoot || d.par[i] >= 0 && m.upper[d.par[i]]; string s = d.bone[i]; m.finger[i] = s.StartsWith("thumb") || s.StartsWith("index") || s.StartsWith("middle") || s.StartsWith("ring") || s.StartsWith("pinky");
            m.parRest[i] = d.par[i] < 0 ? Quaternion.identity : d.rest[d.par[i]].rotation;
        }
        return m;
    }

    public Transform Bone(string n) => d.idx.TryGetValue(n, out int i) ? b[i] : null;

    public SkinnedMeshRenderer Add(string part, Color? tint = null, string tex = null) { var p = d.parts[part]; return Add(p.mesh, RigData.Mats(p, tint ?? Color.white, 0, tex)); }
    public SkinnedMeshRenderer Add(Mesh mesh, params Material[] mats)
    {
        mesh = Hi.Of(mesh); var g = new GameObject(mesh.name); g.transform.SetParent(transform, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = mesh; r.bones = b; r.rootBone = b[0]; r.sharedMaterials = mats; r.quality = SkinQuality.Bone4;
        float s = mesh.bounds.size.magnitude + 2; r.localBounds = new Bounds(Vector3.zero, Vector3.one * s * 1.6f); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; rs.Add(r); return r;
    }

    public bool Visible { get { foreach (var r in rs) if (r.isVisible) return true; return rs.Count == 0; } }

    // t: 0..1 klip konumu; w: karışım; upperOnly: yalnız gövdeden yukarısı
    public void Sample(string clip, float t, float w = 1, bool upperOnly = false, bool loop = true, bool fingers = true)
    {
        if (w <= 0 || !d.clips.TryGetValue(clip, out var c)) return;
        float f = (loop ? Mathf.Repeat(t, 1) : Mathf.Clamp01(t)) * (c.n - 1); int i0 = Mathf.Min((int)f, c.n - 2), n = b.Length; float k = f - i0; int o0 = i0 * n, o1 = o0 + n;
        for (int i = 0; i < n; i++)
        {
            if (upperOnly && !upper[i] || !fingers && finger[i]) continue;
            var qq = Quaternion.Lerp(c.q[o0 + i], c.q[o1 + i], k); var pp = Vector3.Lerp(c.p[o0 + i], c.p[o1 + i], k);
            if (w >= 1) { q[i] = qq; p[i] = pp; } else { q[i] = Quaternion.Slerp(q[i], qq, w); p[i] = Vector3.Lerp(p[i], pp, w); }
        }
    }
    // yalnız sağ el parmakları: silahı kavrar
    public void Grip(string clip, float w) { if (!d.clips.TryGetValue(clip, out var c)) return; for (int i = 0; i < b.Length; i++) if (finger[i] && d.bone[i].EndsWith("_R")) q[i] = Quaternion.Slerp(q[i], c.q[i], w); }
    public void Rest() { for (int i = 0; i < b.Length; i++) { q[i] = d.lr[i]; p[i] = d.lp[i]; } }
    public void RestBlend(string bone, float w) { if (d.idx.TryGetValue(bone, out int i)) q[i] = Quaternion.Slerp(q[i], d.lr[i], w); }
    // modelin kendi eksenlerinde ek dönüş (öne eğ, yana aç...)
    public void Turn(string bone, Vector3 euler) { if (d.idx.TryGetValue(bone, out int i)) q[i] = Quaternion.Inverse(parRest[i]) * Quaternion.Euler(euler) * parRest[i] * q[i]; }
    public void Shift(string bone, Vector3 v) { if (d.idx.TryGetValue(bone, out int i)) p[i] += Quaternion.Inverse(parRest[i]) * v; }
    bool posed; Vector3[] sp; Quaternion[] sq;   // yumuşatılmış duruş: kemiklerden geri okunmaz, yoksa ayak oturtma her karede birikir
    // s < 1: önceki duruştan yumuşak geçiş (klip değişimlerinde sıçrama olmaz)
    public void Apply(bool fingers = true, float s = 1)
    {
        if (!posed) { posed = true; s = 1; sp = (Vector3[])p.Clone(); sq = (Quaternion[])q.Clone(); }
        for (int i = 0; i < b.Length; i++) { if (!fingers && finger[i]) continue; if (s >= 1) { sp[i] = p[i]; sq[i] = q[i]; } else { sp[i] = Vector3.Lerp(sp[i], p[i], s); sq[i] = Quaternion.Slerp(sq[i], q[i], s); } b[i].SetLocalPositionAndRotation(sp[i], sq[i]); }
    }
}
