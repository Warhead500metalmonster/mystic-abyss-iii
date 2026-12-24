using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// Son sözü söyleyen kamera: oyunun kendi kamerasından sonra yerleşir
[DefaultExecutionOrder(20000)]
public class TrailerCam : MonoBehaviour
{
    public Func<float, (Vector3 pos, Vector3 look, float fov)> f; public float t; public float shake;
    void LateUpdate() { if (f == null) return; var c = PlayerController.I.cam; var (p, l, v) = f(t); var j = new Vector3(Mathf.PerlinNoise(t * 1.1f, 3) - 0.5f, Mathf.PerlinNoise(7, t * 0.9f) - 0.5f, 0) * (1.1f + shake * 6); c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(l - p) * Quaternion.Euler(j.x, j.y, 0)); c.fieldOfView = v; }
}

// --auto=trailer --shots=a,b --out=klasör [--fps=60] [--preview]: her sahne kendi klasörüne kare kare yazılır
public static class Trailer
{
    static PlayerController P => PlayerController.I; static World W => Main.I.world; static TrailerCam tc; static Gamepad g; static GamepadState st; static int fps; static bool pre; static string O;
    static void Send() => InputSystem.QueueStateEvent(g, st);
    static void Stick(float x, float y, bool run = false) { st = default; st.leftStick = new Vector2(x, y); if (run) st = st.WithButton(GamepadButton.East); Send(); }
    static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
    static IEnumerator Film(string id, float dur, Func<float, (Vector3, Vector3, float)> cam, Action<float, float> tick = null)
    {
        Directory.CreateDirectory($"{O}/{id}"); tc.f = cam; tc.t = 0; int n = (int)(dur * fps), q = 0, every = pre ? Mathf.Max(1, n / 5) : 1; float prev = -1; int calm = 0; while (pre == false && W && W.Busy && calm++ < 200) yield return null;
        for (int f = 0; f < n; f++)
        {
            tc.t = f / (float)fps; tick?.Invoke(prev, tc.t); prev = tc.t; yield return new WaitForEndOfFrame();
            if (f % every == every / 2) { var tx = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes($"{O}/{id}/f{q++:00000}.jpg", tx.EncodeToJPG(95)); UnityEngine.Object.Destroy(tx); }
            yield return null;
        }
        Time.timeScale = 1; tc.shake = 0; st = default; Send(); Debug.Log($"[test] sahne {id} {q}");
    }
    static bool At(float a, float b, float t) => a < t && b >= t;
    static Vector3 G(Vector3 p) => W ? W.Ground(p) : p;
    static Vector3 L(float r, float u, float f) => P.transform.position + Quaternion.Euler(0, P.bodyYaw, 0) * new Vector3(r, u, f);
    static IEnumerator Go(Vector3 at, float yaw, float hour)
    {
        foreach (var e in Enemy.All.ToArray()) if (e) UnityEngine.Object.Destroy(e.gameObject); if (hour >= 0) Game.SetTime(hour); P.lockOn = null; P.Teleport(G(at) + Vector3.up * 0.2f, yaw); P.yaw = yaw; P.bodyYaw = yaw; P.pitch = 8; P.transform.rotation = Quaternion.Euler(0, yaw, 0); tc.f = null; yield return Frames(70); int k = 0; while (W && W.Busy && k++ < 900) yield return null; yield return Frames(40);
        foreach (var e in Enemy.All.ToArray()) if (e) UnityEngine.Object.Destroy(e.gameObject); if (hour >= 0) Game.SetTime(hour); P.yaw = P.bodyYaw = yaw; P.transform.rotation = Quaternion.Euler(0, yaw, 0); Game.hp = Game.hpMax; Game.mp = Game.mpMax; Game.sp = Game.spMax; yield return null;
    }
    static Enemy E(string k, float r, float f, float hp = 400, bool face = true) { var at = L(r, 0, f); var e = Enemy.Spawn(k, W ? W.Ground(at) : at, W ? W.transform : Main.I.dungeon.transform); e.hp = e.hpMax = hp; if (face) e.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(P.transform.position - at, Vector3.up)); else e.transform.rotation = Quaternion.Euler(0, P.bodyYaw, 0); return e; }
    static World.Poi Site(string kind, int skip = 0) { foreach (var q in W.pois.Values) if (q.kind == "wild_" + kind && skip-- <= 0) return q; return null; }
    static void Hide(bool h) { if (P.model) P.model.gameObject.SetActive(!h); }
    static void Arm(string wp) { if (Game.Count(wp) == 0) Game.AddItem(wp, 1, true); Game.eqWeapon = wp; Game.Changed_(); }
    static Func<float, (Vector3, Vector3, float)> Orbit(Func<Vector3> c, float a0, float a1, float r0, float r1, float h0, float h1, float dur, float fov) => t => { float k = Mathf.Clamp01(t / dur), a = Mathf.Lerp(a0, a1, k) * Mathf.Deg2Rad; var q = c(); var p = q + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Mathf.Lerp(r0, r1, k) + Vector3.up * Mathf.Lerp(h0, h1, k); if (W) p.y = Mathf.Max(p.y, W.Height(p.x, p.z) + 0.35f); return (p, q, fov); };
    static Vector3 Chest => P.transform.position + Vector3.up * 1.15f;

    public static IEnumerator Run()
    {
        var m = Main.I; O = m.Arg("out"); pre = m.HasArg("preview"); fps = m.HasArg("fps") ? int.Parse(m.Arg("fps")) : 60; if (m.story) m.story.enabled = false; UI.I.ShowHud(false); UI.I.SetBlack(0); if (W) W.freeRoam = true;
        foreach (var d in InputSystem.devices) if (d is Mouse or Keyboard or Gamepad) InputSystem.DisableDevice(d); InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; g = InputSystem.AddDevice<Gamepad>(); g.MakeCurrent();
        tc = new GameObject("TrailerCam").AddComponent<TrailerCam>(); P.invuln = true; Dev.stam = Dev.mana = true; Enemy.archers = 0; Game.sex = 0; Game.look = 1; Game.race = "human"; Game.AddItem("armor_leather", 1, true); Game.eqArmor = "armor_leather"; Arm("sword_steel"); foreach (var s in new[] { "firebolt", "frost", "spark" }) if (!Game.spells.Contains(s)) Game.spells.Add(s); Time.captureFramerate = fps; yield return Frames(30);
        foreach (var s in m.Arg("shots").Split(',')) yield return One(s);
        Debug.Log("[test] fragman bitti"); Application.Quit();
    }

    static IEnumerator One(string s)
    {
        var p = P.transform; float a = P.bodyYaw;
        switch (s)
        {
            // ---------------------------------------------------- yerler
            case "cikis":
                yield return Go(World.ABYSS + new Vector3(1.6f, 0, 9.5f), 6, 6.45f); Stick(0, 0.4f); yield return Film(s, 6, t => (L(-0.6f, 1.25f, 5.4f - t * 0.25f), L(0.1f, 1.42f, 0), 40)); break;
            case "yol":
                yield return Go(new Vector3(300, 0, 66), 108, 15.6f); Stick(0, 0.45f); { var o = L(0.9f, 0, -2.6f); yield return Film(s, 7, t => { float k = Mathf.SmoothStep(0, 1, t / 7); var q = L(Mathf.Lerp(0.9f, 0.3f, k), 1.5f + 1.9f * k, -Mathf.Lerp(2.6f, 5.6f, k)); q.y = Mathf.Max(q.y, W.Height(q.x, q.z) + 0.6f); return (q, L(0, 1.7f + 1.2f * k, 14), 48); }); } break;
            case "koy":
                yield return Go(World.DUNMERE + new Vector3(6, 0, -15), -20, 12.5f); Stick(0, 0.4f); yield return Film(s, 5, t => (L(-0.9f, 1.75f, -3.1f + t * 0.1f), L(0.6f, 2.1f, 12), 50)); break;
            case "ates":
                yield return Go(World.DUNMERE + new Vector3(-7.4f, 0, -4.6f), 135, 21.4f); { foreach (var an in UnityEngine.Object.FindObjectsByType<Animal>(FindObjectsSortMode.None)) an.gameObject.SetActive(false); P.pitch = 0; var c = G(World.DUNMERE + new Vector3(-6, 0, -6)) + Vector3.up * 0.95f; yield return Film(s, 5, Orbit(() => c, 150, 190, 5.2f, 4.2f, 0.5f, 0.9f, 5, 44)); } break;
            case "cadi":
                { var q = Site("witch"); yield return Go(q.pos + new Vector3(0, 0, -14), 0, 21.2f); Hide(true); var c = G(q.pos) + Vector3.up * 1.15f; yield return Film(s, 5, Orbit(() => c, 262, 236, 5.6f, 4.4f, 0.1f, 0.5f, 5, 44)); Hide(false); } break;
            case "kale":
                yield return Go(World.VARNHOLD + new Vector3(-80, 0, -4), 86, 13.5f); Stick(0, 0.45f); yield return Film(s, 5.5f, t => (L(1.7f, 0.75f + t * 0.12f, -3.4f), L(-0.6f, 4.6f, 24), 50)); break;
            case "gol":
                { var q = Site("fisher"); yield return Go(q.pos, 0, 18.55f); var c = G(q.pos) + Vector3.up * 1.4f; yield return Film(s, 5, Orbit(() => c, 40, 74, 17, 14, 2.2f, 3.4f, 5, 46)); } break;
            case "hacilar":
                { var q = Site("pilgrims"); yield return Go(q.pos + new Vector3(3, 0, 3), 200, 20.2f); var c = G(q.pos) + Vector3.up; yield return Film(s, 5, Orbit(() => c, 75, 115, 7, 5.6f, 0.8f, 1.5f, 5, 46)); } break;
            // ---------------------------------------------------- dövüş
            case "kombo":
                yield return Go(new Vector3(182, 0, 40), 100, 16.1f); { var e1 = E("bandit", -0.2f, 2.3f, 34); var e2 = E("bandit", 2.2f, 4, 50); var e3 = E("bandit", -2.4f, 4.6f, 60); yield return Film(s, 6, Orbit(() => Chest + p.forward * 0.8f, 190, 300, 4.2f, 3.5f, 0.45f, 0.8f, 6, 50), (x, t) => { if (P.act == PlayerController.Act.None && t > 0.35f) P.StartSwing(t > 3.4f && t < 4); }); } break;
            case "agir":
                yield return Go(new Vector3(182, 0, 40), 100, 18.3f); { var e1 = E("bandit", 0, 2, 20); Dev.freeze = true; var c = p.position; float y0 = P.bodyYaw; yield return Film(s, 3.6f, t => (c + Quaternion.Euler(0, y0, 0) * new Vector3(2.3f - t * 0.25f, 0.65f, 2.9f), c + Vector3.up * 1.25f + p.forward * 0.8f, 42), (x, t) => { if (At(x, 0.35f, t)) P.StartSwing(true); Time.timeScale = t > 0.75f && t < 1.9f ? 0.32f : 1; }); Dev.freeze = false; } break;
            case "tekme":
                yield return Go(new Vector3(182, 0, 40), 60, 17.2f); { World.Spikes(W.transform, G(L(0, 0, 4.3f)), P.bodyYaw + 180); var e1 = E("bandit", 0, 1.7f, 26); Dev.freeze = true; yield return Frames(20); var c = p.position; float y0 = P.bodyYaw; yield return Film(s, 3.4f, t => (c + Quaternion.Euler(0, y0, 0) * new Vector3(3.6f, 0.95f, 1.2f + t * 0.35f), c + Vector3.up * 1.05f + Quaternion.Euler(0, y0, 0) * Vector3.forward * (1.3f + t * 0.4f), 50), (x, t) => { if (At(x, 0.5f, t)) P.Press(PlayerController.Act.Kick); Time.timeScale = t > 0.66f && t < 1.9f ? 0.35f : 1; }); Dev.freeze = false; } break;
            case "okcu":
                yield return Go(new Vector3(120, 0, 20), 200, 16.6f); Enemy.archers = 1; { var e = E("bandit", 0.5f, 11, 300); yield return Frames(10); yield return Film(s, 5, t => (e.transform.position + e.transform.rotation * new Vector3(0.75f, 1.62f, -1.3f), Chest, 40), (x, t) => { if (At(x, 2.2f, t)) P.Press(PlayerController.Act.Roll); }); Enemy.archers = 0; } break;
            case "yay":
                yield return Go(new Vector3(120, 0, 20), 60, 7); Arm("bow_long"); Game.arrows = 30; yield return Frames(20); { var wf = E("wolf", 0, 30, 20); wf.calm = true; } yield return Film(s, 3.6f, t => (L(-1.05f, 1.62f, 1.5f - t * 0.12f), L(0.1f, 1.45f, 0), 38), (x, t) => { if (At(x, 0.2f, t)) { st = default; st.rightTrigger = 1; Send(); } if (At(x, 2.4f, t)) { st = default; Send(); } }); Arm("sword_steel"); break;
            case "atesb": case "buz": case "simsek":
                { var q = Site(s == "atesb" ? "graves" : s == "buz" ? "altar" : "ring"); yield return Go(q.pos + new Vector3(1.5f, 0, -4.5f), 0, 21.8f); string sp = s == "atesb" ? "firebolt" : s == "buz" ? "frost" : "spark"; Arm("staff_oak"); Game.eqArmor = "robe_blue"; if (Game.Count("robe_blue") == 0) Game.AddItem("robe_blue", 1, true); Game.eqArmor = "robe_blue"; Game.Changed_(); yield return Frames(20); string k = s == "atesb" ? "zombie" : "skeleton"; var e1 = E(k, 0, 6.5f, 24); E(k, 1.9f, 7.4f, 30); E(k, -1.7f, 8, 30); P.lockOn = e1; yield return Film(s, 3.6f, t => (L(1.15f, 1.2f, -2.2f - t * 0.12f), L(-0.2f, 1.25f, 6), 52), (x, t) => { if (P.act == PlayerController.Act.None && t > 0.3f) { foreach (var e in Enemy.All) if (e && !e.dead) { P.lockOn = e; break; } P.Cast(sp); } }); P.lockOn = null; Arm("sword_steel"); Game.eqArmor = "armor_leather"; Game.Changed_(); } break;
            case "muhafiz":
                yield return Go(World.TOWER + new Vector3(16, 0, 16), 215, 18.75f); { var e = E("draugr", 0, 3.4f, 900); P.lockOn = e; yield return Film(s, 8, t => { var c = (p.position + e.transform.position) / 2 + Vector3.up * 1.25f; var d = Vector3.ProjectOnPlane(e.transform.position - p.position, Vector3.up).normalized; var pos = p.position - d * 2.7f + Vector3.Cross(Vector3.up, d) * 1.5f + Vector3.up * 0.8f; pos.y = Mathf.Max(pos.y, W.Height(pos.x, pos.z) + 0.4f); return (pos, e.transform.position + Vector3.up * 1.5f, 50); }, (x, t) => { if (P.act == PlayerController.Act.None && (At(x, 2.2f, t) || At(x, 5, t))) P.StartSwing(false); if (At(x, 3.6f, t)) { Stick(-1, 0); P.Press(PlayerController.Act.Roll); } if (At(x, 4.1f, t)) Stick(0, 0); }); P.lockOn = null; } break;
            case "kacis":
                yield return Go(new Vector3(230, 0, 70), 292, 19.1f); { Stick(0, 1, true); yield return Frames(fps * 2 / 3); for (int i = 0; i < 4; i++) E("wolf", -1.8f + i * 1.2f, -2.1f - i % 2 * 0.9f, 300, true); yield return Frames(6); yield return Film(s, 4, t => (L(0.7f, 0.55f, 4.6f), L(0, 1.05f, -1), 44)); } break;
            case "sirt":
                { var q = Site("hold") ?? Site("ambush"); yield return Go(q.pos + new Vector3(0, 0, -5), 0, 21.2f); var e = E("bandit", 0, 1.8f, 45, false); e.calm = false; Dev.ghost = true; P.crouch = true; yield return Frames(25); var c = p.position; float y0 = P.bodyYaw; yield return Film(s, 3.4f, t => (c + Quaternion.Euler(0, y0, 0) * new Vector3(2.1f - t * 0.15f, 1.0f, 3.1f), c + Vector3.up * 1.2f + Vector3.forward * 0.7f, 42), (x, t) => { if (At(x, 0.7f, t)) P.StartSwing(false); Time.timeScale = t > 1.05f && t < 1.9f ? 0.4f : 1; }); Dev.ghost = false; P.crouch = false; } break;
            case "tirman":
                yield return Go(new Vector3(182, 0, 40), 112, 16.4f); { var wl = W.TrailerProp("ruin-arch", L(0, 0, 1.35f), P.bodyYaw, 2.1f); var box = new GameObject("Duvar").AddComponent<BoxCollider>(); box.transform.SetPositionAndRotation(L(0, 0, 1.75f), Quaternion.Euler(0, P.bodyYaw, 0)); box.size = new Vector3(4, 3.6f, 1.3f); UnityEngine.Object.Destroy(wl.gameObject); var rk = W.TrailerProp("rock_largeA", L(0, -0.3f, 1.9f), P.bodyYaw + 20, 2.2f); Physics.SyncTransforms(); yield return Frames(10); var c = p.position; float y0 = P.bodyYaw; yield return Film(s, 3, t => (c + Quaternion.Euler(0, y0, 0) * new Vector3(-3.2f, 1.1f + t * 0.5f, -1.6f), c + Vector3.up * (1.2f + t * 0.45f) + Quaternion.Euler(0, y0, 0) * Vector3.forward, 48), (x, t) => { if (At(x, 0.4f, t)) P.TestClimb(); }); UnityEngine.Object.Destroy(box.gameObject); UnityEngine.Object.Destroy(rk.gameObject); } break;
            // ---------------------------------------------------- zindan
            case "kalp":
                { var d = Main.I.dungeon; if (P.model) P.model.gameObject.SetActive(false); foreach (var e in Enemy.All.ToArray()) e.gameObject.SetActive(false); var c = d.heartPos + new Vector3(0, 2.15f, 0.6f); P.Teleport(d.heartPos + new Vector3(0, 0.2f, 9), 180); yield return Frames(40); float[] B = { 0.8f, 2.3f, 4.2f, 6.6f }; yield return Film(s, 9, t => { float k = t / 9; return (c + Quaternion.Euler(Mathf.Lerp(3, -3, k), Mathf.Lerp(-20, 8, k), 0) * new Vector3(0, 0, -Mathf.Lerp(10.5f, 7, k)), c, 40); }, (x, t) => { float b = 0; foreach (var z in B) foreach (var (o, gg) in new[] { (0f, 1f), (0.27f, 0.7f) }) { float dd = t - z - o; if (dd >= 0) b = Mathf.Max(b, gg * Mathf.Min(1, dd / 0.05f) * Mathf.Exp(-Mathf.Max(0, dd - 0.05f) * (z > 6 ? 1.6f : 3.4f))); } d.teaserBeat = b; }); d.teaserBeat = -1; if (P.model) P.model.gameObject.SetActive(true); } break;
            case "dehliz": case "iskelet":
                {
                    Vector3 C(int r, int cc) => new((cc + 0.5f) * 4, 0.1f, -(r + 0.5f) * 4); foreach (var e in Enemy.All.ToArray()) if (e) UnityEngine.Object.Destroy(e.gameObject); P.Teleport(C(7, s == "dehliz" ? 6 : 8), 90); P.yaw = P.bodyYaw = 90; P.transform.rotation = Quaternion.Euler(0, 90, 0); yield return Frames(40);
                    if (s == "dehliz") { foreach (var (r, f) in new[] { (0.7f, 6.5f), (-0.8f, 8f), (0.1f, 9.5f) }) { var e = E("skeleton", r, f); e.calm = true; } Stick(0, 0.4f); yield return Film(s, 5.5f, t => (L(0.75f, 1.25f, -2.5f), L(-0.1f, 1.3f, 14), 48)); }
                    else { E("skeleton", 0, 2.1f, 26); E("skeleton", 0.9f, 3.8f, 26); E("skeleton", -0.8f, 5.2f, 26); yield return Film(s, 5, t => (L(-1.25f, 1.15f, -2.1f), L(0.15f, 1.15f, 3), 54), (x, t) => { if (P.act == PlayerController.Act.None && t > 0.3f) P.StartSwing(false); }); }
                } break;
            // ---------------------------------------------------- teaser: oynanış yok, ağır kamera
            case "t_dehliz":
                { Vector3 C(int r, int cc) => new((cc + 0.5f) * 4, 0.1f, -(r + 0.5f) * 4); foreach (var e in Enemy.All.ToArray()) if (e) UnityEngine.Object.Destroy(e.gameObject); P.Teleport(C(7, 6), 90); P.yaw = P.bodyYaw = 90; P.transform.rotation = Quaternion.Euler(0, 90, 0); Hide(true); Dev.freeze = true; yield return Frames(30); foreach (var (r, f) in new[] { (0.75f, 9f), (-0.85f, 10.5f), (0.1f, 12f) }) E("skeleton", r, f).calm = true; yield return Frames(30); var c = C(7, 6); yield return Film(s, 6.5f, t => (c + new Vector3(-0.6f + t * 0.42f, 0.75f + t * 0.03f, 0.1f), c + new Vector3(12, 1.35f, 0), 40)); Dev.freeze = false; Hide(false); } break;
            case "t_mezar":
                { var q = Site("graves"); yield return Go(q.pos + new Vector3(0, 0, -9), 0, 21.9f); Hide(true); Dev.freeze = true; Gfx.PointLight(W.transform, L(0.5f, 3.2f, 13), new Color(0.45f, 0.75f, 1f), 7, 17, false, 0); Gfx.PointLight(W.transform, L(-1, 1.2f, 2), new Color(0.5f, 0.45f, 0.9f), 2, 9, false, 0); foreach (var (r, f) in new[] { (0f, 8f), (-2.2f, 9.5f), (2.4f, 10.5f), (-4.4f, 12f), (4.8f, 13f), (0.9f, 14f) }) E(f is 9.5f or 13f ? "skeleton" : "zombie", r, f).calm = true; yield return Frames(40); var c = p.position; yield return Film(s, 7, t => { var pos = c + new Vector3(-1.6f + t * 0.3f, 0.95f, t * 0.34f); pos.y = Mathf.Max(pos.y, W.Height(pos.x, pos.z) + 0.7f); return (pos, c + new Vector3(0, 1.35f, 11), 38); }); Dev.freeze = false; Hide(false); } break;
            case "t_ayin":
                { var q = Site("altar"); yield return Go(q.pos + new Vector3(0, 0, -7), 0, 19.6f); Hide(true); for (int i = 0; i < 6; i++) { float an = i * 1.047f; var n = Npc.Spawn(W.transform, "ayin" + i, "", "mini/character-rahip", G(q.pos + new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an)) * 3.4f), 0); n.transform.rotation = Quaternion.LookRotation(-new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an))); } yield return Frames(70); Gfx.PointLight(W.transform, G(q.pos) + Vector3.up * 1.6f, new Color(1, 0.22f, 0.12f), 5, 11, false, 0); foreach (var n in UnityEngine.Object.FindObjectsByType<Npc>(FindObjectsSortMode.None)) if (n.npcId != null && n.npcId.StartsWith("ayin")) { var dv = Vector3.ProjectOnPlane(q.pos - n.transform.position, Vector3.up); n.enabled = false; n.transform.rotation = Quaternion.LookRotation(dv); } var c = G(q.pos) + Vector3.up * 1.35f; yield return Film(s, 7, Orbit(() => c, 196, 172, 9.5f, 7, 1.3f, 0.4f, 7, 40)); Hide(false); } break;
            case "t_idam":
                { var q = Site("gallows"); yield return Go(q.pos + new Vector3(0, 0, -8), 0, 20.4f); Hide(true); yield return Frames(30); var c = G(q.pos) + Vector3.up * 3.1f; yield return Film(s, 6, Orbit(() => c, 205, 185, 9, 7.6f, -2.5f, -2.2f, 6, 44)); Hide(false); } break;
            case "t_muhafiz":
                { yield return Go(World.TOWER + new Vector3(16, 0, 16), 215, 19.9f); Hide(true); Dev.freeze = true; var e = E("draugr", 0, 5, 900); e.calm = true; yield return Frames(60); var hd = e.transform.position + Vector3.up * 2.16f; var fw = e.transform.forward; var rt = Vector3.Cross(Vector3.up, fw); yield return Film(s, 7, t => { float k = Mathf.SmoothStep(0, 1, t / 7); return (hd + fw * Mathf.Lerp(4.2f, 1.15f, k) + rt * Mathf.Lerp(1.1f, 0.25f, k) - Vector3.up * Mathf.Lerp(1.1f, 0.1f, k), hd - Vector3.up * 0.06f, 40); }); Dev.freeze = false; Hide(false); } break;
            case "t_ayna":
                { yield return Go(World.TOWER + new Vector3(5, 0, 5.5f), 110, 18.9f); Hide(true); Vector3 Q(float x, float y, float z) { var v = G(World.TOWER + new Vector3(x, 0, z)); v.y += y; return v; } yield return Film(s, 6, t => (Vector3.Lerp(Q(6.6f, 1.1f, 4.6f), Q(10, 1.5f, 2.4f), t / 6), Q(13.5f, 1.55f, 2), 44)); Hide(false); } break;
            case "t_siluet":
                { var A = new Vector3(255, 0, 95); var dr = (new Vector3(425, 0, -10) - A).normalized; float best = -99, bd = 20; for (int i = 4; i < 170; i++) { float H(int j) { var v = A + dr * j; return W.RawHeight(v.x, v.z); } float ah = -99; for (int j = i + 6; j < i + 90; j += 3) ah = Mathf.Max(ah, H(j)); if (H(i) - ah > best) { best = H(i) - ah; bd = i; } } Debug.Log($"[test] tepe {bd} {best}"); yield return Go(A + dr * bd, 112, 17.7f); yield return Frames(20); var c = p.position; var bk = -p.forward; var rt = p.right; yield return Film(s, 8, t => { float k = Mathf.SmoothStep(0, 1, t / 8); var pos = c + bk * Mathf.Lerp(3.4f, 6.8f, k) + rt * Mathf.Lerp(1.5f, 0.6f, k) + Vector3.up * Mathf.Lerp(1.45f, 2.3f, k); pos.y = Mathf.Max(pos.y, W.Height(pos.x, pos.z) + 1.35f); return (pos, c + Vector3.up * Mathf.Lerp(1.7f, 2.3f, k) - bk * 6, 44); }); } break;
            case "t_kale":
                yield return Go(World.VARNHOLD + new Vector3(-88, 0, -9), 86, 19.5f); Hide(true); { Vector3 Q(float x, float y, float z) { var v = G(World.VARNHOLD + new Vector3(x, 0, z)); v.y += y; return v; } yield return Film(s, 6.5f, t => (Vector3.Lerp(Q(-84, 0.7f, -8), Q(-74, 1.7f, -4), t / 6.5f), Q(-50, 6.2f, 0), 42)); } Hide(false); break;
            case "t_kahraman":
                yield return Go(new Vector3(182, 0, 40), 100, 18.9f); { Gfx.PointLight(W.transform, L(-1.8f, 1.6f, 1.6f), new Color(1, 0.55f, 0.25f), 3.4f, 7, false, 0); var c = p.position + Vector3.up * 1.52f; yield return Film(s, 5, t => (c + p.forward * (1.5f - t * 0.1f) + p.right * (0.55f - t * 0.05f) - Vector3.up * 0.12f, c, 34)); } break;
            // ---------------------------------------------------- dağların üstünden uçuş ve logo
            case "ucus": case "logo":
                {
                    Vector3 A = new(255, 0, 95), B = new(425, 0, -10); if (P.model) P.model.gameObject.SetActive(false); P.cc.enabled = false; P.enabled = false; P.cam.transform.SetParent(null, true); P.cam.farClipPlane = 4200; float top = -99; for (int i = 0; i <= 40; i++) { var q = Vector3.Lerp(A, B, i / 40f); for (int k = -2; k <= 2; k++) top = Mathf.Max(top, W.RawHeight(q.x, q.z + k * 14)); }
                    float hr = s == "ucus" ? 17.85f : 18.6f, dur = s == "ucus" ? 7 : 14; Game.SetTime(hr); P.transform.position = G(A); W.BuildVista(A); World.vistaWhite = 0; World.vistaFog = 0.00045f; tc.f = t => (new Vector3(A.x, top + 26, A.z), new Vector3(B.x, top + 20, B.z), 43); for (int i = 0; i < 80 || W.Busy && i < 900; i++) yield return null;
                    (Image black, Image dim, CanvasGroup logo, CanvasGroup year, Image eye) cards = default; if (s == "logo") { var cv = new GameObject("TrailerUI").AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 50; var cs = cv.gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cards = UI.TeaserCards(cv.transform); cards.black.color = Color.black; cards.dim.color = Color.clear; cards.logo.alpha = cards.year.alpha = 0; }
                    float w0 = s == "ucus" ? 0 : 0.55f; yield return Film(s, dur, t => { float u = w0 + t / dur * (s == "ucus" ? 0.62f : 0.18f); var q = Vector3.Lerp(A, B, u); q.y = top + Mathf.Lerp(16, 62, Mathf.SmoothStep(0, 1, u * 1.15f)); var r = Quaternion.Euler(Mathf.Lerp(7, 0.5f, Mathf.SmoothStep(0, 1, u * 1.3f)), Mathf.Lerp(114, 102, u), 0); return (q, q + r * Vector3.forward * 50, 43); }, (x, t) =>
                    {
                        P.transform.position = new Vector3(A.x, W.Height(A.x, A.z), A.z); Game.SetTime(hr + t / 60); if (!cards.black) return; float S(float a0, float d0) => Mathf.SmoothStep(0, 1, (t - a0) / d0); cards.black.color = new Color(0, 0, 0, Mathf.Max(1 - S(0.1f, 1.6f), S(dur - 1.5f, 1.3f))); cards.dim.color = new Color(0.02f, 0.01f, 0.05f, 0.45f * S(0.5f, 2)); cards.logo.alpha = S(1.2f, 1.6f); cards.year.alpha = S(5.2f, 1.2f);
                        float q0 = Mathf.Max(t < 10.6f ? 0 : Mathf.Exp(-(t - 10.6f) * 2.4f), t < 10.87f ? 0 : 0.8f * Mathf.Exp(-(t - 10.87f) * 2.4f)); cards.eye.color = Color.Lerp(new Color(0.55f, 0.28f, 0.95f), new Color(1, 0.08f, 0.2f), q0); cards.eye.transform.localScale = Vector3.one * (1 + q0 * 0.12f);
                    });
                } break;
        }
    }
}
