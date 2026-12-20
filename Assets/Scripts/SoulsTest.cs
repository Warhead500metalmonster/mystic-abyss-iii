using System.Collections;
using UnityEngine;

// 0.8.0 denemeleri: --auto=souls --part=0 (kılıç), 1 (tekme, çevre, savuşturma), 2 (büyü), 3 (ölçek, yatak), 4 (uçurum çıkışı)
public static class SoulsTest
{
    static PlayerController P => PlayerController.I; static string D; static void S(string n) => Main.Shot($"{D}/s_{n}.png");
    static Enemy Foe(string k, Vector3 at, float yaw = 180) { var e = Enemy.Spawn(k, at, Main.I.world.transform); e.transform.rotation = Quaternion.Euler(0, yaw, 0); e.calm = true; e.enabled = true; return e; }
    static IEnumerator Cam(float yaw, float pitch, float zoom = 0) { P.yaw = yaw; P.pitch = pitch; yield return null; }

    public static IEnumerator Run(int part, string dir)
    {
        Enemy.archers = 0; D = dir; var m = Main.I; var w = m.world; m.story.enabled = false; P.invuln = true; Vector3 o = default;
        if (w) { o = new Vector3(-250, 0, 140); for (float bs = 1e9f, x = -330; x < 330; x += 20) for (float z = 60; z < 420; z += 20) { float h0 = w.Height(x, z), v = 0; for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 11; v += Mathf.Abs(w.Height(x + q.x, z + q.z) - h0); } if (h0 < World.WATER_Y + 3) v += 50; foreach (var po in w.pois.Values) if (Vector3.Distance(po.pos, new Vector3(x, 0, z)) < 60) v += 20; if (v < bs) { bs = v; o = new Vector3(x, 0, z); } } w.Prebuild(o, 1); P.Teleport(w.Ground(o) + Vector3.up * 0.3f, 0); yield return new WaitForSeconds(2.5f); }
        switch (part)
        {
            case 0:
                {
                    var f = Foe("guard", w.Ground(o + new Vector3(0, 0, 2.6f)) + Vector3.up * 0.1f); f.hp = f.hpMax = 900; foreach (var (n, yw) in new[] { ("a", 55f), ("b", 55f), ("c", 55f), ("h", 55f) })
                    {
                        yield return Cam(yw, 8); f.calm = true; f.transform.position = w.Ground(P.transform.position + P.transform.forward * 1.9f); f.calm = false; Dev.freeze = true; float hp = f.hp; if (n == "h") P.StartSwing(true); else P.StartSwing(false); var mv = n == "a" ? Move.A : n == "b" ? Move.B : n == "c" ? Move.C : Move.H; float sp = 1; yield return new WaitForSeconds(mv.wind * 0.75f / sp); S(n + "0"); yield return new WaitForSeconds(mv.wind * 0.25f + mv.swing * 0.45f); S(n + "1"); yield return new WaitForSeconds(mv.swing * 0.7f); S(n + "2");
                        while (P.act != PlayerController.Act.None) yield return null; Debug.Log($"[test] {n} isabet hasar={hp - f.hp:0} denge kirik={f.Broken}"); if (f.Broken) f.Unbreak(); if (n == "c") yield return new WaitForSeconds(0.7f);
                    }
                    // ıska: iki metre yandaki düşman vurulmamalı
                    f.transform.position = w.Ground(P.transform.position + P.transform.right * 3.1f); float h2 = f.hp; P.StartSwing(false); yield return new WaitForSeconds(1.2f); Debug.Log($"[test] iska dogru={h2 == f.hp}");
                    f.transform.position = w.Ground(P.transform.position + P.transform.forward * 4.2f); h2 = f.hp; P.StartSwing(false); yield return new WaitForSeconds(1.2f); Debug.Log($"[test] uzaktan iska={h2 == f.hp}");
                    foreach (var k in new[] { "wolf", "rat", "crawler", "boar", "skeleton", "zombie" }) { var e = Foe(k, w.Ground(o + new Vector3(6, 0, 0)) + Vector3.up * 0.1f); e.hp = e.hpMax = 500; e.calm = false; yield return null; int hit = 0; for (int i = 0; i < 3; i++) { e.transform.position = w.Ground(P.transform.position + P.transform.forward * (k == "rat" ? 1.35f : 1.6f)); e.transform.rotation = Quaternion.Euler(0, P.bodyYaw + (i == 0 ? 180 : i == 1 ? 90 : 30), 0); float b = e.hp; P.StartSwing(false); while (P.act != PlayerController.Act.None) yield return null; if (e.hp < b) hit++; if (e.Broken) e.Unbreak(); } e.Volume(out var a0, out var b0, out float r); Debug.Log($"[test] {k} isabet {hit}/3 govde boy={Vector3.Distance(a0, b0) + r * 2:0.00} r={r:0.00} yerden={Mathf.Min(a0.y, b0.y) - r - e.transform.position.y:0.00}"); Object.Destroy(e.gameObject); }
                    P.yaw = P.bodyYaw; P.ToggleLock(); P.autoWalk = true; Object.Destroy(f.gameObject); yield return new WaitForSeconds(0.9f); S("walk"); P.yaw += 40; yield return new WaitForSeconds(0.6f); S("walk2"); P.autoWalk = false; P.Press(PlayerController.Act.Roll); yield return new WaitForSeconds(0.2f); S("roll0"); yield return new WaitForSeconds(0.15f); S("roll1"); yield return new WaitForSeconds(0.8f); break;
                }
            case 1:
                {
                    Dev.freeze = true; yield return Cam(62, 10); var f = Foe("bandit", w.Ground(o + new Vector3(0, 0, 1.5f)) + Vector3.up * 0.1f); f.calm = false; var p0 = f.transform.position; P.Press(PlayerController.Act.Kick); yield return new WaitForSeconds(0.24f); S("kick0"); yield return new WaitForSeconds(0.25f); S("kick1"); yield return new WaitForSeconds(0.7f); S("kick2"); yield return new WaitForSeconds(1.4f); Debug.Log($"[test] tekme mesafe={Vector3.Distance(p0, f.transform.position):0.0} m can={f.hp:0}/{f.hpMax:0}"); S("kick3");
                    // diken
                    var sp = World.Spikes(w.transform, w.Ground(o + new Vector3(0, 0, 4.4f)), 0); f.hp = f.hpMax = 50; f.transform.position = w.Ground(P.transform.position + P.transform.forward * 1.3f); float b = f.hp; P.Press(PlayerController.Act.Kick); yield return new WaitForSeconds(0.9f); S("spike"); Debug.Log($"[test] diken olu={f.dead} can={f.hp:0}"); Object.Destroy(sp.gameObject);
                    // ateş
                    var fi = new GameObject("F").transform; fi.SetParent(w.transform); fi.position = w.Ground(P.transform.position + P.transform.forward * 4); w.Campfire(fi, true); var g = Foe("guard", w.Ground(P.transform.position + P.transform.forward * 1.3f)); g.calm = false; yield return new WaitForSeconds(0.3f); P.Press(PlayerController.Act.Kick); yield return new WaitForSeconds(0.9f); S("fire"); yield return new WaitForSeconds(1.5f); Debug.Log($"[test] ates can={g.hp:0}/{g.hpMax:0}"); if (!g.dead) g.Hurt(9999, P.transform.position, true); yield return new WaitForSeconds(0.6f);
                    // savuşturma ve bitirici
                    Dev.freeze = false; var s = Foe("skeleton", w.Ground(P.transform.position + P.transform.forward * 1.6f)); s.calm = false; yield return null; s.Parried(P.transform.position); yield return new WaitForSeconds(0.5f); S("broken"); s.transform.position = w.Ground(P.transform.position + P.transform.forward * 1.5f); P.StartSwing(false); yield return new WaitForSeconds(0.55f); S("finish"); yield return new WaitForSeconds(1); Debug.Log($"[test] bitirici olu={s.dead}");
                    // düşman saldırısı: takla ile kaçınma
                    var h = Foe("bandit", w.Ground(P.transform.position + P.transform.forward * 2)); h.calm = false; P.invuln = false; float hp = Game.hp; yield return new WaitForSeconds(4.5f); S("foe"); Debug.Log($"[test] haydut vurdu={hp - Game.hp:0}"); Game.hp = Game.hpMax; P.invuln = true; break;
                }
            case 2:
                Game.spells.Clear(); foreach (var k in Data.SPELLS.Keys) Game.spells.Add(k); Dev.mana = true; Dev.freeze = true; yield return Cam(20, 9); foreach (var k in new[] { "firebolt", "frost", "spark", "smite", "heal" })
                {
                    var f = Foe("skeleton", w.Ground(o + new Vector3(0, 0, 7)) + Vector3.up * 0.1f); f.calm = false; var f2 = Foe("wolf", w.Ground(o + new Vector3(1.6f, 0, 8)) + Vector3.up * 0.1f); f2.calm = false; f.hp = f2.hp = 400; P.lockOn = f; Game.hp = 20; yield return new WaitForSeconds(0.4f); P.Cast(k); yield return new WaitForSeconds(0.2f); S(k + "0"); yield return new WaitForSeconds(0.12f); S(k + "1"); yield return new WaitForSeconds(k == "spark" || k == "heal" ? 0.12f : 0.17f); S(k + "2"); yield return new WaitForSeconds(0.9f); Debug.Log($"[test] {k} hasar={400 - f.hp:0}/{400 - f2.hp:0} can={Game.hp:0}"); Object.Destroy(f.gameObject); Object.Destroy(f2.gameObject);
                }
                break;
            case 3:
                {
                    var b = World.DUNMERE; w.Prebuild(b, 1); P.Teleport(w.Ground(b + new Vector3(0, 0, -8)) + Vector3.up * 0.4f, 0); yield return new WaitForSeconds(5); yield return Cam(0, 4); S("koy0"); yield return Cam(60, 4); yield return new WaitForSeconds(0.2f); S("koy1"); yield return Cam(200, 4); yield return new WaitForSeconds(0.2f); S("koy2");
                    P.Teleport(w.Ground(b + new Vector3(0, 0, 17)) + Vector3.up * 0.4f, 0); yield return new WaitForSeconds(0.6f); S("konak"); yield return null; yield return null;
                    var c = World.VARNHOLD; w.Prebuild(c, 1); P.Teleport(w.Ground(c + new Vector3(0, 0, -6)) + Vector3.up * 0.4f, 0); yield return new WaitForSeconds(5); S("han"); yield return Cam(110, 4); yield return new WaitForSeconds(0.2f); S("kasaba"); yield return null; yield return null;
                    P.Teleport(w.Ground(o) + Vector3.up * 0.3f, 0); w.Prebuild(o, 1); yield return new WaitForSeconds(2); Main.I.story.TestBed(w.Ground(o + new Vector3(-1, 0, 2.6f))); yield return Cam(8, 24); yield return new WaitForSeconds(0.5f); S("yatak"); break;
                }
            case 4:
                { var pth = m.dungeon.PathOut(); for (int i = pth.Count - 6; i < pth.Count; i += 2) { P.Teleport(pth[i] + Vector3.up * (i >= pth.Count - 3 ? 5.5f : 0.4f), 0); yield return Cam(0, i >= pth.Count - 3 ? -6 : -14); yield return new WaitForSeconds(1.1f); S("cikis" + i); } P.Teleport(pth[^1] + new Vector3(2, 6.2f, 5), 0); yield return Cam(0, 2); yield return new WaitForSeconds(0.8f); S("sahanlik"); break; }
            case 5:
                {
                    for (int i = 0; i < 7; i++) { UI.I.OpenDev(); Dev.TestTab(i); yield return new WaitForSecondsRealtime(0.3f); S("dev" + i); yield return null; yield return null; } UI.I.CloseMenu(); World.Poi po = null; foreach (var q in w.pois.Values) if (q.kind == "wild_hamlet") po = q; Dev.TestGo(po); yield return new WaitForSeconds(4); Debug.Log($"[test] isinlan={Vector3.Distance(P.transform.position, w.Ground(po.pos)):0} m kuruldu={po.built} adi={po.name}"); int n = Enemy.All.Count; Dev.TestPut("wolf"); yield return null; Debug.Log($"[test] cagir {n}->{Enemy.All.Count}"); P.invuln = false; Dev.god = true; float hp = Game.hp; P.TakeDamage(50, null, true); Debug.Log($"[test] olumsuz={Game.hp >= hp}"); Dev.god = false;
                    Dev.fly = true; float y0 = P.transform.position.y; P.Teleport(P.transform.position + Vector3.up * 30); yield return new WaitForSeconds(1); Debug.Log($"[test] ucus={P.transform.position.y - y0:0}"); Dev.fly = false; P.Teleport(w.Ground(P.transform.position) + Vector3.up * 0.4f); IEnumerator End() { yield return new WaitForSecondsRealtime(12); Debug.Log($"[test] bolum atla asama={Main.I.story.stage} gorev={Game.Objective()}"); Application.Quit(); } UI.I.StartCoroutine(End()); Main.I.DevStage("varnhold"); break;
                }
        }
        yield return new WaitForSeconds(0.4f); Application.Quit();
    }
}
