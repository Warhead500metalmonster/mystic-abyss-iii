using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Yüksek poligon: indirilen modelin her üçgeni dörde bölünür, yeni köşeler PN eğrisine oturur; omuz, baş ve kaya siluetleri yuvarlanır.
// Keskin kenarlar (kılıç ağzı, kemer) korunur, aynı yerdeki köşeler aynı kaydırılır: dikiş açılmaz. Hesap arka planda.
public static class Hi
{
    public class Src { public Vector3[] v, n; public Vector2[] uv; public BoneWeight[] w; public int[][] t; }
    class Job { public Task<Src> task; public Mesh mesh; public Matrix4x4[] bind; public string name; }
    static readonly Dictionary<Mesh, Job> jobs = new();

    public static Src Split(Src s)
    {
        int nv = s.v.Length; var sum = new Dictionary<Vector3Int, (Vector3 n, float d)>(nv); Vector3Int K(Vector3 p) => new(Mathf.RoundToInt(p.x * 20000), Mathf.RoundToInt(p.y * 20000), Mathf.RoundToInt(p.z * 20000));
        var key = new Vector3Int[nv]; for (int i = 0; i < nv; i++) { var k = key[i] = K(s.v[i]); sum.TryGetValue(k, out var a); sum[k] = (a.n + s.n[i], 1); }
        for (int i = 0; i < nv; i++) { var a = sum[key[i]]; float d = Vector3.Dot(a.n.normalized, s.n[i]); if (d < a.d) sum[key[i]] = (a.n, d); }
        var wn = new Vector3[nv]; var cr = new float[nv]; for (int i = 0; i < nv; i++) { var a = sum[key[i]]; wn[i] = a.n.normalized; cr[i] = Mathf.Clamp01((a.d - 0.62f) / 0.3f); }
        var v = new List<Vector3>(s.v); var n = new List<Vector3>(s.n); var uv = new List<Vector2>(s.uv); var w = s.w != null ? new List<BoneWeight>(s.w) : null; var mid = new Dictionary<long, int>(nv * 3); var o = new Src { t = new int[s.t.Length][] };
        int M(int a, int b)
        {
            if (a > b) (a, b) = (b, a); long k = (long)a << 32 | (uint)b; if (mid.TryGetValue(k, out int m)) return m; var e = s.v[b] - s.v[a]; var off = (wn[b] * Vector3.Dot(e, wn[b]) - wn[a] * Vector3.Dot(e, wn[a])) * 0.125f * Mathf.Min(cr[a], cr[b]); off = Vector3.ClampMagnitude(off, e.magnitude * 0.16f);
            m = mid[k] = v.Count; v.Add((s.v[a] + s.v[b]) * 0.5f + off); n.Add((s.n[a] + s.n[b]).normalized); uv.Add((s.uv[a] + s.uv[b]) * 0.5f); if (w != null) w.Add(Mix(s.w[a], s.w[b])); return m;
        }
        for (int q = 0; q < s.t.Length; q++)
        {
            var t = s.t[q]; var r = o.t[q] = new int[t.Length * 4]; int j = 0;
            for (int i = 0; i < t.Length; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2], x = M(a, b), y = M(b, c), z = M(c, a); r[j++] = a; r[j++] = x; r[j++] = z; r[j++] = x; r[j++] = b; r[j++] = y; r[j++] = z; r[j++] = y; r[j++] = c; r[j++] = x; r[j++] = y; r[j++] = z; }
        }
        o.v = v.ToArray(); o.n = n.ToArray(); o.uv = uv.ToArray(); o.w = w?.ToArray(); return o;
    }
    static BoneWeight Mix(BoneWeight a, BoneWeight b)
    {
        System.Span<int> id = stackalloc int[8]; System.Span<float> w = stackalloc float[8]; int n = 0;
        void Put(System.Span<int> id, System.Span<float> w, int i, float x) { if (x <= 0) return; for (int k = 0; k < n; k++) if (id[k] == i) { w[k] += x; return; } id[n] = i; w[n++] = x; }
        Put(id, w, a.boneIndex0, a.weight0); Put(id, w, a.boneIndex1, a.weight1); Put(id, w, a.boneIndex2, a.weight2); Put(id, w, a.boneIndex3, a.weight3); Put(id, w, b.boneIndex0, b.weight0); Put(id, w, b.boneIndex1, b.weight1); Put(id, w, b.boneIndex2, b.weight2); Put(id, w, b.boneIndex3, b.weight3);
        for (int i = 0; i < Mathf.Min(4, n); i++) { int m = i; for (int k = i + 1; k < n; k++) if (w[k] > w[m]) m = k; (id[i], id[m]) = (id[m], id[i]); (w[i], w[m]) = (w[m], w[i]); }
        float s = w[0] + w[1] + w[2] + w[3]; if (s <= 0) return a; return new BoneWeight { boneIndex0 = id[0], weight0 = w[0] / s, boneIndex1 = n > 1 ? id[1] : 0, weight1 = w[1] / s, boneIndex2 = n > 2 ? id[2] : 0, weight2 = w[2] / s, boneIndex3 = n > 3 ? id[3] : 0, weight3 = w[3] / s };
    }

    // modelin parçaları yüklenirken sıraya alınır
    public static void Queue(List<(Mesh m, Src s)> l, Matrix4x4[] bind)
    {
        var src = new List<(TaskCompletionSource<Src> c, Src s)>(); foreach (var (m, s) in l) { int n = 0; foreach (var t in s.t) n += t.Length / 3; if (n is < 12 or > 4500) continue; var c = new TaskCompletionSource<Src>(); jobs[m] = new Job { task = c.Task, bind = bind, name = m.name + "+" }; src.Add((c, s)); }
        Task.Run(() => { foreach (var (c, s) in src) try { c.SetResult(Split(s)); } catch (System.Exception e) { c.SetException(e); } });
    }
    public static bool On => Cfg.Get("poly") > 0.5f;
    public static Mesh Of(Mesh m)
    {
        if (!m || !On || !jobs.TryGetValue(m, out var j)) return m; if (j.mesh) return j.mesh; Src s; try { s = j.task.Result; } catch (System.Exception e) { Debug.LogError("[hi] " + m.name + " " + e.InnerException); jobs.Remove(m); return m; }
        var o = new Mesh { name = j.name, indexFormat = s.v.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; o.vertices = s.v; o.normals = s.n; o.uv = s.uv; o.subMeshCount = s.t.Length; for (int i = 0; i < s.t.Length; i++) o.SetTriangles(s.t[i], i, false); if (s.w != null) { o.boneWeights = s.w; o.bindposes = j.bind; } o.bounds = m.bounds; o.RecalculateBounds(); return j.mesh = o;
    }
}
