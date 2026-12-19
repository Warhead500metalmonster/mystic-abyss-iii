using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 3 boyutlu ağaçlar: yakında gerçek model, LOD metreden uzakta aynı ağacın açılışta çizilmiş resmi (impostor).
// Geçişi shader yapar (_Lod), işlemciye yük binmez.
public static class Trees
{
    public class Sub { public Material mat, near; public Vector3[] v, n; public Vector2[] uv; public Color[] c; public ushort[] idx; }
    public class Kind { public string name; public float radius; public Sub[] subs; public Material sprite; }

    public static float lod = 70;
    public static List<Kind> all;
    static readonly List<Material> meshMats = new(), spriteMats = new(), smallMesh = new(), smallSprite = new();
    // bitkiler (Rig/plants): all listesinde ağaçlardan sonra gelir
    public const int FERN = 6, FERN2 = 7, DOCK = 8, NETTLE = 9, SORREL = 10, BUSH = 11, WILLOW = 12, BERRY = 13, TALL = 14, TUFT = 15, PINK = 16, RED = 17, PURPLE = 18, YELLOW = 19, WHITE = 20;
    static bool Small(int k) => k is FERN or FERN2 or SORREL or >= TALL;
    public static void SetSmall(float lod, float far) { foreach (var x in smallMesh) x.SetFloat("_Lod", lod); foreach (var x in smallSprite) { x.SetFloat("_Lod", -lod); x.SetFloat("_Far", far); } }

    public static void SetLod(float m)
    {
        lod = m;
        foreach (var x in meshMats) x.SetFloat("_Lod", m);
        foreach (var x in spriteMats) x.SetFloat("_Lod", -m);
    }

    public static void Ensure()
    {
        if (all != null && all[0].sprite) return;
        all = new(); meshMats.Clear(); spriteMats.Clear(); smallMesh.Clear(); smallSprite.Clear();
        Read("trees", false); Read("plants", true); SetLod(lod);
    }

    static void Read(string file, bool plant)
    {
        using var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Rig/" + file).bytes));
        string S() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
        int count = r.ReadInt32();
        for (int k = 0; k < count; k++)
        {
            var kind = new Kind { name = S(), radius = r.ReadSingle() };
            kind.subs = new Sub[r.ReadInt32()];
            for (int s = 0; s < kind.subs.Length; s++)
            {
                string tex = S(); bool wood = tex.StartsWith("C/"); int nv = r.ReadInt32(), ni = r.ReadInt32();
                var b = new Sub { v = new Vector3[nv], n = new Vector3[nv], uv = new Vector2[nv], c = new Color[nv], idx = new ushort[ni] };
                for (int i = 0; i < nv; i++)
                {
                    var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    var n = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    b.uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); b.v[i] = p;
                    // yapraklar tek bir top gibi ışık alır; içi ve altı koyu kalır
                    b.n[i] = wood ? n : new Vector3(p.x, (p.y - 0.5f) * 0.7f + 0.12f, p.z).normalized;
                    float ao = wood ? Mathf.Lerp(0.85f, 0.5f, p.y) : Mathf.Lerp(0.42f, 1f, Mathf.Clamp01(new Vector2(p.x, p.z).magnitude / kind.radius * 0.75f + (p.y - 0.25f) * 0.6f));
                    b.c[i] = new Color(ao, ao, ao, 1);
                }
                for (int i = 0; i < ni; i++) b.idx[i] = r.ReadUInt16();
                int id = all.Count; if (plant)
                {
                    // yaprakların iki yüzü de görünür; ot ve çiçek zeminle aynı ışığı alır
                    var two = new ushort[ni * 2]; for (int i = 0; i < ni; i += 3) { two[i] = b.idx[i]; two[i + 1] = b.idx[i + 1]; two[i + 2] = b.idx[i + 2]; two[ni + i] = b.idx[i]; two[ni + i + 1] = b.idx[i + 2]; two[ni + i + 2] = b.idx[i + 1]; } b.idx = two;
                    bool ball = id is BUSH or WILLOW or BERRY; for (int i = 0; i < nv; i++) { var q = b.v[i]; b.n[i] = (ball ? new Vector3(q.x, q.y * 0.8f + 0.1f, q.z) : new Vector3(q.x * 0.35f, 1, q.z * 0.35f)).normalized; float ao = ball ? Mathf.Lerp(0.7f, 1.7f, q.y * 0.65f + new Vector2(q.x, q.z).magnitude * 0.5f) : Mathf.Lerp(0.85f, 1.75f, q.y * 1.3f); b.c[i] = new Color(ao, ao, ao, 1); }
                }
                b.mat = new Material(Gfx.MatTex(Gfx.Tex(tex), Color.white, 0, true, wood ? 0 : 0.4f)); b.mat.SetFloat("_Affine", 0);
                if (!wood) { b.mat.SetFloat("_Sway", plant ? 0.012f : 0.05f); b.mat.SetFloat("_Leaf", 1); } b.near = new Material(b.mat); b.near.SetFloat("_Sway", 0);
                (plant && Small(id) ? smallMesh : meshMats).Add(b.mat); kind.subs[s] = b;
            }
            kind.sprite = new Material(Gfx.MatTex(Impostor(kind), Color.white, 0, true, 0.45f));
            kind.sprite.SetFloat("_Affine", 0); kind.sprite.SetFloat("_Leaf", 1); kind.sprite.SetFloat("_Billboard", 2); (plant && Small(all.Count) ? smallSprite : spriteMats).Add(kind.sprite); if (plant) kind.sprite.SetFloat("_Sway", 0.03f);
            all.Add(kind);
        }
    }

    static Texture2D Impostor(Kind k)
    {
        int H = all.Count >= FERN ? 72 : 160; int W = Mathf.CeilToInt(H * k.radius * 2 / 8) * 8;
        var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var cb = new UnityEngine.Rendering.CommandBuffer(); var made = new List<Object>();
        cb.SetRenderTarget(rt); cb.ClearRenderTarget(true, true, new Color(0.1f, 0.14f, 0.06f, 0));
        cb.SetViewProjectionMatrices(Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.Translate(new Vector3(0, 0, 3)), Matrix4x4.Ortho(-k.radius, k.radius, 0, 1, 0.1f, 8));
        foreach (var s in k.subs)
        {
            var m = new Mesh { vertices = s.v, uv = s.uv, colors = s.c }; m.SetTriangles(s.idx, 0);
            var mt = new Material(Resources.Load<Shader>("Shaders/Impostor")); mt.SetTexture("_BaseMap", s.mat.GetTexture("_BaseMap")); mt.SetFloat("_Cut", s.mat.GetFloat("_Cutoff"));
            cb.DrawMesh(m, Matrix4x4.identity, mt, 0, 0); made.Add(m); made.Add(mt);
        }
        Graphics.ExecuteCommandBuffer(cb); cb.Release();
        var old = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "imp_" + k.name };
        t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
        RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
        foreach (var o in made) Object.Destroy(o);
        return t;
    }
}
