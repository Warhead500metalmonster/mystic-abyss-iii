using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Üçüncü şahıs oyuncu: omuz arkası kamera, hedefe kilitlenme, takla, dayanıklılığa bağlı savaş. Dövüşün kendisi Souls.cs'te.
[RequireComponent(typeof(CharacterController))]
public partial class PlayerController : MonoBehaviour
{
    public static PlayerController I;
    public CharacterController cc;
    public Transform head;
    public Camera cam;
    public Transform vm;            // eski birinci şahıs düzeneği: boş, testler kapatabiliyor
    public CharModel model;
    string modelKey = "", kind = "";
    public bool tp = true, frozen, dead, crouch, running, invuln;
    public float yaw, pitch, sens = 0.12f, bodyYaw;   // yaw/pitch: kamera; bodyYaw: gövde
    public float phase;
    float headH, landV, shake, regenPause, spellCd;
    public bool blocking;
    Vector3 vel;
    public IInteractable interactTarget;
    public Vector3? cineLook;
    bool runOn, wasDead; [System.NonSerialized] public bool autoWalk; Vector2 mouseV;
    public System.Action OnDied;
    public System.Action<float> OnHurt;

    public static PlayerController Create()
    {
        var g = new GameObject("Player");
        g.tag = "Player"; g.layer = Phys.PLAYER; g.AddComponent<CCPush>();
        return g.AddComponent<PlayerController>();
    }

    void Awake()
    {
        I = this;
        cc = GetComponent<CharacterController>();
        float h = Data.RACES[Game.race].h;
        cc.height = 1.75f * h; cc.radius = 0.35f; cc.center = new Vector3(0, cc.height * 0.5f, 0);
        cc.stepOffset = 0.45f; cc.slopeLimit = 50;
        head = new GameObject("Head").transform; head.SetParent(transform, false);
        headH = 1.62f * h; head.localPosition = new Vector3(0, headH, 0);
        var cg = new GameObject("Camera"); cg.tag = "MainCamera"; cg.transform.SetParent(head, false);
        cam = cg.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1200; cam.fieldOfView = Cfg.fov;
        cg.AddComponent<AudioListener>();
        WaterFx.Attach(this);
        vm = new GameObject("Viewmodel").transform; vm.SetParent(cam.transform, false);
        RebuildModel(); Game.Changed += OnChanged;
    }

    void OnDestroy() { Game.Changed -= OnChanged; if (I == this) I = null; if (lockMark) Destroy(lockMark.gameObject); }

    string Key() => Game.eqWeapon + "|" + Game.eqArmor + "|" + Game.HeroModel() + "|" + (Game.LeftSpell == "");
    void OnChanged() { if (modelKey != Key() && !dead) RebuildModel(); }

    public void RebuildModel()
    {
        if (model) Destroy(model.gameObject);
        modelKey = Key(); var w = Game.Weapon(); kind = w.kind;
        var r = Data.RACES[Game.race];
        model = CharModel.Spawn(Game.HeroModel(), transform, 1.75f * r.h, r.w);
        model.SetWeapon(w.kind, w.glow); model.SetShield(HasShield()); hidden = false; 
    }

    bool hidden;
    void HideModel(bool on)
    {
        if (hidden == on || !model) return; hidden = on;
        foreach (var rr in model.GetComponentsInChildren<Renderer>()) if (rr is not TrailRenderer) rr.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
    }

    public bool HasShield() => Game.LeftSpell == "" && (kind is "sword" or "mace" or "axe" or "dagger") && (Game.cls is "warrior" or "priest");
    public void SetTp(bool on) { tp = true; }

    // ------------------------------------------------------------------ girdi
    float jumpBuf, groundT;
    void HandleKeys()
    {
        var kb = Keyboard.current; var ms = Mouse.current;
        if (Pad.On)
        {
            var l = Pad.Look; float ps = Cfg.Get("psens") * (Aiming ? 0.45f : 1), ut = Time.unscaledDeltaTime; if (lockOn != null) FlickTarget(Mathf.Abs(l.x) > 0.6f ? Mathf.Sign(l.x) * 40 : 0); else { yaw += l.x * 190 * ps * ut; pitch = Mathf.Clamp(pitch - l.y * 115 * ps * ut * (Cfg.invertY ? -1 : 1), -60, 75); }
        }
        if (ms != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 d = ms.delta.ReadValue();
            if (Cfg.smooth) d = mouseV = Vector2.Lerp(mouseV, d, Mathf.Min(1, Time.unscaledDeltaTime * 22));
            if (lockOn != null) { if (!Pad.On) FlickTarget(d.x); }
            else { yaw += d.x * sens; pitch = Mathf.Clamp(pitch - d.y * sens * (Cfg.invertY ? -1 : 1), -60, 75); }
            float sc = ms.scroll.ReadValue().y; if (sc != 0) zoom = Mathf.Clamp(zoom - Mathf.Sign(sc) * 0.3f, 2.2f, 5.2f);
            if (ms.middleButton.wasPressedThisFrame) ToggleLock();
        }
        if (Cfg.Down("lock")) ToggleLock();
        if (Cfg.Down("view")) shoulder = -shoulder;
        if (Cfg.holdCrouch) crouch = Cfg.Held("crouch"); else if (Cfg.Down("crouch")) crouch = !crouch;
        if (Cfg.toggleRun && Cfg.Down("run")) runOn = !runOn;
        bool canUse = held || interactTarget != null && !(interactTarget is Object o1 && o1 == null), padUse = canUse && Pad.Down("use") && Pad.Of("use") == Pad.Of("jump"); if (!swimming && !padUse && Cfg.Down("jump")) jumpBuf = 0.15f;
        if (!swimming && Cfg.Down("dodge")) Queue(Act.Roll);
        if (!swimming && Cfg.Down("kick")) Queue(Act.Kick);
        if (Cfg.Down("cast")) TryCast();
        if (Cfg.Down("spell") && Game.spells.Count > 0)
        {
            Game.curSpell = (Game.curSpell + 1) % Game.spells.Count;
            Game.Msg("Hazır büyü: " + Data.SPELLS[Game.spells[Game.curSpell]].name);
            Game.Changed_();
        }
        if (Cfg.Down("use") && held) { Release(0); return; }
        if (Cfg.Down("use") && interactTarget != null && !(interactTarget is Object o && o == null)) interactTarget.Interact(this);
    }

    [System.NonSerialized] public bool swimming; [System.NonSerialized] public Vector3? autoSwim; public float VelY => vel.y; public Vector3 Vel => vel; public float HorizSpeed => new Vector2(vel.x, vel.z).magnitude;
    void Swim(Vector2 inp, float depth, float dt)
    {
        crouch = false; blocking = false; float sp = (running ? 4.1f : 2.7f) * (1 + Game.Skill("athletics") / 250f) * (Game.CarryWeight() > Game.CarryMax() ? 0.5f : 1); bool up = !frozen && Cfg.Held("jump") || !frozen && Cfg.Held("dodge"), down = !frozen && Cfg.Held("crouch"), surf = depth < 1.5f;
        var d = head.rotation * new Vector3(inp.x, 0, inp.y); if (surf && d.y > -0.35f) d = Vector3.ProjectOnPlane(d, Vector3.up).normalized * inp.magnitude; if (autoSwim.HasValue) { d = transform.rotation * autoSwim.Value; up = down = false; }
        if (new Vector2(d.x, d.z).magnitude > 0.2f && !autoSwim.HasValue) Face(d, dt * 6);
        var want = d * sp; want.y += (up ? 2.3f : 0) - (down ? 2.3f : 0); if (!up && !down && Mathf.Abs(d.y) < 0.2f) want.y += surf ? Mathf.Clamp((depth - 1.32f + Mathf.Sin(Time.time * 1.6f) * 0.04f) * 5, -1.5f, 1.5f) : depth < 3.2f && d.y > -0.2f ? 1.3f : 0.6f;
        if (depth < 1.24f && want.y > 0) want.y = 0;
        if (vel.y < -4.5f) vel.y = Mathf.MoveTowards(vel.y, -4.5f, dt * 60);   // suya çarpınca hız kesilir
        vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * 3.2f)); if (surf && up && Cfg.Down("jump")) vel.y = 4.6f; landV = 0; if (running) { Game.sp = Mathf.Max(0, Game.sp - 6 * dt); regenPause = 0.6f; } cc.Move(vel * dt);
    }

    void Face(Vector3 d, float k) { if (d.x * d.x + d.z * d.z < 0.0001f) return; bodyYaw = Mathf.LerpAngle(bodyYaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Clamp01(k)); }
    public Vector3 AimDir => Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
    Vector3 FlatAim => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

    void Update()
    {
        Craft.Tick(Time.deltaTime);
        float dt = Time.deltaTime;
        if (dead)
        {
            wasDead = true; autoWalk = false; lockOn = null; vel.y -= 22 * dt; vel.x = vel.z = 0; cc.Move(vel * dt); if (cc.isGrounded) vel.y = 0;
            CameraTick(dt); return;
        }
        if (climbT >= 0) { Climb(dt); CameraTick(dt); return; }
        if (wasDead) { wasDead = false; act = Act.None; modelKey = ""; RebuildModel(); }
        if (!frozen) HandleKeys(); else lockOn = null;
        if (cineLook.HasValue)
        {
            Vector3 d = cineLook.Value - head.position;
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 3); pitch = Mathf.Lerp(pitch, 6 - Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, dt * 3); Face(d, dt * 4);
        }
        TickLock(dt);

        Vector2 inp = Vector2.zero;
        if (!frozen)
        {
            if (Cfg.Held("fwd")) inp.y += 1; if (Cfg.Held("back")) inp.y -= 1;
            if (Cfg.Down("auto")) { autoWalk = !autoWalk; Game.Msg(autoWalk ? "Otomatik yürüme açık" : "Otomatik yürüme kapalı"); } if (autoWalk && (Cfg.Down("fwd") || Cfg.Down("back"))) autoWalk = false; if (autoWalk) inp.y = 1;
            if (Cfg.Held("right")) inp.x += 1; if (Cfg.Held("left")) inp.x -= 1;
            if (Pad.On) { var pm = Pad.Move; if (pm.sqrMagnitude > 0.3f) autoWalk = false; inp += pm; } inp = Vector2.ClampMagnitude(inp, 1);
        }
        bool busy = act != Act.None;
        running = !frozen && !busy && !blocking && (Cfg.toggleRun ? runOn : Cfg.Held("run")) && inp.magnitude > 0.1f && Game.sp > 1 && !crouch && !Aiming;
        float spd = (running ? 7.4f : 4.3f) * (1 + Craft.Get("cev"));
        if (crouch) spd = 2.3f;
        if (blocking) spd *= 0.55f;
        if (Aiming) spd *= 0.5f;
        float load = Game.CarryWeight() / Game.CarryMax(); if (load > 1) spd *= 0.45f;
        spd *= (1f + Game.Skill("athletics") / 250f) * Dev.speed;
        Vector3 dir = Quaternion.Euler(0, yaw, 0) * new Vector3(inp.x, 0, inp.y); moveDir = dir;
        // su: dize kadar yavaşlatır, göğüsten derinde yüzdürür
        float wd = WaterFx.I ? WaterFx.I.Depth : -99; swimming = swimming ? wd > (cc.isGrounded ? 1.28f : 1.0f) : wd > 1.38f;
        if (wd > 0.25f && !swimming) spd *= Mathf.Lerp(0.85f, 0.5f, wd / 1.4f);
        transform.rotation = Quaternion.Euler(0, bodyYaw, 0); head.rotation = Quaternion.Euler(pitch, yaw, 0);
        if (Dev.fly && !frozen) { var fd = head.rotation * new Vector3(inp.x, 0, inp.y) * (Cfg.Held("run") ? 42 : 14) * Dev.speed; fd.y += ((Cfg.Held("jump") || Cfg.Held("dodge") ? 1 : 0) - (Cfg.Held("crouch") ? 1 : 0)) * 12; transform.position += fd * dt; crouch = false; vel = Vector3.zero; landV = 0; Face(dir, dt * 12); goto moved; }
        if (swimming) { act = Act.None; Swim(inp, wd, dt); goto moved; }
        // hareket: eylem sürerken yön eylemin, yoksa kameranın
        if (busy) ActMove(dt);
        else
        {
            float acc = cc.isGrounded ? inp.magnitude > 0.1f ? 11 : 15 : 2.5f;
            vel.x = Mathf.Lerp(vel.x, dir.x * spd, Mathf.Min(1, acc * dt)); vel.z = Mathf.Lerp(vel.z, dir.z * spd, Mathf.Min(1, acc * dt));
            if (lockOn != null && !running) Face(lockOn.transform.position - transform.position, dt * 14);
            else if (Aiming || held) Face(FlatAim, dt * 16);
            else if (blocking && dir.sqrMagnitude < 0.01f) { }
            else Face(dir, dt * 11);
        }
        float hv0 = new Vector2(vel.x, vel.z).magnitude; if (cc.isGrounded)
        {
            groundT = 0.12f; if (wd > 0.8f) landV = 0; if (landV > 14) TakeDamage((landV - 14) * 4, null, true);
            if (landV > 5.5f && act == Act.None && hv0 < 3 && model) model.Do("u_jumpland", 0.42f, 0, 0.8f); if (landV > 7) { Sfx.Play("thud", 1.1f, 0.5f); Shake(Mathf.Min(0.4f, landV * 0.02f)); Fx.Dust(transform.position, Mathf.Min(1.2f, landV * 0.07f)); }
            landV = 0; if (vel.y < 0) vel.y = -2f;
        }
        else { groundT -= dt; vel.y -= 22 * dt; landV = Mathf.Max(landV, -vel.y); }
        if (jumpBuf > 0 && !busy && !frozen && !held && TryClimb()) return; jumpBuf -= dt; if (jumpBuf > 0 && groundT > 0 && !busy && !frozen && Game.sp > 8) { jumpBuf = 0; groundT = 0; vel.y = 7f * Dev.jump; Spend(8); Game.UseSkill("athletics", 0.05f); }
        cc.Move(vel * dt);
        moved:
        float hv = new Vector2(vel.x, vel.z).magnitude;
        if (cc.isGrounded && hv > 0.5f && act != Act.Roll)
        {
            float before = phase; phase += dt * hv * 1.9f;
            if (Mathf.Floor(phase / Mathf.PI) != Mathf.Floor(before / Mathf.PI)) Sfx.Play(Main.I.levelName == "dungeon" ? "step_stone" : wd > 0.12f ? "wade" : "step", Random.Range(0.85f, 1.15f), crouch ? 0.25f : 0.5f); if (running && Main.I.levelName != "dungeon" && wd < 0.1f && Mathf.Floor(phase / Mathf.PI) != Mathf.Floor(before / Mathf.PI)) Fx.Dust(transform.position - transform.forward * 0.2f, 0.28f);
        }
        head.localPosition = new Vector3(0, Mathf.Lerp(head.localPosition.y, headH * (crouch ? 0.66f : 1), Mathf.Min(1, dt * 9)), 0); head.rotation = Quaternion.Euler(pitch, yaw, 0);

        // kaynaklar
        if (running && hv > 1 && !Dev.stam) { Game.sp = Mathf.Max(0, Game.sp - (Perks.Has("athletics2") ? 5.8f : 9) * dt); regenPause = 0.5f; }
        if (running && hv > 4) Game.UseSkill("athletics", hv * dt / 110f);
        if (crouch && hv > 0.5f && Random.value < dt * 0.5f) foreach (var e in Enemy.All) if (!e.dead && !e.aggro && (e.transform.position - transform.position).sqrMagnitude < 400) { Game.UseSkill("sneak", 0.35f); break; }
        if (running && hv > 6) sprintT = 0.25f; else sprintT -= dt; regenPause = Mathf.Max(0, regenPause - dt);
        if (regenPause <= 0) Game.sp = Mathf.Min(Game.spMax, Game.sp + (27 + Game.attrs["CON"] * 0.12f) * (blocking ? 0.35f : 1) * (load > 0.8f ? 0.75f : 1) * dt);
        calmT = Enemy.Fighting ? 0 : calmT + dt;
        Game.mp = Mathf.Min(Game.mpMax, Game.mp + (1.1f + Game.attrs["WIS"] * 0.03f) * (calmT > 6 ? 2.5f : 1) * (Perks.Has("restoration2") ? 1.4f : 1) * dt);
        Game.hp = Mathf.Min(Game.hpMax, Game.hp + (calmT > 10 ? 0.9f : 0.12f) * dt);
        if (Dev.god) Game.hp = Game.hpMax; if (Dev.mana) Game.mp = Game.mpMax; if (Dev.stam) Game.sp = Game.spMax;
        spellCd = Mathf.Max(0, spellCd - dt);
        Fight(dt);
        if (model)
        {
            model.crouch = crouch; model.block = blocking; model.swim = swimming; model.ready = lockOn != null || calmT < 4 || busy;
            if (act == Act.None) { if (hv > 5) model.Play("sprint"); else if (hv > 0.5f) model.Play("walk"); else model.Play(crouch ? "crouch" : "idle"); }
        }
        ScanInteract(); CameraTick(dt);
    }
    float calmT, sprintT; Vector3 moveDir;
    void Spend(float s) { if (!Dev.stam) Game.sp = Mathf.Max(0, Game.sp - s); regenPause = Mathf.Max(regenPause, 0.65f); }

    // ------------------------------------------------------------------ kamera
    float zoom = 3.3f, dist = 3.3f, shoulder = 1, sideK = 0.42f, pivY = 1.45f; Vector3 pivot; bool pivSet; Vector3 punch, punchV; [System.NonSerialized] public float roll;
    const int CAMMASK = ~(1 << Phys.PLAYER | 1 << Phys.RAG | 1 << Phys.FOE | 1 << 2);
    void CameraTick(float dt)
    {
        float h = Data.RACES[Game.race].h; var ps = transform.position; if (!pivSet || (pivot - ps).sqrMagnitude > 25) { pivot = ps; pivSet = true; }
        pivot = new Vector3(Mathf.Lerp(pivot.x, ps.x, 1 - Mathf.Exp(-dt * 18)), Mathf.Lerp(pivot.y, ps.y, 1 - Mathf.Exp(-dt * 11)), Mathf.Lerp(pivot.z, ps.z, 1 - Mathf.Exp(-dt * 18)));
        bool aim = Aiming; float want = dead ? 3.6f : aim ? 1.75f : lockOn != null ? Mathf.Max(zoom, 3.6f) : frozen && cineLook.HasValue ? 2.6f : zoom;
        pivY = Mathf.Lerp(pivY, (dead ? 0.7f : crouch ? 1.12f : swimming ? 1.3f : 1.52f) * h, dt * 7); sideK = Mathf.Lerp(sideK, (aim ? 0.55f : lockOn != null ? 0.28f : 0.4f) * shoulder, dt * 8);
        var rot = Quaternion.Euler(pitch, yaw, 0); var p0 = pivot + Vector3.up * pivY; var p1 = p0 + rot * Vector3.right * sideK;
        if (Physics.SphereCast(p0, 0.18f, (p1 - p0).normalized, out var hs, Mathf.Abs(sideK), CAMMASK, QueryTriggerInteraction.Ignore)) p1 = p0 + (p1 - p0).normalized * Mathf.Max(0, hs.distance - 0.02f);
        float free = want; if (Physics.SphereCast(p1, 0.2f, rot * Vector3.back, out var hit, want, CAMMASK, QueryTriggerInteraction.Ignore)) free = Mathf.Max(0.25f, hit.distance - 0.05f);
        dist = free < dist ? Mathf.Lerp(dist, free, 1 - Mathf.Exp(-dt * 30)) : Mathf.Lerp(dist, free, 1 - Mathf.Exp(-dt * 5)); if (dist > free + 0.25f) dist = free;
        var cp = p1 + rot * Vector3.back * dist; if (shake > 0) { shake = Mathf.Max(0, shake - dt * 2.6f); cp += Random.insideUnitSphere * shake * 0.1f * Cfg.shake; }
        if (WaterFx.I && WaterFx.I.Depth is > 0.12f and < 1.5f) cp.y = Mathf.Max(cp.y, World.WATER_Y + 0.3f);   // baş sudan dışarıdaysa kamera da dışarıda
        for (float left = Mathf.Min(dt, 0.1f); left > 0; left -= 0.01f) { float hh = Mathf.Min(left, 0.01f); punchV += (-punch * 260 - punchV * 19) * hh; punch += punchV * hh; }
        cam.transform.SetPositionAndRotation(cp, rot * Quaternion.Euler(punch * Cfg.shake) * Quaternion.Euler(0, 0, roll)); HideModel(dist < 0.62f); if (testCam.HasValue) { var tc = testCam.Value; cam.transform.position = tc.at + tc.off; cam.transform.LookAt(tc.at); HideModel(false); }
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, aim ? Cfg.fov - (Perks.Has("archery2") ? 24 : 14) : Cfg.fov - 6 + (running ? 5 : 0), Mathf.Min(1, dt * 6));
    }
    [System.NonSerialized] public (Vector3 at, Vector3 off)? testCam;
    public void Punch(float p, float y, float r) => punchV += new Vector3(p, y, r) * 9;
    public void Shake(float k) { shake = Mathf.Max(shake, k); Pad.Rumble(k * 1.3f, k * 0.9f, 0.1f + k * 0.25f); }

    // ------------------------------------------------------------------ hedefe kilitlenme
    [System.NonSerialized] public Enemy lockOn; float flickT, loseT; Transform lockMark;
    Enemy Pick(System.Func<Vector3, float> score)
    {
        Enemy b = null; float bs = 1e9f;
        foreach (var e in Enemy.All)
        {
            if (e.dead || e.calm) continue; var d = e.Center - head.position; if (d.magnitude > 20 || Physics.Raycast(head.position, d.normalized, d.magnitude - 0.6f, CAMMASK, QueryTriggerInteraction.Ignore)) continue;
            float s = score(e.Center); if (s < bs) { bs = s; b = e; }
        }
        return b;
    }
    public void ToggleLock()
    {
        if (lockOn) { lockOn = null; return; }
        lockOn = Pick(c => { var d = c - head.position; float a = Vector3.Angle(FlatAim, new Vector3(d.x, 0, d.z)); return a > 70 ? 1e9f : d.magnitude + a * 0.16f; });
        if (!lockOn) { yaw = bodyYaw; pitch = 10; }
    }
    void FlickTarget(float dx)
    {
        flickT -= Time.unscaledDeltaTime; if (Mathf.Abs(dx) < 28 || flickT > 0) return; flickT = 0.35f; var cur = lockOn; var rt = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        var n = Pick(c => { var d = c - head.position; float s = Vector3.Dot(rt, d.normalized) * Mathf.Sign(dx); return (c - cur.Center).sqrMagnitude < 0.01f || s < 0.04f ? 1e9f : s * 10 + d.magnitude * 0.2f; }); if (n) lockOn = n;
    }
    void TickLock(float dt)
    {
        if (lockOn && (lockOn.dead || (lockOn.Center - head.position).sqrMagnitude > 625)) { bool was = lockOn.dead; lockOn = null; if (was) lockOn = Pick(c => { float d = (c - transform.position).magnitude; return d < 9 ? d : 1e9f; }); }
        if (!lockMark) { lockMark = new GameObject("LockMark").transform; HaloFx.Make(lockMark, Vector3.zero, new Color(1, 0.8f, 0.55f), 0.34f, 1.6f); }
        if (lockMark.gameObject.activeSelf != (bool)lockOn) lockMark.gameObject.SetActive(lockOn); if (!lockOn) return;
        lockMark.position = lockOn.Center - cam.transform.forward * 0.45f; var to = lockOn.Center - pivot - Vector3.up * pivY;
        yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-dt * 9)); pitch = Mathf.Lerp(pitch, Mathf.Clamp(11 - Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg * 0.6f, -10, 32), 1 - Mathf.Exp(-dt * 6));
    }

    // ------------------------------------------------------------------ eşya taşıma
    public PhysProp held; bool throwLock; float heldDist;
    public void Grab(PhysProp p) { held = p; p.Ghost(cc, true); p.rb.useGravity = false; heldDist = p.rb.mass > 15 ? 1.25f : 0.95f; Sfx.Play("cloth", 1, 0.6f); UI.I.Hint("[E] bırak · [Sol Tık] fırlat"); }
    public void Release(float speed)
    {
        if (!held) { held = null; return; }
        var h = held; held = null; h.rb.useGravity = true;
        if (speed > 0) { var to = AimPoint() - h.rb.worldCenterOfMass; h.rb.linearVelocity = to.normalized * speed + Vector3.up * 1.6f; h.rb.angularVelocity = Random.insideUnitSphere * 5; h.thrown = 2; Sfx.Play("swing", 0.8f); Spend(5); if (model) model.Do("throw", 0.5f); }
        StartCoroutine(Unghost(h));
    }
    System.Collections.IEnumerator Unghost(PhysProp h) { yield return new WaitForSeconds(0.5f); if (h && held != h) h.Ghost(cc, false); }
    void FixedUpdate()
    {
        if (!held) return; var rb = held.rb; var want = transform.position + transform.forward * heldDist + Vector3.up * 1.2f; var d = want - rb.worldCenterOfMass;
        if (dead || frozen || d.magnitude > 2.8f) { Release(0); return; }
        rb.linearVelocity = Vector3.ClampMagnitude(d * 14, 9); rb.angularVelocity *= 0.85f;
    }

    // kameranın baktığı nokta (ok, büyü, fırlatma)
    public Vector3 AimPoint()
    {
        if (lockOn) return lockOn.Center; var o = cam.transform.position + cam.transform.forward * (dist + 0.3f);
        foreach (var h in Sorted(Physics.RaycastAll(o, cam.transform.forward, 90, ~(1 << Phys.PLAYER | 1 << Phys.RAG), QueryTriggerInteraction.Ignore))) if (!held || h.rigidbody != held.rb) return h.point;
        return o + cam.transform.forward * 60;
    }
    static RaycastHit[] Sorted(RaycastHit[] h) { System.Array.Sort(h, (a, b) => a.distance.CompareTo(b.distance)); return h; }

    // Gürültü: düşmanların fark etme menzili (metre)
    public float Noise()
    {
        float hv = new Vector2(vel.x, vel.z).magnitude, n = 14;
        if (running) n = Perks.Has("sneak4") ? 15 : 26;
        if (crouch) n = 4 + 6 * (1 - Game.Skill("sneak") / 100f);
        if (crouch && Perks.Has("sneak1")) n *= 0.7f; n *= 1 - Craft.Get("golge");
        if (hv < 0.3f) n *= 0.6f;
        if (act != Act.None) n += 4;
        return Dev.ghost ? -1 : n;
    }

    // ------------------------------------------------------------------ tırmanma: önündeki duvar, kaya ya da kasanın üstüne
    float climbT = -1, climbLen; Vector3 climbA, climbB; public bool Climbing => climbT >= 0;
    public bool TestClimb() => TryClimb();
    bool TryClimb()
    {
        var f = moveDir.sqrMagnitude > 0.1f ? moveDir.normalized : transform.forward; if (Vector3.Angle(f, transform.forward) > 60) return false; var p = transform.position; const int M = 1;
        if (!Physics.SphereCast(p + Vector3.up * 0.75f, 0.2f, f, out var w, 0.85f, M, QueryTriggerInteraction.Ignore) || w.normal.y > 0.6f || w.rigidbody && !w.rigidbody.isKinematic) return false;
        if (!Physics.Raycast(w.point + f * 0.35f + Vector3.up * (2.45f - (w.point.y - p.y)), Vector3.down, out var t, 2.1f, M, QueryTriggerInteraction.Ignore)) return false; float h = t.point.y - p.y; if (h < 0.7f || h > 2.4f || t.normal.y < 0.65f) return false;
        var b = t.point + Vector3.up * 0.06f; float r = cc.radius * 0.8f; if (Physics.CheckCapsule(b + Vector3.up * (r + 0.1f), b + Vector3.up * (cc.height - r), r, M, QueryTriggerInteraction.Ignore) || Physics.Raycast(p + Vector3.up * 1.2f, Vector3.up, h + 0.5f, M, QueryTriggerInteraction.Ignore) || Game.sp < 6) return false;
        climbA = p; climbB = b; climbT = 0; climbLen = Mathf.Lerp(0.42f, 0.75f, (h - 0.7f) / 1.7f); jumpBuf = 0; vel = Vector3.zero; landV = 0; cc.enabled = false; Spend(9); Turn(f); transform.rotation = Quaternion.Euler(0, bodyYaw, 0); blocking = false; act = Act.None; if (model) { model.hold = 0; model.Do("u_climb", climbLen); } Sfx.Play("cloth", 0.9f, 0.8f); Game.UseSkill("athletics", 0.12f); return true;
    }
    void Climb(float dt)
    {
        climbT += dt / climbLen; float k = Mathf.Clamp01(climbT), y = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k / 0.72f)), z = Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.45f) / 0.55f)); transform.position = new Vector3(Mathf.Lerp(climbA.x, climbB.x, z), Mathf.Lerp(climbA.y, climbB.y, y), Mathf.Lerp(climbA.z, climbB.z, z));
        if (k < 1) return; climbT = -1; cc.enabled = true; Sfx.Play("step", 0.9f, 0.7f); Fx.Dust(transform.position, 0.35f);
    }

    public void Teleport(Vector3 p, float? newYaw = null)
    {
        climbT = -1;
        cc.enabled = false; transform.position = p; cc.enabled = true; vel = Vector3.zero; pivSet = false;
        if (newYaw.HasValue) { yaw = bodyYaw = newYaw.Value; transform.rotation = Quaternion.Euler(0, bodyYaw, 0); }
    }

    // ------------------------------------------------------------------ etkileşim: önündeki en yakın şey
    static readonly Collider[] near = new Collider[48]; float scanT;
    void ScanInteract()
    {
        if (frozen) { interactTarget = null; return; } if ((scanT -= Time.deltaTime) > 0 && !(interactTarget is Object o0 && o0 == null)) return; scanT = 0.06f; interactTarget = null;
        var c0 = transform.position + Vector3.up * 0.9f; int n = Physics.OverlapSphereNonAlloc(c0, 2.6f, near, ~(1 << Phys.PLAYER), QueryTriggerInteraction.Collide); float bs = 1e9f;
        for (int i = 0; i < n; i++)
        {
            var it = near[i].GetComponentInParent<IInteractable>(); if (it == null || ReferenceEquals(it, held) || it.Prompt() == "") continue;
            var q = near[i] is MeshCollider m && !m.convex ? near[i].bounds.ClosestPoint(c0) : near[i].ClosestPoint(c0); var d = q - c0; d.y *= 0.5f; float m0 = d.magnitude, a = m0 < 0.45f ? 0 : Vector3.Angle(transform.forward, new Vector3(d.x, 0, d.z)), ca = m0 < 0.45f ? 0 : Vector3.Angle(FlatAim, new Vector3(d.x, 0, d.z));
            if (m0 > 2.1f || Mathf.Min(a, ca) > 80) continue; float s = m0 + Mathf.Min(a, ca) * 0.012f + (it is PhysProp ? 0.8f : 0); if (s < bs) { bs = s; interactTarget = it; }
        }
    }
}
