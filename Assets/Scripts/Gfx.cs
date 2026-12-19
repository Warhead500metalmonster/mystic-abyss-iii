using System.Collections.Generic;
using UnityEngine;

// Grafik çekirdeği (PS1 / Daggerfall / MA2 tarzı): PS1 malzemeleri, birleşik mesh kurucu (MB),
// koddan çizilen pikselli dokular, kutu insan / yaratık / silah modelleri.
public static partial class Gfx
{
    static readonly Dictionary<string, Material> mats = new();
    static readonly Dictionary<string, Texture2D> texs = new();
    static Material basePS1;
    public static Font fontTitle, fontBody, fontSC, fontUI;

    public static void Init()
    {
        basePS1 = Resources.Load<Material>("Mats/PS1");
        mats.Clear(); aspect.Clear(); plain.Clear();
        clothMat = MatTex(Tex("cloth"), Color.white, 0, true);
        fontTitle = Resources.Load<Font>("Fonts/Cinzel");
        fontBody = Resources.Load<Font>("Fonts/Alegreya"); fontUI = Resources.Load<Font>("Fonts/BarlowCondensed-Medium");
        fontSC = Resources.Load<Font>("Fonts/AlegreyaSC-Bold");
    }

    // ---------------------------------------------------------------- malzemeler
    public static Material Mat(Color c, float emit = 0f, bool vc = false) => MatTex(null, c, emit, vc);

    public static Material MatTex(Texture2D tex, Color c, float emit = 0f, bool vc = false, float cutoff = 0, bool unlit = false, bool twoSided = false)
    {
        bool trans = c.a < 0.99f;
        string key = $"{(tex ? tex.name : "-")}|{c.ToString("F3")}|{emit:F2}|{vc}|{cutoff}|{unlit}|{twoSided}";
        if (mats.TryGetValue(key, out var m)) return m;
        m = new Material(basePS1);
        if (tex) m.SetTexture("_BaseMap", tex); if (tex && photo.Contains(tex)) m.SetFloat("_Bump", 2.6f);
        m.SetColor("_BaseColor", c);
        if (emit > 0) m.SetColor("_Emission", new Color(c.r, c.g, c.b) * emit * 0.6f);
        m.SetFloat("_UseVC", vc ? 1 : 0);
        m.SetFloat("_Cutoff", cutoff);
        m.SetFloat("_Unlit", unlit ? 1 : 0);
        if (twoSided || cutoff > 0) m.SetFloat("_Cull", 0);
        if (trans)
        {
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.renderQueue = 3000;
            m.SetOverrideTag("RenderType", "Transparent");
        }
        mats[key] = m;
        if (tex) aspect[m] = tex.height / (float)tex.width;
        if (!tex && emit <= 0 && !vc && !trans && !unlit) plain[m] = c;
        return m;
    }

    // dokunun en-boy oranı (64x128 duvar dokuları için); iş parçacıklarından okunur
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<Material, float> aspect = new();
    static readonly Dictionary<Material, Color> plain = new();

    // Düz renkli kutu parçalarını kemik başına tek dokulu mesh'te birleştirir (çizim çağrısı azalır, yüzeyler dokulu olur)
    public static GameObject Combine(GameObject root)
    {
        var mat = MatTex(Tex("cloth"), Color.white, 0, true);
        foreach (var node in root.GetComponentsInChildren<Transform>(true))
        {
            if (!node) continue;
            var parts = new List<Transform>();
            foreach (Transform c in node)
                if (c.name == "Part" && c.childCount == 0 && c.TryGetComponent<MeshRenderer>(out var mr) && mr.sharedMaterial && plain.ContainsKey(mr.sharedMaterial)) parts.Add(c);
            if (parts.Count == 0) continue;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var col = new List<Color>(); var uv = new List<Vector2>(); var tr = new List<int>();
            foreach (var c in parts)
            {
                var me = c.GetComponent<MeshFilter>().sharedMesh; int b = v.Count;
                var cc = plain[c.GetComponent<MeshRenderer>().sharedMaterial].linear; // köşe rengi otomatik çevrilmez
                var mv = me.vertices; var mn = me.normals; var mu = me.uv;
                for (int i = 0; i < mv.Length; i++)
                {
                    v.Add(c.localPosition + c.localRotation * Vector3.Scale(mv[i], c.localScale)); n.Add(c.localRotation * mn[i]);
                    // yüz başına hafif dikey gölge: alt kenar koyu
                    float sh = mv[i].y < -0.01f ? 0.82f : 1f; col.Add(new Color(cc.r * sh, cc.g * sh, cc.b * sh, 1)); uv.Add(i < mu.Length ? mu[i] : Vector2.zero);
                }
                foreach (var t in me.triangles) tr.Add(b + t);
            }
            foreach (var c in parts) Object.DestroyImmediate(c.gameObject);
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(col); mesh.SetUVs(0, uv); mesh.SetTriangles(tr, 0); mesh.RecalculateBounds();
            var g = new GameObject("Merged"); g.transform.SetParent(node, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = Cast(mat);
        }
        return root;
    }

    public static Material clothMat;
    // ayak altı yuvarlak gölge
    static Mesh quad;
    public static Transform Blob(Transform p, float r)
    {
        if (!quad)
        {
            quad = new Mesh { vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) }, normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up } };
            quad.triangles = new[] { 0, 3, 2, 0, 2, 1 };
        }
        var g = Prim(quad, p, new Vector3(0, 0.05f, 0), Vector3.one * r, MatTex(Tex("blob"), new Color(0, 0, 0, 0.5f), 0, false, 0, true), Vector3.zero);
        g.name = "Blob"; return g.transform;
    }

    // Poly Haven dokuları (içe aktarımda 128 piksel, noktasal süzgeç) veya koddan çizilenler
    static readonly Dictionary<string, string> ALIAS = new() {
        { "grass", "P/grass" }, { "forest", "P/forest" }, { "dirt", "P/dirt" }, { "sand", "P/sand" }, { "snow", "P/snow" }, { "water", "floor_ground_water" }, { "wall_rock", "P/rock" },
        { "stone_wall", "P/stonewall" }, { "wall_stone", "P/stonewall" }, { "cobble", "P/cobble" }, { "planks", "P/planks" }, { "wood", "P/beam" }, { "plaster", "P/plaster" }, { "wall_timber", "P/plaster" },
        { "wall_brick_stone_center", "P/blocks" }, { "wall_stone_depth", "P/oldstone" }, { "wall_brick_small_stone", "P/brick" }, { "floor_stone_pattern", "P/dungeonfloor" }, { "floor_stone_sand_random", "P/cobble" },
        { "floor_wood_planks", "P/planks" }, { "floor_wood_planks_wide", "P/planks" }, { "roof_tiles", "P/rooftile" }, { "roof_clay_red_center", "P/rooftile" }, { "roof_clay_grey_center", "P/roofslate" }, { "thatch", "P/thatch" }, { "roof_thatch_center", "P/thatch" },
    };
    static readonly HashSet<Texture> photo = new();   // kabartma alan dokular
    public static Texture2D Tex(string name)
    {
        if (texs.TryGetValue(name, out var t)) return t;
        string real = ALIAS.TryGetValue(name, out var al) ? al : name;
        if (real.StartsWith("P/")) { t = Resources.Load<Texture2D>("Tex/" + real); if (t) { photo.Add(t); texs[name] = t; return t; } }
        t = real.StartsWith("C/") ? Resources.Load<Texture2D>("Tex/" + real) : Resources.Load<Texture2D>("Tex/K/" + real);
        if (t == null) t = Resources.Load<Texture2D>("Tex/Veg/" + real);
        if (t == null) t = Resources.Load<Texture2D>($"Tex/{name}/{name}_Diffuse_1k");
        if (t == null) t = TexGen.Make(name);
        texs[name] = t;
        return t;
    }

    public static Material TexMat(string tex, Color tint, bool vc = false) => MatTex(Tex(tex), tint, 0, vc);

    // ---------------------------------------------------------------- basit şekiller
    static Mesh cube, sph, cylM;
    static Mesh CubeMesh() { if (!cube) { var mb = new MB(); mb.texel = 1; mb.Box(Vector3.zero, Vector3.one, Color.white, null); cube = mb.CommitSingle(); } return cube; }
    static Mesh SphereMesh()
    {
        if (sph) return sph;
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); sph = g.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(g); return sph;
    }
    static Mesh CylMesh()
    {
        if (cylM) return cylM;
        var mb = new MB(); mb.Cyl(new Vector3(0, -0.5f, 0), 0.5f, 0.5f, 1f, Color.white, null, 8); cylM = mb.CommitSingle(); return cylM;
    }

    // saydam, ışıksız ve uzakta seyrelen otlar gölge düşürmez
    public static UnityEngine.Rendering.ShadowCastingMode Cast(Material m) => m && m.renderQueue < 3000 && m.HasProperty("_Unlit") && m.GetFloat("_Unlit") < 0.5f && !(m.GetFloat("_Billboard") > 0.5f && m.GetFloat("_Far") > 0) ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;

    static GameObject Prim(Mesh mesh, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 rot)
    {
        var g = new GameObject("Part");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localEulerAngles = rot; g.transform.localScale = scale;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
        r.shadowCastingMode = Cast(m);
        return g;
    }

    public static GameObject Box(Transform p, Vector3 size, Vector3 pos, Color c, Vector3 rot = default, float emit = 0) => Prim(CubeMesh(), p, pos, size, Mat(c, emit), rot);
    public static GameObject Box(Transform p, Vector3 size, Vector3 pos, Material m, Vector3 rot = default) => Prim(CubeMesh(), p, pos, size, m, rot);
    public static GameObject Sphere(Transform p, float r, Vector3 pos, Color c, float emit = 0) => Prim(SphereMesh(), p, pos, Vector3.one * r * 2, Mat(c, emit), Vector3.zero);
    public static GameObject Cyl(Transform p, float r, float h, Vector3 pos, Color c, float emit = 0) => Prim(CylMesh(), p, pos, new Vector3(r * 2, h, r * 2), Mat(c, emit), Vector3.zero);

    public static GameObject MeshObj(Transform p, MB mb, string name = "Mesh", bool collide = false)
    {
        var g = new GameObject(name);
        g.transform.SetParent(p, false);
        var mesh = mb.Commit(out var ms);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = ms;
        r.shadowCastingMode = ms.Length > 0 ? Cast(ms[0]) : UnityEngine.Rendering.ShadowCastingMode.Off;
        if (collide) g.AddComponent<MeshCollider>().sharedMesh = mesh;
        return g;
    }

    public static Light PointLight(Transform p, Vector3 pos, Color c, float intensity, float range, bool shadows = false, float halo = 1)
    {
        var g = new GameObject("Light");
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None; if (range >= 7) LightShade.all.Add(l);
        if (halo > 0) HaloFx.Make(g.transform, Vector3.zero, c, Mathf.Clamp(range * 0.21f, 0.7f, 2.8f) * halo, 0.42f, l);
        return l;
    }

    public static Bounds RenderBounds(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    public static void NoShadows(GameObject g) { foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

    // eşyanın 34x34 resminden kalınlıklı piksel model
    static readonly Dictionary<string, Mesh> iconMesh = new();
    public static GameObject IconModel(string id)
    {
        var t = Resources.Load<Texture2D>("UI/Icons/" + id); if (!t) return null;
        if (!iconMesh.TryGetValue(id, out var me) || !me)
        {
            int W = t.width, H = t.height; var px = t.GetPixels(); bool On(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && px[y * W + x].a > 0.5f; var mb = new MB(); mb.texel = 1; float s = 1f / W, z = 0.045f;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    if (!On(x, y)) continue; var c = px[y * W + x]; float a = x * s - 0.5f, b = y * s - 0.5f, a1 = a + s, b1 = b + s; Vector3 P(float i, float j, float k) => new(i, j, k);
                    mb.Quad(P(a, b, -z), P(a1, b, -z), P(a1, b1, -z), P(a, b1, -z), c, null); mb.Quad(P(a1, b, z), P(a, b, z), P(a, b1, z), P(a1, b1, z), c, null); var e = c * 0.7f; e.a = 1;
                    if (!On(x - 1, y)) mb.Quad(P(a, b, z), P(a, b, -z), P(a, b1, -z), P(a, b1, z), e, null); if (!On(x + 1, y)) mb.Quad(P(a1, b, -z), P(a1, b, z), P(a1, b1, z), P(a1, b1, -z), e, null);
                    if (!On(x, y + 1)) mb.Quad(P(a, b1, -z), P(a1, b1, -z), P(a1, b1, z), P(a, b1, z), e, null); if (!On(x, y - 1)) mb.Quad(P(a, b, z), P(a1, b, z), P(a1, b, -z), P(a, b, -z), e, null);
                }
            iconMesh[id] = me = mb.CommitSingle();
        }
        var g = new GameObject("Icon3D"); g.AddComponent<MeshFilter>().sharedMesh = me; g.AddComponent<MeshRenderer>().sharedMaterial = Mat(Color.white, 0, true); return g;
    }

    static Material textMat;
    public static Material TextMat()
    {
        if (textMat) return textMat;
        textMat = new Material(Resources.Load<Shader>("Shaders/WorldText")) { mainTexture = fontSC.material.mainTexture };
        Font.textureRebuilt += f => { if (f == fontSC && textMat) textMat.mainTexture = f.material.mainTexture; };
        return textMat;
    }

    // ahşaba boyanmış yazı (kameraya dönmez)
    public static TextMesh Painted(Transform p, string text, Vector3 pos, Vector3 rot, Color c, float size)
    {
        var t = Label(p, text, pos, c, size, 48);
        Object.DestroyImmediate(t.GetComponent<Billboard>()); t.transform.localEulerAngles = rot;
        return t;
    }

    public static TextMesh Label(Transform p, string text, Vector3 pos, Color c, float size = 0.05f, int fontSize = 64)
    {
        var g = new GameObject("Label");
        if (p) g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        var t = g.AddComponent<TextMesh>();
        t.text = text; t.font = fontSC; t.fontSize = fontSize; t.characterSize = size;
        t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.color = c;
        g.GetComponent<MeshRenderer>().sharedMaterial = TextMat();
        g.AddComponent<Billboard>();
        return t;
    }

    public static void AnimateCreature(GameObject root, string kind, float phase, float move, float attack)
    {
        if (root.TryGetComponent<BeastRig>(out var br)) { br.Pose(phase, move, attack); return; }
        var body = root.transform.Find("Body");
        if (body == null) return;
        int n = kind == "crawler" ? 6 : 4;
        for (int i = 0; i < n; i++)
        {
            var leg = body.Find("Leg" + i);
            if (leg == null) continue;
            float off = Mathf.PI * ((i + i / 2) % 2);
            if (kind == "crawler") leg.localRotation = Quaternion.Euler(0, Mathf.Sin(phase * 1.5f + off) * 28 * move, 0);
            else leg.localRotation = Quaternion.Euler(Mathf.Sin(phase + off) * 40 * move, 0, 0);
        }
        body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(phase)) * 0.05f * move, attack >= 0 ? Mathf.Sin(attack * Mathf.PI) * 0.3f : 0);
        body.localRotation = Quaternion.Euler(attack >= 0 ? Mathf.Sin(attack * Mathf.PI) * 20 : 0, 0, 0);
    }

    // ---------------------------------------------------------------- silahlar (kabza yerel orijinde, uç +Y)
    public static GameObject Weapon(string kind, bool glow = false)
    {
        if (PackName(kind) != null) { var pw = new GameObject("Weapon-" + kind); var pm = PackWeapon(kind, glow).transform; pm.SetParent(pw.transform, false); pm.localScale = Vector3.one * 0.44f; pm.localRotation = PackGrip(kind); return pw; }
        var w = new GameObject("Weapon-" + kind);
        var t = w.transform;
        var steel = new Color(0.79f, 0.8f, 0.82f);
        var wood = new Color(0.42f, 0.29f, 0.16f);
        var grip = new Color(0.23f, 0.15f, 0.09f);
        switch (kind)
        {
            case "sword":
                Box(t, new Vector3(0.04f, 0.2f, 0.04f), new Vector3(0, -0.02f, 0), grip);
                Box(t, new Vector3(0.22f, 0.04f, 0.05f), new Vector3(0, 0.09f, 0), new Color(0.69f, 0.54f, 0.23f));
                Box(t, new Vector3(0.05f, 0.05f, 0.05f), new Vector3(0, -0.13f, 0), new Color(0.69f, 0.54f, 0.23f));
                Box(t, new Vector3(0.06f, 0.8f, 0.014f), new Vector3(0, 0.5f, 0), glow ? new Color(0.55f, 0.3f, 1f) : steel, default, glow ? 1.2f : 0);
                Box(t, new Vector3(0.018f, 0.72f, 0.02f), new Vector3(0, 0.47f, 0), glow ? new Color(0.8f, 0.6f, 1f) : K(steel, 0.68f), default, glow ? 1.2f : 0);
                Box(t, new Vector3(0.042f, 0.042f, 0.013f), new Vector3(0, 0.9f, 0), glow ? new Color(0.55f, 0.3f, 1f) : steel, new Vector3(0, 0, 45), glow ? 1.2f : 0);
                break;
            case "dagger":
                Box(t, new Vector3(0.035f, 0.13f, 0.035f), Vector3.zero, grip);
                Box(t, new Vector3(0.12f, 0.03f, 0.04f), new Vector3(0, 0.07f, 0), new Color(0.54f, 0.42f, 0.23f));
                Box(t, new Vector3(0.045f, 0.36f, 0.012f), new Vector3(0, 0.26f, 0), steel);
                break;
            case "mace":
                Box(t, new Vector3(0.045f, 0.6f, 0.045f), new Vector3(0, 0.2f, 0), wood);
                Box(t, new Vector3(0.16f, 0.18f, 0.16f), new Vector3(0, 0.55f, 0), new Color(0.48f, 0.49f, 0.51f));
                Box(t, new Vector3(0.22f, 0.06f, 0.06f), new Vector3(0, 0.55f, 0), new Color(0.42f, 0.43f, 0.45f));
                break;
            case "axe":
                Box(t, new Vector3(0.05f, 0.8f, 0.05f), new Vector3(0, 0.3f, 0), wood);
                Box(t, new Vector3(0.3f, 0.22f, 0.03f), new Vector3(0.12f, 0.6f, 0), steel);
                break;
            case "staff":
                Box(t, new Vector3(0.05f, 1.5f, 0.05f), new Vector3(0, 0.4f, 0), wood);
                Sphere(t, 0.07f, new Vector3(0, 1.18f, 0), new Color(0.4f, 0.6f, 1f), 0.6f);
                break;
            case "bow":
                for (int i = 0; i < 11; i++)
                {
                    float k = (i - 5) / 5f, th = 0.04f - Mathf.Abs(k) * 0.016f;
                    Box(t, new Vector3(th * 0.8f, 0.125f, th), new Vector3(0, k * 0.55f, 0.2f * (1 - k * k)), i == 5 ? grip : K(wood, 1.15f - Mathf.Abs(k) * 0.25f), new Vector3(-Mathf.Atan(0.727f * k) * Mathf.Rad2Deg, 0, 0));
                }
                Box(t, new Vector3(0.006f, 1.12f, 0.006f), Vector3.zero, new Color(0.85f, 0.83f, 0.75f));
                Box(t, new Vector3(0.05f, 0.16f, 0.055f), new Vector3(0, 0, 0.2f), grip);
                break;
            case "shield":
                Box(t, new Vector3(0.46f, 0.56f, 0.05f), Vector3.zero, new Color(0.35f, 0.23f, 0.13f));
                Box(t, new Vector3(0.5f, 0.05f, 0.06f), new Vector3(0, 0.25f, 0), new Color(0.54f, 0.55f, 0.57f));
                Box(t, new Vector3(0.5f, 0.05f, 0.06f), new Vector3(0, -0.25f, 0), new Color(0.54f, 0.55f, 0.57f));
                Box(t, new Vector3(0.12f, 0.12f, 0.06f), new Vector3(0, 0, 0.03f), new Color(0.69f, 0.54f, 0.23f));
                break;
        }
        return Combine(w);
    }
}

public class Billboard : MonoBehaviour
{
    void LateUpdate()
    {
        var c = Camera.main;
        if (c) transform.rotation = Quaternion.LookRotation(transform.position - c.transform.position);
    }
}

// =====================================================================
// Birleşik mesh kurucu: köşe renkli + dokulu parçaları malzemeye göre alt mesh'lerde toplar.
// UV'ler dünya ölçüsündedir (texel metre = 1 doku tekrarı); pikselli dokular her yüzeyde aynı boyda durur.
// =====================================================================
public class MB
{
    class Sub { public Material m; public List<int> tris = new(); }
    readonly List<Vector3> v = new(), n = new();
    readonly List<Color> c = new();
    readonly List<Vector2> uv = new();
    readonly Dictionary<Material, Sub> subs = new();
    readonly Material defMat;
    public float texel = 2f;

    public MB(Material def = null) { defMat = def; }
    public int Count => v.Count;

    List<int> Tris(Material m)
    {
        m ??= defMat ?? Gfx.Mat(Color.white, 0, true);
        if (!subs.TryGetValue(m, out var s)) { s = new Sub { m = m }; subs[m] = s; }
        return s.tris;
    }

    static float Asp(Material m) => m != null && Gfx.aspect.TryGetValue(m, out var a) ? a : 1f;
    // dokusuz ve kumaş malzemede renk sRGB verilir; dokulu yüzeylerde çarpandır
    static bool Asp2(Material m) => m != null && Gfx.aspect.ContainsKey(m) && !(Gfx.clothMat != null && ReferenceEquals(m, Gfx.clothMat));
    static Color A1(Color c) { c.a = 1; return c; }

    public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color col, Material m, float tx = -1)
    {
        float te = tx > 0 ? tx : texel;
        var nr = Vector3.Cross(d - a, b - a).normalized;
        float w = (b - a).magnitude / te, h = (d - a).magnitude / te / Asp(m);
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
        col = A1(Asp2(m) ? col : col.linear);
        for (int k = 0; k < 4; k++) { n.Add(nr); c.Add(col); }
        uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(w, 0)); uv.Add(new Vector2(w, h)); uv.Add(new Vector2(0, h));
        var t = Tris(m);
        t.Add(i); t.Add(i + 3); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 1);
    }

    // açık UV'li dörtgen (alt bölünmüş yüzeyler için)
    public void QuadUV(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color col, Material m, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        var nr = Vector3.Cross(d - a, b - a).normalized;
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
        col = A1(col);
        for (int k = 0; k < 4; k++) { n.Add(nr); c.Add(col); }
        uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
        var t = Tris(m);
        t.Add(i); t.Add(i + 3); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 1);
    }

    // dörtgeni nu x nv parçaya böler; köşe başına ışık daha yumuşak düşer. UV sürekli (texel ölçeğinde).
    public void Grid(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, int nu, int nv, Color col, Material m, float tx = -1)
    {
        float te = tx > 0 ? tx : texel;
        float W = (b - a).magnitude / te, H = (d - a).magnitude / te / Asp(m);
        Vector3 P(float u, float w) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, cc, u), w);
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
            {
                float u0 = i / (float)nu, u1 = (i + 1f) / nu, w0 = j / (float)nv, w1 = (j + 1f) / nv;
                QuadUV(P(u0, w0), P(u1, w0), P(u1, w1), P(u0, w1), col, m, new Vector2(u0 * W, w0 * H), new Vector2(u1 * W, w0 * H), new Vector2(u1 * W, w1 * H), new Vector2(u0 * W, w1 * H));
            }
    }

    public void Tri(Vector3 a, Vector3 b, Vector3 cc, Color col, Material m)
    {
        var nr = Vector3.Cross(cc - a, b - a).normalized;
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(cc);
        col = A1(col);
        for (int k = 0; k < 3; k++) { n.Add(nr); c.Add(col); }
        uv.Add(new Vector2(0, 0)); uv.Add(new Vector2((b - a).magnitude / texel, 0)); uv.Add(new Vector2((cc - a).magnitude / texel * 0.5f, (cc - a).magnitude / texel));
        var t = Tris(m);
        t.Add(i); t.Add(i + 2); t.Add(i + 1);
    }

    // merkez p, boyut s, dönüş q. Yüzler dışa bakar (saat yönünde sarım, Unity ön yüzü).
    public void Box(Vector3 p, Vector3 s, Color col, Material m, Quaternion? q = null, float tx = -1)
    {
        var r = q ?? Quaternion.identity;
        var h = s * 0.5f;
        Vector3 P(float x, float y, float z) => p + r * new Vector3(h.x * x, h.y * y, h.z * z);
        Vector3 v000 = P(-1, -1, -1), v100 = P(1, -1, -1), v010 = P(-1, 1, -1), v110 = P(1, 1, -1),
                v001 = P(-1, -1, 1), v101 = P(1, -1, 1), v011 = P(-1, 1, 1), v111 = P(1, 1, 1);
        Quad(v010, v110, v111, v011, col, m, tx);          // üst  (+Y)
        Quad(v001, v101, v100, v000, col * 0.75f, m, tx);  // alt  (-Y)
        Quad(v101, v001, v011, v111, col, m, tx);          // ön   (+Z)
        Quad(v000, v100, v110, v010, col * 0.92f, m, tx);  // arka (-Z)
        Quad(v100, v101, v111, v110, col * 0.96f, m, tx);  // sağ  (+X)
        Quad(v001, v000, v010, v011, col * 0.9f, m, tx);   // sol  (-X)
    }

    public void Cyl(Vector3 p, float rb, float rt, float h, Color col, Material m, int sides = 6)
    {
        for (int i = 0; i < sides; i++)
        {
            float a0 = Mathf.PI * 2 * i / sides, a1 = Mathf.PI * 2 * (i + 1) / sides;
            var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
            var col2 = i % 2 == 0 ? col : col * 0.93f;
            Quad(p + d0 * rb, p + d1 * rb, p + d1 * rt + Vector3.up * h, p + d0 * rt + Vector3.up * h, col2, m);
            if (rt > 0.001f) Tri(p + Vector3.up * h, p + d0 * rt + Vector3.up * h, p + d1 * rt + Vector3.up * h, col, m);
        }
    }

    // iki nokta arasında koni parçası (damar, kök, boru)
    public void Tube(Vector3 a, Vector3 b, float ra, float rb, Color col, Material m, int sides = 6)
    {
        var ax = (b - a).normalized; var u = Vector3.Cross(ax, Mathf.Abs(ax.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var w = Vector3.Cross(u, ax);
        for (int i = 0; i < sides; i++) { float a0 = Mathf.PI * 2 * i / sides, a1 = Mathf.PI * 2 * (i + 1) / sides; Vector3 d0 = u * Mathf.Cos(a0) + w * Mathf.Sin(a0), d1 = u * Mathf.Cos(a1) + w * Mathf.Sin(a1); Quad(a + d0 * ra, a + d1 * ra, b + d1 * rb, b + d0 * rb, col, m); }
    }

    // düzgün yüzlü kaya: gürültüyle yontulmuş yumru, altı koyu
    public void Boulder(Vector3 p, Vector3 r, Color col, Material m, System.Random rng, int U = 12, int V = 8)
    {
        float s = (float)rng.NextDouble() * 50; Vector3 P(int i, int j)
        {
            float a = Mathf.PI * 2 * (i % U) / U, b = Mathf.PI * j / V; var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
            float k = 0.62f + (Mathf.PerlinNoise(d.x * 1.3f + s, d.y * 1.3f + d.z * 1.1f + s) * 0.75f + Mathf.PerlinNoise(d.z * 2.9f + s + 7, d.x * 2.7f - d.y * 2.2f + s) * 0.35f) * 0.72f; d.y = Mathf.Clamp(d.y * 1.15f, -0.82f, 0.86f); return p + Vector3.Scale(d, r) * k;
        }
        for (int j = 0; j < V; j++) for (int i = 0; i < U; i++) { Vector3 a = P(i, j + 1), b = P(i + 1, j + 1), c = P(i + 1, j), d = P(i, j); var k = col * Mathf.Lerp(1, 0.66f, j / (float)V); if (j == 0) Tri(a, b, c, k, m); else if (j == V - 1) Tri(b, c, d, k, m); else Quad(a, b, c, d, k, m); }
    }

    // yuvarlak kaya: 3 halka + tepe, düzensiz yarıçap; altı koyu
    public void Rock(Vector3 p, float r, Color col, Material m, System.Random rng)
    {
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        const int S = 7; float[] ry = { -0.6f, 0.0f, 0.42f }, rr = { 0.95f, 1.0f, 0.62f };
        float sx = R(0.85f, 1.2f), sz = R(0.8f, 1.1f), ph = R(0, 6);
        var pt = new Vector3[3, S];
        for (int k = 0; k < 3; k++) for (int i = 0; i < S; i++)
            {
                float a = ph + (i + k * 0.35f) * Mathf.PI * 2 / S, q = rr[k] * R(0.82f, 1.14f) * r;
                pt[k, i] = p + new Vector3(Mathf.Cos(a) * q * sx, (ry[k] + (k == 0 ? 0 : R(-0.12f, 0.14f))) * r, Mathf.Sin(a) * q * sz);
            }
        var top = p + new Vector3(R(-0.2f, 0.2f), R(0.6f, 0.78f), R(-0.2f, 0.2f)) * r;
        float sh0 = 0.62f, sh1 = 0.86f;
        for (int i = 0; i < S; i++)
        {
            int n2 = (i + 1) % S;
            Quad(pt[0, i], pt[0, n2], pt[1, n2], pt[1, i], col * sh0 * R(0.94f, 1.06f), m);
            Quad(pt[1, i], pt[1, n2], pt[2, n2], pt[2, i], col * sh1 * R(0.94f, 1.06f), m);
            Tri(top, pt[2, i], pt[2, n2], col * R(0.96f, 1.08f), m);
        }
    }

    readonly List<Vector2> off = new();
    public void Tree(Trees.Kind k, Vector3 p, float rot, float H, Color tint, bool near = false)
    {
        float cs = Mathf.Cos(rot) * H, sn = Mathf.Sin(rot) * H; var root = new Vector2(p.x, p.z);
        bool uo = !near || off.Count > 0; if (uo) while (off.Count < v.Count) off.Add(Vector2.zero);
        foreach (var s in k.subs)
        {
            int b = v.Count; var t = Tris(near ? s.near : s.mat);
            for (int i = 0; i < s.v.Length; i++)
            {
                var q = s.v[i]; var m = s.n[i];
                v.Add(new Vector3(p.x + q.x * cs + q.z * sn, p.y + q.y * H, p.z - q.x * sn + q.z * cs));
                n.Add(new Vector3(m.x * cs + m.z * sn, m.y * H, -m.x * sn + m.z * cs) / H);
                c.Add(A1(s.c[i] * tint)); uv.Add(s.uv[i]); if (uo) off.Add(root);
            }
            foreach (var i in s.idx) t.Add(b + i);
        }
    }

    // kameraya dönen sprite (Daggerfall usulü): yatay kayma TEXCOORD1'de, shader döndürür
    public void Sprite(Vector3 p, float w, float h, Material m, Color tint, float baseDark = 0.65f)
    {
        while (off.Count < v.Count) off.Add(Vector2.zero);
        int i = v.Count; tint = A1(tint); var low = A1(tint * baseDark);
        for (int q = 0; q < 4; q++)
        {
            bool r = q == 1 || q == 2, t2 = q > 1;
            v.Add(t2 ? p + Vector3.up * h : p); n.Add(Vector3.up); c.Add(t2 ? tint : low); uv.Add(new Vector2(r ? 1 : 0, t2 ? 1 : 0)); off.Add(new Vector2(r ? w / 2 : -w / 2, 0));
        }
        var t = Tris(m);
        t.Add(i); t.Add(i + 3); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 1);
    }

    // çapraz dörtgen sprite (ağaç, çalı): alfa kesmeli doku
    public void Cross(Vector3 p, float w, float h, Material m, float rotDeg, Color tint, int planes = 2, float baseDark = 0.62f)
    {
        tint = A1(tint); var low = A1(tint * baseDark);
        for (int k = 0; k < planes; k++)
        {
            var dir = Quaternion.Euler(0, rotDeg + k * 90, 0) * Vector3.right * (w * 0.5f);
            int i = v.Count;
            v.Add(p - dir); v.Add(p + dir); v.Add(p + dir + Vector3.up * h); v.Add(p - dir + Vector3.up * h);
            for (int q = 0; q < 4; q++) { n.Add(Vector3.up); c.Add(q < 2 ? low : tint); }
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            var t = Tris(m);
            t.Add(i); t.Add(i + 3); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 1);
        }
    }

    public Mesh Commit(out Material[] materials)
    {
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, uv);
        mesh.subMeshCount = subs.Count;
        materials = new Material[subs.Count];
        int k = 0;
        foreach (var s in subs.Values) { mesh.SetTriangles(s.tris, k, false); materials[k] = s.m; k++; }
        mesh.RecalculateBounds();
        if (off.Count > 0) { while (off.Count < v.Count) off.Add(Vector2.zero); mesh.SetUVs(1, off); var bb = mesh.bounds; bb.Expand(12); mesh.bounds = bb; }
        return mesh;
    }

    public Mesh CommitSingle()
    {
        var mesh = new Mesh();
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, uv);
        var all = new List<int>();
        foreach (var s in subs.Values) all.AddRange(s.tris);
        mesh.SetTriangles(all, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
