using System.Collections.Generic;
using UnityEngine;

// İnsan biçimli karakterler: System G6 "Modular RPG Characters" (CC0) parçaları + aynı iskelete oturan kemik adam.
// Dış API: Spawn / Play / PlayOnce / Has / SetWeapon / SetShield.
public partial class CharModel : MonoBehaviour
{
    public GameObject body;
    public Transform handR, handL, weapon, shield;
    public float gesture; public bool ready;
    RigModel rig; string pre, cur = "idle", once = "", wkind = "", breed = "";
    float onceT, onceDur, phase, time, speed, deadT, wFight; bool dead; int swing;
    Vector3 lastPos;
    Enemy foe;
    const float UNITS = 4.2f; // modelin kendi boyu

    static readonly string[] ANIMS = { "idle", "walk", "sprint", "crouch", "die", "fall", "attack-melee-right", "attack-kick-right", "interact-right", "holding-both-shoot" };

    // ------------------------------------------------------------------ görünüş
    class Fit { public bool fem, skeleton, monk; public int head = 1, hair; public string armor = "light_armor_2", boots = "light_boots_2", gloves = "light_gloves_3", helm = "", armorTex; public Color tint = Color.white, skin = Color.white, hairTint = Color.white; public Color? eyes; public string outfit = "p"; public int look = 1, qhair = 1; public bool beard, hood; public Color qskin = Color.white, qhairC = new(0.3f, 0.2f, 0.13f), qtint = Color.white; }

    static void Dress(Fit f, string kind, Color? tint = null)
    {
        f.tint = tint ?? Color.white;
        switch (kind)
        {
            case "heavy": f.outfit = "heavy"; f.armor = "heavy_armor"; f.boots = "heavy_boots"; f.gloves = "heavy_gloves"; break;
            case "medium": f.outfit = "r"; f.armor = "medium_armor"; f.boots = "medium_boots"; f.gloves = "medium_gloves"; break;
            case "robe": f.outfit = "robe"; f.armor = "light_armor"; f.boots = "light_boots"; f.gloves = "light_gloves"; break;
            case "apron": f.look = 2; f.armor = "light_armor_4"; break;
            case "smith": f.look = 3; f.armor = "light_armor_3"; break;
        }
    }

    public static (string armor, string gloves, string tex) ArmFit() { var f = FitFor("mini/character-male-a", "Player"); return (f.armor, f.gloves, f.armorTex); }
    static Fit FitFor(string spec, string who)
    {
        string n = spec.Contains("/") ? spec.Substring(spec.IndexOf('/') + 1) : spec; var f = new Fit();
        int seed = 17; foreach (char ch in n + who) seed = seed * 31 + ch; if (who.StartsWith("Enemy-")) seed += Random.Range(0, 1000);
        var rng = new System.Random(seed & 0x7fffffff); f.fem = n.Contains("female");
        f.head = rng.Next(1, f.fem ? 4 : 7); f.hair = f.fem ? rng.Next(1, 4) : f.head;
        Color[] dye = { Color.white, new(0.74f, 0.92f, 0.7f), new(1.05f, 0.78f, 0.68f), new(0.72f, 0.84f, 1.05f), new(1.15f, 1.08f, 0.88f), new(0.82f, 0.72f, 0.86f) }; f.tint = dye[rng.Next(dye.Length)];
        Color[] hairs = { Color.white, new(1.25f, 0.95f, 0.7f), new(1.1f, 0.75f, 0.55f), new(0.75f, 0.7f, 0.7f) }; f.hairTint = hairs[rng.Next(hairs.Length)]; Color[] tones = { new(0.86f, 0.74f, 0.68f), new(0.84f, 0.72f, 0.64f), new(0.9f, 0.79f, 0.74f), new(0.82f, 0.7f, 0.62f) }; f.skin = tones[who is "Player" or "PreviewRoot" ? 0 : rng.Next(tones.Length)];
        f.look = rng.Next(1, 4); f.qhair = rng.Next(1, 4); f.beard = !f.fem && rng.Next(2) == 0; if (!f.fem && f.qhair == 3 && rng.Next(3) > 0) f.qhair = 1; Color[] hq = { new(0.2f, 0.14f, 0.1f), new(0.36f, 0.23f, 0.13f), new(0.5f, 0.26f, 0.12f), new(0.1f, 0.09f, 0.09f), new(0.62f, 0.5f, 0.32f), new(0.5f, 0.48f, 0.46f) }, sq = { Color.white, new(0.97f, 0.93f, 0.9f), new(0.92f, 0.86f, 0.81f), new(0.88f, 0.8f, 0.73f) }; f.qhairC = hq[rng.Next(hq.Length)]; f.qskin = sq[rng.Next(sq.Length)]; float gr = 0.8f + (float)rng.NextDouble() * 0.25f; f.qtint = new Color(gr, gr * 0.97f, gr * 0.93f);
        if (who == "Player" || who == "PreviewRoot")
        {
            int l = Mathf.Clamp(Game.look, 0, 7); f.head = f.fem ? l % 3 + 1 : l % 6 + 1; f.hair = f.fem ? (l < 3 ? l : l + 1) % 3 + 1 : l % 6 + 1; f.hairTint = l >= (f.fem ? 3 : 6) ? hairs[(l + 1) % 4] : Color.white; f.tint = Color.white; f.qtint = Color.white; f.look = 1; (f.qhair, f.beard, f.qhairC, f.qskin) = f.fem ? (l % 6) switch { 0 => (1, false, hq[1], sq[0]), 1 => (2, false, hq[0], sq[1]), 2 => (1, false, hq[2], sq[0]), 3 => (2, false, hq[3], sq[3]), 4 => (2, false, hq[4], sq[0]), _ => (3, false, hq[1], sq[1]) } : l switch { 0 => (1, false, hq[1], sq[0]), 1 => (3, true, hq[0], sq[1]), 2 => (1, true, hq[2], sq[0]), 3 => (2, false, hq[3], sq[3]), 4 => (1, true, hq[0], sq[0]), 5 => (2, false, hq[4], sq[0]), 6 => (1, false, hq[4], sq[1]), _ => (2, true, hq[3], sq[2]) };
            string ar = Game.eqArmor; if (who == "PreviewRoot") foreach (var id in Data.CLASSES[Game.cls].items) if (Data.ITEMS[id].type == "armor") ar = id;
            switch (ar)
            {
                case "armor_leather": Dress(f, "medium"); f.look = 2; f.qtint = new Color(1.15f, 1.1f, 1.05f); break;
                case "armor_chain": Dress(f, "heavy"); break;
                case "robe_blue": Dress(f, "robe"); f.armorTex = "robe_blue_" + (f.fem ? "female" : "male"); break;
                case "robe_white": Dress(f, "robe"); f.armorTex = "robe_white_" + (f.fem ? "female" : "male"); break;
                case "rags": f.look = 2; f.qtint = new Color(0.8f, 0.76f, 0.7f); f.tint = new Color(0.72f, 0.7f, 0.66f); break;
            }
            return f;
        }
        switch (who)
        {
            case "NPC-bram": f.look = 1; f.qhair = 1; f.beard = true; f.qhairC = hq[2]; f.head = f.hair = 5; f.tint = dye[1]; f.hairTint = hairs[1]; return f;
            case "NPC-osric": f.qhair = 2; f.beard = true; f.qhairC = hq[0]; f.head = f.hair = 6; Dress(f, "smith"); return f;
            case "NPC-marta": f.qhair = 2; f.qhairC = hq[1]; f.head = 3; f.hair = 3; Dress(f, "smith", dye[3]); return f;
            case "NPC-tilda": f.look = 1; f.qhair = 1; f.qhairC = hq[4]; f.head = 1; f.hair = 1; f.tint = dye[4]; f.hairTint = hairs[2]; return f;
            case "NPC-halvard": f.qhair = 2; f.beard = true; f.qhairC = hq[5]; f.look = 3; f.head = 2; f.hair = 2; Dress(f, "medium", new Color(1.15f, 0.85f, 0.75f)); return f;
            case "NPC-edwin": f.monk = true; f.tint = Color.white; return f;
            case "NPC-greta": f.qhair = 2; f.qhairC = hq[2]; f.head = 2; f.hair = 2; Dress(f, "apron"); return f;
            case "NPC-mira": f.look = 3; f.qhair = 1; f.qhairC = hq[2]; f.head = 1; f.hair = 1; f.tint = dye[1]; f.hairTint = hairs[2]; return f;
            case "NPC-maren": f.qhair = 2; f.qhairC = new Color(0.75f, 0.75f, 0.78f); f.head = 3; f.hair = 2; Dress(f, "robe"); f.armorTex = "robe_blue_female"; f.hairTint = new Color(0.62f, 0.62f, 0.66f); return f;
            case "NPC-isolde": f.qhair = 1; f.qhairC = new Color(0.4f, 0.38f, 0.5f); f.qskin = new Color(0.8f, 0.84f, 1.05f); f.head = 2; f.hair = 3; Dress(f, "robe"); f.armorTex = "robe_white_female"; f.skin = new Color(0.72f, 0.74f, 0.92f); f.hairTint = new Color(0.5f, 0.5f, 0.6f); f.eyes = new Color(0.75f, 0.5f, 1f); return f;
            case "NPC-kael": f.look = 2; f.qhair = 3; f.beard = true; f.qhairC = hq[3]; f.head = 3; f.hair = 3; Dress(f, "medium", new Color(0.42f, 0.4f, 0.48f)); return f;
            case "NPC-fenwick": f.qhair = 1; f.qhairC = hq[0]; f.head = 4; f.hair = 4; Dress(f, "apron", dye[2]); return f;
        }
        switch (n)
        {
            case "character-rahip": f.monk = true; f.tint = new Color(0.34f, 0.3f, 0.32f); break;
            case "character-skeleton": f.skeleton = true; f.eyes = new Color(0.85f, 0.4f, 1f); break;
            case "character-vampire": f.qskin = new Color(0.5f, 0.62f, 0.7f); Dress(f, "heavy", new Color(0.33f, 0.36f, 0.46f)); f.helm = "heavy_helmet"; f.skin = new Color(0.45f, 0.55f, 0.6f); f.eyes = new Color(0.4f, 0.8f, 1f); break;
            case "character-zombie": f.qskin = new Color(0.72f, 0.9f, 0.62f); f.qtint = new Color(0.8f, 0.8f, 0.68f); f.look = 2; f.qhair = 0; f.beard = false; f.head = 3; f.hair = 0; f.skin = new Color(0.52f, 0.66f, 0.42f); f.tint = new Color(0.55f, 0.56f, 0.46f); f.gloves = "hands_default"; f.eyes = new Color(0.95f, 0.9f, 0.3f); break;
            case "character-raider": f.fem = rng.Next(4) == 0; if (f.fem) { f.head = rng.Next(1, 4); f.hair = rng.Next(1, 4); } Dress(f, "medium", new Color(0.85f, 0.75f, 0.7f)); f.look = rng.Next(3) == 0 ? 1 : rng.Next(2, 4); f.qtint = new Color(0.85f, 0.78f, 0.72f); if (rng.Next(3) > 0) f.helm = "medium_helmet"; break;
            case "character-soldier": Dress(f, "heavy", new Color(0.98f, 0.9f, 0.84f)); f.helm = "heavy_helmet"; break;
            case "character-knight": Dress(f, "heavy", new Color(0.84f, 0.91f, 1.04f)); f.helm = "heavy_helmet"; break;
            default: if (rng.Next(3) == 0) Dress(f, "apron", f.tint); break;
        }
        return f;
    }

    public static CharModel Spawn(string spec, Transform parent, float height = 1.8f, float width = 1f)
    {
        string who = parent ? parent.name : ""; var holder = new GameObject("Model"); holder.transform.SetParent(parent, false);
        var f = FitFor(spec, who); var cm = holder.AddComponent<CharModel>(); string sx = f.fem ? "female" : "male"; cm.pre = $"human_{sx}_";
        bool cmUndead = spec.Contains("zombie"); Gfx.Blob(holder.transform, 0.42f * height / 1.8f * width);
        RigModel r;
        if (f.monk)
        {
            r = RigModel.Create("monk", holder.transform); cm.breed = "monk"; float ms = height / 1.75f; r.transform.localScale = new Vector3(ms * width, ms, ms * width);
            foreach (var p in r.d.parts.Keys) r.Add(p, f.tint);
        }
        else
        {
            r = RigModel.Create(sx, holder.transform, "torso"); float s = height / UNITS; r.transform.localScale = new Vector3(s * width, s, s * width); string pf = cm.pre;
            if (f.skeleton) r.Add(Gfx.BoneMan(r.d), Gfx.BoneMat());
            else
            {
                string q = f.fem ? "q_f_" : "q_m_", qs = f.fem ? "q_skin_f" : "q_skin_m", lk = f.look < 2 ? "" : f.look.ToString(); bool helm = f.helm == "heavy_helmet"; f.hood = f.helm == "medium_helmet";
                if (f.outfit == "robe")
                {
                    string rt = f.armorTex != null && f.armorTex.Contains("white") ? "q_robe_white" : "q_robe_blue"; foreach (var p in new[] { "robe", "r_belt", "r_arms", "r_legs", "r_feet" }) r.Add(q + p, Color.white, rt);
                }
                else if (f.outfit == "heavy")
                {
                    r.Add(pf + f.armor, f.tint, f.armorTex); r.Add(pf + f.boots, f.boots.StartsWith("heavy") ? f.tint : Color.white); r.Add(pf + f.gloves, f.gloves.StartsWith("heavy") ? f.tint : f.skin);
                    if (helm) { r.Add(pf + (f.head == 1 ? "head_default" : "head_" + f.head), f.skin); r.Add(pf + f.helm, f.tint); }
                }
                else if (f.outfit == "r") foreach (var p in new[] { "r_body", "r_belt", "r_arms", "r_brace", "r_legs", "r_feet", "r_knee", "r_pauld" }) r.Add(q + p, f.qtint, "q_ranger" + lk);
                else { foreach (var p in new[] { "p_body", "p_legs", "p_feet" }) r.Add(q + p, f.qtint, "q_peasant" + lk); r.Add(q + "p_arms", cmUndead ? f.qskin : f.qtint, "q_peasant" + lk); if (!f.fem) r.Add("q_m_hands", f.qskin); }
                if (!helm)
                {
                    r.Add(q + (f.hood ? "headh" : "head"), f.qskin, qs); r.Add(q + "brow", f.qhairC); if (f.eyes.HasValue) r.Add(r.d.parts[q + "eyes"].mesh, Gfx.MatTex(RigData.PTex("q_eyes"), f.eyes.Value, 1.2f)); else r.Add(q + "eyes"); f.eyes = null;
                    if (f.hood) r.Add(q + "r_hood", f.qtint, "q_ranger" + lk); else if (f.qhair > 0) r.Add(q + "hair_" + f.qhair, f.qhairC); if (f.beard && !f.fem) r.Add(q + "beard", f.qhairC); if (who is "Player" or "PreviewRoot" && Game.race == "elf" && !f.hood) Gfx.ElfEars(r);
                }
            }
            if (f.eyes.HasValue) { var h = r.Bone("head"); foreach (int s2 in new[] { -1, 1 }) { var e = Gfx.Sphere(h, 0.022f, Vector3.zero, f.eyes.Value, 0.9f); e.transform.position = r.transform.TransformPoint(f.skeleton ? new Vector3(0.125f * s2, 3.985f, 0.43f) : new Vector3(0.085f * s2, 3.925f, 0.232f)); e.transform.rotation = r.transform.rotation; } }
            cm.handR = r.Bone("wep_pos_R"); cm.handL = r.Bone("wep_pos_L"); if (f.skeleton) cm.breed = "bones"; else if (spec.Contains("zombie")) cm.breed = "zombie";
        }
        cm.rig = r; cm.body = r.gameObject; cm.lastPos = holder.transform.position; cm.time = Random.value * 10; cm.phase = Random.value; cm.foe = holder.GetComponentInParent<Enemy>();
        return cm;
    }

    // ------------------------------------------------------------------ animasyon
    public bool Has(string clip) => System.Array.IndexOf(ANIMS, clip) >= 0;
    public void Play(string clip, float fade = 0.15f) { if (!dead) cur = clip; }
    public void PlayOnce(string clip, float spd = 1f, bool hold = false)
    {
        if (clip == "die" || clip == "fall") { dead = true; deadT = 0; return; }
        once = clip; onceDur = (clip.StartsWith("attack") ? 0.55f : 0.7f) / Mathf.Max(0.05f, spd); onceT = 0; swing++;
    }

    // ---- tüm gövde eylemleri (Quaternius UAL klipleri, CC0): takla, saldırı, savrulma, kalkma
    string doC = "", lastC = "", doNext = ""; float doT, doDur, doA, doB, doW, doK, doNextDur, fadeO = 0.16f, fadeI = 0.07f, doSp = 1; bool doUp; Move doM; [System.NonSerialized] public float draw, slow = 1; [System.NonSerialized] public bool swim;
    public bool Doing => doC != "";
    public void Do(Move m, float sp) { doM = m; doSp = sp; Set(m.clip, m.Total / sp, 0, 1, false); doNext = m.next ?? ""; doNextDur = m.nextT; }
    public void Do(string clip, float dur, float a = 0, float b = 1, bool upper = false, string next = "", float nextDur = 0) { doM = null; Set(clip, dur, a, b, upper); doNext = next; doNextDur = nextDur; }
    void Set(string c, float dur, float a, float b, bool up) { if (dead) return; doC = lastC = c; doDur = dur; doA = a; doB = b; doUp = up; doT = 0; doK = a; once = ""; fadeO = 0.16f; fadeI = doW > 0.5f ? 0.09f : 0.07f; if (doW > 0.5f) doW = 0.45f; }
    public void StopDo(float f) { doC = ""; doNext = ""; fadeO = Mathf.Max(0.04f, f); }
    void DoTick(float dt)
    {
        if (doC != "") { doT += dt * slow; if (doT >= doDur) { if (doNext != "") { doC = lastC = doNext; doDur = doNextDur; doNext = ""; doM = null; doT = 0; doA = lastC == "u_rise" ? 0.1f : 0; doB = 1; } else doC = ""; } if (doC != "") doK = doM != null ? doM.At(doT, doSp) : Mathf.Lerp(doA, doB, doT / doDur); }
        doW = Mathf.MoveTowards(doW, doC != "" ? 1 : 0, dt / (doC != "" ? fadeI : fadeO)); if (doW <= 0) return; float w = Mathf.SmoothStep(0, 1, doW);
        if (lastC == "u_kick")
        {
            float k = doK, up = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k / 0.24f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.5f) / 0.4f))), ex = Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.22f) / 0.12f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.46f) / 0.2f)));
            rig.Sample("u_swordidle", 0.2f, w, false, true); rig.Turn("leg_upper_R", new Vector3(-88 * up - 8 * ex, 0, 0) * w); rig.Turn("leg_lower_R", new Vector3(94 * up - 92 * ex, 0, 0) * w); rig.Turn("foot_R", new Vector3(-26 * ex, 0, 0) * w); rig.Turn("torso", new Vector3(10 * up - 34 * ex, 14 * ex, 0) * w); rig.Shift("pelvis", new Vector3(0, 0.12f * up, 0.28f * ex) * w); return;
        }
        if (lastC == "u_climb")
        {
            float k = doK, up = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.35f) / 0.5f)), kn = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI); rig.Sample("u_crouch", 0.1f, w * 0.45f * kn, false, true); foreach (var e in new[] { "_L", "_R" }) { rig.RestBlend("arm_upper" + e, w * 0.8f); rig.RestBlend("arm_lower" + e, w * 0.8f); rig.Turn("arm_upper" + e, new Vector3(-150 * up - 25, 0, 0) * w); rig.Turn("arm_lower" + e, new Vector3(-30 - 30 * (1 - up), 0, 0) * w); }
            rig.Turn("leg_upper_R", new Vector3(-55 * kn, 0, 0) * w); rig.Turn("leg_lower_R", new Vector3(60 * kn, 0, 0) * w); rig.Turn("torso", new Vector3(-6 * kn, 0, 0) * w); return;
        }
        if (lastC == "u_hop") { rig.Sample("u_crouch", 0.1f, w * 0.75f, false, true); rig.Turn("torso", new Vector3(-12, 0, 0) * w); rig.Shift("pelvis", new Vector3(0, Mathf.Sin(doK * Mathf.PI) * 0.35f, 0) * w); return; }
        rig.Sample(lastC, doK, w, doUp, false);
    }
    // silahın kabzası ve ucu (isabet taraması bunu kullanır)
    float bladeL, cast, bowUp; Transform bowOf; Vector3 bowL, bowB; void FindBlade() { if (!weapon || bladeOf == weapon) return; bladeOf = weapon; var rb = Gfx.RenderBounds(weapon.gameObject); var c = rb.center - weapon.position; blade = weapon.InverseTransformDirection(c).normalized; bladeL = Mathf.Max(0.35f, c.magnitude * 1.95f); edge = EdgeAxis(weapon, blade); }
    public void Blade(out Vector3 a, out Vector3 b) { if (!weapon || wkind is "bow") { a = handR ? handR.position : transform.position + Vector3.up; b = a + transform.forward * 0.2f; return; } FindBlade(); a = weapon.position; b = a + weapon.rotation * blade * bladeL; }

    float flinch; Vector3 flinchDir;
    public void Flinch(Vector3 dir, float k) { flinch = k; flinchDir = transform.InverseTransformDirection(dir.normalized); }
    public Ragdoll Rag(Vector3 vel)
    {
        dead = true; enabled = false; var par = foe ? foe.transform.parent : transform.parent; Phys.Drop(weapon, par, vel); Phys.Drop(shield, par, vel); weapon = shield = null;
        var b = transform.Find("Blob"); if (b) Destroy(b.gameObject); return Ragdoll.Make(rig, "human", vel);
    }

    static float Fade(float t, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / a)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - t) / b));

    [System.NonSerialized] public float hold;
    void LateUpdate()
    {
        float dt = Time.deltaTime; if (hold > 0) { hold -= dt; return; } time += dt;
        var ps = transform.position; var dv = ps - lastPos; dv.y = 0; lastPos = ps; float sp = dt > 0 ? dv.magnitude / dt : 0; if (sp > 30) sp = 0;
        speed = Mathf.Lerp(speed, Mathf.Min(sp, 9), 1 - Mathf.Exp(-dt * 10)); phase += dt * Mathf.Lerp(0.95f, 1.5f, Mathf.InverseLerp(1.2f, 7, speed));
        // yön: öne, geriye ya da yana; adım evresi alınan yola bağlıdır, ayak yerde kaymaz
        if (sp > 0.25f) { float an = Vector3.SignedAngle(transform.forward, dv, Vector3.up); bool rev = back ? Mathf.Abs(an) > 80 : Mathf.Abs(an) > 110; back = rev; turn = Mathf.MoveTowards(turn, Mathf.Clamp(rev ? Mathf.DeltaAngle(0, an - 180) : an, -55, 55), dt * 320); }
        else turn = Mathf.MoveTowards(turn, 0, dt * 200);
        runW = Mathf.MoveTowards(runW, speed > (runW > 0.5f ? 3.1f : 3.6f) && !back ? 1 : 0, dt * 4.5f); go = Mathf.MoveTowards(go, speed > 0.22f ? Mathf.Clamp01(speed / 0.9f) : 0, dt * 6);
        float size = transform.lossyScale.y * rig.transform.localScale.y * UNITS / 1.8f; step += (back ? -1 : 1) * speed * dt / (Mathf.Lerp(1.55f, Mathf.Lerp(3f, 4.3f, Mathf.InverseLerp(5.4f, 6.8f, speed)), runW) * Mathf.Max(0.3f, size));
        if (!ctl && !noCtl) { ctl = GetComponentInParent<CharacterController>(); noCtl = !ctl; }
        airT = ctl ? (ctl.isGrounded ? 0 : airT + dt) : air ? airT + dt : 0; wAir = Mathf.MoveTowards(wAir, airT > 0.14f ? 1 : 0, dt * 7);
        wCrouch = Mathf.MoveTowards(wCrouch, crouch || cur == "crouch" ? 1 : 0, dt * 5); wBlock = Mathf.MoveTowards(wBlock, block && once == "" ? 1 : 0, dt * 8);
        if (dead) { if (deadT >= 1) return; deadT = Mathf.Min(1, deadT + dt * 1.15f); }
        if (once != "") { onceT += dt; if (onceT >= onceDur) once = ""; }
        var cam = Camera.main; float far = cam ? (cam.transform.position - ps).sqrMagnitude : 0;
        if (!dead && far > 400 && !rig.Visible || far > 2500 && Time.frameCount % 3 != 0 && !dead) return; // görünmeyen ya da uzaktaki model seyrek güncellenir
        bool fin = far < 225; float move = Mathf.Clamp01(speed / 3.4f);
        if (breed == "monk") { Monk(move); return; }
        if (dead) { rig.Sample(pre + "death", deadT, 1, false, false); rig.Apply(); return; }
        // ---- hareket: durma -> adım adım yürüyüş -> koşu klibi; hepsi aynı adım evresini paylaşır
        rig.Sample(pre + "idle", time / 3.1f, 1, false, true, fin); rig.Sample("u_idle", time / 3.1f, 1, true, true, fin);   // bacaklar dik duruştan, gövde yeni klipten
        bool two = wkind is "staff" or "bow"; string st = wkind switch { "staff" => "two_handed_staff", "bow" => "two_handed_bow", "" or "fist" => "unarmed", _ => "main_hand_melee" };
        bool fight = foe ? foe.aggro : ready || once != "" || cur == "crouch"; wFight = Mathf.MoveTowards(wFight, fight ? 1 : 0, dt * 4);
        bool one = !two && wkind != ""; rig.Sample(one ? shield ? "u_shield" : "u_swordidle" : pre + "idle_combat_" + st, time / (one ? shield ? 2.6f : 1.9f : 1.6f), wFight * (1 - move * 0.6f), false, true, fin);
        if (wkind != "" && wkind != "bow" && wFight < 1) { rig.Sample(pre + "idle_combat_main_hand_melee", 0.2f, 0.22f * (1 - wFight), true, true, fin); rig.Grip(pre + "idle_combat_main_hand_melee", 1); } // silahı kavrayan el
        float wr = runW * go * (1 - wCrouch);
        if (wr > 0) { float sv = Mathf.InverseLerp(5.4f, 6.8f, speed); rig.Sample("u_jog", step + RunOffset("u_jog"), wr, false, true, fin); if (sv > 0) rig.Sample("u_sprint", step + RunOffset("u_sprint"), wr * sv, false, true, fin); if (two) rig.Sample(pre + "idle_combat_" + st, time / 1.6f, 0.6f * wr * (wkind == "staff" ? wFight : 1), true, true, fin); }
        if (wr > 0) { float lb = wr * Mathf.Lerp(24, 15, Mathf.InverseLerp(5.4f, 6.8f, speed)); rig.Turn("torso", new Vector3(-lb, 0, 0)); rig.Turn("head", new Vector3(lb * 0.85f, 0, 0)); }
        Walk(go * (1 - wr));
        if (wCrouch > 0.01f) { if (go > 0.02f) rig.Sample("u_crouchwalk", step + RunOffset("u_crouchwalk"), wCrouch, false, true, fin); if (go < 0.98f) rig.Sample("u_crouch", time / 3, wCrouch * (1 - go), false, true, fin); }
        if (wAir > 0.01f) rig.Sample("u_jumploop", time * 0.8f, wAir * 0.9f, false, true, fin);
        wSwim = Mathf.MoveTowards(wSwim, swim ? 1 : 0, dt * 3); if (wSwim > 0.01f) { rig.Sample("u_swimidle", time / 2.2f, wSwim, false, true, fin); rig.Sample("u_swim", time / 1.5f, wSwim * Mathf.Clamp01(speed / 1.6f), false, true, fin); }
        if (draw > 0) rig.Sample(pre + "cast_two_handed_bow", Mathf.Min(0.5f, draw * 0.5f), Mathf.Clamp01(draw * 5), true, false, fin);
        if (Mathf.Abs(turn) > 2 && torsoI >= 0)
        {
            rig.Turn("pelvis", new Vector3(0, turn * go, 0)); if (torsoOnPelvis) rig.Turn("torso", new Vector3(0, -turn * go, 0));
            if (!legsOnPelvis) foreach (var l in new[] { "leg_upper_L", "leg_upper_R" }) rig.Turn(l, new Vector3(0, turn * go, 0));
        }
        if (wBlock > 0.01f)
        {
            if (shield) { rig.Turn("arm_upper_L", new Vector3(-42, 22, 0) * wBlock); rig.Turn("arm_lower_L", new Vector3(-38, 18, 0) * wBlock); rig.Turn("torso", new Vector3(8, 10, 0) * wBlock); }
            else { rig.Turn("arm_upper_R", new Vector3(-52, -22, 0) * wBlock); rig.Turn("arm_lower_R", new Vector3(-42, -24, 0) * wBlock); rig.Turn("arm_upper_L", new Vector3(-30, 16, 0) * wBlock); }
        }
        // ---- üst gövde: saldırı, büyü, konuşma
        if (once != "")
        {
            float k = onceT / onceDur, w = Fade(k, 0.14f, 0.22f);
            string clip = once == "holding-both-shoot" || wkind == "bow" ? "cast_two_handed_bow" : once == "interact-right" ? "drink_potion" : wkind switch { "staff" => "cast_two_handed_staff", "" or "fist" => "cast_unarmed_magic", _ => "cast_main_hand_melee" + (swing % 3) switch { 0 => "", 1 => "_2", _ => "_3" } };
            rig.Sample(pre + clip, once.StartsWith("attack") ? Mathf.Pow(k, 1.25f) : k, w, true, false, fin);
            if (once.StartsWith("attack"))
            {
                float up = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k / 0.28f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.28f) / 0.22f))), hit = Mathf.Sin(Mathf.Clamp01((k - 0.25f) / 0.6f) * Mathf.PI), sd = swing % 3 == 2 ? -1 : 1;
                rig.Turn("torso", new Vector3(4 + 12 * hit, (26 * up - 24 * hit) * sd, 0) * w);
                if (wkind is "sword" or "axe" or "mace" or "dagger") { rig.Turn("arm_upper_R", new Vector3(-58 * up - 34 * hit, (14 * up - 16 * hit) * sd, 0) * w); rig.Turn("arm_lower_R", new Vector3(-20 * up + 22 * hit, 0, 0) * w); }
            }
        }
        gestW = Mathf.MoveTowards(gestW, cur == "interact-right" && move < 0.2f && once == "" ? 1 : 0, dt * 3.5f); float g = Mathf.SmoothStep(0, 1, gestW);
        if (g > 0)
        {
            rig.Sample("u_talk", time / 3.4f, g * (one ? 0.75f : 1), true, true, fin);
        }
        if (doW < 0.98f || doUp) { Lean(dv, dt); IdleLife(dt, move); Look(cam, dt, go); }
        if (breed == "zombie" && !dead) { rig.Sample("u_zidle", time / 3.2f, 1 - go, false, true, fin); rig.Sample("u_zwalk", step * 1.1f, go * (1 - wr), false, true, fin); rig.Turn("torso", new Vector3(-24 * (1 - wr), 0, 0)); rig.Turn("head", new Vector3(8 * (1 - wr), 0, 0)); }
        if (wkind == "staff") { float sf = (1 - wFight) * (1 - wSwim) * (once == "" ? 1 : 0); rig.Turn("arm_upper_R", new Vector3(-10, 0, 0) * sf); rig.Turn("arm_lower_R", new Vector3(-38, 0, 0) * sf); }
        DoTick(dt); bool body = doW > 0.5f && !doUp;
        if (flinch > 0) { flinch = Mathf.Max(0, flinch - dt * 3.2f); float k = Mathf.Sin(flinch * Mathf.PI) * 42; rig.Turn("torso", new Vector3(flinchDir.z * k, 0, -flinchDir.x * k)); rig.Turn("head", new Vector3(-flinchDir.z * k * 0.8f, 0, flinchDir.x * k * 0.6f)); }
        rig.Apply(fin, once.StartsWith("attack") || flinch > 0 || body ? 1 : 1 - Mathf.Exp(-dt * 20)); if (!body && wSwim < 0.3f) Plant(dt, fin);
        // yay: gerilirken dikey durur, sırtı hedefe bakar
        if (weapon && wkind == "bow")
        {
            weapon.localRotation = Quaternion.Euler(0, 180, 0); bowUp = Mathf.MoveTowards(bowUp, draw > 0 || once == "holding-both-shoot" ? 1 : 0, dt * 7);
            if (bowUp > 0)
            {
                if (bowOf != weapon) { bowOf = weapon; var mb = weapon.GetComponent<MeshFilter>().sharedMesh.bounds; var e = mb.size; bowL = e.x > e.y && e.x > e.z ? Vector3.right : e.y > e.z ? Vector3.up : Vector3.forward; bowB = -Vector3.ProjectOnPlane(mb.center, bowL).normalized; }
                var up = (Vector3.up + transform.right * 0.18f).normalized; var fw = Vector3.ProjectOnPlane(transform.forward, up).normalized; var rot = Quaternion.LookRotation(fw, up) * Quaternion.Inverse(Quaternion.LookRotation(bowB, bowL)); weapon.rotation = Quaternion.Slerp(weapon.rotation, rot, Mathf.SmoothStep(0, 1, bowUp));
            }
        }
        // asa: taşı yukarıda, ucu yere yakın dik durur; büyüde taş ileri uzanır
        if (weapon && wkind == "staff")
        {
            tilt = Mathf.MoveTowards(tilt, doC != "" && !doUp || once.StartsWith("attack") ? 0 : 1, dt * 6); weapon.localPosition = Vector3.zero; weapon.localRotation = Quaternion.Euler(0, 180, 0); FindBlade(); cast = Mathf.MoveTowards(cast, once != "" || doUp && doC != "" ? 1 : 0, dt * 6);
            var up = (Vector3.up + transform.forward * (0.1f + 0.14f * wFight + 1.1f * cast)).normalized; weapon.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(weapon.rotation * -blade, up), tilt) * weapon.rotation; weapon.position += up * (bladeL * 0.5f + 0.12f) * tilt;
        }
        // dururken ve yürürken silahın ucu yukarı bakar; vuruşta elin doğal açısına döner
        if (weapon && wkind is "sword" or "axe" or "mace" or "dagger")
        {
            bool att = once.StartsWith("attack"); bool full = doW > 0.02f && !doUp; tilt = full ? Mathf.MoveTowards(tilt, doC != "" ? 0 : 1, dt * (doC != "" ? 14 : 5)) : Mathf.MoveTowards(tilt, once != "" && !att ? 0 : 1, dt * 6); tiltUp = Mathf.MoveTowards(tiltUp, foe && foe.aggro || ready ? 62 : 76, dt * 120);
            weapon.localRotation = Quaternion.Euler(0, 180, 0);
            FindBlade();
            var aim = (Vector3.up * Mathf.Sin(tiltUp * Mathf.Deg2Rad) + transform.forward * Mathf.Cos(tiltUp * Mathf.Deg2Rad)).normalized;
            var lead = transform.forward;
            if (att)
            {
                float k = onceT / onceDur, w = Fade(k, 0.16f, 0.24f); var a0 = Slash(k); lead = Vector3.Slerp(lead, Slash(k + 0.04f) - Slash(k - 0.04f), w); aim = Vector3.Slerp(aim, a0, w).normalized;
            }
            weapon.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(weapon.rotation * blade, aim), tilt) * weapon.rotation;
            // namlu kendi ekseninde döner: keskin ağız öne bakar
            var gd = Vector3.ProjectOnPlane(weapon.rotation * edge, aim); float roll = Vector3.SignedAngle(gd, Vector3.ProjectOnPlane(lead, aim), aim); if (wkind is "sword" or "dagger") roll = Mathf.Repeat(roll + 90, 180) - 90;
            weapon.rotation = Quaternion.AngleAxis(roll * tilt, aim) * weapon.rotation;
        }
    }
    // ------------------------------------------------------------------ yürüyüş
    public bool crouch, block, air;
    public void SetSwing(int s) => swing = s;
    float step, runW, go, turn, airT, wAir, wCrouch, wBlock, gestW, lookY, lookX; bool back, noCtl, torsoOnPelvis, legsOnPelvis; int torsoI = -1; CharacterController ctl;

    // koşu klibinde sol ayağın en önde olduğu an; yürüyüşten koşuya geçerken ayaklar karışmaz
    static readonly System.Collections.Generic.Dictionary<string, float> runOff = new();
    float RunOffset(string clip)
    {
        if (runOff.TryGetValue(pre + clip, out var o)) return o;
        var q = new Quaternion[rig.b.Length]; var p = new Vector3[rig.b.Length]; for (int i = 0; i < q.Length; i++) { q[i] = rig.b[i].localRotation; p[i] = rig.b[i].localPosition; }
        var fl = rig.Bone("foot_L"); var fr = rig.Bone("foot_R"); float best = -1e9f;
        for (int i = 0; i < 24; i++) { rig.Sample(clip, i / 24f); rig.Apply(); float z = rig.transform.InverseTransformPoint(fl.position).z - rig.transform.InverseTransformPoint(fr.position).z; if (z > best) { best = z; o = i / 24f; } }
        for (int i = 0; i < q.Length; i++) rig.b[i].SetLocalPositionAndRotation(p[i], q[i]);
        rig.Sample(pre + "idle", time / 2.6f); return runOff[pre + clip] = o;
    }

    // step tam sayıyken sol ayak önde; havadaki bacağın dizi bükülür, kollar bacaklara karşı sallanır
    void Walk(float w)
    {
        if (torsoI < 0) { var d = rig.d; torsoI = d.idx["torso"]; int pv = d.idx["pelvis"]; torsoOnPelvis = d.par[torsoI] == pv; legsOnPelvis = d.par[d.idx["leg_upper_L"]] == pv; }
        if (w <= 0.01f) return;
        rig.Sample("u_walk", step + RunOffset("u_walk"), w); if (two1) rig.Sample(pre + "idle_combat_" + (wkind == "bow" ? "two_handed_bow" : "two_handed_staff"), time / 1.6f, 0.6f * w * (wkind == "staff" ? wFight : 1), true, true);
    }
    float wSwim;
    bool two1 => wkind is "staff" or "bow";

    // yakındaki oyuncuya bakar; kimse yoksa başını ağır ağır gezdirir
    void Look(Camera cam, float dt, float moving)
    {
        float ty = Mathf.Sin(time * 0.4f) * 12 * (1 - moving), tx = 0; var pl = PlayerController.I;
        if (pl && !dead && transform.root != pl.transform && !transform.IsChildOf(pl.transform))
        {
            var d = pl.head.position - (transform.position + Vector3.up * 1.6f); float m = d.magnitude, y = Vector3.SignedAngle(transform.forward, new Vector3(d.x, 0, d.z), Vector3.up);
            if (m < 5.5f && Mathf.Abs(y) < 95) { ty = Mathf.Clamp(y, -58, 58); tx = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -25, 25); }
        }
        float k = 1 - Mathf.Exp(-dt * 5); lookY = Mathf.Lerp(lookY, ty, k); lookX = Mathf.Lerp(lookX, tx, k);
        rig.Turn("torso", new Vector3(0, lookY * 0.2f, 0)); rig.Turn("head", new Vector3(lookX, lookY * 0.8f, 0));
    }

    // vuruş yayı: 0 tepeden inen, 1 sağdan sola, 2 soldan sağa
    Vector3 Slash(float k)
    {
        float e = Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.24f) / 0.36f)); var (e0, e1, a0, a1) = (swing % 3) switch { 0 => (128f, -38f, 14f, -16f), 1 => (48f, -12f, 92f, -78f), _ => (42f, -8f, -84f, 84f) };
        return transform.rotation * Quaternion.Euler(-Mathf.Lerp(e0, e1, e), Mathf.Lerp(a0, a1, e), 0) * Vector3.forward;
    }
    float tilt = 1, tiltUp = 76; Transform bladeOf; Vector3 blade, edge;
    // silahın enine uzun yönü (kılıçta siper, baltada ağız), silahın kendi uzayında
    static Vector3 EdgeAxis(Transform w, Vector3 blade)
    {
        var best = Vector3.zero; float ext = -1;
        foreach (var mf in w.GetComponentsInChildren<MeshFilter>())
        {
            var b = mf.sharedMesh.bounds;
            for (int a = 0; a < 3; a++)
            {
                var ax = Vector3.zero; ax[a] = 1; var d = w.InverseTransformDirection(mf.transform.TransformDirection(ax)); if (Mathf.Abs(Vector3.Dot(d, blade)) > 0.7f) continue;
                if (b.extents[a] > ext) { ext = b.extents[a]; best = b.center[a] < 0 ? -d : d; }
            }
        }
        return best == Vector3.zero ? Vector3.right : best;
    }

    // keşiş kendi iskeletini kullanır; yürüyüşü cüppenin altında işlemseldir
    void Monk(float move)
    {
        rig.Sample("Idle.000", time / 8.3f);
        float s = Mathf.Sin(phase * 8.4f) * 24 * move;
        foreach (var (a, b, k) in new[] { ("UpLeg_L", "Leg_L", 1f), ("UpLeg_R", "Leg_R", -1f) }) { rig.Turn(a, new Vector3(-s * k, 0, 0)); rig.Turn(b, new Vector3(Mathf.Max(0, Mathf.Sin(phase * 8.4f + (k > 0 ? 2.2f : 5.3f))) * 34 * move, 0, 0)); }
        foreach (var (e, s2) in new[] { ("_L", 1f), ("_R", -1f) }) { rig.Turn("Arm" + e, new Vector3(-6 + s * 0.5f * s2, 0, 24 * s2)); rig.Turn("ForeArm" + e, new Vector3(-12 * gesture - Mathf.Sin(time * 3.4f + s2) * 12 * gesture, 34 * s2, 0)); }
        rig.transform.localPosition = new Vector3(0, Mathf.Abs(Mathf.Cos(phase * 8.4f)) * 0.025f * move, 0);
        if (dead) { rig.transform.localRotation = Quaternion.Euler(-88 * deadT * deadT, 0, 0); }
        rig.Apply();
    }

    // ------------------------------------------------------------------ silahlar (aynı yapımcının paketi: kabza soketin tam içinde)
    public void SetWeapon(string kind, bool glow = false)
    {
        if (weapon) Destroy(weapon.gameObject);
        weapon = null; wkind = kind == "spear" ? "staff" : kind; if (wkind == "fist") wkind = "";
        var hand = wkind == "bow" ? handL : handR; if (!hand || wkind == "") return;
        weapon = Gfx.PackWeapon(wkind, glow).transform; weapon.SetParent(hand, false); weapon.localRotation = Quaternion.Euler(0, 180, 0);
    }

    public void SetShield(bool on)
    {
        if (shield) Destroy(shield.gameObject);
        shield = null; if (!on || !handL) return;
        shield = Gfx.PackWeapon("shield", false).transform; shield.SetParent(handL, false);
    }
}
