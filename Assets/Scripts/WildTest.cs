using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// --auto=wild (--part=0..2): açık dünya yerlerinin her türünden birini gezer, resim çeker, sayar.
// --auto=wildrun: dünyayı boydan boya koşar; yol üstünde kaç yer, hayvan, yolcu görüldüğünü ve takılmaları ölçer.
public static class WildTest
{
    public static IEnumerator Run(string dir)
    {
        var m = Main.I; var p = PlayerController.I; var w = m.world; p.invuln = true; m.story.enabled = false; w.freeRoam = true; int part = int.Parse(m.HasArg("part") ? m.Arg("part") : "0"); var first = new Dictionary<string, World.Poi>();
        foreach (var po in w.pois.Values) if (World.Wild(po) && !first.ContainsKey(po.kind)) first[po.kind] = po;
        int i = 0; foreach (var (k, po) in first)
        {
            if (i++ % 3 != part) continue; string kn = k.Substring(5); w.Prebuild(po.pos, 1); Vector3 b = w.Ground(po.pos);
            // kuruluşu uzaktan bekle, sonra uygun bir açıdan bak
            p.Teleport(w.Ground(po.pos + new Vector3(0, 0, -40)) + Vector3.up * 0.5f, 0); float t0 = Time.realtimeSinceStartup; for (int f = 0; f < 600 && !po.built; f++) yield return null; yield return new WaitForSeconds(1.2f);
            float best = -99; Vector3 at = b; for (int a = 0; a < 360; a += 20) { float r = kn is "farm" or "hold" ? 25 : kn == "fisher" ? 13 : 14; var q = w.Ground(b + Quaternion.Euler(0, a, 0) * Vector3.forward * r); float s = -Mathf.Abs(q.y - b.y) + (po.node ? Mathf.Cos((a - Face(po)) * Mathf.Deg2Rad) * 3 : 0); if (q.y < World.WATER_Y + 0.4f) s -= 20; if (Physics.Linecast(q + Vector3.up * 1.7f, b + Vector3.up * 2.2f, 1, QueryTriggerInteraction.Ignore)) s -= 1; if (s > best) { best = s; at = q; } }
            foreach (var e in Enemy.All) e.calm = true; var d = b - at; p.Teleport(at + Vector3.up * 0.2f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); p.pitch = -3; yield return new WaitForSeconds(1.6f);
            int en = po.node ? po.node.GetComponentsInChildren<Enemy>().Length : -1, np = po.node ? po.node.GetComponentsInChildren<Npc>().Length : -1, an = po.node ? po.node.GetComponentsInChildren<Animal>().Length : -1, pr = po.node ? po.node.GetComponentsInChildren<Prop>().Length : -1; Main.Shot($"{dir}/w_{kn}.png"); yield return new WaitForSeconds(0.15f);
            Debug.Log($"[test] yer {kn} '{po.name}' kuruldu={po.built} dusman={en} insan={np} hayvan={an} esya={pr} kesif={Game.flags.ContainsKey("disc_" + po.id)}");
            foreach (var n in po.node.GetComponentsInChildren<Npc>()) { float gh = w.Height(n.transform.position.x, n.transform.position.z); if (Mathf.Abs(n.transform.position.y - gh) > 1.2f) Debug.Log($"[test] UYARI {n.npcName} yerden {n.transform.position.y - gh:F1}"); }
        }
        Application.Quit();
    }
    static float Face(World.Poi po) { foreach (Transform t in po.node) if (t.name is "survival/tent" or "tent_detailedOpen") return 0; return po.node.eulerAngles.y + 180; }

    // hayvanlar yakından + vurma ve ganimet
    public static IEnumerator Beasts(string dir)
    {
        var m = Main.I; var p = PlayerController.I; var w = m.world; p.invuln = true; m.story.enabled = false; var o = new Vector3(330, 0, 330); for (int a = 0; a < 200; a++) { var q = new Vector3(Random.Range(-700f, 900f), 0, Random.Range(-800f, 800f)); if (m.story.PlaceDist(q) > 90 && w.Height(q.x, q.z) > World.WATER_Y + 3 && Mathf.Abs(w.Height(q.x, q.z) - w.Height(q.x + 14, q.z)) < 0.8f && Mathf.Abs(w.Height(q.x, q.z) - w.Height(q.x, q.z + 10)) < 0.8f) { o = q; break; } }
        w.Prebuild(o, 1); p.Teleport(w.Ground(o) + Vector3.up * 0.4f, 90); p.pitch = 6; yield return new WaitForSeconds(1.5f); string[] ks = { "stag", "doe", "cow", "horse", "sheep", "rabbit", "chicken" }; var l = new List<Animal>();
        for (int i = 0; i < ks.Length; i++) { var a = Animal.Spawn(ks[i], w.Ground(o + new Vector3(i > 4 ? 3.5f : 7.5f, 0, i > 4 ? (i - 5.5f) * 1.6f : (2 - i) * 2.7f)), w.transform, 2); a.tame = true; a.Turn(180); l.Add(a); }
        var boar = Enemy.Spawn("boar", w.Ground(o + new Vector3(4.5f, 0, -3)) + Vector3.up * 0.2f, w.transform); boar.calm = true; for (int i = 0; i < 3; i++) Raven.Spawn(w.Ground(o + new Vector3(3.2f + i * 0.5f, 0, 2.6f + i * 0.4f)), w.transform, false).still = true;
        yield return new WaitForSeconds(1); Main.Shot($"{dir}/b_dur.png"); yield return new WaitForSeconds(0.3f);
        foreach (var a in l) { a.tame = false; a.Scare(p.transform.position, 3); } foreach (var r in Raven.All) r.still = false; yield return new WaitForSeconds(0.45f); Main.Shot($"{dir}/b_kac.png"); yield return new WaitForSeconds(0.3f);
        foreach (var a in l) { float gh = w.Height(a.transform.position.x, a.transform.position.z); if (Mathf.Abs(a.transform.position.y - gh) > 0.3f) Debug.Log($"[test] UYARI {a.kind} yerden {a.transform.position.y - gh:F2}"); a.Hurt(999, p.transform.position, true); }
        yield return new WaitForSeconds(2.2f); int ok = 0; foreach (var a in l) if (a && a.Dead && a.Loot.Count > 0) ok++; p.Teleport(l[0].transform.position + new Vector3(-4, 0.3f, 0), 90); p.pitch = 14; yield return new WaitForSeconds(0.6f); Main.Shot($"{dir}/b_olu.png"); Debug.Log($"[test] hayvan {l.Count} avlandi={ok} istem='{l[0].Prompt()}'"); yield return new WaitForSeconds(0.2f); Application.Quit();
    }

    // uzaklaşınca kaldırılan yerin durumu geri gelir mi
    public static IEnumerator Keep()
    {
        var m = Main.I; var p = PlayerController.I; var w = m.world; p.invuln = true; m.story.enabled = false; w.freeRoam = true; World.Poi po = null; foreach (var q in w.pois.Values) if (q.kind == "wild_ruin") { po = q; break; } var near = po.pos + new Vector3(0, 0, -45); var far = po.pos + new Vector3(po.pos.x > 150 ? -520 : 520, 0, 0);
        IEnumerator Go(Vector3 at, bool want) { w.Prebuild(at, 1); p.Teleport(w.Ground(at) + Vector3.up * 0.4f); for (int i = 0; i < 900 && po.built != want; i++) yield return null; yield return new WaitForSeconds(0.6f); }
        yield return Go(near, true); int n0 = po.node.GetComponentsInChildren<Enemy>().Length; var e = po.node.GetComponentInChildren<Enemy>(); string sid = e.sid; e.Hurt(9999, p.transform.position, false); Prop ch = null; foreach (var pr in po.node.GetComponentsInChildren<Prop>()) if (pr.LootName == "Nöbetçi Sandığı") ch = pr; int it0 = ch.Loot.Count; ch.Loot.Clear(); ch.LootGold = 0; yield return new WaitForSeconds(1.5f);
        yield return Go(far, false); bool gone = !po.built; yield return Go(near, true); Enemy e2 = null; foreach (var x in po.node.GetComponentsInChildren<Enemy>()) if (x.sid == sid) e2 = x; ch = null; foreach (var pr in po.node.GetComponentsInChildren<Prop>()) if (pr.LootName == "Nöbetçi Sandığı") ch = pr;
        Debug.Log($"[test] yer sakla: kalkti={gone} dusman={n0}->{po.node.GetComponentsInChildren<Enemy>().Length} olu kaldi={e2 && e2.Dead} sandik {it0}->{ch.Loot.Count}"); var n2 = 0; foreach (var k in w.pois.Values) if (World.Wild(k) && k.built) n2++; Debug.Log($"[test] ayni anda kurulu yer {n2}"); Application.Quit();
    }

    public static IEnumerator Cross(string dir)
    {
        var m = Main.I; var p = PlayerController.I; var w = m.world; p.invuln = true; m.story.enabled = false; w.freeRoam = true; int part = int.Parse(m.HasArg("part") ? m.Arg("part") : "0");
var R = new[] { (new Vector3(-520, 0, -140), new Vector3(150, 0, -30)), (new Vector3(300, 0, 20), new Vector3(900, 0, 120)), (new Vector3(60, 0, -700), new Vector3(330, 0, -60)), (new Vector3(40, 0, 450), new Vector3(-420, 0, 120)) }; var (a, b) = R[part]; w.Prebuild(a, 1); p.Teleport(w.Ground(a) + Vector3.up, 90); yield return new WaitForSeconds(4);
        float L = (b - a).magnitude, s = 0, worst = 0; int slow = 0, frames = 0; var seen = new HashSet<string>(); int maxA = 0, maxT = 0; float sumA = 0, emptyT = 0, emptyMax = 0; var ft = new List<float>();
        while (s < L)
        {
            float dt = Time.unscaledDeltaTime; s += 15 * Time.deltaTime; var q = Vector3.Lerp(a, b, s / L); p.Teleport(new Vector3(q.x, Mathf.Max(w.Height(q.x, q.z), World.WATER_Y) + 0.3f, q.z), Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg); yield return null; frames++; ft.Add(dt); if (dt > 0.045f) slow++; worst = Mathf.Max(worst, dt);
            bool near = false; foreach (var po in w.pois.Values) if (Vector2.Distance(new Vector2(po.pos.x, po.pos.z), new Vector2(q.x, q.z)) < 75) { seen.Add(po.name); near = true; } int an = 0, tr = 0; foreach (var x in Animal.All) if (!x.Dead && (x.transform.position - q).sqrMagnitude < 70 * 70) { an++; near = true; } foreach (var n in Npc.All) if (n.GetComponent<RoadWalker>()) tr++; maxA = Mathf.Max(maxA, an); maxT = Mathf.Max(maxT, tr); sumA += an;
            emptyT = near ? 0 : emptyT + Time.deltaTime * 15; emptyMax = Mathf.Max(emptyMax, emptyT);
        }
        ft.Sort(); Debug.Log($"[test] gezi {L:F0} m: {seen.Count} yer ({string.Join(", ", seen)}), yakinda ort. hayvan {sumA / frames:F1} (en cok {maxA}), yolcu {maxT}, en uzun bosluk {emptyMax:F0} m"); Debug.Log($"[test] kare p50 {ft[ft.Count / 2] * 1000:F1} ms p99 {ft[(int)(ft.Count * 0.99f)] * 1000:F1} ms en kotu {worst * 1000:F0} ms, 45 ms ustu {slow}/{frames}"); Application.Quit();
    }
}
