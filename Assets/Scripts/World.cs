using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Açık dünya: sonsuz işlemsel arazi parçaları (karo mesh, Daggerfall usulü), orman, göller, gök, yollar ve yerleşimler.
public partial class World : MonoBehaviour
{
    const float CH = 128f;      // parça boyu (m)
    static int VIEW => Cfg.view;         // görüş halkası (parça)
    public const float WATER_Y = -9f;

    public static readonly Vector3 ABYSS = Vector3.zero;
    public static readonly Vector3 DUNMERE = new(40, 0, 380);
    public static readonly Vector3 VARNHOLD = new(620, 0, -140);
    public static readonly Vector3 TOWER = new(-380, 0, -480);
    public static readonly Vector3 CAMP = new(330, 0, 260);
    public static readonly Vector3 SHRINE = new(230, 0, 60);

    class Flat { public Vector2 c; public float r, h; }
    class Seg { public Vector2 a, b; public float w; }
    public class Poi { public string id, name, kind; public Vector3 pos; public bool built; public Transform node; }
    class Chunk { public ChunkData data; public GameObject grass, trees; public System.Threading.Tasks.Task<MB> grassTask, treeTask; public GameObject go; public Mesh mesh, vegMesh; public bool coll, ground; public List<(Vector3 p, float r)> trunks; }
    readonly List<GameObject> statics = new();
    readonly List<Flat> yards = new();

    readonly List<Flat> flats = new();
    public readonly List<List<Vector2>> roads = new();
    readonly List<Seg> segs = new();
    readonly Dictionary<Vector2Int, Chunk> chunks = new();
    readonly List<Vector2Int> queue = new();
    public readonly Dictionary<string, Poi> pois = new();
    public readonly Dictionary<string, Npc> npcs = new();
    readonly List<Light> nightLights = new();
    readonly List<GameObject> nightGlows = new();
    readonly List<Light> fires = new();
    public bool freeRoam;
    Light sun, moon;
    Material starMat, cloudMat, rockMat, groundMat;
    Material[] spriteMats, grassMats; Material[] ridgeMats;
    Transform skyDome, water, sunDisc, moonDisc, sunHalo; MeshRenderer sunHaloR; MaterialPropertyBlock haloPb;
    public Vector3 sunDir = Vector3.up; public float sunRays; public Color sunCol = Color.white;
    Mesh domeMesh; Color[] domeCols; readonly List<float> domeT = new();

    public Vector3 DunmereRoot => pois["dunmere"].node ? pois["dunmere"].node.position : Ground(DUNMERE);
    public Transform DunmereTransform => pois["dunmere"].node;
    public bool DunmereBuilt => pois["dunmere"].built;

    public static World Create()
    {
        var g = new GameObject("World");
        var w = g.AddComponent<World>();
        w.Init();
        return w;
    }

    // ================================================================= gürültü
    static float Fbm(float x, float z, int oct)
    {
        float a = 1, f = 1, s = 0, n = 0;
        for (int i = 0; i < oct; i++) { s += (Mathf.PerlinNoise(x * f + 31.7f * i + 1000, z * f + 17.3f * i + 1000) * 2 - 1) * a; n += a; a *= 0.5f; f *= 2.03f; }
        return s / n;
    }

    public float RawHeight(float x, float z)
    {
        float h = Fbm(x * 0.0022f, z * 0.0022f, 4) * 40f;
        float r = 1f - Mathf.Abs(Fbm(x * 0.0008f + 73, z * 0.0008f - 41, 3) * 2.2f);
        h += Mathf.Max(0, r - 0.82f) * 260f;
        h += Fbm(x * 0.03f, z * 0.03f, 1) * 0.8f;
        float da = new Vector2(x, z).magnitude;
        if (da < 120) h -= (1 - da / 120f) * 6f;
        return h;
    }

    public float Height(float x, float z) => Height(x, z, segs);
    float Height(float x, float z, List<Seg> segList)
    {
        float h = RawHeight(x, z);
        var p = new Vector2(x, z);
        // yol yatağı: geniş omuzla yumuşak yarma; sonra yerleşim düzlükleri
        float rd = RoadDist(x, z, segList);
        if (rd < 22) { float sm = Mathf.Max(Fbm(x * 0.0022f, z * 0.0022f, 4) * 34f, WATER_Y + 1.6f); h = Mathf.Lerp(h, sm, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(22, 2f, rd)) * 0.92f); }
        foreach (var f in flats)
        {
            float d = Vector2.Distance(p, f.c);
            if (d < f.r) h = Mathf.Lerp(h, f.h, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(f.r, f.r * 0.55f, d)));
        }
        return h;
    }

    float RoadDist(float x, float z, List<Seg> list)
    {
        var p = new Vector2(x, z); float best = 9999;
        foreach (var s in list)
        {
            var ab = s.b - s.a;
            float t = Mathf.Clamp01(Vector2.Dot(p - s.a, ab) / ab.sqrMagnitude);
            float d = Vector2.Distance(p, s.a + ab * t) - s.w;
            if (d < best) best = d;
        }
        return best;
    }

    public Vector3 Ground(Vector3 p) => new(p.x, Height(p.x, p.z), p.z);

    // ================================================================= kurulum
    void Init()
    {
        void Fl(Vector3 c, float r, float off = 0) => flats.Add(new Flat { c = new Vector2(c.x, c.z), r = r, h = Mathf.Max(RawHeight(c.x, c.z), WATER_Y + 3) + off });
        Fl(ABYSS, 30, -1); Fl(DUNMERE, 105); Fl(VARNHOLD, 110); Fl(TOWER, 46); Fl(CAMP, 38); Fl(SHRINE, 24);
        Vector3[] ruins = { new(-220, 0, 120), new(150, 0, -560), new(-650, 0, 250), new(900, 0, 420) };
        foreach (var r in ruins) Fl(r, 22);
        yards.Add(new Flat { c = new Vector2(DUNMERE.x, DUNMERE.z + 2), r = 34 }); yards.Add(new Flat { c = new Vector2(VARNHOLD.x, VARNHOLD.z), r = 46 }); yards.Add(new Flat { c = new Vector2(CAMP.x, CAMP.z), r = 17 }); yards.Add(new Flat { c = new Vector2(TOWER.x, TOWER.z), r = 18 });
        var rnd = new System.Random(99);
        void Road(float w, params Vector2[] pts)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                var a = pts[i]; var b = pts[i + 1];
                int n = (int)(Vector2.Distance(a, b) / 25) + 1;
                var perp = new Vector2(-(b - a).normalized.y, (b - a).normalized.x);
                for (int k = 0; k < n; k++) { float f = (float)k / n; float wob = k > 0 ? Mathf.Sin(f * Mathf.PI) * (float)(rnd.NextDouble() * 16 - 8) : 0; o.Add(Vector2.Lerp(a, b, f) + perp * wob); }
            }
            o.Add(pts[^1]);
            roads.Add(o);
            for (int i = 0; i < o.Count - 1; i++) segs.Add(new Seg { a = o[i], b = o[i + 1], w = w });
        }
        Road(0.8f, new(0, 20), new(-25, 150), new(25, 300), new(40, 350));
        Road(2.2f, new(40, 380), new(120, 250), new(230, 60));
        Road(2.2f, new(230, 60), new(420, -60), new(575, -140), new(620, -140));
        Road(1.8f, new(230, 60), new(60, -200), new(-150, -380), new(-360, -470));
        Road(2.0f, new(40, 380), new(10, 600), new(-40, 1100));
        Road(2.2f, new(620, -140), new(900, -260), new(1400, -300));
        Road(1.0f, new(230, 60), new(330, 240));
        P("abyss", ABYSS, "Kara Çukur (Uçurumun Ağzı)", "abyss");
        P("dunmere", DUNMERE, "Kültepe Köyü", "village");
        P("varnhold", VARNHOLD, "Halden Geçidi", "town");
        P("tower", TOWER, "Eski Gözcü Kulesi", "tower");
        P("camp", CAMP, "Haydut Kampı", "camp");
        P("shrine", SHRINE, "Yol Ayrımı Sunağı", "shrine");
        P("ruin1", ruins[0], "Yıkık Mabet", "ruin");
        P("ruin2", ruins[1], "Sisli Harabeler", "ruin");
        P("ruin3", ruins[2], "Unutulmuş Mezarlık", "ruin");
        P("ruin4", ruins[3], "Taçsız Sütunlar", "ruin");
        SetupTerrainAssets();
        SetupSky();
        SetupWater();
        // yerleşimlerin modelleri yüklenirken hazırlanır, yolda takılma olmaz
        foreach (var r in new[] { "props", "tavern", "craft", "build", "weapons", "male", "female", "monk" }) { var rd = RigData.Load(r); if (r is "props" or "tavern" or "craft") foreach (var pt in rd.parts.Values) RigData.Mats(pt, Color.white); }
        foreach (var dn in new[] { "survival/fence-fortified", "castle/tower-square", "town/lantern", "town/stall-red", "town/stall-green", "town/fence", "town/fountain-square", "town/fountain-round", "nature/plant_bushSmall", "nature/tent_detailedOpen", "survival/tent", "graveyard/stone-wall", "graveyard/stone-wall-damaged" }) Destroy(Deco.Build(dn));
    }

    void P(string id, Vector3 p, string name, string kind) => pois[id] = new Poi { id = id, pos = p, name = name, kind = kind };

    void SetupTerrainAssets()
    {
        groundMat = new Material(Resources.Load<Material>("Mats/PS1Terrain"));
        groundMat.SetTexture("_Grass", Gfx.Tex("grass")); groundMat.SetTexture("_Dirt", Gfx.Tex("dirt"));
        groundMat.SetTexture("_Rock", Gfx.Tex("wall_rock")); groundMat.SetTexture("_Sand", Gfx.Tex("sand")); groundMat.SetTexture("_Forest", Gfx.Tex("forest")); groundMat.SetTexture("_Snow", Gfx.Tex("snow")); groundMat.SetTexture("_Cobble", Gfx.Tex("cobble"));
        Material S(string tex, Color c) { var m = new Material(Gfx.MatTex(Gfx.Tex(tex), c, 0, true, 0.45f)); m.SetFloat("_Affine", 0); m.SetFloat("_Billboard", 1); return m; }
        Material F(string tex, Color c) { var m = S(tex, c); m.SetFloat("_Sway", 0.09f); m.SetFloat("_Far", Cfg.Get("grassd")); return m; }
        grassMats = new[] { F("tuft", new Color(0.92f, 1.0f, 0.82f)), F("grass_tall", new Color(0.95f, 1.0f, 0.85f)), F("fern", new Color(0.62f, 0.5f, 0.5f)), F("fl_pink", Color.white), F("fl_red", Color.white), F("fl_white", new Color(0.95f, 0.92f, 0.85f)), F("fl_purple", Color.white), F("fl_yellow", Color.white), F("tuft", new Color(1.35f, 1.15f, 0.8f)) };
        spriteMats = new[] { S("fir", new Color(0.8f, 0.92f, 0.88f)), S("wide-tree", new Color(0.78f, 1.12f, 0.95f)), S("pear-tree", new Color(0.85f, 1.1f, 0.95f)), S("red-tree", new Color(1.25f, 1.0f, 0.9f)), S("tree_dead", new Color(1.3f, 1.25f, 1.2f)),
            S("thorn-bush", new Color(0.85f, 1.1f, 0.95f)), S("berry-bush", new Color(1.4f, 1.6f, 1.4f)), S("thick-leafes", new Color(1.2f, 1.4f, 1.2f)), S("tuft", new Color(1.35f, 1.1f, 0.95f)), S("tuft", new Color(1.0f, 1.0f, 0.9f)) };
        rockMat = Gfx.DM("wall_rock", Color.white);
        Trees.Ensure();
    }

    static Material NoFog(Material m) { m = new Material(m); m.SetFloat("_NoFog", 1); return m; }

    void SetupSky()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        var sg = new GameObject("Sun"); sg.transform.SetParent(transform);
        sun = sg.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.95f;
        RenderSettings.sun = sun;
        var mg = new GameObject("Moon"); mg.transform.SetParent(transform);
        moon = mg.AddComponent<Light>(); moon.type = LightType.Directional; moon.color = new Color(0.55f, 0.65f, 1f); moon.shadows = LightShadows.None;
        if (Camera.main) Camera.main.clearFlags = CameraClearFlags.SolidColor;
        // gök kubbesi: köşe renkli yarım küre (ufuk = sis rengi, tepe = gök rengi)
        var dome = new GameObject("SkyDome"); dome.transform.SetParent(transform);
        var mesh = new Mesh();
        var vs = new List<Vector3>(); var ts = new List<int>(); domeT.Clear();
        int seg = 16, rings = 8; float R = 700;
        for (int r = 0; r <= rings; r++)
        {
            float el = Mathf.Lerp(-0.25f, Mathf.PI / 2, r / (float)rings);
            for (int s = 0; s <= seg; s++)
            {
                float az = s / (float)seg * Mathf.PI * 2;
                vs.Add(new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az)) * R);
                domeT.Add(Mathf.Clamp01(Mathf.Sin(el)));
            }
        }
        for (int r = 0; r < rings; r++) for (int s = 0; s < seg; s++)
            {
                int a = r * (seg + 1) + s, b = a + 1, c = a + seg + 1, d = c + 1;
                ts.AddRange(new[] { a, b, d, a, d, c }); // içeriden görünür
            }
        mesh.SetVertices(vs); mesh.SetTriangles(ts, 0);
        domeCols = new Color[vs.Count];
        mesh.colors = domeCols;
        dome.AddComponent<MeshFilter>().sharedMesh = mesh;
        var dm = NoFog(Gfx.MatTex(null, Color.white, 0, true, 0, true));
        dm.SetFloat("_ZWrite", 0); dm.renderQueue = 1000; dm.SetFloat("_Cull", 0);
        var mr = dome.AddComponent<MeshRenderer>(); mr.sharedMaterial = dm; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        domeMesh = mesh; skyDome = dome.transform;
        // bulutlar: başın üstünde kayan pikselli örtü, ufka doğru solar
        cloudMat = new Material(Resources.Load<Shader>("Shaders/Clouds")) { renderQueue = 1003 };
        var cmesh = new Mesh(); var cv = new List<Vector3>(); var cc = new List<Color>(); var cu = new List<Vector2>(); var ct = new List<int>();
        float[] radii = { 0, 120, 260, 450, 680 }; float[] alphas = { 1, 1, 0.85f, 0.45f, 0 };
        for (int r = 0; r < radii.Length; r++) for (int s = 0; s <= 24; s++)
            {
                float az = s / 24f * Mathf.PI * 2; var q = new Vector3(Mathf.Cos(az) * radii[r], 110 - radii[r] * 0.06f, Mathf.Sin(az) * radii[r]);
                cv.Add(q); cc.Add(new Color(1, 1, 1, alphas[r])); cu.Add(new Vector2(q.x, q.z) / 620f);
            }
        for (int r = 0; r < radii.Length - 1; r++) for (int s = 0; s < 24; s++) { int a = r * 25 + s; ct.AddRange(new[] { a, a + 25, a + 26, a, a + 26, a + 1 }); }
        cmesh.SetVertices(cv); cmesh.SetColors(cc); cmesh.SetUVs(0, cu); cmesh.SetTriangles(ct, 0); cmesh.RecalculateNormals();
        var cgo = new GameObject("Clouds"); cgo.transform.SetParent(skyDome, false); cgo.AddComponent<MeshFilter>().sharedMesh = cmesh;
        var cmr = cgo.AddComponent<MeshRenderer>(); cmr.sharedMaterial = cloudMat; cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // ufukta puslu sıradağlar: iki kat siluet, dibi sise karışır
        Material Ridge(int sd, float rad, float lo, float hi, int q)
        {
            var m = NoFog(Gfx.MatTex(null, new Color(0.4f, 0.5f, 0.7f, 0.97f), 0, true, 0, true)); m = new Material(m); m.renderQueue = q; m.SetFloat("_Cull", 0); m.SetFloat("_Affine", 0);
            var mv = new List<Vector3>(); var mc = new List<Color>(); var mt = new List<int>(); const int S = 160;
            for (int s = 0; s <= S; s++)
            {
                float az = s / (float)S * Mathf.PI * 2, u = Mathf.Cos(az), w = Mathf.Sin(az), n = 0, am = 1, fr = 1.7f, tot = 0;
                for (int o = 0; o < 5; o++) { float r0 = Mathf.PerlinNoise(sd * 7.3f + 50 + u * fr, sd * 3.1f + 50 + w * fr); n += (o < 2 ? r0 : 1 - Mathf.Abs(r0 * 2 - 1)) * am; tot += am; am *= 0.48f; fr *= 2.15f; }
                float h = Mathf.Lerp(lo, hi, Mathf.Clamp01((n / tot - 0.32f) * 2.1f));
                foreach (var (f, al) in new[] { (-0.25f, 0f), (0.1f, 0.35f), (0.55f, 0.85f), (1f, 1f) }) { mv.Add(new Vector3(u * rad, h * f, w * rad)); mc.Add(new Color(1, 1, 1, al)); }
                if (s < S) for (int r = 0; r < 3; r++) { int a = s * 4 + r; mt.AddRange(new[] { a, a + 1, a + 5, a, a + 5, a + 4 }); }
            }
            var mm = new Mesh(); mm.SetVertices(mv); mm.SetColors(mc); mm.SetTriangles(mt, 0); mm.RecalculateNormals(); var mg2 = new GameObject("Ridge"); mg2.transform.SetParent(skyDome, false); mg2.AddComponent<MeshFilter>().sharedMesh = mm; var rr2 = mg2.AddComponent<MeshRenderer>(); rr2.sharedMaterial = m; rr2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return m;
        }
        ridgeMats = new[] { Ridge(1, 690, 30, 135, 1004), Ridge(2, 670, 12, 78, 1005) };
        // güneş ve ay
        Transform Disc(Color c, float r)
        {
            var b = Gfx.Blob(skyDome, r); var m = NoFog(Gfx.MatTex(Gfx.Tex("disc"), c, 0, false, 0.5f, true)); m.renderQueue = 1001; m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0);
            b.GetComponent<Renderer>().sharedMaterial = m; return b;
        }
        sunDisc = Disc(new Color(1, 0.95f, 0.72f), 26); moonDisc = Disc(new Color(0.86f, 0.89f, 0.96f), 20);
        var hg = new GameObject("SunHalo"); sunHalo = hg.transform; sunHalo.SetParent(skyDome, false); sunHalo.localScale = Vector3.one * 620;
        hg.AddComponent<MeshFilter>().sharedMesh = HaloFx.Quad(); sunHaloR = hg.AddComponent<MeshRenderer>(); sunHaloR.sharedMaterial = HaloFx.Add(HaloFx.Tex(), 1002); haloPb = new MaterialPropertyBlock();
        // yıldızlar
        var smesh = new Mesh();
        var svs = new List<Vector3>(); var sts = new List<int>();
        var rr = new System.Random(4);
        for (int i = 0; i < 500; i++)
        {
            var d = new Vector3((float)rr.NextDouble() * 2 - 1, (float)rr.NextDouble() * 0.95f + 0.05f, (float)rr.NextDouble() * 2 - 1).normalized * 650;
            float s = (float)(0.7 + rr.NextDouble() * 1.0);
            var right = Vector3.Cross(d, Vector3.up).normalized * s; var up = Vector3.Cross(right, d).normalized * s;
            int b = svs.Count;
            svs.Add(d - right - up); svs.Add(d + right - up); svs.Add(d + right + up); svs.Add(d - right + up);
            sts.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2, b, b + 1, b + 2, b, b + 2, b + 3 });
        }
        smesh.SetVertices(svs); smesh.SetTriangles(sts, 0);
        var sgo = new GameObject("Stars"); sgo.transform.SetParent(skyDome, false);
        sgo.AddComponent<MeshFilter>().sharedMesh = smesh;
        var smr = sgo.AddComponent<MeshRenderer>();
        starMat = NoFog(Gfx.MatTex(null, new Color(1, 1, 1, 0.5f), 0, false, 0, true));
        starMat.renderQueue = 1002;
        smr.sharedMaterial = starMat; smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void SetupWater()
    {
        var wm = new Material(Resources.Load<Shader>("Shaders/Water")) { renderQueue = 2990 };
        var mb = new MB(wm); mb.texel = 5; int n = 24; float s = 64;
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float x0 = (i - n / 2) * s, z0 = (j - n / 2) * s; mb.Quad(new Vector3(x0, 0, z0), new Vector3(x0 + s, 0, z0), new Vector3(x0 + s, 0, z0 + s), new Vector3(x0, 0, z0 + s), Color.white, wm); }
        water = Gfx.MeshObj(transform, mb, "Water").transform;
    }

    readonly List<Vector2Int> keyBuf = new();

    public void SkyNow() => UpdateSky();
    void UpdateSky()
    {
        float h = Game.Hour;
        float a = (h - 6f) / 12f * Mathf.PI;
        var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.35f).normalized;
        float day = Mathf.Clamp01(Mathf.Sin(a) * 2.5f + 0.25f);
        float dusk = Mathf.Clamp01(1 - Mathf.Abs(Mathf.Sin(a)) * 4) * (h > 4.5f && h < 20.5f ? 1 : 0);
        sun.transform.rotation = Quaternion.LookRotation(-dir);
        sun.intensity = Mathf.Clamp01(Mathf.Sin(a) * 7) * 1.75f / Mathf.Max(0.5f, Mathf.Pow(Mathf.Max(0.01f, Mathf.Sin(a)), 0.8f));
        sun.enabled = sun.intensity > 0.01f;
        sun.color = Color.Lerp(new Color(1, 0.9f, 0.72f), new Color(1, 0.5f, 0.24f), dusk);
        var md = -dir; if (md.y < 0.15f) md.y = 0.15f;
        moon.transform.rotation = Quaternion.LookRotation(-md.normalized);
        moon.intensity = (1 - day) * 0.22f; moon.color = new Color(0.5f, 0.45f, 1f);
        var amb = Color.Lerp(new Color(0.042f, 0.034f, 0.1f), new Color(0.185f, 0.215f, 0.3f), day); amb = Color.Lerp(amb, new Color(0.34f, 0.17f, 0.2f), dusk * 0.5f);
        Mood.dark = Mathf.Clamp01(1 - day * 2.4f) * 0.8f; Mood.motes = 0.3f; Mood.mote = new Color(0.75f, 0.9f, 0.35f);
        Shader.SetGlobalColor("_MA_Ambient", amb); Shader.SetGlobalColor("_MA_Ground", Color.Lerp(new Color(0.01f, 0.008f, 0.016f), new Color(0.06f, 0.055f, 0.035f), day)); Shader.SetGlobalVector("_MA_Water", new Vector4(WATER_Y, underwater ? 1 : 0, day * 0.9f, 1));
        RenderSettings.ambientLight = amb;
        var fog = Color.Lerp(new Color(0.024f, 0.014f, 0.06f), new Color(0.5f, 0.57f, 0.7f), day);
        fog = Color.Lerp(fog, new Color(0.62f, 0.3f, 0.24f), dusk * 0.5f);
        if (vistaFog >= 0) fog = Color.Lerp(Color.Lerp(fog, new Color(0.6f, 0.69f, 0.82f), 0.7f), new Color(0.93f, 0.94f, 0.95f), vistaWhite);
        if (underwater) { fog = Color.Lerp(new Color(0.018f, 0.055f, 0.08f), new Color(0.06f, 0.25f, 0.3f), day); }
        RenderSettings.fogColor = fog;
        RenderSettings.fogDensity = vistaFog >= 0 ? vistaFog : underwater ? 0.085f : Mathf.Lerp(0.0135f, 0.0056f, day);
        if (Camera.main) Camera.main.backgroundColor = fog;
        var top = Color.Lerp(new Color(0.03f, 0.01f, 0.08f), new Color(0.17f, 0.33f, 0.66f), day);
        top = Color.Lerp(top, new Color(0.35f, 0.3f, 0.5f), dusk * 0.4f);
        if (vistaFog >= 0) top = Color.Lerp(top, fog, vistaWhite);
        if (underwater) top = fog; Shader.SetGlobalColor("_MA_SkyTop", Color.Lerp(top, Color.white, 0.12f * day).linear);
        for (int i = 0; i < domeCols.Length; i++) domeCols[i] = Color.Lerp(fog, top, Mathf.Pow(domeT[i], 0.6f));
        domeMesh.colors = domeCols;
        for (int i = 0; i < 2; i++) { var rc = Color.Lerp(fog, Color.Lerp(new Color(0.03f, 0.04f, 0.1f), i == 0 ? new Color(0.42f, 0.54f, 0.76f) : new Color(0.3f, 0.43f, 0.6f), day), i == 0 ? 0.72f : 0.85f); rc = Color.Lerp(rc, new Color(0.6f, 0.36f, 0.42f), dusk * 0.4f); rc.a = vistaFog >= 0 ? 0 : 0.97f; ridgeMats[i].SetColor("_BaseColor", rc); }
        Shader.SetGlobalVector("_MA_Player", PlayerController.I ? PlayerController.I.transform.position : Vector3.down * 999);
        var cb = Color.Lerp(new Color(0.07f, 0.08f, 0.14f), new Color(1f, 1f, 1f), day) + new Color(0.25f, 0.02f, -0.08f, 0) * dusk; cb.a = Mathf.Lerp(0.6f, 0.95f, day); cloudMat.SetColor("_BaseColor", cb);
        // güneşin havaya saçılan ışığı: sis parlaması, ekran ışınları, gökteki hale
        float up = Mathf.Clamp01(dir.y * 8 + 0.4f); sunDir = dir; sunCol = Color.Lerp(new Color(1, 0.86f, 0.62f), new Color(1, 0.46f, 0.2f), dusk); sunRays = up * (0.55f * day + 0.85f * dusk);
        Shader.SetGlobalVector("_MA_SunDir", dir); Shader.SetGlobalVector("_MA_SunGlow", sunCol.linear * (up * (0.16f * day + 0.34f * dusk)));
        sunHalo.localPosition = dir * 560; sunHalo.rotation = Quaternion.LookRotation(sunHalo.position - skyDome.position); var hc = sunCol * (up * (0.3f + 0.35f * dusk)); haloPb.SetVector("_BaseColor", new Vector4(hc.r, hc.g, hc.b, 1)); sunHaloR.SetPropertyBlock(haloPb);
        float morning = Mathf.Clamp01(1 - Mathf.Abs(h - 6.6f) / 2.2f); Mood.mist = Mathf.Max(Mathf.Lerp(0.42f, 0.1f, day), morning * 0.6f, dusk * 0.4f); Mood.mistCol = Color.Lerp(fog * 1.15f, sunCol, dusk * 0.18f) + new Color(0.02f, 0.018f, 0.035f);
        sunDisc.localPosition = dir * 600; sunDisc.localRotation = Quaternion.FromToRotation(Vector3.up, -dir); moonDisc.localRotation = Quaternion.FromToRotation(Vector3.up, -md.normalized); sunDisc.gameObject.SetActive(dir.y > -0.05f);
        moonDisc.localPosition = md.normalized * 600; moonDisc.gameObject.SetActive(day < 0.6f);
        starMat.SetColor("_BaseColor", new Color(1, 1, 1, Mathf.Clamp01(1 - day * 1.6f) * 0.9f));
        bool night = day < 0.3f;
        foreach (var l in nightLights) if (l) l.enabled = night;
        foreach (var g in nightGlows) if (g) g.SetActive(night);
    }

    // ================================================================= parçalar
    void Update()
    {
        var pl = PlayerController.I;
        if (pl == null) return;
        Vector3 pp = pl.transform.position;
        var pc = new Vector2Int(Mathf.FloorToInt(pp.x / CH), Mathf.FloorToInt(pp.z / CH));
        for (int dz = -VIEW; dz <= VIEW; dz++)
            for (int dx = -VIEW; dx <= VIEW; dx++)
            {
                if (dx * dx + dz * dz > VIEW * VIEW + 1) continue;
                var k = new Vector2Int(pc.x + dx, pc.y + dz);
                if (!chunks.ContainsKey(k) && !pending.ContainsKey(k) && !queue.Contains(k)) queue.Add(k);
            }
        if (queue.Count > 1) queue.Sort((a, b) => (a - pc).sqrMagnitude.CompareTo((b - pc).sqrMagnitude));
        // en çok 4 parça aynı anda arka planda hesaplanır, kare başına 1 tanesi sahneye eklenir
        while (queue.Count > 0 && pending.Count < 4)
        {
            var k = queue[0]; queue.RemoveAt(0);
            if ((k - pc).sqrMagnitude > (VIEW + 1) * (VIEW + 1) || pending.ContainsKey(k)) continue;
            pending[k] = System.Threading.Tasks.Task.Run(() => Compute(k));
        }
        foreach (var kv in pending)
            if (kv.Value.IsCompleted)
            {
                pending.Remove(kv.Key);
                if (kv.Value.IsFaulted) Debug.LogException(kv.Value.Exception);
                else if (!chunks.ContainsKey(kv.Key)) Finish(kv.Value.Result);
                break;
            }
        keyBuf.Clear(); keyBuf.AddRange(chunks.Keys); bool did = false;
        foreach (var k in keyBuf)
        {
            int dd = Mathf.Max(Mathf.Abs(k.x - pc.x), Mathf.Abs(k.y - pc.y)); var c = chunks[k];
            if (dd > VIEW + 1) { Destroy(c.mesh); if (c.vegMesh) Destroy(c.vegMesh); DropGrass(c); DropTrees(c); Destroy(c.go); chunks.Remove(k); continue; }
            if (dd > 2) DropTrees(c); else if (dd <= 1 && !c.trees && c.treeTask == null && c.data.trees.Count > 0) c.treeTask = System.Threading.Tasks.Task.Run(() => TreeMesh(c.data));
            if (dd > 2) DropGrass(c); else if (dd <= 1 && !c.grass && c.grassTask == null) c.grassTask = System.Threading.Tasks.Task.Run(() => Grass(c.data));
            if (did) continue;
            if (c.grassTask != null && c.grassTask.IsCompleted && !c.grass) { if (c.grassTask.IsFaulted) { Debug.LogException(c.grassTask.Exception); c.grass = new GameObject("x"); c.grass.transform.SetParent(c.go.transform); } else c.grass = Gfx.MeshObj(c.go.transform, c.grassTask.Result, "Grass"); c.grassTask = null; did = true; continue; }
            if (c.treeTask != null && c.treeTask.IsCompleted && !c.trees) { if (c.treeTask.IsFaulted) { Debug.LogException(c.treeTask.Exception); c.trees = new GameObject("x"); c.trees.transform.SetParent(c.go.transform); } else c.trees = Gfx.MeshObj(c.go.transform, c.treeTask.Result, "Trees"); c.treeTask = null; did = true; continue; }
            if (dd <= 2 && !c.ground) { AddGroundCollider(c); did = true; }
            else if (dd <= 1 && !c.coll) { AddTreeColliders(c); did = true; }
        }
        UpdateCarpet(pp); UpdateDrift(pp); if (bedDirty && Time.frameCount % 12 == 0) { bedDirty = false; bed.Apply(false); }
        water.position = new Vector3(Mathf.Round(pp.x / 50) * 50, WATER_Y, Mathf.Round(pp.z / 50) * 50);
        skyDome.position = Camera.main ? Camera.main.transform.position : pp;
        foreach (var po in pois.Values)
        {
            float dist = Vector2.Distance(new Vector2(pp.x, pp.z), new Vector2(po.pos.x, po.pos.z));
            if (!po.built && dist < 300 && IsReady(po.pos)) { po.built = true; BuildPoi(po); }
            if (dist < 90 && !Game.flags.ContainsKey("disc_" + po.id))
            {
                Game.SetFlag("disc_" + po.id); Save.Auto();
                if (po.kind != "abyss") Game.Msg("Keşfedildi: " + po.name);
            }
        }
        if (Time.frameCount % 6 == 0 || !skyInit) { UpdateSky(); skyInit = true; }
        if (Time.frameCount % 8 == 0) GroundGuard();
        float t = Time.time;
        foreach (var f in fires) if (f) f.intensity = 2.6f * (0.8f + 0.2f * Mathf.Sin(t * 11 + f.GetHashCode() % 100) * Mathf.Sin(t * 4.3f));
    }

    public bool NearBuilt(Vector3 p)
    {
        foreach (var po in pois.Values) if (!po.built && Vector2.Distance(new Vector2(p.x, p.z), new Vector2(po.pos.x, po.pos.z)) < 295) return false;
        return true;
    }

    public bool IsReady(Vector3 p) => chunks.ContainsKey(new Vector2Int(Mathf.FloorToInt(p.x / CH), Mathf.FloorToInt(p.z / CH)));

    public IEnumerator WaitReady(Vector3 p)
    {
        for (int i = 0; i < 120 && !IsReady(p); i++) yield return null;
        yield return null;
    }

    // ön yükleme: oyuncu henüz yokken bir noktanın çevresini hemen kur
    public void Prebuild(Vector3 p, int ring = 1)
    {
        var pc = new Vector2Int(Mathf.FloorToInt(p.x / CH), Mathf.FloorToInt(p.z / CH));
        var ts = new List<System.Threading.Tasks.Task<ChunkData>>();
        for (int dz = -ring; dz <= ring; dz++) for (int dx = -ring; dx <= ring; dx++)
            {
                var k = new Vector2Int(pc.x + dx, pc.y + dz);
                if (chunks.ContainsKey(k)) { AddGroundCollider(chunks[k]); continue; }
                if (pending.TryGetValue(k, out var t)) { pending.Remove(k); ts.Add(t); } else ts.Add(System.Threading.Tasks.Task.Run(() => Compute(k)));
            }
        foreach (var t in ts) { Finish(t.Result); AddGroundCollider(chunks[t.Result.k]); }
    }

    void GroundGuard()
    {
        foreach (var e in Enemy.All) Guard(e.transform);
        foreach (var n in Npc.All) Guard(n.transform);
        var pl = PlayerController.I;
        if (pl && pl.transform.position.y < Height(pl.transform.position.x, pl.transform.position.z) - 2)
            pl.Teleport(Ground(pl.transform.position) + Vector3.up * 0.5f);
    }

    void Guard(Transform t)
    {
        float gh = Height(t.position.x, t.position.z);
        if (t.position.y < gh - 1.5f)
        {
            var cc = t.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            t.position = new Vector3(t.position.x, gh + 0.2f, t.position.z);
            if (cc) cc.enabled = true;
        }
    }

    // ------------------------------------------------------------------ parça üretimi (iş parçacığında hesaplanır, ana döngüde mesh'e dönüşür)
    const int N = 64;
    class ChunkData
    {
        public Vector2Int k; public Vector3[] v, n; public Color[] c; public Vector4[] w0; public Vector3[] w1; public MB veg; public float[,] hs; public List<(int k, Vector3 p, float rot, float H, Color tint)>[] plants; public readonly List<(int k, Vector3 p, float rot, float H, Color tint)> trees = new();
        public readonly List<(Vector3 p, float r)> trunks = new(); public float wolfRoll; public int seed;
    }
    static int[] tris;
    readonly Dictionary<Vector2Int, System.Threading.Tasks.Task<ChunkData>> pending = new();

    static float Gauss01(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

    // tanıtım çekimi: ince hava ve ufukta sarp dağlar (kaba, tek ağ)
    public static float vistaFog = -1, vistaWhite; public static bool underwater;
    static readonly (float x, float z, float r, float h)[] CRAGS = { (1330, -330, 300, 330), (1560, -120, 250, 250), (1500, -640, 380, 420), (1900, -380, 420, 400), (2050, 160, 520, 470), (1700, 520, 360, 300), (2300, -900, 620, 520), (1250, -900, 260, 230) };
    float VistaHeight(float x, float z)
    {
        float h = RawHeight(x, z), g = 0; foreach (var c in CRAGS)
        {
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(c.x, c.z)) / c.r; if (d >= 1) continue;
            float n = 1 - Mathf.Abs(Fbm(x * 0.006f + c.x, z * 0.006f - c.z, 4)) * 2.1f, b = Mathf.Pow(1 - d, 1.55f); g = Mathf.Max(g, c.h * 0.6f * b * Mathf.Lerp(0.55f, 1.15f, Mathf.Clamp01(n)));
        }
        return h * (g > 0 ? Mathf.Clamp01(1 - g / 400) : 1) + g;
    }
    public void BuildVista(Vector3 c)
    {
        const float ST = 15; const int NX = 190, NZ = 200; float ox = c.x - 500, oz = c.z - 1500; var v = new Vector3[NX * NZ]; var n = new Vector3[NX * NZ]; var col = new Color[NX * NZ]; var w0 = new Vector4[NX * NZ]; var w1 = new Vector3[NX * NZ]; var t = new List<int>();
        var hs = new float[NX + 2, NZ + 2]; for (int j = 0; j < NZ + 2; j++) for (int i = 0; i < NX + 2; i++) hs[i, j] = VistaHeight(ox + (i - 1) * ST, oz + (j - 1) * ST);
        for (int j = 0; j < NZ; j++) for (int i = 0; i < NX; i++)
            {
                int q = j * NX + i; float x = ox + i * ST, z = oz + j * ST, h = hs[i + 1, j + 1]; var nn = new Vector3(hs[i, j + 1] - hs[i + 2 > NX + 1 ? NX + 1 : i + 2, j + 1], 2 * ST, hs[i + 1, j] - hs[i + 1, j + 2 > NZ + 1 ? NZ + 1 : j + 2]).normalized; bool lake = h < WATER_Y;
                float rock = Mathf.Max(Gauss01(0.12f, 0.24f, 1 - nn.y), Gauss01(60, 95, h)), snow = Gauss01(95, 175, h + Fbm(x * 0.013f, z * 0.013f, 4) * 130) * Gauss01(0.8f, 0.5f, 1 - nn.y), forest = Gauss01(-0.12f, 0.06f, Fbm(x * 0.006f, z * 0.006f, 2)), r = (1 - rock) * (1 - snow), m = 0.85f + Fbm(x * 0.01f, z * 0.01f, 3) * 0.4f;
                v[q] = new Vector3(x, lake ? WATER_Y - 1 : h - 7, z); n[q] = lake ? Vector3.up : nn; w0[q] = lake ? Vector4.zero : new Vector4(r * (1 - forest), r * forest, 0, rock * (1 - snow)); w1[q] = new Vector3(0, lake ? 1 : snow, 0); col[q] = lake ? new Color(0.3f, 0.46f, 0.66f) : new Color(m, m, m * 0.98f) * (forest > 0.5f && rock < 0.5f ? 0.62f : 0.95f); col[q].a = 1;
                if (i < NX - 1 && j < NZ - 1) { t.Add(q); t.Add(q + NX); t.Add(q + 1); t.Add(q + 1); t.Add(q + NX); t.Add(q + NX + 1); }
            }
        var me = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; me.SetVertices(v); me.SetNormals(n); me.SetColors(col); me.SetUVs(0, w0); me.SetUVs(1, w1); me.SetTriangles(t, 0); var go = new GameObject("Vista"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = me; go.AddComponent<MeshRenderer>().sharedMaterial = groundMat;
    }

    ChunkData Compute(Vector2Int k)
    {
        float step = CH / N, ox = k.x * CH, oz = k.y * CH;
        var local = new List<Seg>();
        var rect = new Rect(ox - 30, oz - 30, CH + 60, CH + 60);
        foreach (var s in segs)
        {
            var sr = Rect.MinMaxRect(Mathf.Min(s.a.x, s.b.x) - 1, Mathf.Min(s.a.y, s.b.y) - 1, Mathf.Max(s.a.x, s.b.x) + 1, Mathf.Max(s.a.y, s.b.y) + 1);
            if (rect.Overlaps(sr)) local.Add(s);
        }
        var hs = new float[N + 3, N + 3];
        for (int j = 0; j < N + 3; j++) for (int i = 0; i < N + 3; i++) hs[i, j] = Height(ox + (i - 1) * step, oz + (j - 1) * step, local);
        int V = N + 1;
        var d = new ChunkData { k = k, hs = hs, v = new Vector3[V * V], n = new Vector3[V * V], c = new Color[V * V], w0 = new Vector4[V * V], w1 = new Vector3[V * V] };
        for (int j = 0; j < V; j++)
            for (int i = 0; i < V; i++)
            {
                int q = j * V + i; float x = ox + i * step, z = oz + j * step, h = hs[i + 1, j + 1];
                d.v[q] = new Vector3(x, h, z);
                var nn = new Vector3(hs[i, j + 1] - hs[i + 2, j + 1], 2 * step, hs[i + 1, j] - hs[i + 1, j + 2]).normalized;
                d.n[q] = nn;
                float slope = 1 - nn.y;
                float forest = Gauss01(-0.02f, 0.14f, Fbm(x * 0.006f, z * 0.006f, 2));
                float rock = Mathf.Max(Gauss01(0.12f, 0.22f, slope), Gauss01(44, 56, h));
                float snow = Gauss01(64, 78, h) * (1 - Gauss01(0.2f, 0.4f, slope));
                float sand = Gauss01(WATER_Y + 1.8f, WATER_Y + 0.6f, h);
                float road = local.Count > 0 ? Gauss01(1.6f, -0.6f, RoadDist(x, z, local)) : 0;
                float yard = 0, cob = 0; // yerleşim meydanları: toprak, ortası taş döşeme
                foreach (var f in yards) { float dd = Vector2.Distance(new Vector2(x, z), f.c); if (dd < f.r) { float nz = Fbm(x * 0.12f, z * 0.12f, 2) * 5; yard = Mathf.Max(yard, Gauss01(f.r, f.r * 0.45f, dd + nz)); if (f.r > 30) cob = Mathf.Max(cob, Gauss01(f.r * 0.6f, f.r * 0.45f, dd + nz * 0.8f)); } }
                float dirt = Mathf.Max(road, yard * 0.9f);
                float rest = (1 - rock) * (1 - dirt) * (1 - sand) * (1 - snow);
                d.w0[q] = new Vector4(rest * (1 - forest), rest * forest, dirt * (1 - rock * 0.5f), rock * (1 - dirt) * (1 - snow));
                d.w1[q] = new Vector3(sand * (1 - dirt), snow, cob); d.w0[q] *= 1 - cob;
                // büyük ölçekli ton farkı ve çukurlarda hafif karartma
                float tone = 0.94f + Fbm(x * 0.02f + 50, z * 0.02f, 2) * 0.28f + Fbm(x * 0.11f, z * 0.11f + 90, 1) * 0.09f;
                float ao = Mathf.Clamp((hs[i, j + 1] + hs[i + 2, j + 1] + hs[i + 1, j] + hs[i + 1, j + 2]) * 0.25f - h, -0.6f, 0.6f);
                tone -= ao * 0.25f;
                float warm = Fbm(x * 0.008f - 20, z * 0.008f, 1) * 0.08f;
                d.c[q] = new Color(tone * (0.9f + warm), tone * 0.97f, tone * (0.92f - warm), 1);
            }
        // bitki örtüsü
        d.seed = k.x * 73856093 ^ k.y * 19349663;
        var rng = new System.Random(d.seed);
        float Rn() => (float)rng.NextDouble();
        d.wolfRoll = Rn();
        var veg = new MB(); d.veg = veg;
        float HAt(float x, float z)
        {
            float fx = Mathf.Clamp((x - ox) / step, 0, N - 0.001f), fz = Mathf.Clamp((z - oz) / step, 0, N - 0.001f); int i = (int)fx, j = (int)fz; fx -= i; fz -= j;
            return Mathf.Lerp(Mathf.Lerp(hs[i + 1, j + 1], hs[i + 2, j + 1], fx), Mathf.Lerp(hs[i + 1, j + 2], hs[i + 2, j + 2], fx), fz);
        }
        // ağacın altı gölgeli: zemin köşe renkleri koyulaşır (gerçek gölge maliyeti yok)
        void Shade(float x, float z, float rad, float k)
        {
            int i0 = Mathf.Max(0, Mathf.CeilToInt((x - rad - ox) / step)), i1 = Mathf.Min(N, Mathf.FloorToInt((x + rad - ox) / step)), j0 = Mathf.Max(0, Mathf.CeilToInt((z - rad - oz) / step)), j1 = Mathf.Min(N, Mathf.FloorToInt((z + rad - oz) / step));
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                {
                    float q = 1 - Mathf.Sqrt((ox + i * step - x) * (ox + i * step - x) + (oz + j * step - z) * (oz + j * step - z)) / rad; if (q <= 0) continue;
                    ref var cc = ref d.c[j * V + i]; float m = Mathf.Max(0.42f / Mathf.Max(0.42f, cc.g), 1 - k * Mathf.Min(1, q * 1.6f)); cc = new Color(cc.r * m, cc.g * m, cc.b * m, 1);
                }
        }
        for (int i = 0; i < 190; i++)
        {
            float wx = ox + Rn() * CH, wz = oz + Rn() * CH, fn = Fbm(wx * 0.006f, wz * 0.006f, 2), roll = Rn(), pick = Rn(), size = Rn(), rot = Rn() * 90, tint = 0.82f + Rn() * 0.3f;
            int kind = -1;
            // 0 köknar 1 geniş ağaç 2 meyveli 3 kızıl 4 kuru fidan 5 dikenli çalı 6 böğürtlen 7 geniş yaprak 8 kaya
            if (fn > 0.02f && roll < 0.78f) kind = fn > 0.16f ? (pick < 0.86f ? 0 : pick < 0.95f ? 1 : 4) : (pick < 0.45f ? 0 : pick < 0.86f ? 1 : pick < 0.91f ? 3 : 4);
            else if (roll < 0.07f) kind = pick < 0.6f ? 1 : pick < 0.8f ? 2 : pick < 0.9f ? 3 : 4;
            else if (roll < 0.22f) kind = pick < 0.4f ? 5 : pick < 0.7f ? 6 : 7;
            else if (roll < 0.25f) kind = 8;
            if (kind < 0) continue;
            float hh = HAt(wx, wz);
            if (hh < WATER_Y + 0.7f || hh > 60) continue;
            if (Blocked(wx, wz, local, kind >= 5 && kind < 8 ? 2.4f : 4f)) continue;
            var p = new Vector3(wx, hh - 0.12f, wz);
            if (kind == 8) { float r = 0.7f + size * size * 2.2f; veg.Rock(p + Vector3.up * r * 0.25f, r, Color.white * tint * 1.7f, rockMat, rng); if (size > 0.4f) veg.Rock(p + new Vector3(r, r * 0.1f, r * 0.4f), r * 0.5f, Color.white * tint * 1.6f, rockMat, rng); d.trunks.Add((p, r * 0.8f)); continue; }
            if (kind < 5)
            {
                // Trees.all: 0-1 iğne yapraklı, 2 ulu ağaç, 3 geniş, 4 huş, 5 fidan
                int tk = kind switch { 0 => rot < 55 ? 0 : 1, 1 => rot < 40 ? 2 : 3, 2 => 4, 3 => 3, _ => 5 };
                float th = tk switch { 0 => 10 + size * 8, 1 => 8 + size * 7, 2 => 12 + size * 7, 3 => 8 + size * 4, 4 => 8.5f + size * 4, _ => 3.5f + size * 2.5f };
                var tc = (kind == 3 ? new Color(1.9f, 0.78f, 0.42f) : tk < 2 ? new Color(0.82f, 1.0f, 0.95f) : new Color(1.02f, 1.04f, 0.85f)) * tint;
                d.trees.Add((tk, p, rot * 0.07f, th, tc)); d.trunks.Add((p, tk == 5 ? 0.12f : tk == 2 ? 0.55f : 0.32f));
                veg.Sprite(p, th * Trees.all[tk].radius * 2, th, Trees.all[tk].sprite, tc, 0.9f);
                Shade(wx, wz, tk == 5 ? 1.5f : Mathf.Max(2.2f, th * Trees.all[tk].radius * 0.8f), 0.5f);
                continue;
            }
            if (kind is 5 or 6 or 7)
            {
                // 3B çalılar: yuvarlak yapraklı, söğüt, böğürtlen; ısırgan ve labada
                int pk = kind == 5 ? (rot < 62 ? Trees.BUSH : Trees.NETTLE) : kind == 6 ? Trees.BERRY : rot < 55 ? Trees.WILLOW : Trees.DOCK; float ph = pk == Trees.DOCK ? 0.4f + size * 0.25f : pk == Trees.NETTLE ? 0.9f + size * 0.5f : 1.0f + size * 0.9f; var pc = new Color(tint, tint, tint * 0.95f);
                d.trees.Add((pk, p + Vector3.up * 0.07f, rot * 0.07f, ph, pc)); veg.Sprite(p + Vector3.up * 0.07f, ph * Trees.all[pk].radius * 2, ph, Trees.all[pk].sprite, pc, 0.9f); if (ph > 1) Shade(wx, wz, ph * 0.9f, 0.35f); continue;
            }
            float H = kind switch { 0 => 9 + size * 8, 1 => 7.5f + size * 4, 2 => 6.5f + size * 2, 3 => 6 + size * 3, 4 => 3.5f + size * 3, 5 => 1.5f + size * 0.8f, 6 => 1.4f + size, _ => 1f + size * 0.6f };
            float W = H * (kind == 0 ? 0.85f : 1.05f);
            veg.Sprite(p, W, H, spriteMats[kind], new Color(tint, tint, tint * 0.95f));
            if (kind < 5) d.trunks.Add((p, kind == 4 ? 0.15f : 0.35f));
        }
        return d;
    }

    // yakın çevrenin 3B ağaçları (ayrı iş parçacığında)
    static MB TreeMesh(ChunkData d) { var mb = new MB(); foreach (var (k, p, rot, H, tint) in d.trees) mb.Tree(Trees.all[k], p, rot, H, tint); return mb; }
    void DropTrees(Chunk c) { c.treeTask = null; if (!c.trees) return; if (c.trees.TryGetComponent<MeshFilter>(out var mf)) Destroy(mf.sharedMesh); Destroy(c.trees); c.trees = null; }

    public int ChunkCount => chunks.Count;
    public bool Busy { get { if (queue.Count + pending.Count > 0) return true; foreach (var c in chunks.Values) if (c.grassTask != null || c.treeTask != null) return true; return false; } }
    public void RefreshGrass()
    {
        CarpetRange();
        foreach (var c in chunks.Values) DropGrass(c); RefreshCarpet();
    }

    void DropGrass(Chunk c) { c.grassTask = null; if (!c.grass) return; if (c.grass.TryGetComponent<MeshFilter>(out var mf)) Destroy(mf.sharedMesh); Destroy(c.grass); c.grass = null; }

    // yakın çevre: sık çimen ve çiçek tarlaları (ayrı iş parçacığında)
    MB Grass(ChunkData d)
    {
        float step = CH / N, ox = d.k.x * CH, oz = d.k.y * CH; int V = N + 1; var hs = d.hs; var rng = new System.Random(d.seed + 77); float Rn() => (float)rng.NextDouble(); var veg = new MB(); var cells = new List<(int, Vector3, float, float, Color)>[PER * PER]; for (int i = 0; i < cells.Length; i++) cells[i] = new();
        float HAt(float x, float z)
        {
            float fx = Mathf.Clamp((x - ox) / step, 0, N - 0.001f), fz = Mathf.Clamp((z - oz) / step, 0, N - 0.001f); int i = (int)fx, j = (int)fz; fx -= i; fz -= j;
            return Mathf.Lerp(Mathf.Lerp(hs[i + 1, j + 1], hs[i + 2, j + 1], fx), Mathf.Lerp(hs[i + 1, j + 2], hs[i + 2, j + 2], fx), fz);
        }
        for (int i = 0; i < 7200 * Cfg.grass; i++)
        {
            float wx = ox + Rn() * CH, wz = oz + Rn() * CH, a = Rn(), b = Rn(), c = Rn(), tint = 0.78f + Rn() * 0.34f;
            int gi = Mathf.RoundToInt((wz - oz) / step) * V + Mathf.RoundToInt((wx - ox) / step); var w = d.w0[gi];
            if (w.x + w.y < 0.72f) continue;
            float patch = Fbm(wx * 0.017f + 300, wz * 0.017f, 2), lush = Fbm(wx * 0.011f - 70, wz * 0.011f + 40, 2); bool forest = w.y > w.x;
            int kind; float H;
            if (!forest && patch > 0.1f && a < Mathf.Min(0.92f, 0.25f + (patch - 0.1f) * 5))
            {
                float sp = Fbm(wx * 0.009f + 11, wz * 0.009f - 33, 2); int main = sp > 0.12f ? 3 : sp > 0 ? 7 : sp > -0.14f ? 4 : 6, sub = main switch { 3 => 4, 4 => 3, 6 => 3, _ => 3 };
                kind = c < 0.68f ? main : sub; H = kind == 5 ? 0.42f + b * 0.2f : kind == 7 ? 0.45f + b * 0.22f : 0.55f + b * 0.35f; tint += 0.12f;
            }
            else if (forest) { if (a > 0.6f) continue; kind = c < 0.14f ? 2 : c < 0.3f ? 1 : 0; H = kind == 2 ? 0.45f + b * 0.35f : kind == 1 ? 0.5f + b * 0.3f : 0.25f + b * 0.3f; }
            else { if (a > 0.62f + lush * 1.6f) continue; kind = lush > 0.06f && c < 0.45f ? 1 : c > 0.95f ? 8 : 0; H = kind == 1 ? 0.6f + b * 0.4f : 0.26f + b * 0.34f; }
            int pk = kind switch { 1 => Trees.TALL, 2 => b < 0.5f ? Trees.FERN : Trees.FERN2, 3 => Trees.PINK, 4 => Trees.RED, 5 => Trees.WHITE, 6 => Trees.PURPLE, 7 => Trees.YELLOW, _ => c > 0.9f && kind == 0 ? Trees.SORREL : Trees.TUFT }; if (pk == Trees.SORREL) H *= 0.7f; if (pk >= Trees.PINK) H *= 1.12f;
            var at = new Vector3(wx, HAt(wx, wz) - 0.03f, wz); var col = kind == 8 ? new Color(tint * 1.45f, tint * 1.2f, tint * 0.8f) : new Color(tint, tint, tint); veg.Sprite(at, H * Trees.all[pk].radius * 2, H, Trees.all[pk].sprite, col, 0.8f);
            cells[Mathf.Clamp((int)((wz - oz) / CC), 0, PER - 1) * PER + Mathf.Clamp((int)((wx - ox) / CC), 0, PER - 1)].Add((pk, at, (a * 37 + b * 11) % 6.28f, H, col));
        }
        d.plants = cells;
        return veg;
    }

    // su gölgelendiricisi için dip yükseklikleri: 16x16 parçalık, sarmalanan tek doku (2 m aralık)
    Texture2D bed;
    void Bed(ChunkData d)
    {
        if (!bed) { bed = new Texture2D(1024, 1024, TextureFormat.RHalf, false, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; var all = bed.GetRawTextureData<ushort>(); ushort dp = Mathf.FloatToHalf(-20); for (int i = 0; i < all.Length; i++) all[i] = dp; Shader.SetGlobalTexture("_MA_Bed", bed); }
        int bx = ((d.k.x % 16) + 16) % 16 * N, bz = ((d.k.y % 16) + 16) % 16 * N;
        var px = bed.GetRawTextureData<ushort>(); for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) px[(bz + j) * 1024 + bx + i] = Mathf.FloatToHalf(d.hs[i + 1, j + 1]);
        bedDirty = true;
    }
    bool bedDirty;

    void Finish(ChunkData d)
    {
        var mesh = new Mesh();
        mesh.SetVertices(d.v); mesh.SetNormals(d.n); mesh.SetColors(d.c); mesh.SetUVs(0, d.w0); mesh.SetUVs(1, d.w1);
        if (tris == null)
        {
            tris = new int[N * N * 6]; int t = 0;
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { int a = j * (N + 1) + i, b = a + 1, c = a + N + 2, e = a + N + 1; tris[t++] = a; tris[t++] = e; tris[t++] = c; tris[t++] = a; tris[t++] = c; tris[t++] = b; }
        }
        mesh.SetTriangles(tris, 0); mesh.RecalculateBounds(); Bed(d);
        var go = new GameObject($"Chunk {d.k.x},{d.k.y}"); go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = groundMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var ch = new Chunk { data = d, go = go, mesh = mesh, trunks = d.trunks };
        if (d.veg.Count > 0) ch.vegMesh = Gfx.MeshObj(go.transform, d.veg, "Vegetation").GetComponent<MeshFilter>().sharedMesh;
        chunks[d.k] = ch;
        // rastgele kurtlar
        if (freeRoam && d.wolfRoll < (Game.IsNight() ? 0.12f : 0.06f))
        {
            var rng = new System.Random(d.seed + 5); float Rn() => (float)rng.NextDouble();
            var c = new Vector3((d.k.x + 0.5f) * CH, 0, (d.k.y + 0.5f) * CH);
            bool far = true;
            foreach (var po in pois.Values) if (Vector2.Distance(new Vector2(c.x, c.z), new Vector2(po.pos.x, po.pos.z)) < 160) far = false;
            var pl = PlayerController.I;
            if (far && pl && Vector3.Distance(new Vector3(pl.transform.position.x, 0, pl.transform.position.z), c) > 90)
                for (int i = 0; i < 2 + rng.Next(2); i++)
                    Enemy.Spawn("wolf", Ground(c + new Vector3(Rn() * 12 - 6, 0, Rn() * 12 - 6)) + Vector3.up * 0.3f, go.transform, 1f + Game.level * 0.06f);
        }
    }

    bool Blocked(float x, float z, List<Seg> local, float margin)
    {
        var p = new Vector2(x, z);
        foreach (var f in flats) if (Vector2.Distance(p, f.c) < f.r * 0.85f) return true;
        return local.Count > 0 && RoadDist(x, z, local) < margin;
    }

    void AddGroundCollider(Chunk c) { if (c.ground) return; c.ground = true; c.go.AddComponent<MeshCollider>().sharedMesh = c.mesh; }

    void AddTreeColliders(Chunk c)
    {
        c.coll = true;
        var g = new GameObject("TreeColliders"); g.transform.SetParent(c.go.transform, false);
        foreach (var (p, r) in c.trunks)
        {
            var cap = g.AddComponent<CapsuleCollider>(); cap.center = p + Vector3.up * 2; cap.radius = r; cap.height = 4;
        }
    }

    // ================================================================= yapı yardımcıları
    // Kenney modelini zemine (alt-orta) oturtur
    Transform Place(string path, Transform parent, Vector3 worldPos, float rotY, float height, bool collide = true)
    {
        var p = Gfx.ModelPivoted(path, parent, height, new Vector3(0.5f, 0, 0.5f));
        p.position = worldPos;
        p.rotation = Quaternion.Euler(0, rotY, 0);
        string pn = path.Substring(path.LastIndexOfAny(new[] { '/', ':' }) + 1); if (PhysProp.Is(pn)) { PhysProp.Make(p.gameObject, pn); return p; }
        foreach (var mf in p.GetComponentsInChildren<MeshFilter>()) statics.Add(mf.gameObject);
        if (collide)
        {
            var bb = new Bounds(); bool first = true;
            foreach (var mf in p.GetComponentsInChildren<MeshFilter>())
            {
                var mb = mf.sharedMesh.bounds; var tr = mf.transform; // çocuklarda dönüş yok: ölçek + konum yeter
                var lb = new Bounds(p.InverseTransformPoint(tr.TransformPoint(mb.center)), Vector3.Scale(mb.size, tr.lossyScale));
                if (first) { bb = lb; first = false; } else bb.Encapsulate(lb);
            }
            var bc = p.gameObject.AddComponent<BoxCollider>();
            bc.center = bb.center; bc.size = bb.size * 0.95f;
        }
        return p;
    }

    // indirilen eşya paketleri gerçek ölçüsünde (paket birimi 2,26 = 1 m)
    Transform Set(string rig, string part, Transform root, Vector3 local, float rotY, bool collide = true, float up = 0)
    {
        float h = RigData.Load(rig).parts[part].mesh.bounds.size.y * 0.443f; var p = Place($"x/pk:{rig}:{part}", root, Ground(root.position + local) + Vector3.up * up, rotY, h, collide); return p;
    }
    // masa + iki tabure + üstünde bardak, tabak, mum
    void TableSet(Transform root, Vector3 local, float rotY, bool round)
    {
        Set("tavern", round ? "table_wood_round" : "table_wood", root, local, rotY); float h = round ? 0.57f : 0.85f; var q = Quaternion.Euler(0, rotY, 0);
        foreach (int s in new[] { -1, 1 }) { Set("tavern", "chair_wood_2", root, local + q * new Vector3(1.15f * s, 0, 0.2f), rotY + 90 * s, false); Set("tavern", "tankard_wood", root, local + q * new Vector3(0.42f * s, 0, 0.25f * s), 50 * s, false, h); }
        Set("tavern", "plate_wood", root, local + q * new Vector3(0.15f, 0, -0.35f), 0, false, h); Set("tavern", "candle_plate", root, local, 0, false, h);
    }

    public PhysProp Place2(string path, Vector3 at) => Place(path, transform, Ground(at), 0, 0.8f).GetComponent<PhysProp>();
    public float FlowerAt(Vector3 q) { if (Blocked(q.x, q.z, segs, 6)) return -9; float sl = 0, h0 = Height(q.x, q.z); for (int i = 0; i < 6; i++) { var e = Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 12; sl = Mathf.Max(sl, Mathf.Abs(Height(q.x + e.x, q.z + e.z) - h0)); } if (sl > 3.2f) return -9; float fo = Fbm(q.x * 0.006f, q.z * 0.006f, 2); return Fbm(q.x * 0.017f + 300, q.z * 0.017f, 2) - Mathf.Max(0, fo) * 4; }

    // Ortaçağ evi: PS1 dokulu karolar (Kenney Retro Textures Fantasy). Taş / çatkılı alt kat, çıkmalı üst kat, gerçek kapı-pencere dokuları.
    static readonly string[] TIMBER = { "wall_timber_structure", "wall_timber_structure_horizontal", "wall_timber_structure_vertical", "wall_timber_structure_diagonal", "wall_timber_structure_cross" };
    void House(Transform root, Vector3 pos, float rotY, int wn, int dn, bool stone, Color roofC, System.Random rng, bool big = false)
    {
        var hgo = new GameObject("House").transform; hgo.SetParent(root, true);
        hgo.position = pos; hgo.rotation = Quaternion.Euler(0, rotY, 0);
        float w = wn * 2.4f, d = dn * 2.4f;
        bool two = big || rng.NextDouble() < 0.4;
        var mb = new MB(); mb.texel = 2; var lit = new MB();
        Material D(string t) => Gfx.DM(t, Color.white);
        var found = D("wall_stone"); var beamM = D("wood"); var plasterM = D("plaster"); var shutM = D("P/shutter"); bool shutters = rng.NextDouble() < 0.7; Color[] SC = { new(0.55f, 0.75f, 0.6f), new(0.6f, 0.72f, 0.9f), new(0.95f, 0.6f, 0.5f), new(1, 0.95f, 0.85f) }; var shutC = SC[rng.Next(4)];
        string roofT = roofC.b > roofC.r ? "roof_clay_grey_center" : roofC.r > 0.6f || roofC.g < 0.19f ? "roof_tiles" : "thatch";
        var roofM = D(roofT);
        Color warm = new(1, 0.94f, 0.85f), beamC = new(0.85f, 0.75f, 0.65f);
        float vr = 0.9f + (float)rng.NextDouble() * 0.12f;
        Color wallC = stone ? new Color(0.95f * vr, 0.9f * vr, 0.84f * vr) : new Color(vr, vr * 0.97f, vr * 0.9f);
        string lowT = stone ? (rng.NextDouble() < 0.5 ? "wall_stone" : "wall_brick_stone_center") : null;
        mb.Box(new Vector3(0, -0.45f, 0), new Vector3(w + 0.3f, 1.5f, d + 0.3f), new Color(0.75f, 0.72f, 0.68f), found);
        void Pane(MB m, Vector3 c, Vector3 outN, float pw, float ph, Material mat, float off, Color col)
        {
            var r = Vector3.Cross(outN, Vector3.up) * pw / 2; var u = Vector3.up * ph / 2; c += outN * off;
            m.QuadUV(c - r - u, c + r - u, c + r + u, c - r + u, col, mat, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        }
        void Frame(Vector3 c, Vector3 outN, float pw, float ph)
        {
            var q = Quaternion.LookRotation(outN); var r = Vector3.Cross(outN, Vector3.up);
            mb.Box(c + Vector3.up * (ph / 2 + 0.05f) + outN * 0.06f, new Vector3(pw + 0.3f, 0.12f, 0.2f), beamC, beamM, q);
            mb.Box(c - Vector3.up * (ph / 2 + 0.04f) + outN * 0.08f, new Vector3(pw + 0.24f, 0.1f, 0.24f), beamC, beamM, q);
        }
        void Floor(float fw, float fd, float y, float h, bool lower)
        {
            foreach (var outN in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
            {
                bool fb = outN.x == 0; float L = fb ? fw : fd; int n = Mathf.Max(2, Mathf.RoundToInt(L / 1.6f)); float tw = L / n;
                var right = Vector3.Cross(outN, Vector3.up);
                var start = outN * (fb ? fd : fw) / 2 - right * L / 2 + Vector3.up * y;
                int door = lower && outN == Vector3.forward ? n / 2 : -9;
                int lastWin = -5;
                for (int i = 0; i < n; i++)
                {
                    bool isDoor = i == door; bool win = !isDoor && Mathf.Abs(i - door) > 0 && i - lastWin > 1 && rng.NextDouble() < (lower ? 0.45 : 0.6);
                    string tex = lower && stone ? lowT : isDoor || win ? TIMBER[0] : TIMBER[rng.Next(TIMBER.Length)];
                    var a = start + right * tw * i; var b = a + right * tw; var up = Vector3.up * h; var mid = (a + b) / 2;
                    if (lower && stone) mb.Quad(a, b, b + up, a + up, wallC, D(lowT));
                    else
                    {
                        // sıva + duvardan çıkan gerçek kirişler
                        mb.Quad(a, b, b + up, a + up, wallC, plasterM); void Bm(Vector3 p0, Vector3 p1, float wd) => mb.Box((p0 + p1) / 2 + outN * 0.035f, new Vector3(wd, 0.13f, (p1 - p0).magnitude), beamC * (0.92f + (float)rng.NextDouble() * 0.16f), beamM, Quaternion.LookRotation(p1 - p0, outN));
                        var hm = up * 0.46f; Bm(a, a + up, 0.17f); if (i == n - 1) Bm(b, b + up, 0.17f); Bm(a + up * 0.02f, b + up * 0.02f, 0.2f); Bm(a + up * 0.98f, b + up * 0.98f, 0.2f);
                        if (!isDoor && !win) { Bm(a + hm, b + hm, 0.14f); int kd = rng.Next(5); if (kd == 0) { Bm(a + up * 0.04f, b + hm, 0.13f); } else if (kd == 1) { Bm(b + up * 0.04f, a + hm, 0.13f); } else if (kd == 2) { Bm(a + up * 0.04f, b + hm, 0.13f); Bm(b + up * 0.04f, a + hm, 0.13f); } else if (kd == 3) Bm(mid, mid + hm, 0.13f); }
                        else if (win) Bm(a + up * 0.3f, b + up * 0.3f, 0.14f);
                    }
                    if (isDoor)
                    {
                        var c = mid + Vector3.up * 1.12f;
                        Pane(mb, c, outN, big ? 1.5f : 1.25f, 2.24f, D(rng.NextDouble() < 0.5 ? "door_wood_window" : "door_wood_handle"), 0.05f, warm);
                        Frame(c, outN, big ? 1.5f : 1.25f, 2.24f);
                        mb.Box(mid + outN * 0.45f - Vector3.up * 0.12f, new Vector3(1.7f, 0.25f, 0.9f), warm * 0.9f, found, Quaternion.LookRotation(outN));
                    }
                    else if (win)
                    {
                        lastWin = i; var c = mid + Vector3.up * (h * 0.56f); string wt = lower && stone ? "window_tall_rounded" : "window_square_divided";
                        float ph = wt.Contains("tall") ? 1.5f : 1.0f, pw = wt.Contains("tall") ? 0.85f : 1.0f;
                        Pane(mb, c, outN, pw, ph, Gfx.MatTex(Gfx.Tex(wt), Color.white, 0, true, 0.5f), 0.05f, warm); Frame(c, outN, pw, ph);
                        if (shutters) foreach (int sh in new[] { -1, 1 }) mb.Box(c + right * sh * (pw * 0.5f + 0.2f) + outN * 0.1f, new Vector3(0.36f, ph + 0.04f, 0.05f), shutC, shutM, Quaternion.LookRotation(outN) * Quaternion.Euler(0, sh * 9, 0));
                        if (rng.NextDouble() < 0.75) Pane(lit, c, outN, pw, ph, Gfx.MatTex(Gfx.Tex(wt + "_lit"), new Color(1, 0.86f, 0.6f), 0, true, 0.5f, true), 0.065f, Color.white);
                    }
                }
            }
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) mb.Box(new Vector3(sx * fw / 2, y + h / 2, sz * fd / 2), new Vector3(0.24f, h, 0.24f), lower && stone ? warm * 0.85f : beamC, lower && stone ? found : beamM);
        }
        float y0 = 0.3f, h1 = 3.1f, h2 = 2.7f, rw = w, rd = d, roofY = y0 + h1;
        Floor(w, d, y0, h1, true);
        if (two)
        {
            rw = w + 0.6f; rd = d + 0.6f;
            mb.Box(new Vector3(0, roofY + 0.08f, 0), new Vector3(rw + 0.1f, 0.24f, rd + 0.1f), beamC, beamM);
            // çıkma payandaları
            for (int i = 0; i <= wn; i++) foreach (var s in new[] { -1, 1 }) mb.Box(new Vector3(-w / 2 + i * w / wn, roofY - 0.18f, s * (d / 2 + 0.12f)), new Vector3(0.16f, 0.36f, 0.36f), beamC, beamM);
            Floor(rw, rd, roofY + 0.2f, h2, false); roofY += 0.2f + h2;
        }
        bool alongX = rw >= rd;
        float span = alongX ? rd : rw, len = (alongX ? rw : rd) + 0.9f, pitch = roofT == "thatch" ? 46f : 40f, tan = Mathf.Tan(pitch * Mathf.Deg2Rad), rise = span * 0.5f * tan, over = 0.55f;
        Vector3 Ax(float along, float y, float across) => alongX ? new Vector3(along, y, across) : new Vector3(across, y, -along);
        float ey = roofY - over * tan + 0.12f, ry = roofY + rise + 0.12f, e = span / 2 + over;
        foreach (var s in new[] { -1, 1 })
        {
            Vector3 l = Ax(-s * len / 2, ey, s * e), r = Ax(s * len / 2, ey, s * e), rt = Ax(s * len / 2, ry, 0), lt = Ax(-s * len / 2, ry, 0);
            // dış yüz: yukarı bakan sarım
            if (Vector3.Cross(lt - l, r - l).y < 0) { (l, r) = (r, l); (lt, rt) = (rt, lt); }
            int nu = Mathf.Max(2, Mathf.RoundToInt(len / 2f));
            mb.Grid(l, r, rt, lt, nu, 2, roofT == "thatch" ? new Color(1, 0.93f, 0.78f) : warm, roofM);
            var dn2 = Vector3.down * 0.18f;
            mb.Quad(r + dn2, l + dn2, lt + dn2, rt + dn2, beamC * 0.55f, beamM);                     // alt yüz
            mb.Quad(l + dn2, r + dn2, r, l, roofT == "thatch" ? new Color(0.75f, 0.66f, 0.5f) : beamC, roofT == "thatch" ? roofM : beamM); // saçak kenarı
            foreach (var g in new[] { -1, 1 }) { var a = Ax(g * len / 2, ey, s * e); var b = Ax(g * len / 2, ry, 0); mb.Box((a + b) / 2 - Vector3.up * 0.1f, new Vector3(0.14f, 0.26f, (b - a).magnitude + 0.1f), beamC, beamM, Quaternion.LookRotation(b - a)); }
        }
        mb.Box(new Vector3(0, ry + 0.02f, 0), alongX ? new Vector3(len, 0.18f, 0.28f) : new Vector3(0.28f, 0.18f, len), beamC, beamM);
        foreach (var s in new[] { -1, 1 })
        {
            float al = s * (alongX ? rw : rd) / 2; Vector3 A = Ax(al, roofY, -span / 2), B = Ax(al, roofY, span / 2), C = Ax(al, roofY + rise, 0); var outN = Ax(s, 0, 0);
            if (Vector3.Dot(Vector3.Cross(C - A, B - A), outN) < 0) (A, B) = (B, A);
            mb.Tri(A, B, C, wallC, D("wall_timber"));
            var m = (A + B) / 2; mb.Box(Vector3.Lerp(m, C, 0.5f) + outN * 0.04f, alongX ? new Vector3(0.1f, rise, 0.18f) : new Vector3(0.18f, rise, 0.1f), beamC, beamM);
            mb.Box(m + Vector3.up * rise * 0.35f + outN * 0.05f, alongX ? new Vector3(0.1f, 0.18f, span * 0.62f) : new Vector3(span * 0.62f, 0.18f, 0.1f), beamC, beamM);
        }
        var chimP = Ax((alongX ? rw : rd) * 0.27f, roofY + rise * 0.55f, span * 0.2f);
        mb.Box(chimP + Vector3.up * 0.7f, new Vector3(0.75f, 2.6f, 0.75f), warm * 0.85f, D("wall_brick_small_stone"));
        mb.Box(chimP + Vector3.up * 2.05f, new Vector3(0.95f, 0.2f, 0.95f), warm * 0.7f, found);
        statics.Add(Gfx.MeshObj(hgo, mb, "HouseMesh")); houseList.Add(new HouseAt { t = hgo, w = w, d = d });
        if (lit.Count > 0) nightGlows.Add(Gfx.MeshObj(hgo, lit, "WindowsLit"));
        if (rng.NextDouble() < 0.75) Smoke(hgo, hgo.TransformPoint(chimP + Vector3.up * 2.2f), 1);
        var bc = hgo.gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, roofY * 0.5f, 0); bc.size = new Vector3(w + 0.1f, roofY, d + 0.1f);
        for (int i = 0; i < 3; i++)
        {
            if (rng.NextDouble() < 0.4) continue;
            float sx = rng.NextDouble() < 0.5 ? -1 : 1; string pn = new[] { "survival/barrel", "survival/box-large", "survival/barrel" }[i];
            var lp2 = new Vector3(sx * (w * 0.5f - 0.5f - i * 0.9f), 0, d / 2 + 0.75f); if (Mathf.Abs(lp2.x) < 1.6f) continue;
            Place(pn, hgo, Ground(hgo.TransformPoint(lp2)), rotY + (float)rng.NextDouble() * 30, 0.85f + (float)rng.NextDouble() * 0.2f);
        }
        // kapı feneri
        var lp = hgo.TransformPoint(new Vector3(1.3f, 2.3f, d / 2 + 0.35f));
        var lm = Gfx.Box(hgo, new Vector3(0.18f, 0.26f, 0.18f), new Vector3(1.3f, 2.3f, d / 2 + 0.3f), new Color(1, 0.78f, 0.4f), default, 1.5f); nightGlows.Add(lm);
        if (big || rng.NextDouble() < 0.45) { var l = Gfx.PointLight(hgo, new Vector3(1.3f, 2.4f, d / 2 + 0.6f), new Color(1, 0.52f, 0.2f), 2.2f, 10); nightLights.Add(l); }
    }

    public void Smoke(Transform parent, Vector3 worldPos, float scale)
    {
        var g = new GameObject("Smoke"); g.transform.SetParent(parent, true); g.transform.position = worldPos;
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.startLifetime = 7; main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * scale, 1.4f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(0.8f * scale, 1.6f * scale);
        main.startColor = new Color(0.7f, 0.7f, 0.72f, 0.35f);
        main.maxParticles = scale > 2 ? 40 : 20;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.prewarm = true; main.loop = true;
        var em = ps.emission; em.rateOverTime = scale > 2 ? 5 : 2.5f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8; sh.radius = 0.2f * scale;
        sh.rotation = new Vector3(-90, 0, 0);
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.5f, 1, 2.6f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.0f, 0), new GradientAlphaKey(0.4f, 0.15f), new GradientAlphaKey(0, 1) });
        col.color = gr;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = 0.4f * scale; vel.y = 0.2f; vel.z = 0.1f;
        g.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("Mats/Smoke");
        ps.Play();
    }

    public Light Campfire(Transform parent, bool lit)
    {
        foreach (Transform c in parent) if (c.name.StartsWith("Campfire")) Destroy(c.gameObject);
        var f = new GameObject(lit ? "CampfireLit" : "Campfire").transform; f.SetParent(parent, false);
        Place("nature/campfire_stones", f, parent.position, 0, 0.5f, false);
        if (!lit) return null;
        Place("nature/campfire_logs", f, parent.position, 40, 0.45f, false);
        FlameFx.Make(f, new Vector3(0, 0.12f, 0), 1.15f); FlameFx.Make(f, new Vector3(0.18f, 0.1f, 0.1f), 0.75f); FlameFx.Make(f, new Vector3(-0.16f, 0.1f, -0.08f), 0.8f);
        var l = Gfx.PointLight(f, Vector3.up * 1.1f, new Color(1, 0.5f, 0.2f), 3.1f, 13, true);
        fires.Add(l);
        Smoke(f, parent.position + Vector3.up * 1.1f, 0.6f);
        Sfx.Loop3D(f.gameObject, "fire", 12);
        return l;
    }

    public Npc MakeNpc(Transform parent, string id, string name, string model, Vector3 local, float wander = 4, string weapon = "", bool shield = false)
    {
        var n = Npc.Spawn(parent, id, name, model, Ground(parent.position + local) + Vector3.up * 0.1f, wander);
        n.weapon = weapon; n.shield = shield;
        npcs[id] = n;
        return n;
    }

    void BuildPoi(Poi po)
    {
        var root = new GameObject("POI_" + po.id).transform;
        root.SetParent(transform);
        root.position = Ground(po.pos);
        po.node = root;
        Save.Begin(po.id); var sw = System.Diagnostics.Stopwatch.StartNew();
        switch (po.kind)
        {
            case "abyss": BuildAbyss(root); break;
            case "village": BuildDunmere(root); break;
            case "town": BuildVarnhold(root); break;
            case "tower": BuildTower(root); break;
            case "camp": BuildCamp(root); break;
            case "shrine": BuildShrine(root); break;
            case "ruin": BuildRuin(root, po.id); break;
        }
        Signposts(); Save.End(root); statics.RemoveAll(x => !x); var st = statics.ToArray(); statics.Clear(); var hs = houseList.ToArray(); houseList.Clear();
        if (Main.I.HasArg("auto")) Debug.Log($"[test] yer {po.id} {sw.Elapsed.TotalMilliseconds:F0} ms t={Time.time:F1}"); StartCoroutine(FinishPoi(root, po.kind, st, hs));
    }

    // süsleme ve birleştirme karelere yayılır: uzaktaki yer görünür olmadan çok önce biter
    System.Collections.IEnumerator FinishPoi(Transform root, string kind, GameObject[] st, HouseAt[] hs)
    {
        yield return null; yield return null; var d = Dress(root, kind, hs); while (root && d.MoveNext()) yield return null;
        for (int i = 0; i < st.Length && root; i += 30) { var part = new List<GameObject>(); for (int k = i; k < Mathf.Min(st.Length, i + 30); k++) if (st[k]) part.Add(st[k]); if (part.Count > 0) StaticBatchingUtility.Combine(part.ToArray(), root.gameObject); yield return null; }
    }

    bool signsDone, skyInit;
    void Signposts()
    {
        if (signsDone) return;
        signsDone = true;
        Sign(new Vector3(238, 0, 52), ("Kültepe", new Vector2(40, 380)), ("Halden Geçidi", new Vector2(620, -140)), ("Gözcü Kulesi", new Vector2(-380, -480)));
        Sign(new Vector3(32, 0, 362), ("Halden Geçidi", new Vector2(230, 60)), ("Kuzey Geçidi", new Vector2(10, 600)));
        Sign(new Vector3(600, 0, -128), ("Kültepe", new Vector2(420, -60)), ("Doğu Yolu", new Vector2(900, -260)));
    }

    // direkten sarkan resimli tabela; iki yüzü de boyalı
    void HangSign(Transform root, Vector3 at, float rotY, string icon)
    {
        var r = new GameObject("HangSign").transform; r.SetParent(root, false); r.position = Ground(at); r.rotation = Quaternion.Euler(0, rotY, 0);
        var wood = Gfx.DM("planks", new Color(0.42f, 0.3f, 0.21f)); var iron = new Color(0.16f, 0.15f, 0.16f);
        Gfx.Box(r, new Vector3(0.17f, 3.1f, 0.17f), new Vector3(0, 1.55f, 0), wood); Gfx.Box(r, new Vector3(1.3f, 0.12f, 0.12f), new Vector3(0.55f, 2.85f, 0), wood);
        Gfx.Box(r, new Vector3(0.62f, 0.08f, 0.08f), new Vector3(0.24f, 2.58f, 0), wood, new Vector3(0, 0, 45));
        var sw = new GameObject("Plate").transform; sw.SetParent(r, false); sw.localPosition = new Vector3(0.65f, 2.8f, 0);
        foreach (var x in new[] { -0.29f, 0.29f }) Gfx.Box(sw, new Vector3(0.03f, 0.22f, 0.03f), new Vector3(x, -0.1f, 0), iron);
        Gfx.Box(sw, new Vector3(0.9f, 0.9f, 0.06f), new Vector3(0, -0.65f, 0), Gfx.TexMat(icon, Color.white)); var sg = sw.gameObject.AddComponent<Swing>(); sg.len = 0.7f; sg.mask = new Vector2(1, 0.12f);
        var post = r.gameObject.AddComponent<CapsuleCollider>(); post.radius = 0.12f; post.height = 3; post.center = Vector3.up * 1.5f;
    }

    // duvara çakılı, çerçeveli ad tabelası (yüzü -Z)
    void NameBoard(Transform root, Vector3 at, string text, float w)
    {
        var r = new GameObject("NameBoard").transform; r.SetParent(root, false); r.position = at;
        var dark = Gfx.DM("planks", new Color(0.36f, 0.25f, 0.17f));
        Gfx.Box(r, new Vector3(w, 0.95f, 0.08f), Vector3.zero, Gfx.DM("planks", new Color(0.62f, 0.45f, 0.32f)));
        foreach (var s in new[] { -1, 1 }) { Gfx.Box(r, new Vector3(w + 0.16f, 0.1f, 0.14f), new Vector3(0, 0.47f * s, 0), dark); Gfx.Box(r, new Vector3(0.1f, 1.04f, 0.14f), new Vector3((w * 0.5f + 0.03f) * s, 0, 0), dark); }
        Gfx.Painted(r, text, new Vector3(0, 0, -0.05f), Vector3.zero, new Color(0.95f, 0.78f, 0.4f), 0.11f);
    }

    void Sign(Vector3 p, params (string name, Vector2 to)[] entries)
    {
        var root = new GameObject("Sign").transform; root.SetParent(transform); root.position = Ground(p);
        Place("survival/signpost", root, root.position, 0, 2.4f);
        int i = 0;
        foreach (var (name, to) in entries)
        {
            var d = to - new Vector2(p.x, p.z);
            var arm = new GameObject("Arm").transform; arm.SetParent(root, false);
            arm.localPosition = new Vector3(0, 2.6f - i * 0.45f, 0);
            arm.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg - 90, 0);
            var wood = Gfx.DM("planks", new Color(0.82f, 0.64f, 0.46f)); var edge = Gfx.DM("planks", new Color(0.4f, 0.29f, 0.2f));
            Gfx.Box(arm, new Vector3(1.75f, 0.36f, 0.06f), new Vector3(0.8f, 0, 0), wood);
            Gfx.Box(arm, new Vector3(0.255f, 0.255f, 0.058f), new Vector3(1.675f, 0, 0), wood, new Vector3(0, 0, 45));   // ok ucu
            foreach (var y in new[] { -1, 1 }) Gfx.Box(arm, new Vector3(1.77f, 0.035f, 0.075f), new Vector3(0.79f, y * 0.18f, 0), edge);
            foreach (var s in new[] { -1, 1 }) Gfx.Painted(arm, name, new Vector3(0.82f, -0.01f, 0.034f * s), new Vector3(0, s > 0 ? 180 : 0, 0), new Color(0.1f, 0.05f, 0.03f), 0.027f);
            i++;
        }
    }

    // ---------------------------------------------------------------- Kara Çukur
    void BuildAbyss(Transform root)
    {
        var rng = new System.Random(66);
        var cave = Place("nature/cliff_cave_rock", root, root.position + new Vector3(0, -0.3f, -7), 180, 7f);
        // dikili taşlar
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.PI * 2 * i / 9;
            var sp = root.position + new Vector3(Mathf.Cos(a) * 18, 0, Mathf.Sin(a) * 18 + 4);
            var st = Place("graveyard/pillar-obelisk", root, Ground(sp), -a * Mathf.Rad2Deg, 3.5f + (float)rng.NextDouble() * 1.5f);
            var rune = Gfx.Box(st, new Vector3(0.25f, 0.5f, 0.02f), Vector3.zero, new Color(0.7f, 0.35f, 1f), default, 3f);
            rune.transform.position = st.position + Vector3.up * 2.2f - (st.position - root.position).normalized * 0.35f;
            rune.transform.rotation = Quaternion.LookRotation(st.position - root.position);
        }
        for (int i = 0; i < 10; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2, r = 8 + (float)rng.NextDouble() * 10;
            Place(rng.NextDouble() < 0.5 ? "nature/rock_largeB" : "nature/rock_tallC", root, Ground(root.position + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r - 8)), (float)rng.NextDouble() * 360, 1.5f + (float)rng.NextDouble() * 2);
        }
        Gfx.PointLight(root, new Vector3(0, 2, -5), new Color(0.6f, 0.3f, 1f), 2, 10);
        Prop.Make(root, root.position + new Vector3(0, 0, -4.5f), new Vector3(3.5f, 3.5f, 1.5f), "use", "[E] Uçuruma geri in", () => Game.Msg("Merdivenler çökmüş. Uçurumun ağzı artık kapalı... şimdilik.")).once = false;
    }

    // ---------------------------------------------------------------- Dunmere
    public void Crops(Transform root, Vector3 fp, System.Random rng = null)
    {
        rng ??= new System.Random(5);
        for (int row = 0; row < 8; row++)
        {
            Gfx.Box(root, new Vector3(14, 0.25f, 0.8f), Vector3.zero, new Color(0.35f, 0.25f, 0.14f)).transform.position = Ground(fp + new Vector3(0, 0, -7 + row * 2)) + Vector3.up * 0.05f;
            for (int k = 0; k < 7; k++) Place("nature/plant_bushSmall", root, Ground(fp + new Vector3(-6 + k * 2, 0, -7 + row * 2)), (float)rng.NextDouble() * 360, 0.6f, false);
        }
        for (int k = 0; k < 4; k++)
        {
            Place("town/fence", root, Ground(fp + new Vector3(-6 + k * 4, 0, -9)), 90, 1.2f);
            Place("town/fence", root, Ground(fp + new Vector3(-6 + k * 4, 0, 9)), 90, 1.2f);
        }
    }

    void BuildDunmere(Transform root)
    {
        var rng = new System.Random(404);
        var b = root.position;
        var roofs = new[] { new Color(0.72f, 0.28f, 0.25f), new Color(0.3f, 0.6f, 0.55f), new Color(0.55f, 0.35f, 0.2f) };
        // konak (kuzey, kapısı güneye)
        House(root, Ground(b + new Vector3(0, 0, 24)), 180, 5, 4, true, new Color(0.45f, 0.18f, 0.16f), rng, true);
        Place("town/banner-red", root, Ground(b + new Vector3(-4.2f, 0, 19.3f)), 180, 3.2f, false);
        Place("town/banner-red", root, Ground(b + new Vector3(4.2f, 0, 19.3f)), 180, 3.2f, false);
        float[][] spots = { new float[] { -22, 8 }, new float[] { 22, 8 }, new float[] { -26, -12 }, new float[] { 26, -12 }, new float[] { -12, -28 }, new float[] { 12, -28 }, new float[] { -40, 20 }, new float[] { 40, 22 }, new float[] { 0, -46 } };
        foreach (var s in spots)
        {
            var lp = new Vector3(s[0], 0, s[1]);
            float face = Mathf.Atan2(-lp.x, -lp.z) * Mathf.Rad2Deg;
            House(root, Ground(b + lp), face, 3, 2 + rng.Next(2), rng.NextDouble() < 0.3, roofs[rng.Next(roofs.Length)], rng);
        }
        Place("town/fountain-round", root, Ground(b + new Vector3(0, 0, -4)), 0, 1.2f);
        Place("town/stall-red", root, Ground(b + new Vector3(8, 0, 2)), -90, 2.6f);
        Place("town/stall-green", root, Ground(b + new Vector3(-8, 0, 3)), 90, 2.6f);
        Place("town/cart", root, Ground(b + new Vector3(12, 0, -8)), 30, 1.6f);
        // tarlalar ve çitler
        foreach (var f in new[] { new Vector2(-55, -30), new Vector2(55, -25), new Vector2(-50, 50) })
        {
            var fp = Ground(b + new Vector3(f.x, 0, f.y));
            Crops(root, fp, rng);
        }
        Smoke(root, root.position + new Vector3(0, 6, 26), 4);
        // demirci, odunluk, pazar yeri, ahır eşyaları
        Set("craft", "blacksmith_forge", root, new Vector3(-15, 0, 1.2f), 110); Set("tavern", "bucket_wood", root, new Vector3(-13.7f, 0, 0), 20); Set("tavern", "barrel", root, new Vector3(-16.6f, 0, -1.6f), 0);
        Set("props", "sawbuck", root, new Vector3(-6.5f, 0, -16), 70); Set("props", "wooden_log", root, new Vector3(-8.6f, 0, -15.5f), 60); Set("props", "wooden_log_2", root, new Vector3(-4.9f, 0, -16.8f), 10);
        Set("props", "bench_wood", root, new Vector3(-8.4f, 0, -6), 90); Set("props", "bench_wood", root, new Vector3(-6, 0, -8.5f), 0); Set("tavern", "bucket_wood", root, new Vector3(2.4f, 0, -5), 0, false);
        Set("props", "crate", root, new Vector3(10.6f, 0, 4), 12); Set("props", "crate", root, new Vector3(10.4f, 0, 4.9f), -20); Set("tavern", "sack_2", root, new Vector3(9.6f, 0, 4.5f), 0, false); Set("tavern", "basket", root, new Vector3(-10.4f, 0, 5), 0); Set("props", "basket_2", root, new Vector3(-10.6f, 0, 4), 0, false); Set("tavern", "barrel", root, new Vector3(-6.2f, 0, 5.4f), 0);
        Set("props", "hitching_post", root, new Vector3(17, 0, -3), 90); Set("props", "trough_wood", root, new Vector3(15.6f, 0, -3), 90); Set("props", "hay_bundle", root, new Vector3(17.6f, 0, -6.4f), 30, true, 0.3f); Set("props", "hay_bundle", root, new Vector3(18.4f, 0, -7.6f), 100, true, 0.3f); Set("props", "hay_bundle", root, new Vector3(-43, 0, -22), 10, true, 0.3f);
        Set("tavern", "firewood", root, new Vector3(5.4f, 0, 18.3f), 90, false, 0.05f); Set("tavern", "firewood", root, new Vector3(5.4f, 0, 18.7f), 88, false, 0.05f); Set("tavern", "barrel", root, new Vector3(-6.4f, 0, 18.2f), 0);
        HangSign(root, b + new Vector3(-12.6f, 0, 3.4f), 0, "sign_smith"); HangSign(root, b + new Vector3(5.6f, 0, 2.4f), 180, "sign_trade");
        var cf = new GameObject("VillageFire").transform; cf.SetParent(root); cf.position = Ground(b + new Vector3(-6, 0, -6));
        Campfire(cf, true);
        // köylüler
        MakeNpc(root, "bram", "Oduncu Bram", "mini/character-male-e", new Vector3(-3, 0, -14), 3, "axe").SetJob("chop", Ground(b + new Vector3(-3.7f, 0, -16.2f)), Ground(b + new Vector3(-4.9f, 0, -16.8f)));
        MakeNpc(root, "marta", "Ebe Marta", "mini/character-female-d", new Vector3(4, 0, -2), 4);
        MakeNpc(root, "osric", "Demirci Osric", "mini/character-worker", new Vector3(-12, 0, 2), 2, "mace").SetJob("smith", Ground(b + new Vector3(-13.4f, 0, 1.9f)), Ground(b + new Vector3(-15, 0, 1.2f)));
        MakeNpc(root, "tilda", "Çoban Tilda", "mini/character-female-b", new Vector3(10, 0, -10), 5);
        MakeNpc(root, "edwin", "Rahip Edwin", "graveyard/character-keeper", new Vector3(2, 0, 12), 2);
        MakeNpc(root, "halvard", "Muhtar Bran Halvik", "mini/character-male-f", new Vector3(0, 0, 21), 0);
        for (int i = 0; i < 4; i++)
            MakeNpc(root, "guard" + i, "Kültepe Muhafızı", "mini/character-soldier", new Vector3(-5 + i * 3.4f, 0, 17 - (i % 2) * 2), 1, "sword", true);
        string[] vm = { "mini/character-male-a", "mini/character-female-a", "mini/character-male-b", "mini/character-female-c", "mini/character-male-c" };
        string[] vn = { "Köylü Ama", "Köylü Hob", "Köylü Nell", "Köylü Pip", "Köylü Wat" };
        for (int i = 0; i < 5; i++) MakeNpc(root, "vil" + i, vn[i], vm[i], new Vector3((float)rng.NextDouble() * 40 - 20, 0, (float)rng.NextDouble() * 40 - 30), 8);
        if (Game.Flag("dunmere_hostile")) MakeDunmereHostile();
        else MakeNpc(root, "mira", "Mira", "mini/character-female-b", new Vector3(-1.6f, 0, -12.8f), 1.5f).height = 1.28f;
    }

    public bool InVillage(Component c) { var d = DunmereTransform; return d && c && c.transform.IsChildOf(d); }
    public void MakeDunmereHostile()
    {
        foreach (var id in new List<string>(npcs.Keys))
        {
            var n = npcs[id];
            if (!n) continue;
            if (id == "mira") { if (InVillage(n)) { Destroy(n.gameObject); npcs.Remove(id); } continue; }
            if (id.StartsWith("guard"))
            {
                var e = Enemy.Spawn("guard", n.transform.position, n.transform.parent, 1f);
                e.alwaysAggro = true; e.leash = 120; e.sid = "dunmere:" + id;
                Destroy(n.gameObject); npcs.Remove(id);
            }
            else if (InVillage(n)) n.afraid = true;
        }
    }

    // ---------------------------------------------------------------- Varnhold
    void BuildVarnhold(Transform root)
    {
        var rng = new System.Random(808);
        var b = root.position;
        // ahşap sur (batı kapısı)
        int n = 104;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.PI * 2 * i / n;
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            if (dir.x < -0.95f) continue;
            var p = Ground(b + dir * 50);
            Place("survival/fence-fortified", root, p, -a * Mathf.Rad2Deg + 90, 3.2f);
        }
        foreach (var s in new[] { -1, 1 })
            Place("castle/tower-square", root, Ground(b + new Vector3(-50, 0, s * 6)), 90, 7f);
        // han ve evler
        House(root, Ground(b + new Vector3(0, 0, 16)), 180, 6, 4, false, new Color(0.35f, 0.2f, 0.15f), rng, true);
        NameBoard(root, Ground(b + new Vector3(0, 0, 10.5f)) + Vector3.up * 3.5f, "Yorgun Ejder", 4.6f);
        HangSign(root, b + new Vector3(4.6f, 0, 8.6f), 90, "sign_inn"); HangSign(root, b + new Vector3(15.8f, 0, -7.6f), 0, "sign_trade");
        float[][] spots = { new float[] { -22, -14 }, new float[] { 22, -14 }, new float[] { -24, 12 }, new float[] { 24, 18 }, new float[] { 10, -32 }, new float[] { -10, -32 }, new float[] { 34, -2 }, new float[] { -34, 0 } };
        var roofs = new[] { new Color(0.72f, 0.28f, 0.25f), new Color(0.3f, 0.6f, 0.55f), new Color(0.3f, 0.35f, 0.6f) };
        foreach (var s in spots)
        {
            var lp = new Vector3(s[0], 0, s[1]);
            House(root, Ground(b + lp), Mathf.Atan2(-lp.x, -lp.z) * Mathf.Rad2Deg, 3, 2 + rng.Next(2), rng.NextDouble() < 0.4, roofs[rng.Next(roofs.Length)], rng);
        }
        Set("tavern", "bar_counter", root, new Vector3(0, 0, 6.4f), 0); foreach (float x in new[] { -1.5f, -0.3f, 1.2f }) Set("tavern", "tankard_wood", root, new Vector3(x, 0, 6.4f), x * 90, false, 0.95f);
        TableSet(root, new Vector3(-5.5f, 0, 2), 20, false); TableSet(root, new Vector3(5.5f, 0, 2), -15, true); TableSet(root, new Vector3(-5.5f, 0, -3), 70, true);
        Set("tavern", "barrel", root, new Vector3(5, 0, 9.3f), 0); Set("tavern", "barrel", root, new Vector3(5.9f, 0, 9), 40); Set("tavern", "sack_2", root, new Vector3(4.3f, 0, 9), 0, false); Set("props", "cabinet_wood_small", root, new Vector3(-4.6f, 0, 9.5f), 180);
        Set("craft", "cooking_cauldron", root, new Vector3(0, 0, -2), 0, false); Set("props", "bench_wood", root, new Vector3(2.6f, 0, -2.2f), 90); Set("tavern", "firewood", root, new Vector3(-2.2f, 0, -0.6f), 40, false, 0.05f);
        Set("props", "crate", root, new Vector3(15.3f, 0, -7.2f), 15); Set("props", "crate", root, new Vector3(14.3f, 0, -7.5f), -10); Set("props", "chest_wood", root, new Vector3(16.6f, 0, -3), 80); Set("tavern", "basket", root, new Vector3(12.6f, 0, -6.9f), 0); Set("tavern", "sack_2", root, new Vector3(13.4f, 0, -6.6f), 0, false);
        Set("props", "cart", root, new Vector3(-30, 0, -12), 60); Set("props", "hay_bundle", root, new Vector3(-27.4f, 0, -9), 20, true, 0.3f); Set("props", "hitching_post", root, new Vector3(-40, 0, 9), 0); Set("props", "trough_wood", root, new Vector3(-40, 0, 10.6f), 0); Set("craft", "blacksmith_forge", root, new Vector3(18, 0, 6), -120);
        Place("town/stall-red", root, Ground(b + new Vector3(14, 0, -4)), -90, 2.8f);
        Place("town/fountain-square", root, Ground(b + new Vector3(0, 0, -12)), 0, 3.5f);
        var cf = new GameObject("TownFire").transform; cf.SetParent(root); cf.position = Ground(b + new Vector3(0, 0, -2));
        Campfire(cf, true);
        foreach (var lp in new[] { new Vector3(-47, 0, 4), new Vector3(-47, 0, -4), new Vector3(-3, 0, 9.5f), new Vector3(3, 0, 9.5f) })
        {
            var lt = Place("town/lantern", root, Ground(b + lp), 0, 2.4f);
            var l = Gfx.PointLight(root, Vector3.zero, new Color(1, 0.65f, 0.3f), 1.8f, 10);
            l.transform.position = lt.position + Vector3.up * 2.2f;
            nightLights.Add(l);
        }
        MakeNpc(root, "greta", "Hancı Greta", "mini/character-female-e", new Vector3(0, 0, 7.6f), 0);
        MakeNpc(root, "fenwick", "Tüccar Fenwick", "mini/character-male-c", new Vector3(13, 0, -4), 0);
        MakeNpc(root, "vguard0", "Halden Muhafızı", "mini/character-knight", new Vector3(-46, 0, 3), 0, "sword", true);
        MakeNpc(root, "vguard1", "Halden Muhafızı", "mini/character-knight", new Vector3(-46, 0, -3), 0, "sword", true);
        string[] tm = { "mini/character-male-d", "mini/character-female-f", "mini/character-male-b", "mini/character-female-a", "mini/character-male-a" };
        string[] tn = { "Kasabalı Ivo", "Kasabalı Rena", "Ozan Lior", "Kasabalı Dagny", "Yaşlı Corm" };
        for (int i = 0; i < 5; i++) MakeNpc(root, "town" + i, tn[i], tm[i], new Vector3((float)rng.NextDouble() * 50 - 25, 0, (float)rng.NextDouble() * 33 - 28), 10);
        Main.I.story.C1Town(root);
    }

    // ---------------------------------------------------------------- Gözcü Kulesi
    void BuildTower(Transform root)
    {
        var rng = new System.Random(77);
        var b = root.position;
        // kule parçaları aynı ölçekle üst üste (yerel yükseklikler: taban 1.31, orta 0.46, tepe 0.13)
        float ts = 4.2f;
        Place("castle/tower-hexagon-base", root, b, 0, 1.31f * ts);
        float y = 1.31f * ts;
        for (int k = 0; k < 4; k++) { Place("castle/tower-hexagon-mid", root, b + Vector3.up * y, 0, 0.46f * ts); y += 0.46f * ts; }
        Place("castle/tower-hexagon-top", root, b + Vector3.up * y, 0, 0.42f * ts);
        for (int i = 0; i < 14; i++)
        {
            float a = Mathf.PI * 2 * i / 14;
            if (rng.NextDouble() < 0.35) continue;
            Place(rng.NextDouble() < 0.5 ? "graveyard/stone-wall-damaged" : "graveyard/stone-wall", root, Ground(b + new Vector3(Mathf.Cos(a) * 18, 0, Mathf.Sin(a) * 18)), -a * Mathf.Rad2Deg + 90, 1.6f + (float)rng.NextDouble());
        }
        for (int i = 0; i < 8; i++) Place("graveyard/gravestone-broken", root, Ground(b + new Vector3((float)rng.NextDouble() * 24 - 12, 0, (float)rng.NextDouble() * 24 - 12)), (float)rng.NextDouble() * 360, 0.8f);
        var dp = new Vector3(5, 0, -7);
        Place("graveyard/altar-wood", root, Ground(b + dp), 0, 1.0f);
        Place("graveyard/candle-multiple", root, Ground(b + dp + new Vector3(0.6f, 0, 0)) + Vector3.up * 0.95f, 0, 0.3f, false);
        Set("craft", "alchemy_table", root, new Vector3(8.6f, 0, -5.4f), -70); Set("props", "bookshelf_wood", root, new Vector3(8.2f, 0, -9.6f), -40); Set("weapons", "grimoire_1", root, dp + new Vector3(-0.35f, 0, 0), 30, false, 1.0f); Set("props", "chest_wood", root, new Vector3(2.4f, 0, -9.4f), 15); Set("tavern", "chair_wood_2", root, new Vector3(5, 0, -5.6f), 200, false);
        Gfx.PointLight(root, Vector3.zero, new Color(1, 0.75f, 0.4f), 1.4f, 6).transform.position = Ground(b + dp) + Vector3.up * 1.4f;
        Prop.Chest(root, Ground(b + dp + new Vector3(0, 0, -1.6f)), 0, new List<InvEntry> { new() { id = "note_hermit", n = 1 }, new() { id = "potion_mana", n = 2 }, new() { id = "gem_ruby", n = 1 } }, 80, "Münzevinin Sandığı");
        for (int i = 0; i < 3; i++) Enemy.Spawn("skeleton", Ground(b + new Vector3((float)rng.NextDouble() * 24 - 12, 0, -6 - (float)rng.NextDouble() * 8)) + Vector3.up * 0.2f, root, 1.2f);
        Enemy.Spawn("zombie", Ground(b + new Vector3(-8, 0, -4)) + Vector3.up * 0.2f, root, 1.1f);
        var boss = Enemy.Spawn("draugr", Ground(b + new Vector3(0, 0, -8)) + Vector3.up * 0.2f, root, 1f);
        boss.tag2 = "tower_boss";
        Main.I.story.C1Tower(root);
    }

    // ---------------------------------------------------------------- Haydut kampı
    void BuildCamp(Transform root)
    {
        var rng = new System.Random(31);
        var b = root.position;
        for (int i = 0; i < 4; i++)
        {
            float a = Mathf.PI * 2 * i / 4 + 0.4f;
            Place(i % 2 == 0 ? "nature/tent_detailedOpen" : "survival/tent", root, Ground(b + new Vector3(Mathf.Cos(a) * 9, 0, Mathf.Sin(a) * 9)), -a * Mathf.Rad2Deg - 90, 2.4f);
        }
        for (int i = 0; i < 6; i++) Place(rng.NextDouble() < 0.5 ? "survival/box-large" : "survival/barrel", root, Ground(b + new Vector3((float)rng.NextDouble() * 12 - 6, 0, (float)rng.NextDouble() * 12 - 6)), (float)rng.NextDouble() * 360, 0.9f);
        for (int i = 0; i < 46; i++)
        {
            float a = Mathf.PI * 2 * i / 46;
            if (Mathf.Sin(a) < -0.94f) continue; // giriş güneyde
            Place("survival/fence-fortified", root, Ground(b + new Vector3(Mathf.Cos(a) * 15, 0, Mathf.Sin(a) * 15)), -a * Mathf.Rad2Deg + 90, 2f);
        }
        var cf = new GameObject("CampFire").transform; cf.SetParent(root); cf.position = b;
        Campfire(cf, true);
        Set("craft", "cooking_cauldron", root, Vector3.zero, 30, false); Set("props", "bench_wood", root, new Vector3(2.4f, 0, 0.8f), 75); Set("props", "wooden_log", root, new Vector3(-0.6f, 0, -2.6f), 95); Set("tavern", "sack_2", root, new Vector3(-4.4f, 0, 3.4f), 0, false); Set("tavern", "barrel", root, new Vector3(-4.6f, 0, 4.5f), 0); Set("props", "cart", root, new Vector3(7, 0, -9), 130);
        Prop.Chest(root, Ground(b + new Vector3(-3, 0, 4)), 20, new List<InvEntry> { new() { id = "note_bandit", n = 1 }, new() { id = "potion_heal", n = 2 }, new() { id = "bow_long", n = 1 }, new() { id = "arrows", n = 1 } }, 65, "Haydut Sandığı");
        for (int i = 0; i < 4; i++) Enemy.Spawn("bandit", Ground(b + new Vector3((float)rng.NextDouble() * 12 - 6, 0, (float)rng.NextDouble() * 12 - 6)) + Vector3.up * 0.2f, root, 1f);
        Main.I.story.C1Camp(root);
    }

    void BuildShrine(Transform root)
    {
        Place("graveyard/altar-stone", root, root.position, 0, 1.3f);
        foreach (var s in new[] { -1, 1 }) Place("graveyard/pillar-large", root, Ground(root.position + new Vector3(s * 2, 0, 1.8f)), 0, 4f);
        var cm = new Material(Gfx.Mat(new Color(0.3f, 0.6f, 1f), 0.6f, true)); var cb = new MB(cm); cb.Cyl(Vector3.zero, 0.2f, 0.001f, 0.5f, Color.white, cm, 6); cb.Tube(Vector3.zero, Vector3.down * 0.34f, 0.2f, 0.001f, new Color(0.8f, 0.85f, 1), cm, 6);
        for (int i = 0; i < 3; i++) { float ca = i * 2.1f; var cp = new Vector3(Mathf.Cos(ca) * 0.42f, -0.1f, Mathf.Sin(ca) * 0.42f); cb.Cyl(cp, 0.05f, 0.001f, 0.16f, Color.white, cm, 5); cb.Tube(cp, cp + Vector3.down * 0.12f, 0.05f, 0.001f, Color.white, cm, 5); }
        var cry = Gfx.MeshObj(root, cb, "ShrineCrystal"); cry.transform.localPosition = Vector3.up * 2.05f; cry.AddComponent<Floaty>();
        Gfx.PointLight(root, Vector3.up * 2.2f, new Color(0.5f, 0.8f, 1f), 2, 9);
        Prop.Make(root, root.position + new Vector3(0, 0, -0.9f), new Vector3(2, 2.5f, 1), "use", "[E] Sunakta dua et", Pray).once = false;
    }

    void Pray()
    {
        if (Game.flags.TryGetValue("shrine_day", out var d) && d is int dd && dd == Game.day) { Game.Msg("Sunak bugün sana zaten şifa verdi."); return; }
        Game.flags["shrine_day"] = Game.day;
        Game.hp = Game.hpMax; Game.mp = Game.mpMax; Game.sp = Game.spMax;
        Sfx.Play("heal");
        Game.Msg("Mavi ışık içini ısıtıyor. Yaraların kapandı.");
        Game.Changed_();
    }

    // string.GetHashCode oturumdan oturuma değişebilir; kayıtların tutması için sabit özet
    static int StableHash(string s) { int h = 17; foreach (char c in s) h = unchecked(h * 31 + c); return h; }

    void BuildRuin(Transform root, string id)
    {
        var rng = new System.Random(StableHash(id));
        var b = root.position;
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI * 2 * i / 10;
            Place(rng.NextDouble() < 0.6 ? "graveyard/pillar-square" : "graveyard/column-large", root, Ground(b + new Vector3(Mathf.Cos(a) * 10, 0, Mathf.Sin(a) * 10)), (float)rng.NextDouble() * 360, 1.5f + (float)rng.NextDouble() * 3);
        }
        for (int i = 0; i < 6; i++) Place(new[] { "graveyard/gravestone-round", "graveyard/gravestone-cross", "graveyard/debris", "graveyard/crypt-small" }[rng.Next(4)], root, Ground(b + new Vector3((float)rng.NextDouble() * 14 - 7, 0, (float)rng.NextDouble() * 14 - 7)), (float)rng.NextDouble() * 360, 1.1f);
        string[][] pool = { new[] { "potion_heal", "1" }, new[] { "potion_mana", "1" }, new[] { "gem_ruby", "1" }, new[] { "armor_chain", "1" }, new[] { "sword_steel", "1" }, new[] { "dagger_glass", "1" }, new[] { "abyss_shard", "2" }, new[] { "arrows", "1" } };
        var items = new List<InvEntry>();
        for (int i = 0; i < 3; i++) { var e = pool[rng.Next(pool.Length)]; items.Add(new InvEntry { id = e[0], n = int.Parse(e[1]) }); }
        Prop.Chest(root, Ground(b + new Vector3(0, 0, -2.5f)), 0, items, rng.Next(15, 61), "Eski Sandık");
        int cnt = 2 + rng.Next(2);
        for (int i = 0; i < cnt; i++) Enemy.Spawn(rng.NextDouble() < 0.7 ? "skeleton" : "zombie", Ground(b + new Vector3((float)rng.NextDouble() * 14 - 7, 0, (float)rng.NextDouble() * 14 - 7)) + Vector3.up * 0.2f, root, 1f + Game.level * 0.05f);
    }
}
