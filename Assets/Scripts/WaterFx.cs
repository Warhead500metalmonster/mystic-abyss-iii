using System.Collections;
using UnityEngine;

// Suyun oyuncuya etkisi: girip çıkarken sıçrama ve halkalar, su altında boğuk ses, kabarcık, nefes
public class WaterFx : MonoBehaviour
{
    public static WaterFx I; public static float breath = 1, wet; public static bool Under => World.underwater;
    static readonly Vector4[] rip = new Vector4[8]; static int ripI; AudioLowPassFilter low; AudioSource loop; ParticleSystem bub; PlayerController p; bool inWater; float stroke, hurtT, ripT;
    public const float MAX_BREATH = 30;

    public static void Attach(PlayerController pc)
    {
        I = pc.gameObject.AddComponent<WaterFx>(); I.p = pc; breath = 1; wet = 0; World.underwater = false; I.low = pc.cam.gameObject.AddComponent<AudioLowPassFilter>(); I.low.cutoffFrequency = 22000; I.low.enabled = false;
        I.loop = pc.cam.gameObject.AddComponent<AudioSource>(); I.loop.clip = Resources.Load<AudioClip>("Audio/water_under"); I.loop.loop = true; I.loop.volume = 0; I.loop.spatialBlend = 0; for (int i = 0; i < 8; i++) rip[i] = new Vector4(0, 0, 0, -99); Shader.SetGlobalVectorArray("_MA_Rip", rip);
        var g = new GameObject("Bubbles"); g.transform.SetParent(pc.cam.transform, false); g.transform.localPosition = new Vector3(0, -0.35f, 0.7f); I.bub = g.AddComponent<ParticleSystem>(); I.bub.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = I.bub.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.6f); m.startSpeed = 0.2f; m.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.05f); m.gravityModifier = -0.12f; m.maxParticles = 60; m.playOnAwake = false;
        var e = I.bub.emission; e.rateOverTime = 5; e.SetBursts(new[] { new ParticleSystem.Burst(0, 22) }); var s = I.bub.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.35f; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Gfx.MatTex(Gfx.Tex("disc"), new Color(0.75f, 0.95f, 1, 0.45f), 0, false, 0, true); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public static void Ripple(Vector3 at, float power) { rip[ripI] = new Vector4(at.x, power, at.z, Time.time); ripI = (ripI + 1) % 8; Shader.SetGlobalVectorArray("_MA_Rip", rip); }
    public static void Splash(Vector3 at, float k, bool world = false)
    {
        at.y = World.WATER_Y; HitFx.Spawn(at + Vector3.up * 0.1f, new Color(0.72f, 0.86f, 0.92f), Vector3.up * 2, Mathf.RoundToInt(Mathf.Lerp(8, 30, k))); Ripple(at, Mathf.Lerp(0.35f, 1, k)); if (k > 0.6f) Ripple(at + new Vector3(0.3f, 0, 0.2f), 0.6f);
        if (world) Sfx.PlayAt(k > 0.5f ? "splash" : "splash_s", at, Random.Range(0.85f, 1.15f)); else Sfx.Play(k > 0.5f ? "splash" : "splash_s", Random.Range(0.85f, 1.1f), Mathf.Lerp(0.45f, 1, k));
    }

    // oyuncunun suya göre hâli: ayakların derinliği (m)
    public float Depth => Main.I.world && Main.I.levelName == "world" ? World.WATER_Y - p.transform.position.y : -99;

    void Update()
    {
        if (!p) return; float dt = Time.deltaTime, d = Depth; bool on = d > 0.12f, under = d > -50 && p.cam.transform.position.y < Buoy.Wave(p.cam.transform.position.x, p.cam.transform.position.z, d + 1) - 0.03f;
        if (on != inWater) { inWater = on; if (Mathf.Abs(p.VelY) > 1.5f || d > 0.5f) Splash(p.transform.position, Mathf.Clamp01(Mathf.Abs(p.VelY) / 11)); }
        if (under != World.underwater)
        {
            World.underwater = under; Main.I.world.SkyNow(); if (under) { bub.Play(); Sfx.Play("bubble", 0.8f); loop.Play(); } else { bub.Stop(); wet = 1; Sfx.Play("splash_s", 1.1f, 0.7f); if (breath < 0.45f) Sfx.Play("hurt", 1.3f, 0.5f); }
        }
        low.enabled = under || low.cutoffFrequency < 21000; low.cutoffFrequency = Mathf.Lerp(low.cutoffFrequency, under ? 620 : 22000, 1 - Mathf.Exp(-dt * (under ? 12 : 5))); loop.volume = Mathf.MoveTowards(loop.volume, under ? 0.6f * Sfx.volume : 0, dt * 1.5f); if (!under && loop.volume <= 0 && loop.isPlaying) loop.Stop();
        wet = Mathf.MoveTowards(wet, 0, dt * 0.32f);
        // hareket halkaları ve kulaç sesi
        float hv = p.HorizSpeed; if (on && !under && hv > 0.6f && (ripT -= dt * hv) < 0) { ripT = 1.5f; Ripple(p.transform.position, 0.3f); }
        if (p.swimming && hv > 0.8f && (stroke -= dt) < 0) { stroke = p.running ? 0.75f : 1.1f; Sfx.Play(under ? "bubble" : "splash_s", Random.Range(0.75f, 1f), under ? 0.25f : 0.35f); Game.UseSkill("athletics", 0.4f); }
        if (p.dead) return;
        bool sub = d > 1.5f; breath = Mathf.Clamp01(breath + (sub ? -dt / (MAX_BREATH * (1 + Game.Skill("athletics") / 100f)) : dt * 0.6f));
        if (sub && breath <= 0 && (hurtT -= dt) < 0) { hurtT = 1; p.TakeDamage(Game.hpMax * 0.09f, null, true); Sfx.Play("bubble", 0.7f); if (Game.hp > 0) UI.I.Hint("Nefesin bitti, yüzeye çık! " + (Pad.On ? "[Alt]" : "[Boşluk]")); }
    }
    void OnDestroy() { World.underwater = false; wet = 0; }

    // --auto=water: göl kıyısı, yüzeyde yüzme, dalma, nefes bitmesi
    public static IEnumerator Test(string dir)
    {
        var w = Main.I.world; var p = PlayerController.I; var c = p.transform.position; Vector3 deep = c, shore = c; float best = 0;
        for (int i = 0; i < 9000; i++) { var q = c + new Vector3(Random.Range(-420f, 420f), 0, Random.Range(-420f, 420f)); float h = w.Height(q.x, q.z); if (World.WATER_Y - h > best) { best = World.WATER_Y - h; deep = q; } }
        float sb = 1e9f; for (int a = 0; a < 360; a += 10) for (float r = 4; r < 90; r += 2) { var q = deep + Quaternion.Euler(0, a, 0) * Vector3.forward * r; float h = w.Height(q.x, q.z); if (h > World.WATER_Y + 0.8f) { if (r < sb) { sb = r; shore = q; } break; } }
        Debug.Log($"[test] göl derinlik={best:F1} m kiyi={sb:F0} m"); w.Prebuild(deep, 1); p.Teleport(w.Ground(shore) + Vector3.up * 0.4f); yield return w.WaitReady(deep); var to = deep - shore; p.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; p.pitch = 9; yield return new WaitForSeconds(5); Main.Shot(dir + "/w_shore.png"); yield return new WaitForSeconds(0.3f);
        p.Teleport(new Vector3(deep.x, World.WATER_Y + 4, deep.z)); yield return new WaitForSeconds(0.75f); Main.Shot(dir + "/w_splash.png"); for (float t = 0; t < 12 && World.underwater; t += Time.deltaTime) yield return null; Debug.Log($"[test] yuk {Game.CarryWeight():F0}/{Game.CarryMax():F0} hiz={p.HorizSpeed:F1}"); yield return new WaitForSeconds(1.2f); p.pitch = 4; yield return null; Main.Shot(dir + "/w_float.png"); Debug.Log($"[test] yuzuyor={p.swimming} derinlik={I.Depth:F2} su alti={World.underwater}");
        p.autoSwim = new Vector3(0, -1, 0.4f); yield return new WaitForSeconds(Mathf.Min(3.2f, best * 0.4f)); p.autoSwim = Vector3.zero; p.pitch = 12; yield return new WaitForSeconds(0.3f); Main.Shot(dir + "/w_under.png"); p.pitch = -60; yield return new WaitForSeconds(0.3f); Main.Shot(dir + "/w_up.png"); Debug.Log($"[test] dalis derinlik={I.Depth:F2} su alti={World.underwater} nefes={breath:F2}");
        p.invuln = false; breath = 0.02f; float hp0 = Game.hp; p.autoSwim = new Vector3(0, -0.5f, 0); yield return new WaitForSeconds(3.2f); Debug.Log($"[test] nefes bitti can {hp0:F0}->{Game.hp:F0}"); p.autoSwim = new Vector3(0, 1, 0); float t0 = Time.time; while (I.Depth > 1.5f && Time.time - t0 < 12) yield return null; Debug.Log($"[test] cikis suresi {Time.time - t0:F1}"); yield return new WaitForSeconds(0.25f); Debug.Log($"[test] yuzey su alti={World.underwater} nefes={breath:F2} derinlik={I.Depth:F2}"); Main.Shot(dir + "/w_wet.png");
        // yüzen ve batan cisimler
        p.autoSwim = new Vector3(0, 0, 0); p.pitch = 14; p.Teleport(new Vector3(deep.x, World.WATER_Y - 1.2f, deep.z)); yield return new WaitForSeconds(0.5f); var f = p.transform.forward; var rt = p.transform.right; PhysProp Fl(string id, float x, float z) { var q = w.Place2(id, shore); q.transform.position = p.transform.position + f * z + rt * x + Vector3.up * 4; q.rb.isKinematic = false; q.rb.position = q.transform.position; q.rb.WakeUp(); return q; }
        var fb = Fl("x/pk:tavern:barrel", -1.6f, 4); var fc = Fl("x/pk:props:crate", 0.2f, 5); var fs = Fl("x/pk:tavern:sack_2", 1.8f, 4); var ez = Enemy.Spawn("bandit", p.transform.position + f * 6.5f + rt * -0.6f + Vector3.up * 4, w.transform); yield return null; yield return null; ez.Hurt(9999, p.transform.position, true);
        yield return new WaitForSeconds(0.85f); Main.Shot(dir + "/w_drop.png"); yield return new WaitForSeconds(7); Main.Shot(dir + "/w_float2.png"); yield return null; float WY(Component c2) => c2.transform.position.y - World.WATER_Y; Debug.Log($"[test] yuzme: fici={WY(fb):F2} kasa={WY(fc):F2} cuval={WY(fs):F2} ceset={ez.CorpsePos.y - World.WATER_Y:F2} hiz={fb.rb.linearVelocity.magnitude:F2}"); yield return new WaitForSeconds(0.3f);
        p.autoSwim = null; p.Teleport(w.Ground(shore) + Vector3.up * 0.4f); p.pitch = 38; yield return new WaitForSeconds(1.5f); Main.Shot(dir + "/w_edge.png"); yield return null; Debug.Log($"[test] kiyida yuzuyor={p.swimming}"); Application.Quit();
    }
}
