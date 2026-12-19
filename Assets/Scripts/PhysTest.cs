using System.Collections;
using UnityEngine;

// --auto=phys: ragdoll, eşya itme / taşıma / fırlatma ve manzara görüntüleri.
public static class PhysTest
{
    public static IEnumerator Run(string dir)
    {
        var m = Main.I; var p = PlayerController.I; p.invuln = true; m.story.enabled = false; var w = m.world; var o = w.Ground(World.VARNHOLD + new Vector3(-75, 0, -14));
        w.Prebuild(o, 1); p.Teleport(o + Vector3.up * 0.4f, 90); yield return new WaitForSeconds(2);
        string[] ks = { "bandit", "skeleton", "wolf", "rat", "crawler" }; var es = new Enemy[5];
        for (int i = 0; i < 5; i++) { es[i] = Enemy.Spawn(ks[i], w.Ground(o + new Vector3(4.2f, 0, -3.4f + i * 1.7f)) + Vector3.up * 0.2f, w.transform); es[i].enabled = false; }
        yield return new WaitForSeconds(0.6f); Main.Shot($"{dir}/p_0.png"); yield return new WaitForSeconds(0.2f); var at = new Vector3[5];
        for (int i = 0; i < 5; i++) { at[i] = es[i].transform.position; es[i].Hurt(9999, p.transform.position, i % 2 == 0); }
        yield return new WaitForSeconds(0.28f); Main.Shot($"{dir}/p_1.png"); yield return new WaitForSeconds(2.6f); p.pitch = 14; yield return null; Main.Shot($"{dir}/p_2.png"); yield return new WaitForSeconds(0.3f);
        string s = ""; for (int i = 0; i < 5; i++) { var c = es[i].CorpsePos; s += $"{ks[i]} savrulma {Vector2.Distance(new Vector2(c.x, c.z), new Vector2(at[i].x, at[i].z)):F1}m yerden {c.y - w.Height(c.x, c.z):F2}m; "; } Debug.Log("[test] " + s);
        p.frozen = false; p.autoWalk = true; var aw = p.transform.position; yield return new WaitForSeconds(1.2f); float ad = Vector3.Distance(aw, p.transform.position); p.autoWalk = false; yield return new WaitForSeconds(0.8f); aw = p.transform.position; yield return new WaitForSeconds(0.4f); Debug.Log($"[test] oto yurume={ad:F1}m durunca={Vector3.Distance(aw, p.transform.position):F2}m"); p.Teleport(o + Vector3.up * 0.4f, 90); yield return new WaitForSeconds(0.4f);
        // fıçı: it, tut, fırlat
        p.pitch = 10; var b = w.Place2("x/pk:tavern:barrel", o + new Vector3(1.6f, 0, 0)); var t = Enemy.Spawn("zombie", w.Ground(o + new Vector3(6.5f, 0, 0.2f)) + Vector3.up * 0.2f, w.transform); t.enabled = false; yield return new WaitForSeconds(0.8f);
        var b0 = b.transform.position; float t0 = Time.time; while (Time.time - t0 < 0.5f) { p.cc.Move(Vector3.right * 5 * Time.deltaTime); yield return null; } yield return new WaitForSeconds(0.5f); float pushed = Vector3.Distance(b.transform.position, b0);
        b.Interact(p); p.yaw = 90; yield return new WaitForSeconds(0.8f); Main.Shot($"{dir}/p_3.png"); yield return new WaitForSeconds(0.1f); bool held = p.held == b; float hp = t.hp; var td = t.transform.position + Vector3.up * 0.9f - p.head.position; p.yaw = Mathf.Atan2(td.x, td.z) * Mathf.Rad2Deg; p.pitch = -4; yield return new WaitForSeconds(0.2f); p.Release(10); yield return new WaitForSeconds(0.35f); Main.Shot($"{dir}/p_4.png"); yield return new WaitForSeconds(1.2f);
        Debug.Log($"[test] fici itildi={pushed:F2}m tutuldu={held} firlatma hasari={hp - t.hp:F0}");
        p.yaw = 90; p.pitch = 10; p.Teleport(o + Vector3.up * 0.3f, 90); string br = ""; foreach (var id in new[] { "x/pk:props:crate", "x/pk:tavern:barrel", "graveyard/urn-round", "x/pk:tavern:table_wood" })
        {
            var q = w.Place2(id, o + new Vector3(1.8f, 0, 0)); yield return new WaitForSeconds(0.6f); if (!q) { br += id + " yok "; continue; } q.rb.isKinematic = false; int n = 0; for (; n < 12 && q; n++) { Phys.Shove(q.rb.worldCenterOfMass, 0.6f, new Vector3(3.6f, 1.1f, 0)); if (n == 2) Main.Shot($"{dir}/p_break.png"); yield return new WaitForSeconds(0.25f); } br += $"{id.Split('/')[^1].Split(':')[^1]}={(q ? "kirilmadi" : n + " vurus")} ";
        }
        Main.Shot($"{dir}/p_4.png"); yield return new WaitForSeconds(0.2f); Debug.Log("[test] kirilma " + br + "kiyi=" + (w.Shores?.Count ?? -1));
        // manzara: çiçekli çayır ara
        Vector3 best = o; float bs = -9; for (int i = 0; i < 4000; i++) { var q = new Vector3(Random.Range(-500f, 700f), 0, Random.Range(-450f, 450f)); float f = w.FlowerAt(q); float h = w.Height(q.x, q.z); if (h < World.WATER_Y + 3 || h > 45) continue; f += (h - 8) * 0.006f; if (f > bs) { bs = f; best = q; } }
        w.Prebuild(best, 1); p.Teleport(w.Ground(best) + Vector3.up * 0.4f, 0); for (int i = 0; i < 4; i++) { p.yaw = i * 90; p.pitch = 4; yield return new WaitForSeconds(i == 0 ? 5 : 0.4f); Main.Shot($"{dir}/l_{i}.png"); yield return new WaitForSeconds(0.2f); }
        Application.Quit();
    }
}
