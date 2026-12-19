using System.Collections.Generic;
using UnityEngine;

// İnsan biçimli karakterler: System G6 "Modular RPG Characters" (CC0) parçaları + aynı iskelete oturan kemik adam.
// Dış API: Spawn / Play / PlayOnce / Has / SetWeapon / SetShield.
public class CharModel : MonoBehaviour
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
    class Fit { public bool fem, skeleton, monk; public int head = 1, hair; public string armor = "light_armor_2", boots = "light_boots_2", gloves = "light_gloves_3", helm = "", armorTex; public Color tint = Color.white, skin = Color.white, hairTint = Color.white; public Color? eyes; }

    static void Dress(Fit f, string kind, Color? tint = null)
    {
        f.tint = tint ?? Color.white;
        switch (kind)
        {
            case "heavy": f.armor = "heavy_armor"; f.boots = "heavy_boots"; f.gloves = "heavy_gloves"; break;
            case "medium": f.armor = "medium_armor"; f.boots = "medium_boots"; f.gloves = "medium_gloves"; break;
            case "robe": f.armor = "light_armor"; f.boots = "light_boots"; f.gloves = "light_gloves"; break;
            case "apron": f.armor = "light_armor_4"; break;
            case "smith": f.armor = "light_armor_3"; break;
        }
    }

    static Fit FitFor(string spec, string who)
    {
        string n = spec.Contains("/") ? spec.Substring(spec.IndexOf('/') + 1) : spec; var f = new Fit();
        int seed = 17; foreach (char ch in n + who) seed = seed * 31 + ch; if (who.StartsWith("Enemy-")) seed += Random.Range(0, 1000);
        var rng = new System.Random(seed & 0x7fffffff); f.fem = n.Contains("female");
        f.head = rng.Next(1, f.fem ? 4 : 7); f.hair = f.fem ? rng.Next(1, 4) : f.head;
        Color[] dye = { Color.white, new(0.74f, 0.92f, 0.7f), new(1.05f, 0.78f, 0.68f), new(0.72f, 0.84f, 1.05f), new(1.15f, 1.08f, 0.88f), new(0.82f, 0.72f, 0.86f) }; f.tint = dye[rng.Next(dye.Length)];
        Color[] hairs = { Color.white, new(1.25f, 0.95f, 0.7f), new(1.1f, 0.75f, 0.55f), new(0.75f, 0.7f, 0.7f) }; f.hairTint = hairs[rng.Next(hairs.Length)];
        if (who == "Player" || who == "PreviewRoot")
        {
            int l = Mathf.Clamp(Game.look, 0, 7); f.head = f.fem ? l % 3 + 1 : l % 6 + 1; f.hair = f.fem ? (l < 3 ? l : l + 1) % 3 + 1 : l % 6 + 1; f.hairTint = l >= (f.fem ? 3 : 6) ? hairs[(l + 1) % 4] : Color.white; f.tint = Color.white;
            string ar = Game.eqArmor; if (who == "PreviewRoot") foreach (var id in Data.CLASSES[Game.cls].items) if (Data.ITEMS[id].type == "armor") ar = id;
            switch (ar)
            {
                case "armor_leather": Dress(f, "medium"); break;
                case "armor_chain": Dress(f, "heavy"); break;
                case "robe_blue": Dress(f, "robe"); f.armorTex = "robe_blue_" + (f.fem ? "female" : "male"); break;
                case "robe_white": Dress(f, "robe"); f.armorTex = "robe_white_" + (f.fem ? "female" : "male"); break;
                case "rags": f.tint = new Color(0.72f, 0.7f, 0.66f); break;
            }
            return f;
        }
        switch (who)
        {
            case "NPC-bram": f.head = f.hair = 5; f.tint = dye[1]; f.hairTint = hairs[1]; return f;
            case "NPC-osric": f.head = f.hair = 6; Dress(f, "smith"); return f;
            case "NPC-marta": f.head = 3; f.hair = 3; Dress(f, "smith", dye[3]); return f;
            case "NPC-tilda": f.head = 1; f.hair = 1; f.tint = dye[4]; f.hairTint = hairs[2]; return f;
            case "NPC-halvard": f.head = 2; f.hair = 2; Dress(f, "medium", new Color(1.15f, 0.85f, 0.75f)); return f;
            case "NPC-edwin": f.monk = true; return f;
            case "NPC-greta": f.head = 2; f.hair = 2; Dress(f, "apron"); return f;
            case "NPC-fenwick": f.head = 4; f.hair = 4; Dress(f, "apron", dye[2]); return f;
        }
        switch (n)
        {
            case "character-skeleton": f.skeleton = true; f.eyes = new Color(0.85f, 0.4f, 1f); break;
            case "character-vampire": Dress(f, "heavy", new Color(0.33f, 0.36f, 0.46f)); f.helm = "heavy_helmet"; f.skin = new Color(0.45f, 0.55f, 0.6f); f.eyes = new Color(0.4f, 0.8f, 1f); break;
            case "character-zombie": f.head = 3; f.hair = 0; f.skin = new Color(0.52f, 0.66f, 0.42f); f.tint = new Color(0.55f, 0.56f, 0.46f); f.gloves = "hands_default"; f.eyes = new Color(0.95f, 0.9f, 0.3f); break;
            case "character-raider": f.fem = rng.Next(4) == 0; if (f.fem) { f.head = rng.Next(1, 4); f.hair = rng.Next(1, 4); } Dress(f, "medium", new Color(0.85f, 0.75f, 0.7f)); if (rng.Next(3) > 0) f.helm = "medium_helmet"; break;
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
            foreach (var p in r.d.parts.Keys) r.Add(p);
        }
        else
        {
            r = RigModel.Create(sx, holder.transform, "torso"); float s = height / UNITS; r.transform.localScale = new Vector3(s * width, s, s * width); string pf = cm.pre;
            if (f.skeleton) r.Add(Gfx.BoneMan(r.d), Gfx.BoneMat());
            else
            {
                r.Add(pf + f.armor, f.tint, f.armorTex); r.Add(pf + f.boots, f.boots.StartsWith("heavy") || cmUndead ? f.tint : Color.white); r.Add(pf + f.gloves, f.gloves.StartsWith("heavy") || f.gloves.StartsWith("medium") ? f.tint : f.skin);
                r.Add(pf + (f.head == 1 ? "head_default" : "head_" + f.head), f.skin);
                if (f.helm != "") r.Add(pf + f.helm, f.tint); else if (f.hair > 0) r.Add(pf + "hair_" + f.hair, f.hairTint);
                if (who is "Player" or "PreviewRoot" && Game.race == "elf" && f.helm == "") r.Add(Gfx.ElfEars(r.d), Gfx.Mat(new Color(0.95f, 0.79f, 0.66f)));
            }
            if (f.eyes.HasValue) { var h = r.Bone("head"); foreach (int s2 in new[] { -1, 1 }) { var e = Gfx.Box(h, new Vector3(0.045f, 0.03f, 0.03f), Vector3.zero, f.eyes.Value, default, 0.9f); e.transform.position = r.transform.TransformPoint(new Vector3(0.085f * s2, 3.925f, f.skeleton ? 0.2f : 0.232f)); e.transform.rotation = r.transform.rotation; } }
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

    float flinch; Vector3 flinchDir;
    public void Flinch(Vector3 dir, float k) { flinch = k; flinchDir = transform.InverseTransformDirection(dir.normalized); }
    public Ragdoll Rag(Vector3 vel)
    {
        dead = true; enabled = false; var par = foe ? foe.transform.parent : transform.parent; Phys.Drop(weapon, par, vel); Phys.Drop(shield, par, vel); weapon = shield = null;
        var b = transform.Find("Blob"); if (b) Destroy(b.gameObject); return Ragdoll.Make(rig, "human", vel);
    }

    static float Fade(float t, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / a)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - t) / b));

    void LateUpdate()
    {
        float dt = Time.deltaTime; time += dt;
        var ps = transform.position; var dv = ps - lastPos; dv.y = 0; lastPos = ps; float sp = dt > 0 ? dv.magnitude / dt : 0; if (sp > 30) sp = 0;
        speed = Mathf.Lerp(speed, Mathf.Min(sp, 9), 1 - Mathf.Exp(-dt * 10)); phase += dt * Mathf.Lerp(0.95f, 1.5f, Mathf.InverseLerp(1.2f, 7, speed));
        if (dead) { if (deadT >= 1) return; deadT = Mathf.Min(1, deadT + dt * 1.15f); }
        if (once != "") { onceT += dt; if (onceT >= onceDur) once = ""; }
        var cam = Camera.main; float far = cam ? (cam.transform.position - ps).sqrMagnitude : 0;
        if (!dead && far > 400 && !rig.Visible || far > 2500 && Time.frameCount % 3 != 0 && !dead) return; // görünmeyen ya da uzaktaki model seyrek güncellenir
        bool fin = far < 225; float move = Mathf.Clamp01(speed / 3.4f);
        if (breed == "monk") { Monk(move); return; }
        if (dead) { rig.Sample(pre + "death", deadT, 1, false, false); rig.Apply(); return; }
        // ---- hareket: durma <-> koşu karışımı yürüyüş verir
        rig.Sample(pre + "idle", time / 2.6f, 1, false, true, fin);
        bool two = wkind is "staff" or "bow"; string st = wkind switch { "staff" => "two_handed_staff", "bow" => "two_handed_bow", "" or "fist" => "unarmed", _ => "main_hand_melee" };
        bool fight = foe ? foe.aggro : ready || once != "" || cur == "crouch"; wFight = Mathf.MoveTowards(wFight, fight ? 1 : 0, dt * 4);
        rig.Sample(pre + "idle_combat_" + st, time / 1.6f, wFight * (1 - move * 0.6f), false, true, fin);
        if (!two && wkind != "" && wFight < 1) rig.Sample(pre + "idle_combat_" + st, time / 1.6f, 0.35f * (1 - wFight), true, true, fin); // silahı kavrayan el
        float wr = move <= 0 ? 0 : Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(1.5f, 5.5f, speed)) * Mathf.Clamp01(move * 3);
        rig.Sample(pre + "run", phase * 1.35f, wr, false, true, fin);
        if (two && wr > 0) rig.Sample(pre + "idle_combat_" + st, time / 1.6f, 0.6f, true, true, fin);
        // ---- üst gövde: saldırı, büyü, konuşma
        if (once != "")
        {
            float k = onceT / onceDur, w = Fade(k, 0.14f, 0.22f);
            string clip = once == "holding-both-shoot" || wkind == "bow" ? "cast_two_handed_bow" : once == "interact-right" ? "drink_potion" : wkind switch { "staff" => "cast_two_handed_staff", "" or "fist" => "cast_unarmed_magic", _ => "cast_main_hand_melee" + (swing % 3) switch { 0 => "", 1 => "_2", _ => "_3" } };
            rig.Sample(pre + clip, once.StartsWith("attack") ? Mathf.Pow(k, 1.25f) : k, w, true, false, fin);
            if (once.StartsWith("attack")) rig.Turn("torso", new Vector3(10 * Mathf.Sin(k * Mathf.PI), 0, 0));
        }
        float g = cur == "interact-right" ? 1 : gesture;
        if (g > 0 && move < 0.2f && once == "")
        {
            rig.Turn("arm_upper_R", new Vector3(-22 * g - Mathf.Sin(time * 3.1f) * 8 * g, 0, 0)); rig.Turn("arm_lower_R", new Vector3(-48 * g - Mathf.Sin(time * 4.3f) * 16 * g, 12 * Mathf.Sin(time * 2.2f), 0));
            rig.Turn("arm_lower_L", new Vector3(-20 * g - Mathf.Sin(time * 3.7f + 1) * 12 * g, 0, 0)); rig.Turn("head", new Vector3(Mathf.Sin(time * 3.3f) * 4, Mathf.Sin(time * 1.7f) * 7, 0));
        }
        else if (move < 0.2f) rig.Turn("head", new Vector3(0, Mathf.Sin(time * 0.4f) * 14, 0));
        if (cur == "crouch") { rig.Shift("pelvis", new Vector3(0, -0.5f, 0)); foreach (var s in new[] { "_L", "_R" }) { rig.Turn("leg_upper" + s, new Vector3(-48, 0, 0)); rig.Turn("leg_lower" + s, new Vector3(78, 0, 0)); rig.Turn("foot" + s, new Vector3(-30, 0, 0)); } rig.Turn("torso", new Vector3(22, 0, 0)); }
        if (breed == "zombie")
        {
            rig.Turn("torso", new Vector3(16, Mathf.Sin(time * 1.3f) * 6, 5)); rig.Turn("head", new Vector3(-8, 0, 14 + Mathf.Sin(time) * 5));
            if (once == "") { rig.Turn("arm_upper_R", new Vector3(-38 - 26 * wFight, 0, 0)); rig.Turn("arm_upper_L", new Vector3(-26 - 40 * wFight, 0, 0)); }
        }
        if (flinch > 0) { flinch = Mathf.Max(0, flinch - dt * 3.2f); float k = Mathf.Sin(flinch * Mathf.PI) * 30; rig.Turn("torso", new Vector3(flinchDir.z * k, 0, -flinchDir.x * k)); rig.Turn("head", new Vector3(-flinchDir.z * k * 0.8f, 0, flinchDir.x * k * 0.6f)); }
        rig.Apply(fin);
        // dururken ve yürürken silahın ucu yukarı bakar; vuruşta elin doğal açısına döner
        if (weapon && wkind is "sword" or "axe" or "mace" or "dagger")
        {
            tilt = Mathf.MoveTowards(tilt, once != "" ? 0 : foe && foe.aggro || ready ? 42 : 62, dt * 420);
            weapon.localRotation = Quaternion.Euler(0, 180, 0); weapon.rotation = Quaternion.AngleAxis(-tilt, transform.right) * weapon.rotation;
        }
    }
    float tilt = 60;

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
