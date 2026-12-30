using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// --auto=gfx [--part=n]: aynı yerden yeni grafikler kapalı ve açık çekim + kare süresi. Her efektin tek tek maliyeti part=9
public static class GfxTest
{
    static readonly string[] K = { "aces", "pbr", "disp", "wind", "waves", "scat", "vcloud", "vfog", "poly" }; static readonly float[] ON = { 0.6f, 1, 1, 1, 1, 1, 2, 2, 1 };
    static void All(bool on) { for (int i = 0; i < K.Length; i++) Cfg.Set(K[i], on ? ON[i] : 0, false); Cfg.Apply(); }
    static IEnumerator Ms(string id)
    {
        var l = new List<float>(); for (int i = 0; i < 15; i++) yield return null; for (int i = 0; i < 90; i++) { yield return null; l.Add(Time.unscaledDeltaTime * 1000); } l.Sort(); Debug.Log($"[test] {id} ort {Avg(l):F2} ms p95 {l[(int)(l.Count * 0.95f)]:F2}");
    }
    static float Avg(List<float> l) { float s = 0; foreach (var x in l) s += x; return s / l.Count; }
    public static IEnumerator Run(string dir, int part)
    {
        var m = Main.I; var p = PlayerController.I; var w = m.world; m.story.enabled = false; p.invuln = true; UI.I.ShowHud(false); Enemy.archers = 0; if (w) w.freeRoam = false; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; float t0 = Time.time; while (!Volumetric.NoiseReady && Time.time - t0 < 15) yield return null; Debug.Log($"[test] gürültü hazır {Volumetric.NoiseReady} {Time.time - t0:F1}s");
        IEnumerator At(string id, Vector3 at, Vector3 look, float hour, float up)
        {
            if (w) { Game.SetTime(hour); p.Teleport(w.Ground(at) + Vector3.up * 0.2f, 0); for (int i = 0; i < 60 || w.Busy && i < 900; i++) yield return null; Game.SetTime(hour); }
            var c = (w ? w.Ground(at) : at) + Vector3.up * up; if (w) c.y = Mathf.Max(c.y, World.WATER_Y + 0.7f); p.testCam = (look, c - look); if (p.model) p.model.gameObject.SetActive(false); foreach (var on in new[] { false, true }) { All(on); for (int i = 0; i < 50; i++) yield return null; Main.Shot($"{dir}/g{part}_{id}_{(on ? 1 : 0)}.png"); yield return new WaitForSeconds(0.4f); yield return Ms($"{id} {(on ? "yeni" : "eski")}"); }
            p.testCam = null;
        }
        Vector3 lake = default, shore = default; if (w) { World.Poi q = null; foreach (var x in w.pois.Values) if (x.kind == "wild_fisher") { q = x; break; } lake = shore = q.pos; float lo = 99; for (int a = 0; a < 360; a += 10) for (float r = 10; r < 60; r += 5) { var z = q.pos + Quaternion.Euler(0, a, 0) * Vector3.forward * r; float h = w.Height(z.x, z.z); if (h < lo) { lo = h; lake = z; } } lake.y = World.WATER_Y; var d = Vector3.ProjectOnPlane(lake - shore, Vector3.up).normalized; for (float r = 0; r < 60; r += 1) { var z = shore + d * r; if (w.Height(z.x, z.z) < World.WATER_Y + 0.3f) { shore = z; break; } } }
        Vector3 D(Vector3 a, float y) => a + Vector3.up * y;
        switch (part)
        {
            case 0: yield return At("gol", shore, lake, 10, 1.6f); yield return At("golaksam", shore, D(lake, 1), 18.1f, 1.3f); yield return At("gok", new Vector3(182, 0, 40), w.Ground(new Vector3(182, 0, 40)) + new Vector3(60, 32, -20), 12, 1.6f); yield return At("gun", new Vector3(255, 0, 95), w.Ground(new Vector3(255, 0, 95)) + new Vector3(-60, 12, 22), 17.7f, 1.7f); break;
            case 1: { var v = World.DUNMERE + new Vector3(6, 0, -13); yield return At("tas", v, w.Ground(v + new Vector3(-2, 0, 5)), 9.5f, 0.75f); yield return At("koy", v, D(w.Ground(v + new Vector3(-6, 0, 16)), 2.5f), 7.2f, 1.7f); yield return At("gece", World.DUNMERE + new Vector3(-10, 0, -10), D(w.Ground(World.DUNMERE + new Vector3(-6, 0, -6)), 1), 21.5f, 1.5f); var k = World.VARNHOLD + new Vector3(-44, 0, 4); yield return At("kale", k, D(w.Ground(k + new Vector3(10, 0, 0)), 3), 8.2f, 1.6f); } break;
            case 2: { Vector3 C(int r, int cc) => new((cc + 0.5f) * 4, 0.1f, -(r + 0.5f) * 4); p.Teleport(C(7, 6), 90); yield return new WaitForSeconds(1); yield return At("zindan", C(7, 6), C(7, 9) + Vector3.up * 1.2f, 0, 1.5f); yield return At("duvar", C(7, 7), C(7, 8) + new Vector3(0, 1.2f, 1.7f), 0, 1.4f); } break;
            case 3: { var ds = Vector3.ProjectOnPlane(lake - shore, Vector3.up).normalized; yield return At("dalga", lake, lake + ds * 9 - Vector3.up * 0.6f, 16.2f, 0.9f); foreach (var (id, kn, wp) in new[] { ("muhafiz", "guard", ""), ("draugr", "draugr", "") }) { var o = new Vector3(182, 0, 40); Game.SetTime(16.2f); p.Teleport(w.Ground(o) + Vector3.up * 0.2f, 100); for (int i = 0; i < 60 || w.Busy && i < 900; i++) yield return null; Dev.freeze = true; var e = Enemy.Spawn(kn, w.Ground(o + new Vector3(3, 0, 0)), w.transform); e.calm = true; yield return new WaitForSeconds(0.6f); yield return At(id, o + new Vector3(0.6f, 0, 0.5f), e.transform.position + Vector3.up * 1.15f, 16.2f, 1.4f); if (e) Object.Destroy(e.gameObject); } } break;
            case 9: { var at = new Vector3(255, 0, 95); Game.SetTime(17.2f); p.Teleport(w.Ground(at) + Vector3.up * 0.2f, 112); for (int i = 0; i < 60 || w.Busy && i < 900; i++) yield return null; All(false); yield return Ms("hepsi kapalı"); for (int i = 0; i < K.Length; i++) { All(false); Cfg.Set(K[i], ON[i], false); Cfg.Apply(); yield return Ms("yalnız " + K[i]); } All(true); yield return Ms("hepsi açık"); } break;
        }
        Debug.Log("[test] gfx bitti"); Application.Quit();
    }
}
