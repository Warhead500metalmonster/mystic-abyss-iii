using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// --auto=feet: her canlının en alçak noktasının zemine uzaklığı (düzde ve yokuşta, dururken ve yürürken). Eksi değer gömülmedir.
public static class FeetTest
{
    static readonly Mesh bake = new(); static readonly List<Vector3> vs = new();
    static float Low(GameObject g, World w)
    {
        var own = new List<Collider>(); foreach (var cl in g.GetComponentsInChildren<Collider>()) if (cl.enabled) { cl.enabled = false; own.Add(cl); } Physics.SyncTransforms();   // kendi çarpışma kabına çarpmasın
        float lo = 99; foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            if (r.name == "Blob" || !r.enabled || r is ParticleSystemRenderer || r.GetComponent<TextMesh>()) continue; Matrix4x4 m; if (r is SkinnedMeshRenderer sk) { sk.BakeMesh(bake, true); bake.GetVertices(vs); m = sk.transform.localToWorldMatrix; } else if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.isReadable) { mf.sharedMesh.GetVertices(vs); m = mf.transform.localToWorldMatrix; } else continue;
            foreach (var v in vs) { var p = m.MultiplyPoint3x4(v); foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + 2, p.z), Vector3.down, 6, 1, QueryTriggerInteraction.Ignore)) if (h.collider is MeshCollider) lo = Mathf.Min(lo, p.y - h.point.y); }
        }
        foreach (var cl in own) cl.enabled = true; return lo;
    }
    public static IEnumerator Run(string dir)
    {
        var m = Main.I; var p = PlayerController.I; p.invuln = true; m.story.enabled = false; var w = m.world; var c = World.VARNHOLD + new Vector3(-80, 0, -14); Vector3 slope = c; float best = 0; for (int i = 0; i < 4000; i++) { var q = c + new Vector3(Random.Range(-160f, 60f), 0, Random.Range(-160f, 160f)); float s = Mathf.Abs(w.Height(q.x + 2, q.z) - w.Height(q.x - 2, q.z)) / 4; if (s < 0.5f && s > best && w.Height(q.x, q.z) > World.WATER_Y + 3) { best = s; slope = q; } }
        string[] ks = { "bandit", "guard", "skeleton", "zombie", "wolf", "rat", "crawler" }; string bad = "";
        foreach (var (nm, o0) in new[] { ("duz", c), ("yokus", slope) })
        {
            w.Prebuild(o0, 1); p.Teleport(w.Ground(o0) + Vector3.up * 0.3f, 90); yield return new WaitForSeconds(1.5f); var es = new List<(string, GameObject, Enemy, Npc)>();
            for (int i = 0; i < ks.Length; i++) { var e = Enemy.Spawn(ks[i], w.Ground(o0 + new Vector3(5, 0, -5 + i * 1.6f)) + Vector3.up * 0.2f, w.transform); e.calm = true; es.Add((ks[i], e.gameObject, e, null)); }
            foreach (var (id, mdl) in new[] { ("koylu", "mini/character-female-a"), ("kesis", "graveyard/character-keeper") }) { var n = Npc.Spawn(w.transform, "t_" + id + nm, id, mdl, w.Ground(o0 + new Vector3(4, 0, es.Count * 1.6f - 6)) + Vector3.up * 0.2f, 0); es.Add((id, n.gameObject, null, n)); }
            p.SetTp(true); yield return new WaitForSeconds(2.5f); p.pitch = 12; yield return null; Main.Shot($"{dir}/f_{nm}.png"); string s = $"[test] {nm} dururken: "; foreach (var (k, g, _, _) in es) { float l = Low(g, w); s += $"{k}={l:F2} "; if (l < -0.1f || l > 0.15f) bad += nm + ":" + k + " "; } float pl = Low(p.gameObject, w); s += $"oyuncu={pl:F2}"; if (pl < -0.1f || pl > 0.15f) bad += nm + ":oyuncu "; Debug.Log(s);
            foreach (var (k, g, e, n) in es) if (n) n.WalkTo(n.transform.position + new Vector3(9, 0, 0)); p.autoWalk = true; yield return new WaitForSeconds(1.2f); s = $"[test] {nm} yururken: "; float[] mn = new float[es.Count + 1]; for (int f = 0; f < 12; f++) { for (int i = 0; i < es.Count; i++) mn[i] = Mathf.Min(mn[i], Low(es[i].Item2, w)); mn[^1] = Mathf.Min(mn[^1], Low(p.gameObject, w)); yield return new WaitForSeconds(0.07f); }
            Main.Shot($"{dir}/f_{nm}2.png"); for (int i = 0; i < es.Count; i++) if (es[i].Item4) s += $"{es[i].Item1}={mn[i]:F2} "; s += $"oyuncu={mn[^1]:F2}"; Debug.Log(s); p.autoWalk = false; yield return new WaitForSeconds(0.2f); foreach (var (_, g, _, _) in es) Object.Destroy(g);
        }
        // şehir kapısından ve köy meydanından yürüyerek geçiş
        p.SetTp(false); p.Teleport(w.Ground(World.VARNHOLD + new Vector3(-64, 0, 0)) + Vector3.up * 0.3f, 90); p.pitch = 0; yield return new WaitForSeconds(0.6f); p.autoWalk = true; yield return new WaitForSeconds(2.2f); Main.Shot($"{dir}/f_kapi.png"); yield return new WaitForSeconds(5.5f); p.autoWalk = false; Main.Shot($"{dir}/f_kapi2.png"); yield return null;
        Debug.Log($"[test] kapidan gecti={(p.transform.position - World.VARNHOLD).x > -42} x={(p.transform.position - World.VARNHOLD).x:F1}");
        Debug.Log("[test] gomulen/havada: " + (bad == "" ? "yok" : bad)); Application.Quit();
    }
}
