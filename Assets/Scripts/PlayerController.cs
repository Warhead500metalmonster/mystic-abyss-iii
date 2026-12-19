using UnityEngine;
using UnityEngine.InputSystem;

// Birinci / üçüncü şahıs oyuncu: hareket, yakın dövüş, yay, büyü, blok, gizlilik, etkileşim.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController I;
    public CharacterController cc;
    public Transform head;
    public Camera cam;
    public Transform vm;            // birinci şahıs silah düzeneği
    Transform vmWeapon, vmLeft, vmArrow;
    string vmKind = "";
    public CharModel model;
    string modelKey = "";
    public bool tp, frozen, dead, crouch, running, invuln;
    public float yaw, pitch, sens = 0.12f;
    public float phase;
    float headH, landV, shake, regenPause, spellCd, castT = -1;
    public float swingT = -1, holdT = -1;
    float swingDur = 0.5f;
    bool swingPower, swingHitDone;
    public bool blocking;
    Vector3 vel;
    public IInteractable interactTarget;
    public Vector3? cineLook;
    bool runOn; [System.NonSerialized] public bool autoWalk; Vector2 mouseV;
    public System.Action OnDied;
    public System.Action<float> OnHurt;
    float tpDist;

    public static PlayerController Create()
    {
        var g = new GameObject("Player");
        g.tag = "Player"; g.layer = Phys.PLAYER; g.AddComponent<CCPush>();
        var p = g.AddComponent<PlayerController>();
        return p;
    }

    void Awake()
    {
        I = this;
        cc = GetComponent<CharacterController>();
        float h = Data.RACES[Game.race].h;
        cc.height = 1.75f * h; cc.radius = 0.35f; cc.center = new Vector3(0, cc.height * 0.5f, 0);
        cc.stepOffset = 0.45f; cc.slopeLimit = 50;
        head = new GameObject("Head").transform;
        head.SetParent(transform, false);
        headH = 1.62f * h;
        head.localPosition = new Vector3(0, headH, 0);
        var cg = new GameObject("Camera");
        cg.tag = "MainCamera";
        cg.transform.SetParent(head, false);
        cam = cg.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f; cam.farClipPlane = 1200; cam.fieldOfView = Cfg.fov;
        cg.AddComponent<AudioListener>();
        WaterFx.Attach(this);
        vm = new GameObject("Viewmodel").transform;
        vm.SetParent(cam.transform, false);
        RebuildViewmodel();
        RebuildModel();
        Game.Changed += OnChanged;
    }

    void OnDestroy() { Game.Changed -= OnChanged; if (I == this) I = null; }

    void OnChanged()
    {
        if (Game.Weapon().kind != vmKind || Game.eqArmor != vmArmor) RebuildViewmodel();
        if (modelKey != Game.eqWeapon + "|" + Game.eqArmor + "|" + Game.HeroModel()) RebuildModel();
    }

    public void RebuildModel()
    {
        if (model) Destroy(model.gameObject);
        modelKey = Game.eqWeapon + "|" + Game.eqArmor + "|" + Game.HeroModel();
        var r = Data.RACES[Game.race];
        model = CharModel.Spawn(Game.HeroModel(), transform, 1.75f * r.h, r.w);
        var w = Game.Weapon();
        model.SetWeapon(w.kind, w.glow);
        model.SetShield(HasShield());
        SetModelVisible(tp);
    }

    void SetModelVisible(bool on)
    {
        foreach (var rr in model.GetComponentsInChildren<Renderer>())
            rr.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
    }

    public bool HasShield() => Game.LeftSpell == "" && (vmKind == "sword" || vmKind == "mace" || vmKind == "axe" || vmKind == "dagger") && (Game.cls == "warrior" || Game.cls == "priest");

    // zırha göre kol: deri eldiven, zincir kol, cüppe yeni
    static Gfx.Look ArmLook()
    {
        var o = new Gfx.Look { skin = Gfx.SKIN[0], cloth = new Color(0.45f, 0.34f, 0.22f), trim = new Color(0.3f, 0.2f, 0.13f), boot = new Color(0.3f, 0.18f, 0.12f) };
        switch (Game.eqArmor)
        {
            case "armor_leather": o.wear = Gfx.Wear.Leather; o.gloves = true; o.cloth = new Color(0.34f, 0.2f, 0.15f); o.cloth2 = new Color(0.3f, 0.35f, 0.22f); break;
            case "armor_chain": o.wear = Gfx.Wear.Mail; o.gloves = true; o.boot = new Color(0.5f, 0.51f, 0.53f); break;
            case "robe_blue": o.wear = Gfx.Wear.Robe; o.cloth = new Color(0.2f, 0.28f, 0.52f); o.trim = new Color(0.72f, 0.6f, 0.3f); break;
            case "robe_white": o.wear = Gfx.Wear.Robe; o.cloth = new Color(0.8f, 0.77f, 0.68f); o.trim = new Color(0.65f, 0.5f, 0.25f); break;
        }
        return o;
    }
    string vmArmor = "";

    public void RebuildViewmodel()
    {
        for (int i = vm.childCount - 1; i >= 0; i--) DestroyImmediate(vm.GetChild(i).gameObject);
        var w = Game.Weapon();
        vmKind = w.kind; vmArmor = Game.eqArmor;
        var look = ArmLook();
        vmWeapon = new GameObject("W").transform; vmWeapon.SetParent(vm, false); vmWeapon.localPosition = new Vector3(0.32f, -0.5f, 0.5f);
        Gfx.Arm(vmWeapon, look, false);
        vmLeft = new GameObject("L").transform; vmLeft.SetParent(vm, false);
        Gfx.Arm(vmLeft, look, true);
        vmLeft.localPosition = new Vector3(-0.38f, -0.42f, 0.45f);
        vmLeft.gameObject.SetActive(false);
        vmArrow = null;
        if (vmKind == "bow")
        {
            var bow = Gfx.ModelPivoted("mini/weapon-bow", vmLeft, 0.9f, new Vector3(0.5f, 0.5f, 0.5f));
            bow.localRotation = Quaternion.Euler(0, -38, -14);
            Gfx.NoShadows(bow.gameObject);
            vmLeft.gameObject.SetActive(true);
            vmLeft.localPosition = new Vector3(-0.2f, -0.22f, 0.75f);
            vmArrow = new GameObject("Arrow").transform; vmArrow.SetParent(vmWeapon, false);
            Gfx.Box(vmArrow, new Vector3(0.012f, 0.012f, 0.75f), new Vector3(0, 0, 0.3f), new Color(0.54f, 0.42f, 0.23f));
            Gfx.Box(vmArrow, new Vector3(0.03f, 0.03f, 0.08f), new Vector3(0, 0, 0.68f), new Color(0.74f, 0.75f, 0.78f));
        }
        else if (vmKind != "fist")
        {
            string path = vmKind switch { "staff" => "mini/weapon-spear", "mace" => "survival/tool-hammer", "axe" => "survival/tool-axe", "dagger" => "mini/weapon-dagger", _ => w.glow ? "mini/weapon-sword-glow" : "mini/weapon-sword" };
            var wm = Gfx.ModelPivoted(path, vmWeapon, vmKind == "dagger" ? 0.4f : vmKind == "staff" ? 1.3f : 0.85f, new Vector3(0.5f, 0.08f, 0.5f));
            wm.localRotation = Quaternion.Euler(vmKind == "dagger" ? 35 : 13, 0, vmKind == "staff" ? 4 : 7) * Quaternion.Euler(0, vmKind is "sword" or "dagger" ? 102 : 0, 0); // uç yukarı, keskin ağız ileri
            Gfx.NoShadows(wm.gameObject);
        }
        else vmLeft.gameObject.SetActive(true);
        if (HasShield())
        {
            var sh = Gfx.ModelPivoted("mini/shield-round", vmLeft, 0.42f, new Vector3(0.5f, 0.5f, 0.5f));
            sh.localPosition = new Vector3(0.02f, 0.05f, 0.1f);
            sh.localRotation = Quaternion.Euler(-10, -20, 0);
            Gfx.NoShadows(sh.gameObject);
            vmLeft.gameObject.SetActive(true);
            vmLeft.localPosition = new Vector3(-0.7f, -0.66f, 0.62f);
        }
        Gfx.Combine(vm.gameObject);
        foreach (var r in vm.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void SetTp(bool on)
    {
        tp = on;
        vm.gameObject.SetActive(!tp);
        SetModelVisible(tp);
    }

    // ------------------------------------------------------------------ girdi
    void HandleKeys()
    {
        var kb = Keyboard.current; var ms = Mouse.current;
        if (kb == null || ms == null) return;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 d = ms.delta.ReadValue();
            if (Cfg.smooth) d = mouseV = Vector2.Lerp(mouseV, d, Mathf.Min(1, Time.unscaledDeltaTime * 22));
            yaw += d.x * sens;
            pitch = Mathf.Clamp(pitch - d.y * sens * (Cfg.invertY ? -1 : 1), -85, 85);
        }
        if (Cfg.Down("view")) SetTp(!tp);
        if (Cfg.holdCrouch) crouch = Cfg.Held("crouch"); else if (Cfg.Down("crouch")) crouch = !crouch;
        if (Cfg.toggleRun && Cfg.Down("run")) runOn = !runOn;
        if (!swimming && Cfg.Down("jump") && cc.isGrounded && Game.sp > 8)
        {
            vel.y = 7f; Game.sp -= 8; Game.UseSkill("athletics", 0.3f);
        }
        if (Cfg.Down("cast")) TryCast();
        if (Cfg.Down("spell") && Game.spells.Count > 0)
        {
            Game.curSpell = (Game.curSpell + 1) % Game.spells.Count;
            Game.Msg("Hazır büyü: " + Data.SPELLS[Game.spells[Game.curSpell]].name);
            Game.Changed_();
        }
        if (Cfg.Down("use") && held) { Release(0); return; }
        if (Cfg.Down("use") && interactTarget != null && !(interactTarget is Object o && o == null))
            interactTarget.Interact(this);
    }

    [System.NonSerialized] public bool swimming; [System.NonSerialized] public Vector3? autoSwim; public float VelY => vel.y; public float HorizSpeed => new Vector2(vel.x, vel.z).magnitude;
    void Swim(Vector2 inp, float depth, float dt)
    {
        crouch = false; blocking = false; float sp = (running ? 4.1f : 2.7f) * (1 + Game.Skill("athletics") / 250f) * (Game.CarryWeight() > Game.CarryMax() ? 0.5f : 1); bool up = !frozen && Cfg.Held("jump"), down = !frozen && Cfg.Held("crouch"), surf = depth < 1.5f;
        var d = head.rotation * new Vector3(inp.x, 0, inp.y); if (surf && d.y > -0.35f) d = Vector3.ProjectOnPlane(d, Vector3.up).normalized * inp.magnitude; if (autoSwim.HasValue) { d = transform.rotation * autoSwim.Value; up = down = false; }
        var want = d * sp; want.y += (up ? 2.3f : 0) - (down ? 2.3f : 0); if (!up && !down && Mathf.Abs(d.y) < 0.2f) want.y += surf ? Mathf.Clamp((depth - 1.32f + Mathf.Sin(Time.time * 1.6f) * 0.04f) * 5, -1.5f, 1.5f) : depth < 3.2f && d.y > -0.2f ? 1.3f : 0.6f;
        if (depth < 1.24f && want.y > 0) want.y = 0;
        if (vel.y < -4.5f) vel.y = Mathf.MoveTowards(vel.y, -4.5f, dt * 60);   // suya çarpınca hız kesilir
        vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * 3.2f)); if (surf && up && Cfg.Down("jump")) vel.y = 4.6f; landV = 0; if (running) { Game.sp = Mathf.Max(0, Game.sp - 6 * dt); regenPause = 0.6f; } cc.Move(vel * dt);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dead)
        {
            autoWalk = false; vel.y -= 22 * dt; vel.x = vel.z = 0;
            cc.Move(vel * dt);
            if (cc.isGrounded) vel.y = 0;
            head.localPosition = Vector3.Lerp(head.localPosition, new Vector3(0, 0.3f, 0), dt * 3);
            return;
        }
        if (!frozen) HandleKeys();
        if (cineLook.HasValue)
        {
            Vector3 d = cineLook.Value - head.position;
            float ty = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float tpch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            yaw = Mathf.LerpAngle(yaw, ty, dt * 3); pitch = Mathf.Lerp(pitch, tpch, dt * 3);
        }
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        head.localRotation = Quaternion.Euler(pitch, 0, 0);

        Vector2 inp = Vector2.zero;
        var kb = Keyboard.current;
        if (!frozen && kb != null)
        {
            if (Cfg.Held("fwd")) inp.y += 1; if (Cfg.Held("back")) inp.y -= 1;
            if (Cfg.Down("auto")) { autoWalk = !autoWalk; Game.Msg(autoWalk ? "Otomatik yürüme açık" : "Otomatik yürüme kapalı"); } if (autoWalk && (Cfg.Down("fwd") || Cfg.Down("back"))) autoWalk = false; if (autoWalk) inp.y = 1;
            if (Cfg.Held("right")) inp.x += 1; if (Cfg.Held("left")) inp.x -= 1;
            inp = Vector2.ClampMagnitude(inp, 1);
        }
        running = !frozen && kb != null && (Cfg.toggleRun ? runOn : Cfg.Held("run")) && inp.magnitude > 0.1f && Game.sp > 1 && !crouch;
        float spd = 4.2f;
        if (running) spd = 7.6f;
        if (crouch) spd = 2.3f;
        if (blocking) spd *= 0.5f;
        if (holdT >= 0 && vmKind == "bow") spd *= 0.55f;
        if (Game.CarryWeight() > Game.CarryMax()) spd *= 0.45f;
        spd *= 1f + Game.Skill("athletics") / 250f;
        // su: dize kadar yavaşlatır, göğüsten derinde yüzdürür
        float wd = WaterFx.I ? WaterFx.I.Depth : -99; swimming = swimming ? wd > (cc.isGrounded ? 1.28f : 1.0f) : wd > 1.38f;
        if (wd > 0.25f && !swimming) spd *= Mathf.Lerp(0.85f, 0.5f, wd / 1.4f);
        if (swimming) { Swim(inp, wd, dt); goto moved; }
        Vector3 dir = transform.TransformDirection(new Vector3(inp.x, 0, inp.y));
        float acc = cc.isGrounded ? 12 : 3;
        vel.x = Mathf.Lerp(vel.x, dir.x * spd, Mathf.Min(1, acc * dt));
        vel.z = Mathf.Lerp(vel.z, dir.z * spd, Mathf.Min(1, acc * dt));
        if (cc.isGrounded)
        {
            if (wd > 0.8f) landV = 0; if (landV > 14) TakeDamage((landV - 14) * 4, null, true);
            landV = 0;
            if (vel.y < 0) vel.y = -2f;
        }
        else { vel.y -= 22 * dt; landV = Mathf.Max(landV, -vel.y); }
        cc.Move(vel * dt);
        moved:
        float hv = new Vector2(vel.x, vel.z).magnitude;
        if (cc.isGrounded && hv > 0.5f)
        {
            float before = phase;
            phase += dt * hv * 1.9f;
            if (Mathf.Floor(phase / Mathf.PI) != Mathf.Floor(before / Mathf.PI))
                Sfx.Play(Main.I.levelName == "dungeon" ? "step_stone" : wd > 0.12f ? "wade" : "step", Random.Range(0.85f, 1.15f), crouch ? 0.25f : 0.6f);
        }
        float bh = Data.RACES[Game.race].h * 1.62f;
        float ht = bh * (crouch ? 0.62f : 1f) + (!tp ? Mathf.Sin(phase * 2) * 0.045f * Cfg.bob * Mathf.Min(1, hv / 4) : 0);
        head.localPosition = new Vector3(0, Mathf.Lerp(head.localPosition.y, ht, Mathf.Min(1, dt * 12)), 0);
        // kamera (3. şahıs: geri çekil, duvara çarpınca yaklaş)
        float wantDist = tp ? 2.8f : 0f;
        if (tp)
        {
            Vector3 back = -head.forward;
            Vector3 origin = head.position + transform.right * 0.45f;
            if (Physics.SphereCast(origin, 0.2f, back, out var hit, wantDist, ~0, QueryTriggerInteraction.Ignore) && hit.collider.gameObject != gameObject)
                wantDist = Mathf.Max(0.3f, hit.distance - 0.1f);
        }
        tpDist = Mathf.Lerp(tpDist, wantDist, dt * 10);
        Vector3 camLocal = tp ? new Vector3(0.45f, 0.15f, -tpDist) : Vector3.zero;
        if (shake > 0) { shake = Mathf.Max(0, shake - dt * 3); camLocal += Random.insideUnitSphere * shake * 0.08f * Cfg.shake; }
        cam.transform.localPosition = camLocal;
        for (float left = Mathf.Min(dt, 0.1f); left > 0; left -= 0.01f) { float h = Mathf.Min(left, 0.01f); punchV += (-punch * 260 - punchV * 19) * h; punch += punchV * h; }
        cam.transform.localRotation = Quaternion.Euler(punch * Cfg.shake);

        // kaynaklar
        if (running && hv > 1) { Game.sp = Mathf.Max(0, Game.sp - (Perks.Has("athletics2") ? 7.2f : 11) * dt); regenPause = 0.6f; if (Random.value < dt * 2) Game.UseSkill("athletics", 0.25f); }
        if (crouch && hv > 0.5f && Random.value < dt * 0.6f) Game.UseSkill("sneak", 0.15f);
        regenPause = Mathf.Max(0, regenPause - dt);
        if (regenPause <= 0) Game.sp = Mathf.Min(Game.spMax, Game.sp + (14 + Game.attrs["CON"] * 0.1f) * dt);
        Game.mp = Mathf.Min(Game.mpMax, Game.mp + (0.8f + Game.attrs["WIS"] * 0.03f) * (Perks.Has("restoration2") ? 1.4f : 1) * dt);
        Game.hp = Mathf.Min(Game.hpMax, Game.hp + 0.12f * dt);
        spellCd = Mathf.Max(0, spellCd - dt);
        Combat(dt);
        { AnimateVm(dt, hv); AimSleeve(); }
        if (model)
        {
            model.crouch = crouch; model.block = blocking;
            if (swingT < 0)
            {
                if (hv > 5) model.Play("sprint"); else if (hv > 0.5f) model.Play("walk");
                else model.Play(crouch && model.Has("crouch") ? "crouch" : "idle");
            }
        }
        ScanInteract();
    }

    // ------------------------------------------------------------------ dövüş
    bool UiFree => Cursor.lockState == CursorLockMode.Locked && !frozen;

    void Combat(float dt)
    {
        if (swimming) { swingT = -1; holdT = -1; blocking = false; return; }
        var ms = Mouse.current;
        bool lmb = UiFree && ms != null && ms.leftButton.isPressed;
        bool rmb = UiFree && ms != null && ms.rightButton.isPressed;
        if (held) { if (lmb) { Release(Mathf.Lerp(11, 6, held.rb.mass / 26)); throwLock = true; } return; }
        if (throwLock) { if (lmb) return; throwLock = false; }
        var w = Game.Weapon();
        if (vmKind == "bow")
        {
            blocking = false;
            if (lmb && Game.arrows > 0)
            {
                if (holdT < 0) { holdT = 0; Sfx.Play("bowdraw", 1f, 0.7f); }
                holdT += dt * w.speed * (0.8f + Game.attrs["DEX"] / 300f) * (Perks.Has("archery4") ? 1.3f : 1);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, rmb ? Cfg.fov - (Perks.Has("archery2") ? 30 : 15) : Cfg.fov - 6, dt * 6);
            }
            else if (lmb && Game.arrows <= 0 && ms.leftButton.wasPressedThisFrame) Game.Msg("Okun kalmadı.");
            else if (holdT >= 0) { ShootArrow(Mathf.Clamp01(holdT)); holdT = -1; }
            else cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Cfg.fov, dt * 6);
            return;
        }
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Cfg.fov, dt * 6);
        bashT -= dt; bool leftMagic = Game.LeftSpell != ""; if (leftMagic && rmb && ms.rightButton.wasPressedThisFrame) Cast(Game.LeftSpell);
        blocking = rmb && !leftMagic && swingT < 0 && Game.sp > 0.5f;
        if (swingT >= 0)
        {
            if (hitStop > 0) { hitStop -= dt; return; }
            swingT += dt / swingDur;
            if (swingT >= 0.5f && !swingHitDone) { swingHitDone = true; MeleeHit(); }
            if (swingT >= 1) swingT = -1;
            return;
        }
        if (blocking)
        {
            // savunurken vuruş: kalkan / kabza darbesi
            if (ms.leftButton.wasPressedThisFrame && Game.sp > 8 && bashT <= 0) Bash();
            return;
        }
        if (lmb)
        {
            if (holdT < 0) holdT = 0;
            holdT += dt;
            if (holdT > 0.45f) { StartSwing(true); holdT = -1; }
        }
        else if (holdT >= 0) { StartSwing(false); holdT = -1; }
    }

    float bashT;
    void Bash()
    {
        bashT = 0.9f; Game.sp -= 8; regenPause = 0.8f; Sfx.Play("block", 0.8f); Shake(0.3f); Game.UseSkill("block", 0.6f); bool strong = Perks.Has("block3");
        foreach (var e in Enemy.All.ToArray()) { if (e.Dead) continue; var to = e.transform.position - transform.position; if (to.magnitude < 2.6f && Vector3.Angle(transform.forward, to) < 60) { e.Hurt(strong ? 8 : 3, transform.position, true); e.Stagger(strong ? 1.6f : 0.9f); UI.I.HitFoe(e); } }
    }

    public void StartSwing(bool power)
    {
        var w = Game.Weapon();
        float cost = power ? (Perks.Has("melee3") ? 12.5f : 18) : 0;   // hafif vuruş dayanıklılık harcamaz
        if (Game.sp < cost * 0.5f) { power = false; cost = 0; }
        if (cost > 0) { Game.sp = Mathf.Max(0, Game.sp - cost); regenPause = 0.8f; }
        swingPower = power; swingHitDone = false; swingT = 0;
        swingDur = (power ? 0.62f : 0.44f) / (w.speed * (0.85f + Game.attrs["DEX"] / 400f));
        Sfx.Play("swing", power ? 0.9f : 1.1f);
        if (model) model.PlayOnce(model.Has("attack-melee-right") ? "attack-melee-right" : "attack-kick-right", 0.5f / swingDur);
    }

    // ---- eşya taşıma
    public PhysProp held; bool throwLock; float heldDist;
    public void Grab(PhysProp p) { held = p; p.Ghost(cc, true); p.rb.useGravity = false; heldDist = p.rb.mass > 15 ? 1.9f : 1.45f; Sfx.Play("cloth", 1, 0.6f); UI.I.Hint("[E] bırak · [Sol Tık] fırlat"); }
    public void Release(float speed)
    {
        if (!held) { held = null; return; }
        var h = held; held = null; h.rb.useGravity = true;
        if (speed > 0) { h.rb.linearVelocity = cam.transform.forward * speed + Vector3.up * 1.2f; h.rb.angularVelocity = Random.insideUnitSphere * 5; h.thrown = 2; Sfx.Play("swing", 0.8f); Game.sp = Mathf.Max(0, Game.sp - 5); }
        StartCoroutine(Unghost(h));
    }
    System.Collections.IEnumerator Unghost(PhysProp h) { yield return new WaitForSeconds(0.5f); if (h && held != h) h.Ghost(cc, false); }
    void FixedUpdate()
    {
        if (!held) return; var rb = held.rb; var want = head.position + cam.transform.forward * heldDist - Vector3.up * 0.15f; var d = want - rb.worldCenterOfMass;
        if (dead || frozen || d.magnitude > 2.6f) { Release(0); return; }
        rb.linearVelocity = Vector3.ClampMagnitude(d * 14, 9); rb.angularVelocity *= 0.85f;
    }

    void MeleeHit()
    {
        { var f = cam.transform.forward; if (Phys.Shove(head.position + f * (Game.Weapon().reach * 0.62f), 0.65f, f * (swingPower ? 6.5f : 3.6f) + Vector3.up * 1.1f)) { Sfx.Play("wood", Random.Range(0.9f, 1.1f), 0.7f); shake = Mathf.Max(shake, 0.08f); } }
        var w = Game.Weapon();
        float reach = w.reach + 0.2f;
        Vector3 fwd = cam.transform.forward, origin = head.position;
        IHittable best = null; float bestD = 999;
        foreach (var e in Enemy.All)
        {
            if (e == null || e.Dead) continue;
            Vector3 to = (e.transform.position + Vector3.up * 0.8f) - origin;
            float d = to.magnitude;
            if (d > reach + 0.5f) continue;
            if (Vector3.Angle(fwd, to) > 55 && d > 1) continue;
            if (d < bestD) { bestD = d; best = e; }
        }
        if (best != null)
        {
            float dmg = Game.MeleeDamage(swingPower);
            bool sneak = best.IsUnaware() && crouch;
            if (sneak)
            {
                float mul = (vmKind == "dagger" ? 3 : 2) * (Perks.Has("sneak2") ? 2 : 1); dmg *= mul;
                Game.Msg($"{mul:0} kat hasarlı gizli saldırı!");
                Game.UseSkill("sneak", 2);
            }
            if (Perks.Has("melee4") && Random.value < 0.15f) { dmg *= 1.5f; Sfx.Play("slice", 0.7f); Shake(0.4f); }
            best.Hurt(dmg, transform.position, swingPower); if (best is Enemy be) { UI.I.HitFoe(be); if (swingPower && Perks.Has("melee5")) be.Stagger(1.3f); }
            Game.UseSkill("melee", swingPower ? 1.5f : 1f);
            Impact(best as Enemy, best.Dead);
        }
        // duvara ya da taşa çarpan silah geri teper, kıvılcım çıkarır
        else if (vmKind != "fist" && Physics.Raycast(origin, fwd, out var wall, reach * 0.8f, ~0, QueryTriggerInteraction.Ignore) && !wall.rigidbody && wall.collider is not TerrainCollider && wall.normal.y < 0.6f && !wall.collider.transform.IsChildOf(transform))
        {
            HitFx.Spawn(wall.point + wall.normal * 0.05f, new Color(1, 0.75f, 0.35f), wall.normal, 9, true); Sfx.Play("block", Random.Range(1.15f, 1.35f), 0.45f); hitStop = 0.05f; Punch(-1.2f, 1.5f, -1.5f); shake = Mathf.Max(shake, 0.15f);
        }
    }

    public void ShootArrow(float draw)
    {
        if (draw < 0.15f) return;
        Game.arrows--;
        var p = Projectile.Spawn("arrow", cam.transform.position + cam.transform.forward * 0.6f - cam.transform.up * 0.05f,
            cam.transform.forward * Mathf.Lerp(18, 55, draw), Game.BowDamage(draw), true, Color.white, 9f);
        if (crouch) p.sneakMult = Perks.Has("sneak3") ? 3 : 2; if (Perks.Has("archery3") && Random.value < 0.5f) Game.arrows++;
        Game.UseSkill("archery", 0.5f + draw * 0.7f);
        Sfx.Play("bow");
        if (model) model.PlayOnce(model.Has("holding-both-shoot") ? "holding-both-shoot" : "attack-melee-right");
        Game.Changed_();
    }

    public void TryCast()
    {
        if (Game.spells.Count == 0) return;
        Cast(Game.spells[Game.curSpell]);
    }

    public void Cast(string sid)
    {
        if (spellCd > 0 || swingT >= 0) return; float cost = Game.SpellCost(sid);
        var s = Data.SPELLS[sid];
        if (Game.mp < cost) { Game.Msg("Yeterli manan yok."); return; }
        Game.mp -= cost; spellCd = s.cd; castT = 0;
        if (s.heal > 0)
        {
            float amt = Game.SpellPower(sid);
            Game.hp = Mathf.Min(Game.hpMax, Game.hp + amt);
            Game.UseSkill("restoration", 1.2f);
            Game.Msg($"+{(int)amt} can");
            Sfx.Play("heal");
        }
        else
        {
            Projectile.Spawn(sid, cam.transform.position + cam.transform.forward * 0.7f, cam.transform.forward * 26f, Game.SpellPower(sid), true, s.col, 0);
            Sfx.Play("cast");
        }
        if (model) model.PlayOnce("interact-right");
        Game.Changed_();
    }

    public void RecordSpellHit() => Game.UseSkill("destruction", 1f);

    float hitStop; Vector3 punch, punchV;
    public void Punch(float pitch, float yaw, float roll) => punchV += new Vector3(pitch, yaw, roll) * 20;
    // silahın ağırlığı: yavaş silah daha uzun donar, daha sert sarsar
    void Impact(Enemy e, bool kill)
    {
        float k = (swingPower ? 1.7f : 1) / Mathf.Clamp(Game.Weapon().speed, 0.6f, 1.5f) * (vmKind is "axe" or "mace" ? 1.2f : 1); hitStop = Mathf.Clamp(0.06f * k + (kill ? 0.03f : 0), 0.045f, 0.16f); if (e && !kill) e.Freeze(hitStop);
        Punch(1.6f * k, -1.9f * k, 2.2f * k); shake = Mathf.Max(shake, 0.22f * k); cam.fieldOfView -= 2.2f * k;
        bool bone = e && e.kind == "skeleton"; Sfx.Play(bone ? "bones" : vmKind is "mace" or "fist" ? "hit" : "slice", Random.Range(0.82f, 0.98f)); Sfx.Play("thud", (swingPower ? 0.62f : 0.8f) * Random.Range(0.95f, 1.05f), 1); Sfx.Play("hit", (swingPower ? 0.6f : 0.75f) * Random.Range(0.95f, 1.05f), 0.8f); if (kill) Sfx.Play("thud", 0.5f, 1);
    }

    public void Shake(float k) => shake = Mathf.Max(shake, k);

    public void TakeDamage(float amount, Vector3? from, bool raw = false)
    {
        if (dead || invuln) return;
        float dmg = amount;
        if (!raw)
        {
            dmg *= Cfg.dmgIn * 100f / (100f + Game.ArmorValue() * 3f);
            if (blocking && from.HasValue)
            {
                Vector3 to = from.Value - transform.position; to.y = 0;
                if (Vector3.Angle(transform.forward, to) < 70)
                {
                    float red = 0.55f + Game.Skill("block") / 250f + (HasShield() ? 0.15f : 0f) + (Perks.Has("block1") ? 0.15f : 0);
                    dmg *= 1f - Mathf.Min(0.92f, red);
                    Game.sp = Mathf.Max(0, Game.sp - amount * (Perks.Has("block2") ? 0.4f : 0.8f));
                    if (Perks.Has("block4")) foreach (var e in Enemy.All.ToArray()) if (!e.Dead && (e.transform.position - from.Value).sqrMagnitude < 0.5f) { e.Hurt(amount * 0.25f, transform.position, false); break; }
                    regenPause = 0.8f;
                    Game.UseSkill("block", 1);
                    Sfx.Play("block");
                    shake = 0.3f; Punch(-2.4f, 0, Random.Range(-1.5f, 1.5f)); Sfx.Play("thud", 0.9f, 0.8f); HitFx.Spawn(head.position + transform.forward * 0.7f - Vector3.up * 0.15f, new Color(1, 0.75f, 0.35f), -transform.forward, 7, true);
                }
            }
        }
        Game.hp -= dmg;
        shake = Mathf.Max(shake, Mathf.Clamp(dmg / 20f, 0.1f, 0.6f));
        OnHurt?.Invoke(dmg); if (dmg > 2) { float pk = Mathf.Clamp(dmg / 9f, 0.6f, 2.2f); float sd = from.HasValue ? Mathf.Sign(Vector3.Dot(transform.right, from.Value - transform.position)) : 1; Punch(-1.4f * pk, 1.2f * sd * pk, 2.6f * sd * pk); Sfx.Play("thud", 0.75f, 0.9f); }
        if (dmg > 2) Sfx.Play("hurt", Random.Range(0.9f, 1.1f));
        if (Game.hp <= 0)
        {
            Game.hp = 0; dead = true; SetTp(false);
            OnDied?.Invoke();
        }
        Game.Changed_();
    }

    // Gürültü: düşmanların fark etme menzili (metre)
    public float Noise()
    {
        float hv = new Vector2(vel.x, vel.z).magnitude;
        float n = 14;
        if (running) n = Perks.Has("sneak4") ? 15 : 26;
        if (crouch) n = 4 + 6 * (1 - Game.Skill("sneak") / 100f);
        if (crouch && Perks.Has("sneak1")) n *= 0.7f;
        if (hv < 0.3f) n *= 0.6f;
        if (swingT >= 0 || holdT >= 0) n += 4;
        return n;
    }

    public void Teleport(Vector3 p, float? newYaw = null)
    {
        cc.enabled = false;
        transform.position = p;
        cc.enabled = true;
        vel = Vector3.zero;
        if (newYaw.HasValue) yaw = newYaw.Value;
    }

    // ------------------------------------------------------------------ etkileşim
    void ScanInteract()
    {
        interactTarget = null;
        if (frozen) return;
        Vector3 from = tp ? head.position : cam.transform.position;
        var hits = Physics.RaycastAll(from, cam.transform.forward, tp ? 5f : 3.2f, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            var it = h.collider.GetComponentInParent<IInteractable>();
            if (it != null) { if (it.Prompt() != "") interactTarget = it; return; }
            if (!h.collider.isTrigger) return;
        }
    }

    // ------------------------------------------------------------------ görünüm
    void AimSleeve()
    {
        var sl = vmWeapon ? vmWeapon.Find("Sleeve") : null; if (!sl) return; var d = vmWeapon.localPosition - new Vector3(0.4f, -0.72f, -0.25f);
        sl.rotation = vm.rotation * Quaternion.LookRotation(d, Vector3.up);
    }

    Vector2 swayV; float dipV, dipY, runPose, lastYaw, lastPitch, fallV;
    void AnimateVm(float dt, float hv)
    {
        if (dt <= 0) return; var dl = new Vector2(Mathf.DeltaAngle(lastYaw, yaw), pitch - lastPitch) / Mathf.Max(dt, 0.004f) * 0.016f; lastYaw = yaw; lastPitch = pitch; swayV = Vector2.Lerp(swayV, Vector2.ClampMagnitude(dl, 7), 1 - Mathf.Exp(-dt * 11));
        if (cc.isGrounded) { if (fallV < -3.5f) dipV -= Mathf.Min(1.5f, -fallV * 0.11f); fallV = 0; } else fallV = vel.y; dipV += (-dipY * 130 - dipV * 15) * dt; dipY = Mathf.Clamp(dipY + dipV * dt, -0.14f, 0.08f);
        runPose = Mathf.MoveTowards(runPose, running && cc.isGrounded && hv > 5 && swingT < 0 && holdT < 0 && !blocking ? 1 : 0, dt * 4.5f); if (tp) return;
        float t = Time.time;
        float m = Mathf.Min(1, hv / 4) * Cfg.bob;
        float bx = Mathf.Sin(phase) * 0.012f * m;
        float by = Mathf.Abs(Mathf.Cos(phase)) * 0.014f * m + Mathf.Sin(t * 1.6f) * 0.004f;
        float rs = Mathf.SmoothStep(0, 1, runPose); bx *= 1 + rs * 1.1f; by *= 1 + rs * 0.9f; bx -= swayV.x * 0.0065f; by += swayV.y * 0.005f + dipY + Mathf.Clamp(-vel.y, -6, 8) * (cc.isGrounded ? 0 : 0.006f);
        Vector3 p = new(0.3f + bx, -0.33f + by - 0.03f * rs, 0.52f);
        Vector3 r = vmKind is "sword" or "axe" or "mace" ? new Vector3(rs * 9, -rs * 5, rs * 5) : Vector3.zero; r += new Vector3(swayV.y * 1.3f + Mathf.Abs(Mathf.Cos(phase)) * 2.2f * m, swayV.x * 1.5f, -swayV.x * 1.9f + Mathf.Sin(phase) * 2.4f * m);
        if (vmKind == "bow")
        {
            float dr = holdT >= 0 ? Mathf.Clamp01(holdT) : 0;
            vmLeft.localPosition = Vector3.Lerp(vmLeft.localPosition, new Vector3(-0.2f + bx, -0.2f + by, 0.75f), dt * 10);
            if (vmArrow) vmArrow.gameObject.SetActive(Game.arrows > 0 && holdT >= 0);
            Vector3 target = holdT >= 0 ? new Vector3(-0.19f, -0.19f, Mathf.Lerp(0.62f, 0.28f, dr)) : new Vector3(0.36f, -0.5f, 0.5f);
            vmWeapon.localPosition = Vector3.Lerp(vmWeapon.localPosition, target, dt * 14);
            vmWeapon.localRotation = Quaternion.identity;
            return;
        }
        if (swingT >= 0)
        {
            float s = swingT;
            if (vmKind == "dagger")
            {
                float k = Mathf.Sin(s * Mathf.PI);
                p = new Vector3(0.22f, -0.3f, 0.5f + k * 0.45f);
                r = new Vector3(45 * k, -10, 0);
            }
            else
            {
                float k2 = s < 0.34f ? -0.16f * Mathf.Sin(s / 0.34f * Mathf.PI * 0.5f) : s < 0.6f ? Mathf.LerpUnclamped(-0.16f, 0.9f, Mathf.Pow((s - 0.34f) / 0.26f, 1.5f)) : Mathf.Lerp(0.9f, 1, (s - 0.6f) / 0.4f);
                p = new Vector3(Mathf.LerpUnclamped(0.45f, -0.25f, k2), Mathf.LerpUnclamped(-0.1f, -0.5f, k2), 0.55f + Mathf.Sin(s * Mathf.PI) * 0.25f);
                r = new Vector3(Mathf.LerpUnclamped(-28, 88, k2), Mathf.LerpUnclamped(-17, 23, k2), Mathf.LerpUnclamped(50, -45, k2));
            }
            if (hitStop > 0) p += Random.insideUnitSphere * 0.008f;
            vmWeapon.localPosition = p;
            vmWeapon.localRotation = Quaternion.Euler(r);
        }
        else
        {
            if (holdT > 0)
            {
                float c = Mathf.Clamp01(holdT / 0.45f);
                p += new Vector3(0.12f, 0.18f, -0.12f) * c;
                r = Vector3.Lerp(r, new Vector3(-40, 0, 34), c);
            }
            if (blocking && !HasShield()) { p = new Vector3(0.05f, -0.25f, 0.45f); r = new Vector3(0, 0, -75); }
            if (castT >= 0)
            {
                castT += dt * 3;
                p += new Vector3(-0.1f, 0.1f, 0.15f) * Mathf.Sin(Mathf.Min(1, castT) * Mathf.PI);
                if (castT > 1) castT = -1;
            }
            vmWeapon.localPosition = Vector3.Lerp(vmWeapon.localPosition, p, dt * 16);
            vmWeapon.localRotation = Quaternion.Slerp(vmWeapon.localRotation, Quaternion.Euler(r), dt * 16);
        }
        if (vmLeft.gameObject.activeSelf)
        {
            Vector3 lp = new(-0.7f + bx, -0.66f + by, 0.62f);
            if (vmKind == "fist") lp = new Vector3(-0.32f + bx, -0.4f + by, 0.5f);
            if (blocking && HasShield()) lp = new Vector3(-0.12f, -0.28f, 0.42f);
            vmLeft.localPosition = Vector3.Lerp(vmLeft.localPosition, lp, dt * 14);
        }
    }
}
