using System.Collections.Generic;
using UnityEngine;

// Düşman yapay zekâsı: dolaşma, fark etme, kovalama, saldırı, ölüm ve ganimet.
public class Enemy : MonoBehaviour, IHittable, IInteractable, ILootable
{
    public static readonly List<Enemy> All = new();
    static float fightT; public static bool Fighting => Time.time - fightT < 1.2f;
    float poise, poiseMax = 30, poiseT, brokenT, knockT, airT, burnT, burnTick, strafe = 1, strafeT, backT, moveT; int chain; bool landed, struckP, leap; Move mv; float mvSp = 1, mvT = -1; Vector3 volC; float volL, volR = 0.36f; HitVol vol; HaloFx warn; GameObject flames;
    [System.NonSerialized] public Vector3? hitAt; public bool Broken => brokenT > 0 && !dead; public bool Heavyset => poiseMax > 60;
    public Color Blood => kind == "skeleton" ? new Color(0.85f, 0.8f, 0.68f) : kind == "crawler" ? new Color(0.6f, 0.15f, 0.7f) : new Color(0.45f, 0.04f, 0.03f);
    public Vector3 Center => cm ? transform.position + Vector3.up * (cc ? cc.height * 0.62f : 1) : transform.TransformPoint(volC);
    public void Volume(out Vector3 a, out Vector3 b, out float r)
    {
        r = volR; if (cm) { float h = cc ? cc.height : 1.8f; a = transform.position + Vector3.up * r; b = transform.position + Vector3.up * (h - r * 0.8f); }
        else { a = transform.TransformPoint(volC + Vector3.forward * volL); b = transform.TransformPoint(volC - Vector3.forward * volL); }
    }
    public string kind;
    public EnemyDef d;
    public float hp, hpMax, levelMult = 1, leash = 45;
    public bool dead, aggro, alwaysAggro, calm;
    public Vector3 home;
    public string tag2 = "", sid = "";
    CharacterController cc;
    CharModel cm;
    GameObject proc;
    string procKind = "";
    float phase, atkT = -1, atkCd, wanderT, stun, flash, senseT, steer;
    Vector3 wanderTo, vel;
    readonly List<InvEntry> loot = new();
    int lootGold;
    public bool Dead => dead;
    public string LootName => d.name;
    public List<InvEntry> Loot => loot;
    public int LootGold { get => lootGold; set => lootGold = value; }
    public bool IsGear => false;

    public static Enemy Spawn(string kind, Vector3 pos, Transform parent, float mult = 1f)
    {
        var g = new GameObject("Enemy-" + kind);
        g.transform.SetParent(parent, true);
        g.transform.position = pos;
        var e = g.AddComponent<Enemy>();
        e.sid = Save.NextId();
        e.Setup(kind, mult);
        return e;
    }

    void Setup(string k, float mult)
    {
        kind = k; d = Data.ENEMIES[k]; levelMult = mult;
        hpMax = d.hp * mult; hp = hpMax;
        home = transform.position; wanderTo = home;
        cc = gameObject.AddComponent<CharacterController>();
        bool quad = d.model.StartsWith("proc:");
        float sc = d.scale;
        if (quad)
        {
            procKind = d.model.Substring(5);
            var col = procKind == "rat" ? new Color32(0x4a, 0x3a, 0x46, 255) : procKind == "wolf" ? new Color32(0x5e, 0x5a, 0x55, 255) : new Color32(0x5a, 0x2c, 0x6a, 255);
            proc = Gfx.Creature(procKind, col);
            proc.transform.SetParent(transform, false);
            Gfx.Blob(transform, procKind is "wolf" or "boar" ? 0.6f : 0.4f);
            cc.height = procKind is "wolf" or "boar" ? 1.0f : 0.6f; cc.radius = procKind is "wolf" or "boar" ? 0.45f : 0.3f;
        }
        else
        {
            cm = CharModel.Spawn(d.model, transform, 1.75f * sc);
            uint hs = 2166136261; foreach (char ch in sid ?? "") hs = (hs ^ ch) * 16777619; archer = k == "bandit" && (hs >> 8) % 100 < archers * 100;
            if (archer) { cm.SetWeapon("bow"); loot.Add(new InvEntry { id = "arrows", n = 1 }); } else cm.SetWeapon(k == "bandit" ? (Random.value < 0.5f ? "axe" : "sword") : k == "zombie" ? "" : "sword", k == "draugr");
            if (k == "guard") cm.SetShield(true);
            cc.height = 1.8f * sc; cc.radius = 0.35f * sc;
        }
        gameObject.layer = Phys.FOE; gameObject.AddComponent<CCPush>().force = 0.7f;
        cc.center = new Vector3(0, cc.height * 0.5f, 0);
        cc.stepOffset = 0.4f;
        poise = poiseMax = k switch { "rat" => 8, "crawler" => 26, "wolf" => 28, "skeleton" => 34, "bandit" => 46, "zombie" => 58, "boar" => 62, "guard" => 72, "draugr" => 88, _ => 40 } * (mult > 1.3f ? 1.35f : 1);
        if (cm) volR = 0.34f * sc;
        else
        {
            var rb = proc.GetComponent<BeastRig>().Body(); var sz = rb.size; float tail = k is "rat" or "crawler" ? 0.62f : 0.9f; volR = Mathf.Clamp(Mathf.Max(sz.x * 0.45f, sz.y * 0.27f), 0.13f, 0.42f); volL = Mathf.Max(0.05f, sz.z * tail * 0.5f - volR); volC = new Vector3(0, Mathf.Max(volR, rb.min.y + sz.y * (k is "wolf" or "boar" ? 0.62f : 0.5f)), rb.center.z + (k is "rat" or "crawler" ? sz.z * 0.14f : 0));
            if (k is "wolf" or "boar") { cc.radius = Mathf.Clamp(volR + 0.06f, 0.3f, 0.5f); }
        }
        // ok ve büyü için görünen gövdeye oturan isabet kapsülü
        var hv = new GameObject("HitVol") { layer = Phys.FOE }; hv.transform.SetParent(transform, false); vol = hv.AddComponent<HitVol>(); var cap = hv.AddComponent<CapsuleCollider>(); cap.isTrigger = true; cap.radius = volR * 1.12f;
        if (cm) { cap.height = cc.height; cap.center = Vector3.up * cc.height * 0.5f; } else { cap.direction = 2; cap.height = (volL + volR) * 2.1f; cap.center = volC; }
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public float BodyH => cc ? cc.height : 1.2f;
    // kalkanlı muhafız: beklerken önden gelen hafif vuruşu karşılar; ağır saldırı ve tekme kalkanı açar
    bool guardUp; public bool Guarding(Vector3 from) { var d = from - transform.position; d.y = 0; return guardUp && !dead && Vector3.Angle(transform.forward, d) < 70; }
    public void GuardHit(float p, Vector3 from) { Alert(); poise -= p; poiseT = 3.5f; var kb = transform.position - from; kb.y = 0; vel += kb.normalized * 2.6f; if (cm) cm.Flinch(kb, 0.4f); if (poise <= 0) Break(2.3f); }
    public bool Quad => !cm; public static float archers = 0.3f; bool archer; float shootT = -1, chargeT = -1, evadeT, flin; int seenSwing; bool slam;
    public bool IsUnaware() => !aggro && !dead;

    void Update()
    {
        float dt = Time.deltaTime; var pl = PlayerController.I; if (dead || pl == null) return; if (freeze > 0) { freeze -= dt; return; }
        Vector3 toP = pl.transform.position - transform.position; float dist = toP.magnitude; toP.y = 0; if (dist > 120 && !aggro) return;
        atkCd = Mathf.Max(0, atkCd - dt); stun = Mathf.Max(0, stun - dt); senseT -= dt; flash -= dt; Burning(dt); if (dead) return;
        if (poise < poiseMax && (poiseT -= dt) < 0) poise = Mathf.Min(poiseMax, poise + poiseMax * 0.5f * dt);
        if (brokenT > 0) { brokenT -= dt; if (brokenT <= 0) Unbreak(); }
        if (calm || Dev.ghost || Dev.freeze) aggro = false; else if (!aggro && senseT <= 0) { senseT = 0.25f; Sense(pl, dist); }
        if (pl.dead) aggro = false; if (aggro && dist < 25) fightT = Time.time;
        if (knockT > 0) { guardUp = false; Knocked(dt); Pose(0); return; }
        Vector3 move = Vector3.zero; float spd = d.speed, turn = 8; Vector3 face = Vector3.zero; bool quad = !cm;
        if (Dev.freeze || stun > 0 || brokenT > 0) { if (mvT >= 0) Cancel(); }
        else if (aggro)
        {
            if ((transform.position - home).magnitude > leash && !alwaysAggro) { aggro = false; Cancel(); }
            else if (evadeT > 0) { evadeT -= dt; face = toP; move = -toP.normalized; spd = 7; goto go; }
            else if (chargeT >= 0) { Charge(pl, toP, dist, dt, ref move, ref spd); goto go; }
            else if (archer && mvT < 0) { Shoot(pl, toP, dist, dt, ref move, ref spd, ref face); goto go; }
            else if (kind == "boar" && atkCd <= 0 && dist > 4.5f && dist < 12 && Token() && Random.value < dt * 1.5f && Los(pl)) { chargeT = 0; struckP = false; Warn(); Sfx.PlayAt(Voice, transform.position, 0.8f); goto go; }
            else if (kind is "bandit" or "skeleton" && mvT < 0 && pl.Attacking && pl.swingN != seenSwing && dist < 3.2f) { seenSwing = pl.swingN; if (Random.value < (kind == "bandit" ? 0.28f : 0.16f)) { evadeT = 0.34f; cm.Do("u_hop", 0.36f); Sfx.PlayAt("roll", transform.position, 1.1f); } }
            else if (mvT >= 0 || atkT >= 0) { Attack(pl, toP, dist, dt, ref move, ref spd); goto go; }
            else if (atkCd <= 0 && dist < Reach(1.35f) && Token()) { Start(pl, dist); goto go; }
            else if (quad && kind is "wolf" or "crawler" && atkCd <= 0 && dist > 3.6f && dist < 6.2f && Token() && Random.value < dt * 2.2f) { leap = true; atkT = 0; struckP = false; Warn(); Sfx.PlayAt(Voice, transform.position, 1.2f); goto go; }
            else
            {
                face = toP; strafeT -= dt; if (strafeT <= 0) { strafeT = Random.Range(1.2f, 2.8f); strafe = Random.value < 0.25f ? 0 : Random.value < 0.5f ? 1 : -1; }
                float want = atkCd > 0 || !Token() ? cm ? 3.1f : 3.6f : 0; var dir = toP.normalized; var side = Vector3.Cross(Vector3.up, dir) * strafe;
                if (backT > 0) { backT -= dt; move = -dir + side * 0.3f; spd *= 0.6f; } else if (dist > Mathf.Max(want, d.reach * 0.8f) + 1.6f) { move = dir; face = Vector3.zero; }
                else if (dist > want + 0.35f && want > 0 || want == 0 && dist > d.reach * 0.75f) { move = (dir + side * 0.35f).normalized; spd *= want > 0 ? 0.5f : 0.85f; }
                else if (want > 0) { move = (side + dir * (dist < want - 0.7f ? -0.8f : 0)).normalized; if (strafe == 0 && dist > want - 0.7f) move = Vector3.zero; spd *= kind == "wolf" ? 0.7f : 0.36f; }
            }
        }
        else
        {
            wanderT -= dt; if (wanderT <= 0) { wanderT = Random.Range(3f, 7f); wanderTo = home + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f)); }
            Vector3 tw = wanderTo - transform.position; tw.y = 0; if (tw.magnitude > 0.8f) { move = tw.normalized; spd *= 0.35f; }
        }
        go:
        if (move != Vector3.zero && mvT < 0 && atkT < 0)
        {
            if ((cc.collisionFlags & CollisionFlags.Sides) != 0) { if (steer == 0) steer = Random.value < 0.5f ? 1 : -1; } else steer = Mathf.MoveTowards(steer, 0, dt * 0.7f);
            move = Quaternion.Euler(0, steer * 63, 0) * move; foreach (var o in All) if (o != this && !o.dead) { var q = transform.position - o.transform.position; q.y = 0; float m = q.magnitude; if (m < 1.3f && m > 0.01f) move += q / m * (1.3f - m) * 0.9f; }
            move = Vector3.ClampMagnitude(move, 1); if (face == Vector3.zero) face = move;
        }
        if (face != Vector3.zero) Face(face, dt * turn);
        vel.x = Mathf.Lerp(vel.x, move.x * spd, Mathf.Min(1, dt * 8)); vel.z = Mathf.Lerp(vel.z, move.z * spd, Mathf.Min(1, dt * 8)); Fall(dt);
        // derin suya girmez
        if (transform.position.y < World.WATER_Y + 2 && Main.I.world && Main.I.levelName == "world") { var nx = transform.position + new Vector3(vel.x, 0, vel.z).normalized * 0.9f; if (Main.I.world.Height(nx.x, nx.z) < World.WATER_Y - 0.7f) { vel.x = 0; vel.z = 0; } }
        cc.Move(vel * dt); Pose(new Vector2(vel.x, vel.z).magnitude);
    }
    // domuzun hücumu: eşelenir, düz koşar; ıskalayıp duvara toslarsa kendi sersemler
    void Charge(PlayerController pl, Vector3 toP, float dist, float dt, ref Vector3 move, ref float spd)
    {
        chargeT += dt; if (chargeT < 0.75f) { Face(toP, dt * 8); if (Random.value < dt * 9) Fx.Dust(transform.position - transform.forward * 0.4f, 0.35f); return; } Face(toP, dt * 0.8f); move = transform.forward; spd = 11.5f; if (Random.value < dt * 10) Fx.Dust(transform.position - transform.forward * 0.5f, 0.4f);
        if (!struckP && Bite(pl, 0.5f)) { struckP = true; pl.TakeDamage(Dmg(1.5f), transform.position, false, true, this); chargeT = 9; } else if (chargeT > 0.95f && (cc.collisionFlags & CollisionFlags.Sides) != 0 && Physics.SphereCast(Center, 0.3f, transform.forward, out _, volL + volR + 0.6f, 1, QueryTriggerInteraction.Ignore)) { Sfx.PlayAt("impact", transform.position, 0.8f); pl.Shake(0.2f); chargeT = 9; Hurt(8, transform.position + transform.forward, true); if (!dead) Break(2.2f); }
        if (chargeT > 2.3f) { chargeT = -1; atkCd = Random.Range(2f, 3.5f); }
    }
    // okçu: mesafe korur, yayı gerer, gözü parlayınca bırakır; dibine girince yumruklar
    void Shoot(PlayerController pl, Vector3 toP, float dist, float dt, ref Vector3 move, ref float spd, ref Vector3 face)
    {
        face = toP; var dir = toP.normalized; strafeT -= dt; if (strafeT <= 0) { strafeT = Random.Range(1.4f, 3); strafe = Random.value < 0.4f ? 0 : Random.value < 0.5f ? 1 : -1; } var side = Vector3.Cross(Vector3.up, dir) * strafe;
        if (shootT >= 0)
        {
            float b4 = shootT; shootT += dt; cm.draw = Mathf.Clamp01(shootT / 0.9f); if (b4 < 0.75f && shootT >= 0.75f) Warn(); if (shootT < 1.15f) return; shootT = -1; cm.draw = 0; cm.PlayOnce("holding-both-shoot"); atkCd = Random.Range(1.6f, 3); var from = transform.position + Vector3.up * 1.4f + transform.forward * 0.5f; var to = pl.transform.position + Vector3.up * 1.1f; float t = (to - from).magnitude / 32; to += new Vector3(pl.Vel.x, 0, pl.Vel.z) * t * 0.7f + Random.insideUnitSphere * 0.25f; var v = (to - from) / Mathf.Max(0.05f, t) + Vector3.up * 2.2f * t;
            Projectile.Spawn("arrow", from, v, Dmg(0.9f), false, Color.white, 4.4f); Sfx.PlayAt("bow", transform.position); return;
        }
        if (dist < 2 && atkCd <= 0.6f && Token()) { mv = Move.Cross.Slow(2.2f); chain = 0; Play(); return; }
        if (dist < 6.5f) { move = (-dir + side * 0.6f).normalized; spd *= 0.75f; } else if (dist > 17 || !losOk) { move = (dir + side * 0.4f).normalized; spd *= 0.8f; } else { move = side; spd *= 0.4f; }
        if ((losT -= dt) < 0) { losT = 0.4f; losOk = Los(pl); } if (atkCd <= 0 && dist < 22 && dist > 3 && losOk && Token()) { shootT = 0; Sfx.PlayAt("bowdraw", transform.position); }
    }
    float flinS = 1, losT; bool losOk = true;
    void Pose(float hv)
    {
        phase += Time.deltaTime * hv * 2.2f; if (cm) { cm.Play(hv > 3.5f ? "sprint" : hv > 0.3f ? "walk" : "idle"); }
        if (cm && kind == "guard") { guardUp = aggro && mvT < 0 && stun <= 0 && brokenT <= 0 && knockT <= 0 && atkCd > 0.25f; cm.block = guardUp; }
        if (proc) { float a = chargeT >= 0.75f ? 0.25f : leap ? Mathf.Clamp01(atkT * 0.8f) : atkT; Gfx.AnimateCreature(proc, procKind, phase, Mathf.Min(1, hv / 3), a); if (knockT > 0) proc.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Min(1, (1.1f - knockT) * 3) * (brokenT > 0 ? 80 : 60)); else if (flin > 0) { flin = Mathf.Max(0, flin - Time.deltaTime * 3.4f); float q = Mathf.Sin(flin * Mathf.PI); proc.transform.localRotation = Quaternion.Euler(-9 * q, flinS * 14 * q, flinS * 17 * q); } else proc.transform.localRotation = Quaternion.Slerp(proc.transform.localRotation, Quaternion.Euler(0, 0, brokenT > 0 ? 14 : 0), Time.deltaTime * 7); }
    }
    float fallV; void Fall(float dt) { if (cc.isGrounded && vel.y <= 0) { if (fallV > 9.5f) { float q = (fallV - 8) * 7; fallV = 0; Sfx.PlayAt("thud", transform.position, 0.8f); Hurt(q, transform.position + Vector3.up, true); if (dead) return; } fallV = 0; vel.y = -1; } else { vel.y -= 20 * dt; fallV = Mathf.Max(fallV, -vel.y); } }

    // ---------------------------------------------------------------- saldırı: aynı anda en çok iki düşman vurur, hazırlık uzun ve okunaklıdır
    bool Token() { int n = 0; foreach (var e in All) if (e != this && !e.dead && (e.mvT >= 0 || e.atkT >= 0 || e.shootT >= 0 || e.chargeT >= 0)) n++; return n < 2; }
    float Reach(float k) => (cm ? Mathf.Max(1.7f, d.reach) : d.reach) * k;
    float Windup => Mathf.Clamp(1.25f * d.rate, 1.15f, 2.3f);
    void Start(PlayerController pl, float dist)
    {
        struckP = false; leap = false; if (!cm) { atkT = 0; if (Random.value < 0.6f) Sfx.PlayAt(Voice, transform.position, Random.Range(0.9f, 1.15f)); return; }
        bool strong = kind is "guard" or "draugr" || tag2 != "" || levelMult > 1.3f; float q = Random.value; chain = 0; if (kind == "zombie") mv = Move.Claw; else if (q < (strong ? 0.38f : 0.24f)) mv = Move.H.Slow(1.9f); else { mv = Move.A.Slow(2.1f * Windup); chain = strong ? Random.Range(0, 3) : Random.Range(0, 2); }
        Play();
    }
    void Play() { mvT = 0; slam = false; mvSp = kind == "skeleton" ? 0.95f : 1; struckP = false; cm.Do(mv, mvSp); if (mv.heavy) { Warn(); Sfx.PlayAt(Voice, transform.position, 0.8f); } }
    void Warn() { if (warn) Destroy(warn.gameObject); warn = HaloFx.Make(transform, (cm ? Vector3.up * (cc.height * 0.9f) : volC + Vector3.up * 0.2f) + Vector3.forward * 0.3f, new Color(1, 0.16f, 0.08f), 0.9f, 1.5f); Destroy(warn.gameObject, 0.4f); Sfx.PlayAt("warn", transform.position); }
    void TrailOff() { if (cm && cm.TryGetComponent<SwordTrail>(out var st)) st.Set(false); }
    void Cancel() { TrailOff(); shootT = chargeT = -1; if (cm) cm.draw = 0; mvT = atkT = -1; leap = false; atkCd = Mathf.Max(atkCd, 0.5f); if (cm) cm.StopDo(0.12f); }
    void Attack(PlayerController pl, Vector3 toP, float dist, float dt, ref Vector3 move, ref float spd)
    {
        if (mvT >= 0)
        {
            float b4 = mvT * mvSp; mvT += dt; float a = mvT * mvSp; if (a < mv.wind * 0.8f) Face(toP, dt * 7);
            if (b4 < mv.wind * 0.82f && a >= mv.wind * 0.82f) { Sfx.PlayAt(mv.heavy ? "swing_big" : "swing", transform.position, Random.Range(0.85f, 1.05f)); if (cm.weapon) SwordTrail.For(cm, mv.heavy ? new Color(0.95f, 0.28f, 0.16f) : new Color(0.5f, 0.34f, 0.3f)).Set(true); } if (a > mv.wind + mv.swing + 0.06f) TrailOff();
            float w = a - mv.wind * 0.7f, L = mv.wind * 0.3f + mv.swing * 0.6f; if (w > 0 && w < L && dist > 1.25f) { move = transform.forward; spd = mv.lunge * (mv.heavy ? 1.5f : 1.25f) / L; }
            if (!struckP && a > mv.wind - 0.02f && a < mv.wind + mv.swing + 0.04f) Strike(pl);
            // kule muhafızının ağır darbesi yeri sarsar
            if (mv.heavy && kind == "draugr" && !slam && a > mv.wind + mv.swing * 0.7f) { slam = true; var sp = transform.position + transform.forward * 1.7f; Fx.Ring(sp, new Color(0.6f, 0.4f, 1), 7); Fx.Dust(sp, 1.5f); Sfx.PlayAt("thud", sp, 0.6f); pl.Shake(0.45f); var q = pl.transform.position - sp; if (!struckP && Mathf.Abs(q.y) < 1 && pl.cc.isGrounded && q.magnitude < 3.3f) { struckP = true; pl.TakeDamage(Dmg(0.8f), sp, false, true, this); } }
            if (a > mv.wind + mv.swing + 0.1f && chain > 0 && dist < Reach(1.6f)) { chain--; mv = (mv.clip == "u_a" ? Move.B : mv.clip == "u_b" && chain > 0 ? Move.C : Move.A).Slow(1.35f); Play(); return; }
            if (a >= mv.Total) { mvT = -1; atkCd = d.rate * Random.Range(0.55f, 1.15f); if (Random.value < 0.35f) backT = Random.Range(0.4f, 0.9f); }
            return;
        }
        float st = dt / (d.rate * (leap ? 0.75f : 0.62f)), bf = atkT; atkT += st; if (atkT < 0.45f) Face(toP, dt * 7);
        if (leap && bf < 0.42f && atkT >= 0.42f) { Face(toP, 1); vel = transform.forward * Mathf.Clamp(dist * 2.2f, 7, 12) + Vector3.up * 3.6f; cc.Move(Vector3.up * 0.06f); Sfx.PlayAt("swing", transform.position, 0.8f); }
        if (leap && atkT > 0.42f && atkT < 0.8f) { move = transform.forward; spd = Mathf.Max(6.5f, new Vector2(vel.x, vel.z).magnitude); if (!struckP && Bite(pl, 0.45f)) { struckP = true; pl.TakeDamage(Dmg(1.25f), transform.position, false, kind == "wolf" && levelMult > 1.2f, this); } }
        else if (!leap && !struckP && atkT > 0.48f && atkT < 0.66f && Bite(pl, 0.4f)) { struckP = true; pl.TakeDamage(Dmg(1), transform.position, false, kind == "boar", this); }
        else if (!leap && atkT > 0.36f && atkT < 0.6f) { move = transform.forward; spd = d.speed * 0.8f; }
        if (atkT >= 1) { atkT = -1; leap = false; atkCd = d.rate * Random.Range(0.5f, 1.2f); if (Random.value < 0.5f) backT = Random.Range(0.5f, 1.1f); }
    }
    float Dmg(float k) => d.dmg * levelMult * k * Random.Range(0.9f, 1.12f);
    // ısırık: burnun ucu oyuncunun gövdesine değiyor mu
    bool Bite(PlayerController pl, float r) { var n = transform.TransformPoint(volC + Vector3.forward * (volL + volR * 0.7f)); var q = pl.transform.position; q.y = Mathf.Clamp(n.y, q.y, q.y + pl.cc.height); var v = q - n; return v.magnitude < r + pl.cc.radius; }
    // silahın taradığı alan oyuncunun gövdesine değiyor mu; el ile menzil birlikte denetlenir
    void Strike(PlayerController pl)
    {
        var to = pl.transform.position - transform.position; float dy = Mathf.Abs(to.y); to.y = 0; if (to.magnitude > Reach(1) + 0.35f || dy > 1.8f || Vector3.Angle(transform.forward, to) > (mv.heavy ? 38 : 58)) return; struckP = true;
        pl.TakeDamage(Dmg(mv.heavy ? 1.7f : mv.dmg), transform.position, false, mv.heavy, this);
    }

    // ---------------------------------------------------------------- denge, savrulma, çevre
    public void PoiseHit(float p) { if (dead || brokenT > 0) return; poise -= p; poiseT = 3.5f; if (poise <= 0) Break(2.3f); else if (p > poiseMax * 0.55f && mvT >= 0 && !Heavyset) Cancel(); }
    void Break(float s) { poise = poiseMax; brokenT = s; Cancel(); Sfx.PlayAt("guard_break", transform.position); if (cm) cm.Do("u_break", s); Fx.Ring(transform.position, new Color(1, 0.7f, 0.3f), 2.6f); HitFx.Spawn(Center, new Color(1, 0.8f, 0.45f), Vector3.up, 10, true); }
    public void Break2() => Break(2);
    public void Unbreak() { brokenT = 0; stun = 0; if (cm) cm.StopDo(0.15f); }
    public void Hold(float s) { stun = Mathf.Max(stun, s); brokenT = Mathf.Max(brokenT, s); }
    public void Parried(Vector3 from) { Cancel(); var kb = transform.position - from; kb.y = 0; vel += kb.normalized * 5; Break(2.4f); }
    public void Kicked(Vector3 dir, float v, float dmg)
    {
        if (dead) return; float k = Heavyset && brokenT <= 0 ? 0.5f : 1; bool low = hp < hpMax * 0.22f; Hurt(dmg, transform.position - dir, true); if (dead) return; if (low) { hp = 0; kick = dir * v * 1.1f + Vector3.up * 3.4f; Die(); return; }
        Knock(dir * v * k + Vector3.up * (cm ? 3.1f : 4.2f) * k); PoiseHit(28);
    }
    public void Knock(Vector3 v) { if (dead) return; Cancel(); knockT = 1.1f; landed = false; airT = 0; vel = v; fallV = 0; cc.Move(Vector3.up * 0.05f); if (cm && v.magnitude > 6) cm.Do("u_knock", 0.75f, 0, 1, false, "u_rise", 0.9f); else if (cm) cm.Do("u_hit", 0.5f); hard = v.magnitude > 6; }
    bool hard;
    void Knocked(float dt)
    {
        airT += dt; bool g = cc.isGrounded && airT > 0.08f; var h = new Vector3(vel.x, 0, vel.z); float sp = h.magnitude; if (g) h = Vector3.MoveTowards(h, Vector3.zero, dt * 17); vel = new Vector3(h.x, vel.y, h.z); if (g) { if (!landed) { landed = true; Sfx.PlayAt("thud", transform.position, 0.95f); Fx.Dust(transform.position, 0.8f); } } Fall(dt); if (dead) return;
        var f = cc.Move(vel * dt);
        // duvara çarpma: hız kadar hasar ve sersemleme
        if ((f & CollisionFlags.Sides) != 0 && sp > 5.5f && airT > 0.04f) { float v = sp; var dir = h.normalized; vel = -dir * 1.5f; Sfx.PlayAt("impact", transform.position, 0.8f); Sfx.PlayAt("thud", transform.position, 0.7f); PlayerController.I.Shake(0.25f); Phys.Shove(Center + dir * 0.5f, 0.8f, dir * v * 0.8f); Hurt((v - 3) * 4.5f, transform.position - dir, true); if (dead) return; Break(1.8f); knockT = 0.35f; }
        // başka düşmana çarpınca o da devrilir
        foreach (var o in All) if (o != this && !o.dead && o.knockT <= 0 && sp > 4.5f && (o.transform.position - transform.position).sqrMagnitude < 1.4f) { o.Hurt(6, transform.position, false); if (!o.dead) o.Knock(h * 0.7f + Vector3.up * 2); }
        if (g) { knockT -= dt; if (knockT <= 0 && hard && cm) stun = Mathf.Max(stun, 0.55f); } if (airT > 6) knockT = 0; Env();
    }
    // ateş ve dikenler
    float envT; void Env()
    {
        if ((envT -= Time.deltaTime) > 0) return; envT = 0.06f; var p = transform.position;
        foreach (var z in Hazard.All) { var q = p - z.transform.position; if (Mathf.Abs(q.y) > 2) continue; q.y = 0; if (q.magnitude > z.r + volR) continue; if (z.fire) Burn(5); else if (new Vector2(vel.x, vel.z).magnitude > 2.5f) { vel = Vector3.zero; Sfx.PlayAt("slice", p, 0.7f); Sfx.PlayAt("impact", p, 0.8f); HitFx.Spawn(Center, Blood, -transform.forward, 30); Hurt(55, p - transform.forward, true); envT = 1; if (dead) return; } }
    }
    public void Burn(float s) { if (dead) return; burnT = Mathf.Max(burnT, s); if (!flames) { flames = new GameObject("Yanma"); flames.transform.SetParent(transform, false); flames.transform.localPosition = cm ? Vector3.up * 0.7f : volC; FlameFx.Make(flames.transform, Vector3.zero, 0.8f); FlameFx.Make(flames.transform, new Vector3(0.12f, 0.35f, 0.05f), 0.6f); Sfx.PlayAt("burn", transform.position); } }
    GameObject chill; public float slowT; void Burning(float dt)
    {
        if (cm) cm.slow = slowT > 0 ? 0.5f : 1; if (slowT > 0 != (bool)chill) { if (chill) Destroy(chill, 0.1f); chill = slowT > 0 ? Fx.Chill(transform, BodyH) : null; } if (slowT > 0) { slowT -= dt; vel.x *= 1 - dt * 7; vel.z *= 1 - dt * 7; } if (burnT <= 0) return; burnT -= dt; burnTick -= dt; if (burnTick <= 0) { burnTick = 0.5f; hp -= 2.6f * Dev.dmg; DmgNumber.Show(Center, 3); if (hp <= 0) { kick = Vector3.up; Die(); return; } }
        if (burnT <= 0 && flames) Destroy(flames);
    }

    void Face(Vector3 dir, float k)
    {
        if (new Vector2(dir.x, dir.z).magnitude < 0.01f) return;
        float ty = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(transform.eulerAngles.y, ty, Mathf.Min(1, k)), 0);
    }

    void Sense(PlayerController pl, float dist)
    {
        if (alwaysAggro && dist < 60) { Alert(); return; }
        float rng = pl.Noise();
        Vector3 to = (pl.transform.position - transform.position).normalized;
        if (Vector3.Dot(transform.forward, to) > 0.2f) rng *= 1.6f;
        if (dist < rng && Los(pl)) Alert();
    }

    bool Los(PlayerController pl)
    {
        Vector3 a = transform.position + Vector3.up * 1.2f, b = pl.transform.position + Vector3.up * 1.2f;
        foreach (var h in Physics.RaycastAll(a, (b - a).normalized, (b - a).magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(transform) || h.collider.CompareTag("Player")) continue;
            if (h.collider.GetComponentInParent<Enemy>() || h.collider.GetComponentInParent<Npc>()) continue;
            return false;
        }
        return true;
    }

    string Voice => kind switch { "wolf" => "wolf", "rat" => "rat", "crawler" => "crawler", "skeleton" => "bones", "draugr" => "shade", "zombie" => "zombie", _ => "grunt" };

    void Alert()
    {
        if (aggro) return;
        aggro = true;
        Sfx.PlayAt(Voice, transform.position, Random.Range(0.85f, 1.12f));
        foreach (var e in All)
            if (e != this && !e.dead && !e.aggro && Vector3.Distance(e.transform.position, transform.position) < 10) e.aggro = true;
    }

    float freeze; public void Freeze(float s) { freeze = s; if (cm) cm.hold = s; }
    public string ShownName => d.name; public void Stagger(float s) { if (dead) return; stun = Mathf.Max(stun, s); Cancel(); }
    public void Hurt(float dmg, Vector3 from, bool power)
    {
        if (dead) return;
        dmg *= Cfg.dmgOut; hp -= dmg; flash = 0.15f; if (Random.value < 0.5f) Sfx.PlayAt(Voice, transform.position, Random.Range(1.05f, 1.25f));
        Alert();
        Vector3 kb = transform.position - from; kb.y = 0;
        float hk = Heavyset ? 0.45f : 1; if (knockT <= 0) vel += kb.normalized * (power ? 8.5f : 4.2f) * hk; kick = Phys.Kick(kb, power, dmg); if (cm) cm.Flinch(kb, power ? 1 : 0.7f); else { flin = 1; flinS = Vector3.Dot(transform.right, kb) > 0 ? -1 : 1; }
        bool high = hitAt.HasValue && hitAt.Value.y - transform.position.y > BodyH * 0.72f; HitFx.Spawn(hitAt ?? transform.position + Vector3.up * cc.height * 0.65f, Blood, kb, power ? 26 : 14); hitAt = null;
        if (brokenT <= 0 && knockT <= 0 && dmg > 1) { if (power && !Heavyset) { if (mvT >= 0 || atkT >= 0) Cancel(); stun = Mathf.Max(stun, 0.55f); if (cm) cm.Do(high ? "u_hithead" : "u_hit", 0.55f); } else if (mvT < 0 && atkT < 0 && !Heavyset) { stun = Mathf.Max(stun, 0.3f); if (cm) cm.Do(high ? "u_hithead" : "u_hit", 0.4f, 0.05f, 0.85f); } }
        DmgNumber.Show(transform.position + Vector3.up * (cc.height + 0.2f), dmg);
        if (hp <= 0) Die();
    }

    void Die()
    {
        if (dead) return; dead = true; aggro = false; TrailOff(); if (chill) Destroy(chill, 1.5f); if (kind is "skeleton" or "draugr" or "zombie" or "crawler") Fx.Soul(Center); brokenT = knockT = 0; if (vol) Destroy(vol.gameObject); if (flames) Destroy(flames, 2.5f);
        Game.kills++;
        Sfx.PlayAt(Voice, transform.position, 0.72f);
        foreach (var (id, ch) in d.loot) if (Random.value < ch) loot.Add(new InvEntry { id = id, n = 1 });
        lootGold = Random.Range(d.goldMin, d.goldMax + 1);
        if (kind == "skeleton" && Random.value < 0.4f && Game.cls == "archer") loot.Add(new InvEntry { id = "arrows", n = 1 });
        Corpse(true);
        Main.I?.story?.OnEnemyKilled(this);
    }

    public ObjSave Capture() => new() { id = sid, dead = dead, hp = hp, pos = dead ? CorpsePos : transform.position, yaw = transform.eulerAngles.y, gold = lootGold, loot = new List<InvEntry>(loot) };
    public void Restore(ObjSave o)
    {
        cc.enabled = false; transform.SetPositionAndRotation(o.pos, Quaternion.Euler(0, o.yaw, 0)); cc.enabled = true;
        hp = o.hp;
        if (!o.dead) return;
        dead = true; if (vol) Destroy(vol.gameObject); lootGold = o.gold; loot.Clear(); loot.AddRange(o.loot);
        restAt = o.pos; Corpse(false);
    }

    Vector3 kick; Ragdoll rag; Vector3? restAt; Rigidbody procRb;
    public Vector3 CorpsePos => restAt ?? (rag ? rag.main.position : procRb ? procRb.position : transform.position);

    // physical: yeni ölüm fizikle savrulur; kayıttan gelen ceset hazır pozda yatar
    void Corpse(bool physical)
    {
        cc.enabled = false; Destroy(cc);
        if (physical)
        {
            if (cm) { rag = cm.Rag(kick); }
            else if (procKind != "boar" && proc.TryGetComponent<BeastRig>(out var br)) rag = br.Rag(kick);
            else { proc.layer = Phys.RAG; var b = proc.AddComponent<BoxCollider>(); b.center = new Vector3(0, 0.36f, -0.1f); b.size = new Vector3(0.6f, 0.5f, 1.3f); procRb = proc.AddComponent<Rigidbody>(); procRb.mass = 25; Buoy.Add(procRb, 1.2f, 0.35f); procRb.linearDamping = 0.5f; procRb.angularDamping = 1.5f; procRb.linearVelocity = kick * 0.7f; procRb.angularVelocity = Vector3.Cross(Vector3.up, kick) * 0.9f + transform.forward * 3; }
            return;
        }
        // tetikleyici kutu
        var bc = gameObject.AddComponent<BoxCollider>();
        bc.isTrigger = true; bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(1.2f, 0.8f, 1.6f);
        if (cm) cm.PlayOnce(cm.Has("die") ? "die" : "fall", 1f, true);
        if (proc) StartCoroutine(Topple());
    }

    System.Collections.IEnumerator Topple()
    {
        float t = 0; var br = proc.GetComponent<BeastRig>();
        if (br) { while (t < 1) { t += Time.deltaTime * 1.4f; br.Die(Mathf.Min(1, t)); yield return null; } yield break; }
        while (t < 1) { t += Time.deltaTime * 2; proc.transform.localRotation = Quaternion.Euler(0, 0, 90 * t); proc.transform.localPosition = new Vector3(0, 0.2f * t, 0); yield return null; }
    }

    public string Prompt()
    {
        if (!dead) return "";
        if (loot.Count == 0 && lootGold == 0) return $"{d.name} (boş)";
        return $"[E] Ara: {d.name}";
    }

    public void Interact(PlayerController p) { if (dead) UI.I.OpenLoot(this); }
}

public class HitVol : MonoBehaviour { }

// çevredeki tehlike: ateş ya da dikenli kazık; savrulan düşman değince yanar / saplanır
public class Hazard : MonoBehaviour
{
    public static readonly List<Hazard> All = new(); public float r = 0.8f; public bool fire; float t;
    public static Hazard Add(GameObject g, float r, bool fire) { var h = g.AddComponent<Hazard>(); h.r = r; h.fire = fire; return h; }
    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);
    void Update()
    {
        var p = PlayerController.I; if (!p || p.dead) return; var q = p.transform.position - transform.position; if (Mathf.Abs(q.y) > 1.5f) return; q.y = 0; if (q.magnitude > r * (fire ? 0.65f : 0.8f)) { t = 0; return; }
        if ((t -= Time.deltaTime) > 0) return; t = 0.7f; if (fire) p.TakeDamage(5, null, true); else if (p.HorizSpeed > 5) p.TakeDamage(12, transform.position, true);
    }
}

public class DmgNumber : MonoBehaviour
{
    float t; TextMesh tm; Vector3 start;
    public static void Show(Vector3 pos, float dmg)
    {
        if (!Cfg.dmgNumbers) return;
        var tm = Gfx.Label(null, Mathf.RoundToInt(dmg).ToString(), pos + new Vector3(Random.Range(-0.3f, 0.3f), 0, 0), new Color(1, 0.85f, 0.5f), 0.04f);
        var d = tm.gameObject.AddComponent<DmgNumber>();
        d.tm = tm; d.start = tm.transform.position;
    }
    void Update()
    {
        t += Time.deltaTime / 0.8f;
        transform.position = start + Vector3.up * 0.9f * t;
        var c = tm.color; c.a = 1 - t; tm.color = c;
        if (t >= 1) Destroy(gameObject);
    }
}
