using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Bir saldırı: klip + vuruş penceresi (klip payı) + gerçek süreler. Hazırlık uzayabilir, savuruş hep hızlı kalır.
public class Move
{
    public string clip, next; public float h0, h1, wind, swing, rec, nextT, lunge, dmg = 1, poise = 24, sp = 13; public bool heavy;
    public float Total => wind + swing + rec;
    // geçen süre -> klip konumu
    public float At(float t, float sp) { t *= sp; return t < wind ? t / wind * h0 : t < wind + swing ? Mathf.Lerp(h0, h1, (t - wind) / swing) : Mathf.Lerp(h1, 1, (t - wind - swing) / rec); }
    public Move Slow(float w) { var m = (Move)MemberwiseClone(); m.wind *= w; m.rec *= 1.15f; return m; }
    public static readonly Move A = new() { clip = "u_a", next = "u_ar", h0 = 0.34f, h1 = 0.68f, wind = 0.2f, swing = 0.15f, rec = 0.14f, nextT = 0.62f, lunge = 1.5f }, B = new() { clip = "u_b", next = "u_br", h0 = 0.35f, h1 = 0.62f, wind = 0.21f, swing = 0.15f, rec = 0.18f, nextT = 0.6f, lunge = 1.3f },
        C = new() { clip = "u_c", h0 = 0.22f, h1 = 0.42f, wind = 0.36f, swing = 0.22f, rec = 0.85f, lunge = 2f, dmg = 1.45f, poise = 42, sp = 18 }, H = new() { clip = "u_heavy", h0 = 0.18f, h1 = 0.38f, wind = 0.42f, swing = 0.2f, rec = 0.75f, lunge = 1.9f, dmg = 1.95f, poise = 60, sp = 25, heavy = true },
        Jab = new() { clip = "u_jab", h0 = 0.12f, h1 = 0.28f, wind = 0.12f, swing = 0.12f, rec = 0.26f, lunge = 0.8f, poise = 14, sp = 9 }, Cross = new() { clip = "u_cross", h0 = 0.12f, h1 = 0.28f, wind = 0.14f, swing = 0.12f, rec = 0.3f, lunge = 0.9f, poise = 18, sp = 10 }, Hook = new() { clip = "u_hook", h0 = 0.4f, h1 = 0.62f, wind = 0.24f, swing = 0.12f, rec = 0.5f, lunge = 1.1f, dmg = 1.5f, poise = 38, sp = 14 },
        Claw = new() { clip = "u_zhit", h0 = 0.26f, h1 = 0.4f, wind = 0.6f, swing = 0.2f, rec = 0.8f, lunge = 1.2f };
    static Move V(Move m, System.Action<Move> f) { var c = (Move)m.MemberwiseClone(); f(c); return c; }
    // koşarken dalış, takladan kalkarken ters kesiş, havadan inen darbe
    public static readonly Move Dash = V(C, m => { m.wind = 0.22f; m.swing = 0.2f; m.rec = 0.7f; m.lunge = 4.2f; m.dmg = 1.35f; m.poise = 38; }), Up = V(B, m => { m.wind = 0.13f; m.dmg = 1.1f; m.lunge = 1.9f; }), Air = V(H, m => { m.wind = 0.2f; m.swing = 0.16f; m.rec = 0.6f; m.lunge = 1.2f; m.dmg = 1.7f; m.poise = 50; m.sp = 18; });
    // balta ve topuz omuzdan iner, hançer beş kısa kesik atar
    static readonly Move Chop = V(H, m => { m.wind = 0.34f; m.swing = 0.17f; m.rec = 0.5f; m.lunge = 1.4f; m.dmg = 1.15f; m.poise = 34; m.sp = 16; m.heavy = false; }); static Move Quick(Move b, float k) => V(b, m => { m.wind *= 0.72f; m.swing *= 0.85f; m.rec *= 0.8f; m.dmg *= k; m.sp *= 0.7f; m.lunge *= 1.15f; });
    static readonly Move[] SWORD = { A, B, C }, FIST = { Jab, Cross, Hook }, HAMMER = { B, Chop, C }, KNIFE = { Quick(A, 0.9f), Quick(B, 0.9f), Quick(A, 0.95f), Quick(B, 1), Quick(C, 1.1f) };
    public static Move[] Chain(string kind) => kind switch { "fist" => FIST, "axe" or "mace" => HAMMER, "dagger" => KNIFE, _ => SWORD };
}

public partial class PlayerController
{
    public enum Act { None, Light, Heavy, Roll, Kick, Cast, Hurt, Down, Finish, Drink }
    public Act act; float actT, actDur; Act buf; float bufT, holdL = -1, drawT = -1; int combo; float comboT; Move mv; float mvSp = 1; Vector3 rollDir; bool did; readonly HashSet<object> struck = new(); Vector3 pa, pb; bool swept, propHit;
    float blockT; string castId; Enemy finishing;
    public bool Aiming => kind == "bow" && act == Act.None && UiFree && drawT >= 0;
    public bool Rolling => act == Act.Roll && actT > 0.03f && actT < 0.43f;
    bool UiFree => (Cursor.lockState == CursorLockMode.Locked || Pad.On) && !frozen;
    public bool Attacking => act is Act.Light or Act.Heavy; public int swingN;
    public void Press(Act a) { if (act == Act.None) Do(a); } public void Demo(float d) { if (model) model.draw = d; }
    void Queue(Act a) { buf = a; bufT = 0.35f; }

    void Begin(Act a, float dur) { act = a; actT = 0; actDur = dur; did = false; EndDrink(); Trail(false); struck.Clear(); swept = false; propHit = false; buf = Act.None; blocking = false; drawT = -1; }
    float WeaponSpeed => Mathf.Clamp(Game.Weapon().speed, 0.7f, 1.45f) * (0.9f + Game.attrs["DEX"] / 500f);

    // saldırıda dönülecek yön: kilitli hedef, yürüme yönü, ya da önündeki en yakın düşman
    Vector3 Heading(float range)
    {
        if (lockOn) return lockOn.transform.position - transform.position; var f = moveDir.sqrMagnitude > 0.05f ? moveDir.normalized : transform.forward; IHittable b = null; float bs = 1e9f;
        foreach (var e in Animal.Targets()) { if (e == null || e.Dead || e is Enemy { calm: true }) continue; var d = e.transform.position - transform.position; d.y = 0; float m = d.magnitude, an = Mathf.Min(Vector3.Angle(f, d), Vector3.Angle(FlatAim, d) + 12); if (m > range || an > 75) continue; float s = m + an * 0.03f + (e is Animal ? 1.5f : 0); if (s < bs) { bs = s; b = e; } }
        return b != null ? b.transform.position - transform.position : moveDir.sqrMagnitude > 0.05f ? moveDir : FlatAim;
    }

    public void StartSwing(bool power) { if (kind == "bow" || act is Act.Light or Act.Heavy) return; Swing(power); }
    // ekranda "Bitir" / "Sırtından vur" ipucu
    public string KillPrompt()
    {
        if (act != Act.None || dead || swimming || held || kind == "bow") return ""; foreach (var e in Enemy.All) { if (e.dead || e.calm) continue; var d = e.transform.position - transform.position; if (d.magnitude > 2.5f || Vector3.Angle(transform.forward, d) > 70) continue; if (e.Broken) return "Bitir"; d.y = 0; if (kind != "fist" && cc.isGrounded && !e.Quad && e.IsUnaware() && d.magnitude < 2.1f && Vector3.Angle(e.transform.forward, d) < 75) return "Sırtından vur"; }
        return "";
    }
    void Swing(bool power)
    {
        if (Game.sp < 2) { UI.I.Tired(); return; }
        foreach (var e in Enemy.All) if (!e.dead && e.Broken && (e.transform.position - transform.position).magnitude < 2.5f && Vector3.Angle(transform.forward, e.transform.position - transform.position) < 80) { Finish(e); return; }
        // arkasından habersiz düşmana: tek ölümcül darbe
        if (kind != "fist" && cc.isGrounded) foreach (var e in Enemy.All) { if (e.dead || e.calm || !e.IsUnaware() || e.Quad) continue; var d = e.transform.position - transform.position; d.y = 0; if (d.magnitude < 2.1f && Vector3.Angle(transform.forward, d) < 70 && Vector3.Angle(e.transform.forward, d) < 75) { back = true; Finish(e); return; } }
        var ch = Move.Chain(kind); if (comboT <= 0) combo = 0; mv = power ? kind == "fist" ? Move.Hook : Move.H : ch[combo % ch.Length]; combo = power ? 0 : combo + 1; if (kind != "fist") { if (!cc.isGrounded && groundT < 0.02f) { mv = Move.Air; combo = 0; } else if (!power && sprintT > 0) { mv = Move.Dash; combo = 0; } else if (!power && Time.time - rollEnd < 0.3f) { mv = Move.Up; combo = 2 % ch.Length; } } sprintT = 0;
        chg = 0; full = false; mvSp = WeaponSpeed; swingN++; Begin(power ? Act.Heavy : Act.Light, mv.Total / mvSp); Spend(mv.sp * (power && Perks.Has("melee3") ? 0.7f : 1)); Turn(Heading(4.5f)); if (model) model.Do(mv, mvSp);
    }
    float rollEnd; string potId; GameObject flask;
    void Turn(Vector3 d) { d.y = 0; if (d.sqrMagnitude > 0.01f) bodyYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
    bool back, heavyHeld, full; float chg;
    void Finish(Enemy e) { finishing = e; mv = Move.H; mvSp = 1.15f; Begin(Act.Finish, mv.Total / mvSp); e.Hold(1.2f); Trail(true); Turn(e.transform.position - transform.position); if (model) model.Do(mv, mvSp); Sfx.Play("draw", 0.8f); }

    void Roll()
    {
        if (Game.sp < 4 || !cc.isGrounded && groundT <= 0) return; float load = Game.CarryWeight() / Game.CarryMax(); bool back = moveDir.sqrMagnitude < 0.05f; rollDir = back ? -transform.forward : moveDir.normalized; float d = load > 0.8f ? 0.82f : 0.66f; Begin(Act.Roll, back ? 0.42f : d); Spend(load > 0.8f ? 22 : 17);
        crouch = false; if (!back) Turn(rollDir); if (model) model.Do(back ? "u_hop" : "u_roll", back ? 0.42f : d, 0.02f, 0.8f); Sfx.Play("roll", Random.Range(0.92f, 1.08f), 0.8f); Game.UseSkill("athletics", 0.06f);
    }
    void Kick() { if (Game.sp < 4) { UI.I.Tired(); return; } Begin(Act.Kick, 0.62f); Spend(13); Turn(Heading(3.2f)); if (model) model.Do("u_kick", 0.62f); Sfx.Play("swing", 0.75f, 0.7f); }

    // eylem sürerken hareket: atılma hızı vuruş anına doğru yükselir, hedefin içine girilmez
    void ActMove(float dt)
    {
        float v = 0; var dir = transform.forward;
        switch (act)
        {
            case Act.Roll: dir = rollDir; float k = actT / actDur; v = (actDur < 0.5f ? 6.2f : 7.8f) * Mathf.Clamp01(1.25f - k) * Mathf.Min(1, k * 8 + 0.4f); break;
            case Act.Light: case Act.Heavy: case Act.Finish:
                float a = actT * mvSp, pk = mv.wind + mv.swing * 0.4f, w = mv.wind * 0.9f; v = mv.lunge * 1.9f * Mathf.Max(0, 1 - Mathf.Abs(a - pk) / Mathf.Max(0.1f, w)) * mvSp;
                if (a < mv.wind && moveDir.sqrMagnitude > 0.05f && !lockOn) Face(moveDir, dt * 5); else if (a < mv.wind && lockOn) Face(lockOn.transform.position - transform.position, dt * 10); break;
            case Act.Kick: v = actT < 0.2f ? 2.4f : 0; break;
            case Act.Drink: var dd = moveDir * 1.7f; vel.x = Mathf.Lerp(vel.x, dd.x, dt * 10); vel.z = Mathf.Lerp(vel.z, dd.z, dt * 10); if (lockOn) Face(lockOn.transform.position - transform.position, dt * 10); else Face(moveDir, dt * 8); return;
            case Act.Cast: var md = moveDir * 1.4f; vel.x = Mathf.Lerp(vel.x, md.x, dt * 10); vel.z = Mathf.Lerp(vel.z, md.z, dt * 10); Face(AimPoint() - transform.position, dt * 14); return;
            case Act.Hurt: case Act.Down: vel.x = Mathf.MoveTowards(vel.x, 0, dt * 14); vel.z = Mathf.MoveTowards(vel.z, 0, dt * 14); return;
        }
        if (act != Act.Roll && v > 0) foreach (var e in Animal.Targets()) { if (e == null || e.Dead) continue; var d = e.transform.position - transform.position; d.y = 0; e.Volume(out _, out _, out float r); if (d.magnitude < r + 0.75f && Vector3.Dot(d, dir) > 0) v = 0; }
        vel.x = dir.x * v; vel.z = dir.z * v;
    }

    void Fight(float dt)
    {
        if (act != Act.Drink && flask) EndDrink(); if (swimming) { act = Act.None; blocking = false; drawT = holdL = -1; return; }
        if (hitStop > 0) { hitStop -= dt; if (hitStop <= 0 && model) model.hold = 0; else return; }
        var ms = Mouse.current; bool fr = UiFree, ml = Cursor.lockState == CursorLockMode.Locked && ms != null, bow = kind == "bow", lmb = fr && (ml && ms.leftButton.isPressed || (bow || held || throwLock) && (Pad.Held("atk") || Pad.Held("heavy"))), rmb = fr && (ml && ms.rightButton.isPressed || Pad.Held("block")), ldn = fr && (ml && ms.leftButton.wasPressedThisFrame || Pad.Down("atk")), hh = heavyHeld = fr && (ml && ms.leftButton.isPressed || Pad.Held("heavy")), rdn = fr && (ml && ms.rightButton.wasPressedThisFrame || Pad.Down("block")); comboT -= dt; bufT -= dt; if (bufT <= 0) buf = Act.None;
        if (held) { if (lmb) { Release(Mathf.Lerp(13, 7, held.rb.mass / 26)); throwLock = true; } return; }
        if (throwLock) { if (lmb) return; throwLock = false; }
        // girdi: kısa tık hafif, basılı tutma ağır; eylem sürerken sıraya girer
        if (kind != "bow")
        {
            if (fr && Pad.Down("heavy")) Queue(Act.Heavy); else if (fr && Pad.Down("atk")) Queue(Act.Light);
            if (lmb) { if (holdL < 0) holdL = 0; if (holdL < 9) { holdL += dt; if (holdL > 0.26f) { Queue(Act.Heavy); holdL = 10; } } }
            else if (holdL >= 0) { if (holdL < 9) Queue(Act.Light); holdL = -1; }
        }
        if (act != Act.None)
        {
            actT += dt; TickAct();
            // zincir ve iptal noktaları
            bool cancel = act switch { Act.Light => actT * mvSp > mv.wind + mv.swing, Act.Heavy => actT * mvSp > mv.wind + mv.swing + 0.1f, Act.Roll => actT > actDur * 0.78f, Act.Kick => actT > 0.4f, Act.Cast => actT > 0.34f, Act.Drink => did && actT > 0.62f, _ => false };
            if (cancel && buf != Act.None && !frozen) { var b = buf; if (act == Act.Roll) rollEnd = Time.time; act = Act.None; comboT = 0.5f; Do(b); return; }
            if (cancel && act is Act.Light or Act.Heavy && actT * mvSp > mv.wind + mv.swing + 0.16f && moveDir.sqrMagnitude > 0.1f) { act = Act.None; comboT = 0.45f; if (model) model.StopDo(0.18f); return; }
            if (actT >= actDur) { bool sw = act is Act.Light; if (act == Act.Roll) rollEnd = Time.time; act = Act.None; if (sw) { comboT = 0.45f; } }
            return;
        }
        if (frozen) return;
        if (buf != Act.None) { var b = buf; buf = Act.None; Do(b); return; }
        if (kind == "bow")
        {
            blocking = false; var w = Game.Weapon();
            if (lmb && Game.arrows > 0)
            {
                if (drawT < 0) { drawT = 0; Sfx.Play("bowdraw", 1f, 0.7f); }
                drawT += dt * w.speed * (0.8f + Game.attrs["DEX"] / 300f) * (Perks.Has("archery4") ? 1.3f : 1);
                if (Perks.Has("archery2") && rmb) { Time.timeScale = 0.55f; slowSet = true; } else if (slowSet) { Time.timeScale = 1; slowSet = false; }
            }
            else
            {
                if (slowSet) { Time.timeScale = 1; slowSet = false; } if (lmb && Game.arrows <= 0 && ldn) Game.Msg("Okun kalmadı."); else if (drawT >= 0) ShootArrow(Mathf.Clamp01(drawT)); drawT = -1;
            }
            if (model) model.draw = drawT >= 0 ? Mathf.Clamp01(drawT) : 0; return;
        }
        bool leftMagic = Game.LeftSpell != ""; if (leftMagic && rmb && rdn) { Cast(Game.LeftSpell); return; }
        bool bl = rmb && !leftMagic && Game.sp > 0.5f; if (bl && !blocking) { blockT = 0; Sfx.Play("cloth", 1.2f, 0.4f); } blocking = bl; blockT += dt;
    }
    void EndDrink() { if (flask) Destroy(flask); flask = null; if (model && model.shield && !model.shield.gameObject.activeSelf) model.shield.gameObject.SetActive(true); }
    // iksir: yürürken içilir, yudum tamamlanmadan darbe alırsan boşa gitmez ama şifa da gelmez
    public void Drink(string id)
    {
        if (act != Act.None || swimming || held || dead) return; potId = id; Begin(Act.Drink, 0.95f); Sfx.Play("cloth", 1.3f, 0.5f); if (!model) return; model.Do("u_drink", 0.95f, 0.08f, 0.9f, true); var hand = kind == "bow" || !model.weapon ? model.handR : model.handL; if (!hand) return; flask = Ext.Item(id); flask.transform.SetParent(hand, false); flask.transform.localPosition = Vector3.zero; flask.transform.localScale *= 0.75f / Mathf.Max(0.01f, hand.lossyScale.x); if (hand == model.handL && model.shield) model.shield.gameObject.SetActive(false);
    }
    bool slowSet;
    void Do(Act a) { switch (a) { case Act.Light: Swing(false); break; case Act.Heavy: Swing(true); break; case Act.Roll: Roll(); break; case Act.Kick: Kick(); break; } }

    void TickAct()
    {
        switch (act)
        {
            case Act.Light: case Act.Heavy:
                // ağır saldırı basılı tutulursa güç toplar
                if (act == Act.Heavy && mv == Move.H && !did && heavyHeld && chg < 0.95f && actT * mvSp > mv.wind * 0.6f && Game.sp > 1) { chg += Time.deltaTime; actT -= Time.deltaTime; if (model) { model.hold = Time.deltaTime * 1.01f; if (!full && chg > 0.8f) { full = true; Fx.Seal(transform, new Color(1, 0.6f, 0.25f), 0.5f); Sfx.Play("parry", 0.7f, 0.5f); Pad.Rumble(0.4f, 0.6f, 0.15f); } } if (lockOn) Face(lockOn.transform.position - transform.position, Time.deltaTime * 6); return; }
                float a = actT * mvSp; if (!did && a > mv.wind * 0.75f) { did = true; Sfx.Play(mv.heavy ? "swing_big" : "swing", Random.Range(0.94f, 1.06f) * (Game.Weapon().speed < 0.9f ? 0.85f : 1)); if (model) Trail(true); if (mv.heavy || mv == Move.Dash) Fx.Dust(transform.position, 0.45f); }
                if (a > mv.wind - 0.02f && (a < mv.wind + mv.swing + 0.03f || !swept)) Sweep(); else if (a > mv.wind + mv.swing + 0.1f) Trail(false); break;
            case Act.Finish:
                if (!did && actT * mvSp > mv.wind + mv.swing * 0.45f)
                {
                    did = true; if (finishing && !finishing.dead) { float d = Mathf.Max(45, Game.MeleeDamage(true) * 2.6f); if (back) { back = false; d *= (kind == "dagger" ? 2 : 1.35f) * (Perks.Has("sneak2") ? 1.6f : 1); Game.Msg("Sırttan vurdun!"); Game.UseSkill("sneak", 2); } HitFx.Spawn(finishing.Center, finishing.Blood, transform.forward, 34); Fx.Ring(finishing.transform.position, new Color(1, 0.3f, 0.15f), 3.5f); finishing.Unbreak(); finishing.Hurt(d, transform.position, true); UI.I.HitFoe(finishing); Impact(finishing, true); SlowMo(0.22f, 0.45f); Game.UseSkill("melee", 1.5f); Game.sp = Mathf.Min(Game.spMax, Game.sp + 25); }
                }
                break;
            case Act.Kick: if (!did && actT > 0.2f) { did = true; KickHit(); } break;
            case Act.Drink: if (!did && actT > 0.46f) { did = true; Game.UseItem(potId); } if (actT > 0.7f) EndDrink(); break;
            case Act.Cast: if (!did && actT > 0.22f) { did = true; Loose(); } break;
        }
    }

    // ------------------------------------------------------------------ isabet: kılıcın iki kare arasında taradığı alan ile gövde
    static float SegSeg(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out Vector3 at)
    {
        Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2; float a = d1.sqrMagnitude, e = d2.sqrMagnitude, f = Vector3.Dot(d2, r), s, t; if (a < 1e-6f) { s = 0; t = Mathf.Clamp01(f / Mathf.Max(1e-6f, e)); }
        else { float c = Vector3.Dot(d1, r); if (e < 1e-6f) { t = 0; s = Mathf.Clamp01(-c / a); } else { float b = Vector3.Dot(d1, d2), den = a * e - b * b; s = den > 1e-6f ? Mathf.Clamp01((b * f - c * e) / den) : 0; t = (b * s + f) / e; if (t < 0) { t = 0; s = Mathf.Clamp01(-c / a); } else if (t > 1) { t = 1; s = Mathf.Clamp01((b - c) / a); } } }
        at = p2 + d2 * t; return Vector3.Distance(p1 + d1 * s, at);
    }
    void Sweep()
    {
        if (!model) return; model.Blade(out var a, out var b); var ext = (b - a).normalized * (kind == "fist" ? 0.15f : 0.22f); b += ext; if (!swept) { pa = a; pb = b; swept = true; }
        var root = transform.position + Vector3.up * 1.1f;
        foreach (var e in Animal.Targets())
        {
            if (e == null || e.Dead || struck.Contains(e) || e is Enemy { calm: true }) continue; e.Volume(out var c0, out var c1, out float r); bool hit = false; Vector3 at = default;
            for (int i = 0; i <= 5 && !hit; i++) { float k = i / 5f; hit = SegSeg(Vector3.Lerp(pa, a, k), Vector3.Lerp(pb, b, k), c0, c1, out at) < r + 0.1f; }
            // dibindeki düşman: kılıç gövdenin içinden geçse de sayılır
            if (!hit) { var d = (c0 + c1) * 0.5f - root; d.y = 0; hit = d.magnitude < r + 0.75f && Vector3.Angle(transform.forward, d) < 60; at = (c0 + c1) * 0.5f; }
            if (hit && !Physics.Linecast(root, at, out var wl, 1, QueryTriggerInteraction.Ignore)) { struck.Add(e); Strike(e, at); }
        }
        if (!propHit)
        {
            var f = (b - pb).normalized; if (f.sqrMagnitude < 0.1f) f = transform.forward; f = (f * 0.6f + transform.forward).normalized;
            if (Phys.Shove(Vector3.Lerp(a, b, 0.7f), 0.5f, f * (mv.heavy ? 7.5f : 4.2f) + Vector3.up * 1.2f)) { propHit = true; Sfx.Play("wood", Random.Range(0.9f, 1.1f), 0.7f); Shake(0.08f); }
            else if (kind != "fist" && Physics.Linecast(Vector3.Lerp(a, root, 0.4f), b, out var wall, 1, QueryTriggerInteraction.Ignore) && !wall.rigidbody && wall.collider is not TerrainCollider && wall.normal.y < 0.6f)
            { propHit = true; HitFx.Spawn(wall.point + wall.normal * 0.05f, new Color(1, 0.75f, 0.35f), wall.normal, 9, true); Sfx.Play("clash", Random.Range(1.1f, 1.3f), 0.4f); Shake(0.15f); }
        }
        pa = a; pb = b;
    }
    void Strike(IHittable e, Vector3 at)
    {
        bool power = mv.heavy, first = struck.Count == 1; float dmg = Game.MeleeDamage(false) * mv.dmg * (1 + chg * 0.75f) * (first ? 1 : 0.75f) * Dev.dmg; bool sneak = e.IsUnaware() && crouchT > 0;
        if (sneak) { float mul = (kind == "dagger" ? 3 : 2) * (Perks.Has("sneak2") ? 2 : 1); dmg *= mul; Game.Msg($"{mul:0} kat hasarlı gizli saldırı!"); Game.UseSkill("sneak", 1.5f); }
        if (e is Enemy ge && ge.Guarding(transform.position))
        {
            at = ge.Center + (transform.position - ge.Center).normalized * 0.45f; HitFx.Spawn(at, new Color(1, 0.75f, 0.35f), transform.position - at, 12, true); Sfx.Play("block", Random.Range(0.95f, 1.1f)); ge.GuardHit(mv.poise * (power ? 1.9f : 0.8f), transform.position); UI.I.HitFoe(ge); hitStop = 0.08f; if (model) model.hold = 0.08f; Shake(0.25f); Punch(-1.2f, 1, -1); if (!power) { vel = -transform.forward * 3; } return;
        }
        if (Perks.Has("melee4") && Random.value < 0.15f) { dmg *= 1.5f; Sfx.Play("slice", 0.7f); Shake(0.4f); }
        if (e is Enemy en) { en.hitAt = at; en.PoiseHit(mv.poise * (1 + chg * 0.6f) * (kind is "mace" or "axe" ? 1.35f : kind == "dagger" ? 0.6f : 1) * (power && Perks.Has("melee5") ? 1.4f : 1)); e.Hurt(dmg, transform.position, power); UI.I.HitFoe(en); Game.UseSkill("melee", power ? 1.4f : 1); Impact(en, en.dead); }
        else { e.Hurt(dmg, transform.position, power); Game.UseSkill("melee", 0.4f); Impact(null, e.Dead); }
    }
    float crouchT => crouch ? 1 : 0;

    void KickHit()
    {
        bool any = false; var f = transform.forward;
        foreach (var e in Animal.Targets())
        {
            if (e == null || e.Dead) continue; e.Volume(out var c0, out var c1, out float r); var d = (c0 + c1) * 0.5f - transform.position; d.y = 0; if (d.magnitude > r + 1.45f || d.magnitude > 0.5f && Vector3.Angle(f, d) > 50) continue; any = true; float str = 0.85f + Game.attrs["STR"] / 260f;
            if (e is Enemy en) { UI.I.HitFoe(en); en.Kicked((f + d.normalized * 0.4f).normalized, 10.5f * str, 4 + Game.attrs["STR"] * 0.05f); Game.UseSkill("melee", 0.4f); } else e.Hurt(6, transform.position, true);
        }
        if (Phys.Shove(transform.position + f * 0.9f + Vector3.up * 0.6f, 0.75f, f * 11 * Mathf.Sqrt(Dev.dmg) + Vector3.up * 2.6f)) any = true;
        if (any) { Fx.Dust(transform.position + f * 0.9f, 0.55f); Sfx.Play("kick", Random.Range(0.92f, 1.06f)); hitStop = 0.07f; if (model) model.hold = 0.07f; Shake(0.35f); Punch(-1.5f, 0, 1.2f); }
    }

    // silahın ağırlığı: yavaş silah daha uzun donar, daha sert sarsar
    float hitStop;
    void Impact(Enemy e, bool kill)
    {
        float k = (mv != null && mv.heavy ? 1.6f : 1) / Mathf.Clamp(Game.Weapon().speed, 0.6f, 1.5f) * (kind is "axe" or "mace" ? 1.2f : 1); hitStop = Mathf.Clamp(0.05f * k + (kill ? 0.03f : 0), 0.04f, 0.14f); if (model) model.hold = hitStop; if (e && !kill) e.Freeze(hitStop);
        Punch(1.1f * k, -1.2f * k, 1.4f * k); Shake(0.2f * k); bool bone = e && e.kind == "skeleton"; Sfx.Play(bone ? "bones" : kind is "mace" or "fist" ? "hit" : "slice", Random.Range(0.86f, 1.02f)); Sfx.Play("impact", (mv != null && mv.heavy ? 0.8f : 1) * Random.Range(0.95f, 1.05f), 0.9f); if (kill) { Sfx.Play("thud", 0.5f, 1); if (!Enemy.Fighting) SlowMo(0.35f, 0.3f); }
    }
    Coroutine slow; public void SlowMo(float s, float t) { if (Main.I.HasArg("auto")) return; if (slow != null) StopCoroutine(slow); slow = StartCoroutine(SlowCo(s, t)); }
    System.Collections.IEnumerator SlowCo(float s, float t) { Time.timeScale = s; for (float q = 0; q < t; q += Time.unscaledDeltaTime) { if (UI.I.curMenu != "") yield break; yield return null; } if (UI.I.curMenu == "") Time.timeScale = 1; }

    void Trail(bool on)
    {
        if (!model || kind is "fist" or "bow" || !model.weapon && on) return; var c = Game.Weapon().glow ? new Color(0.62f, 0.32f, 1) : new Color(0.62f, 0.6f, 0.58f); SwordTrail.For(model, c * (mv != null && mv.heavy ? 1.25f : 0.85f)).Set(on);
    }

    // ------------------------------------------------------------------ ok ve büyü
    public void ShootArrow(float draw)
    {
        if (draw < 0.15f) return; Game.arrows--; Turn(AimPoint() - transform.position);
        var from = transform.position + Vector3.up * 1.42f + transform.right * 0.12f + transform.forward * 0.45f; var dir = (AimPoint() - from).normalized; float v = Mathf.Lerp(20, 58, draw);
        if (lockOn) dir = (dir + Vector3.up * (Vector3.Distance(AimPoint(), from) * 4.5f / (v * v))).normalized;
        var p = Projectile.Spawn("arrow", from, dir * v, Game.BowDamage(draw) * Dev.dmg, true, Color.white, 9f);
        if (crouch) p.sneakMult = Perks.Has("sneak3") ? 3 : 2; if (Perks.Has("archery3") && Random.value < 0.5f) Game.arrows++;
        Spend(6); Sfx.Play("bow"); if (model) { model.draw = 0; model.PlayOnce("holding-both-shoot"); } Game.Changed_();
    }
    public void TryCast() { if (Game.spells.Count > 0) Cast(Game.spells[Game.curSpell % Game.spells.Count]); }
    public void Cast(string sid)
    {
        if (spellCd > 0 || act != Act.None || swimming || frozen && !Main.I.HasArg("auto")) return; float cost = Game.SpellCost(sid); var s = Data.SPELLS[sid];
        if (Game.mp < cost && !Dev.mana) { Game.Msg("Yeterli manan yok."); Sfx.Play("ui", 0.6f, 0.5f); return; }
        Game.mp = Mathf.Max(0, Game.mp - cost); spellCd = s.cd; castId = sid; Begin(Act.Cast, 0.62f); if (s.heal <= 0) Turn(AimPoint() - transform.position); if (model) { model.Do("u_cast", 0.62f, 0, 1, true); Fx.Seal(transform, s.col, 0.6f); Fx.Charge(model.handL ? model.handL : transform, sid, s.col, 0.24f); } Sfx.Play("charge_" + sid, Random.Range(0.96f, 1.04f), 0.7f); Game.Changed_();
    }
    void Loose()
    {
        var s = Data.SPELLS[castId];
        if (s.heal > 0)
        {
            float amt = Game.SpellPower(castId), b = Game.hp; Game.hp = Mathf.Min(Game.hpMax, Game.hp + amt); if (Game.hp - b > 1) Game.UseSkill("restoration", 1.1f); Game.Msg($"+{(int)(Game.hp - b)} can"); Sfx.Play("heal"); Fx.Heal(transform); Game.Changed_(); return;
        }
        var from = model && model.handL ? model.handL.position + transform.forward * 0.25f : head.position + transform.forward * 0.6f; var dir = (AimPoint() - from).normalized; Sfx.Play("cast_" + castId); Punch(-0.9f, 0, 0.4f);
        if (castId == "spark") { Fx.Lightning(this, from, dir, Game.SpellPower(castId) * Dev.dmg); return; }
        Projectile.Spawn(castId, from, dir * (castId == "frost" ? 34 : 25), Game.SpellPower(castId) * Dev.dmg, true, s.col, 0);
    }
    public void RecordSpellHit() => Game.UseSkill("destruction", 1f);

    // ------------------------------------------------------------------ darbe almak
    public void TakeDamage(float amount, Vector3? from, bool raw = false, bool heavy = false, Enemy by = null)
    {
        if (Climbing || dead || invuln || Dev.god || !raw && Rolling) return; float dmg = amount;
        if (!raw)
        {
            dmg *= Cfg.dmgIn * 100f / (100f + Game.ArmorValue() * 3f);
            if (blocking && from.HasValue)
            {
                Vector3 to = from.Value - transform.position; to.y = 0;
                if (Vector3.Angle(transform.forward, to) < 80)
                {
                    var bp = transform.position + Vector3.up * 1.25f + transform.forward * 0.6f;
                    if (blockT < 0.2f && by)   // tam zamanında: savuşturma
                    { by.Parried(transform.position); Sfx.Play("parry"); Fx.Ring(transform.position, new Color(1, 0.75f, 0.4f), 3.2f); Pad.Rumble(0.9f, 1, 0.22f); HitFx.Spawn(bp, new Color(1, 0.85f, 0.5f), -transform.forward, 18, true); Shake(0.3f); SlowMo(0.3f, 0.18f); Game.UseSkill("block", 1.6f); UI.I.HitFoe(by); Game.sp = Mathf.Min(Game.spMax, Game.sp + 12); return; }
                    float red = 0.55f + Game.Skill("block") / 250f + (HasShield() ? 0.2f : 0f) + (Perks.Has("block1") ? 0.15f : 0); dmg *= 1f - Mathf.Min(0.97f, red);
                    Spend(amount * (heavy ? 1.5f : 1) * (Perks.Has("block2") ? 0.5f : 1f) * (HasShield() ? 0.8f : 1.2f)); if (Perks.Has("block4") && by) by.Hurt(amount * 0.25f, transform.position, false);
                    Game.UseSkill("block", 1); Sfx.Play("block"); Shake(0.3f); Punch(-1.6f, 0, Random.Range(-1f, 1f)); HitFx.Spawn(bp, new Color(1, 0.75f, 0.35f), -transform.forward, 7, true); vel -= transform.forward * (heavy ? 5 : 2.6f); if (model) model.Flinch(-transform.forward, heavy ? 0.8f : 0.45f); if (heavy) Fx.Dust(transform.position, 0.5f);
                    if (Game.sp <= 0.5f) { Begin(Act.Hurt, 1.0f); if (model) model.Do("u_break", 1.0f); Sfx.Play("impact", 0.7f); UI.I.Tired(); }
                    Game.hp -= dmg; if (Game.hp <= 0) Die(from); Game.Changed_(); return;
                }
            }
        }
        Game.hp -= dmg; Shake(Mathf.Clamp(dmg / 20f, 0.1f, 0.6f)); OnHurt?.Invoke(dmg);
        if (dmg > 2) { float pk = Mathf.Clamp(dmg / 9f, 0.6f, 2.2f), sd = from.HasValue ? Mathf.Sign(Vector3.Dot(transform.right, from.Value - transform.position)) : 1; Punch(-1f * pk, 0.9f * sd * pk, 1.8f * sd * pk); Sfx.Play("impact", 0.85f, 0.8f); Sfx.Play("hurt", Random.Range(0.9f, 1.1f)); if (from.HasValue) HitFx.Spawn(transform.position + Vector3.up * 1.2f, new Color(0.45f, 0.04f, 0.03f), transform.position - from.Value, 8); }
        if (Game.hp <= 0) { Die(from); Game.Changed_(); return; }
        if (from.HasValue && dmg > 4 && act is not (Act.Heavy or Act.Finish or Act.Down))
        {
            var kb = transform.position - from.Value; kb.y = 0; kb = kb.normalized; if (heavy) { Turn(-kb); Begin(Act.Down, 1.55f); vel = kb * 7 + Vector3.up * 2; if (model) model.Do("u_knock", 0.7f, 0, 1, false, "u_rise", 0.85f); Sfx.Play("thud", 0.8f, 1); }
            else if (act != Act.Hurt) { Begin(Act.Hurt, 0.36f); vel = kb * 3.6f; if (model) model.Do("u_hit", 0.4f); }
        }
        Game.Changed_();
    }
    void Die(Vector3? from)
    {
        Game.hp = 0; dead = true; Craft.buffs.Clear(); Trail(false); if (held) Release(0); var kb = from.HasValue ? transform.position - from.Value : -transform.forward; if (model) { HideModel(false); model.Rag(Phys.Kick(kb, true, 10)); } Time.timeScale = 1; OnDied?.Invoke();
    }
}
