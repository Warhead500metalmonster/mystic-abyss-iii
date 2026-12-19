using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 3 boyutlu ağaçlar: yakında gerçek model, LOD metreden uzakta aynı ağacın açılışta çizilmiş resmi (impostor).
// Geçişi shader yapar (_Lod), işlemciye yük binmez.
public static class Trees
{
    public class Sub { public Material mat; public Vector3[] v, n; public Vector2[] uv; public Color[] c; public ushort[] idx; }
    public class Kind { public string name; public float radius; public Sub[] subs; public Material sprite; }

    public static float lod = 70;
    public static List<Kind> all;
    static readonly List<Material> meshMats = new(), spriteMats = new();

    public static void SetLod(float m)
    {
        lod = m;
        foreach (var x in meshMats) x.SetFloat("_Lod", m);
        foreach (var x in spriteMats) x.SetFloat("_Lod", -m);
    }

    public static void Ensure()
    {
        if (all != null && all[0].sprite) return;
        all = new(); meshMats.Clear(); spriteMats.Clear();
        using var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Rig/trees").bytes));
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
                b.mat = new Material(Gfx.MatTex(Gfx.Tex(tex), Color.white, 0, true, wood ? 0 : 0.4f)); b.mat.SetFloat("_Affine", 0);
                if (!wood) b.mat.SetFloat("_Sway", 0.05f);
                meshMats.Add(b.mat); kind.subs[s] = b;
            }
            kind.sprite = new Material(Gfx.MatTex(Impostor(kind), Color.white, 0, true, 0.45f));
            kind.sprite.SetFloat("_Affine", 0); kind.sprite.SetFloat("_Billboard", 1); spriteMats.Add(kind.sprite);
            all.Add(kind);
        }
        SetLod(lod);
    }

    static Texture2D Impostor(Kind k)
    {
        const int H = 160; int W = Mathf.CeilToInt(H * k.radius * 2 / 8) * 8;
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
