using System.Collections.Generic;
using UnityEngine;

// Mystic Abyss II havası: elde kandil, ışık haleleri, ışık hüzmeleri, uçuşan közler. Hepsi sahnede gerçek ışık ve sprite; ekran filtresi yok.
public class HaloFx : MonoBehaviour
{
    Light l; float size, baseI, pull; MeshRenderer mr; MaterialPropertyBlock pb; Color col; static Mesh quad; static Material mat; static readonly int BC = Shader.PropertyToID("_BaseColor");
    static Texture2D tex;
    public static Texture2D Tex()
    {
        if (tex) return tex; const int N = 64; tex = new Texture2D(N, N, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        // gözle bakınca düzgün sönen düşüş: sert disk kenarı kalmaz
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float k = Mathf.Clamp01(1 - new Vector2(x - 31.5f, y - 31.5f).magnitude / 31f), a = Mathf.Pow(k, 3.4f); tex.SetPixel(x, y, new Color(a, a, a, 1)); }
        tex.Apply(); return tex;
    }
    public static Material Add(Texture2D t, int q = 3050)
    {
        var m = new Material(Gfx.MatTex(t, Color.white, 0, true, 0, true)); m.SetFloat("_NoFog", 1); m.SetFloat("_Affine", 0); m.SetFloat("_SrcBlend", 1); m.SetFloat("_DstBlend", 1); m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0); m.renderQueue = q; return m;
    }
    public static Mesh Quad() { if (!quad) { quad = new Mesh { vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, colors = new[] { Color.white, Color.white, Color.white, Color.white } }; quad.triangles = new[] { 0, 3, 2, 0, 2, 1 }; } return quad; }

    public static HaloFx Make(Transform p, Vector3 pos, Color c, float size, float strength, Light l = null)
    {
        if (!mat) mat = Add(Tex());
        var g = new GameObject("Halo"); g.transform.SetParent(p, false); g.transform.localPosition = pos; g.AddComponent<MeshFilter>().sharedMesh = Quad();
        var h = g.AddComponent<HaloFx>(); h.mr = g.AddComponent<MeshRenderer>(); h.mr.sharedMaterial = mat; h.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        h.size = size; h.col = c * strength; h.l = l; h.baseI = l ? Mathf.Max(0.01f, l.intensity) : 1; h.pb = new MaterialPropertyBlock(); return h;
    }
    void LateUpdate()
    {
        var cam = Camera.main; if (!cam) return; var d = transform.parent.position - transform.position; float dist = Vector3.Distance(cam.transform.position, transform.position);
        bool on = dist < 95 && (!l || l.enabled && l.isActiveAndEnabled); if (mr.enabled != on) mr.enabled = on; if (!on) return;
        float k = (l ? Mathf.Clamp(l.intensity / baseI, 0, 1.6f) : 1) * Cfg.halo; k *= Mathf.Clamp01((dist - 0.7f) * 0.8f) * Mathf.Clamp01((95 - dist) / 35);
        transform.rotation = cam.transform.rotation; var ls = transform.parent.lossyScale; float s = size * (0.94f + 0.06f * k); transform.localScale = new Vector3(s / ls.x, s / ls.y, s / ls.z);
        pb.SetVector(BC, new Vector4(col.r * k, col.g * k, col.b * k, 1)); mr.SetPropertyBlock(pb);
    }

    // eğik ışık hüzmesi: kesişen üç düzlem, kenarları yumuşak, aşağı doğru söner
    static Material shaftMat;
    public static void Shaft(Transform p, Vector3 from, Vector3 to, float w0, float w1, Color c)
    {
        if (!shaftMat)
        {
            var t = new Texture2D(16, 1, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; for (int x = 0; x < 16; x++) { float a = Mathf.Pow(Mathf.Sin((x + 0.5f) / 16f * Mathf.PI), 1.6f); t.SetPixel(x, 0, new Color(a, a, a, 1)); }
            t.Apply(); shaftMat = Add(t, 3040);
        }
        var v = new List<Vector3>(); var cl = new List<Color>(); var uv = new List<Vector2>(); var tr = new List<int>(); var ax = (to - from).normalized; var r = Vector3.Cross(ax, Mathf.Abs(ax.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var u = Vector3.Cross(r, ax);
        for (int k = 0; k < 3; k++)
        {
            float an = k * Mathf.PI / 3; var sd = r * Mathf.Cos(an) + u * Mathf.Sin(an); int b = v.Count;
            for (int ring = 0; ring < 4; ring++) { float f = ring / 3f, w = Mathf.Lerp(w0, w1, f) * 0.5f; var o = Vector3.Lerp(from, to, f); var q = c * ((1 - f * 0.92f) * 0.95f); q.a = 1; v.Add(o - sd * w); v.Add(o + sd * w); cl.Add(q); cl.Add(q); uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); }
            for (int ring = 0; ring < 3; ring++) { int a = b + ring * 2; tr.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 }); }
        }
        var m = new Mesh(); m.SetVertices(v); m.SetColors(cl); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateNormals(); var g = new GameObject("Shaft"); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = shaftMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}

// oyuncunun kandili + havadaki közler / ateş böcekleri
public class Mood : MonoBehaviour
{
    public static Mood I; public static float dark; public static Color mote = new(1, 0.55f, 0.2f); public static float motes = 1, mist; public static Color mistCol = Color.gray;   // dark: 0 gündüz, 1 zifiri
    Light lamp; Mesh mesh; const int N = 110; readonly Vector3[] p = new Vector3[N], vel = new Vector3[N]; readonly float[] seed = new float[N]; readonly Vector3[] vs = new Vector3[N * 4]; readonly Color[] cs = new Color[N * 4]; MeshRenderer mr;
    public static void Ensure() { if (!I) { var g = new GameObject("Mood"); DontDestroyOnLoad(g); I = g.AddComponent<Mood>(); g.AddComponent<LightShade>(); g.AddComponent<MistFx>(); } }
    void Awake()
    {
        var lg = new GameObject("Kandil"); lg.transform.SetParent(transform); lamp = lg.AddComponent<Light>(); lamp.type = LightType.Point; lamp.color = new Color(1, 0.6f, 0.3f); lamp.range = 13; lamp.shadows = LightShadows.None; lamp.renderMode = LightRenderMode.ForcePixel;
        mesh = new Mesh(); mesh.MarkDynamic(); mesh.vertices = vs; var t = new int[N * 6]; for (int i = 0; i < N; i++) { int a = i * 4, b = i * 6; t[b] = a; t[b + 1] = a + 3; t[b + 2] = a + 2; t[b + 3] = a; t[b + 4] = a + 2; t[b + 5] = a + 1; seed[i] = Random.value * 100; p[i] = Vector3.one * 9999; }
        mesh.triangles = t; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; mr = gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = HaloFx.Add(null, 3060);
    }
    void LateUpdate()
    {
        var pl = PlayerController.I; var cam = Camera.main; bool on = pl && cam && dark > 0.02f; lamp.enabled = on; mr.enabled = on && motes > 0; if (!on) return;
        float t = Time.time; lamp.transform.position = pl.transform.position + Vector3.up * 1.7f + cam.transform.right * 0.3f + cam.transform.forward * 0.15f;
        lamp.intensity = dark * (2.3f + Mathf.Sin(t * 8) * 0.06f + Mathf.Sin(t * 19) * 0.04f);
        if (motes <= 0) return; var c0 = cam.transform.position; var rt = cam.transform.right; var up = cam.transform.up; float dt = Mathf.Min(Time.deltaTime, 0.05f);
        for (int i = 0; i < N; i++)
        {
            if ((p[i] - c0).sqrMagnitude > 190) { p[i] = c0 + new Vector3(Random.Range(-12f, 12f), Random.Range(-2.5f, 4), Random.Range(-12f, 12f)); vel[i] = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0.05f, 0.4f), Random.Range(-0.15f, 0.15f)); }
            float s = seed[i]; p[i] += (vel[i] + new Vector3(Mathf.Sin(t * 0.9f + s), 0, Mathf.Cos(t * 0.7f + s * 2)) * 0.12f) * dt;
            float d = Vector3.Distance(p[i], c0), b = Mathf.Clamp01((d - 0.8f) * 0.7f) * Mathf.Clamp01((13.5f - d) / 4) * (0.45f + 0.55f * Mathf.Sin(t * (1.4f + s % 2) + s)) * dark * (i < N * motes * Cfg.motes ? 1 : 0); b = Mathf.Max(0, b);
            float z = 0.012f + (s % 1) * 0.02f; Vector3 a = rt * z, u = up * z; int k = i * 4; vs[k] = p[i] - a - u; vs[k + 1] = p[i] + a - u; vs[k + 2] = p[i] + a + u; vs[k + 3] = p[i] - a + u; var c = mote * b; c.a = 1; cs[k] = cs[k + 1] = cs[k + 2] = cs[k + 3] = c;
        }
        mesh.vertices = vs; mesh.colors = cs;
    }
}

// yere yakın, ağır ağır sürüklenen sis öbekleri; oyuncunun çevresinde yenilenir
public class MistFx : MonoBehaviour
{
    const int N = 20; readonly Transform[] t = new Transform[N]; readonly MeshRenderer[] r = new MeshRenderer[N]; readonly float[] seed = new float[N]; MaterialPropertyBlock pb; bool made;
    static readonly int BC = Shader.PropertyToID("_BaseColor");
    void Make()
    {
        made = true; pb = new MaterialPropertyBlock(); const int W = 64, H = 32; var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "mist" };
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W * 2 - 1, v = (y + 0.5f) / H * 2 - 1, n = Mathf.PerlinNoise(x * 0.11f + 5, y * 0.17f) * 0.7f + Mathf.PerlinNoise(x * 0.27f, y * 0.33f + 9) * 0.3f;
                float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01(1 - Mathf.Sqrt(u * u + v * v))) * Mathf.Clamp01(n * 1.7f - 0.2f); tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply(); var m = new Material(Gfx.MatTex(tex, new Color(1, 1, 1, 0.97f), 0, false, 0, true)); m.SetFloat("_NoFog", 1); m.SetFloat("_Affine", 0); m.SetFloat("_Cull", 0); m.SetFloat("_ZWrite", 0); m.renderQueue = 3020;
        for (int i = 0; i < N; i++) { var g = new GameObject("Mist"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = HaloFx.Quad(); r[i] = g.AddComponent<MeshRenderer>(); r[i].sharedMaterial = m; r[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t[i] = g.transform; t[i].position = Vector3.one * 9999; seed[i] = Random.value * 50; }
    }
    void LateUpdate()
    {
        var pl = PlayerController.I; var cam = Camera.main; float k = Mood.mist * Cfg.mist * (Volumetric.On ? 0.4f : 1); bool on = pl && cam && k > 0.02f;
        if (!made) { if (!on) return; Make(); }
        var w = Main.I ? Main.I.world : null; float R = w ? 58 : 17; var c0 = cam ? cam.transform.position : Vector3.zero;
        for (int i = 0; i < N; i++)
        {
            if (r[i].enabled != on) r[i].enabled = on; if (!on) continue;
            var p = t[i].position; float d = new Vector2(p.x - c0.x, p.z - c0.z).magnitude, s = seed[i];
            if (d > R) { float a = Random.value * 6.283f, q = (d > R * 2 ? Random.Range(0.25f, 0.98f) : 0.97f) * R; p = new Vector3(c0.x + Mathf.Cos(a) * q, 0, c0.z + Mathf.Sin(a) * q); if (w) p = w.Ground(p); else p.y = pl.transform.position.y; float sz = w ? 20 + s % 12 : 7 + s % 3; t[i].localScale = new Vector3(sz, sz * (w ? 0.2f : 0.24f), 1); p.y += sz * 0.055f; d = q; }
            p += new Vector3(0.5f, 0, 0.3f) * (Time.deltaTime * (w ? 0.9f : 0.3f)); t[i].position = p; t[i].rotation = Quaternion.Euler(0, cam.transform.eulerAngles.y, 0);
            float al = k * Mathf.Clamp01((d - R * 0.1f) / (R * 0.22f)) * Mathf.Clamp01((R - d) / (R * 0.25f)) * (0.75f + 0.25f * Mathf.Sin(Time.time * 0.3f + s)); var c = Mood.mistCol.linear; pb.SetVector(BC, new Vector4(c.r, c.g, c.b, al)); r[i].SetPropertyBlock(pb);
        }
    }
}

// Meşale gölgeleri pahalıdır: yalnız oyuncuya en yakın N lamba gölge düşürür
public class LightShade : MonoBehaviour
{
    public static readonly List<Light> all = new(); float t;
    void Update()
    {
        if ((t -= Time.unscaledDeltaTime) > 0) return; t = 0.35f; int n = (int)Cfg.Get("lshadow"); var cam = Camera.main; if (!cam) return; var p = cam.transform.position; all.RemoveAll(l => !l);
        all.Sort((a, b) => Key(a, p).CompareTo(Key(b, p))); for (int i = 0; i < all.Count; i++) { var want = i < n && Key(all[i], p) < 500 ? LightShadows.Soft : LightShadows.None; if (all[i].shadows != want) { all[i].shadows = want; all[i].shadowStrength = 0.85f; all[i].shadowNearPlane = 0.25f; all[i].shadowBias = 0.6f; all[i].shadowNormalBias = 0.5f; } }
    }
    static float Key(Light l, Vector3 p) => !l.isActiveAndEnabled || l.intensity < 0.05f ? 9999 : (l.transform.position - p).sqrMagnitude * (l.shadows != LightShadows.None ? 0.75f : 1);
}

// havada ağır ağır dönen kristal
public class Floaty : MonoBehaviour { Vector3 p0; void Start() => p0 = transform.localPosition; void Update() { transform.localPosition = p0 + Vector3.up * Mathf.Sin(Time.time * 1.1f) * 0.08f; transform.localRotation = Quaternion.Euler(0, Time.time * 22, 0); } }
