using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class InvEntry { public string id; public int n; }

public class Quest
{
    public string title;
    public List<string> log = new();
    public bool done;
    public Vector3? target;
}

// Oyuncunun karakter sayfası ve dünya durumu (envanter, görevler, zaman, bayraklar).
public static class Game
{
    public static event Action<string> Message;
    public static event Action Changed;
    public static event Action QuestChanged;
    public static event Action LevelReady;

    public static string pname = "Gezgin";
    public static string race = "human";
    public static string cls = "warrior";
    public static int sex = 0;
    public static int look = 0;
    public static Dictionary<string, int> attrs = new();
    public static Dictionary<string, float> skills = new();
    public static List<string> majors = new();
    public static int level = 1, levelProgress = 0, pendingLevels = 0;
    public static float hp = 100, hpMax = 100, mp = 50, mpMax = 50, sp = 100, spMax = 100;
    public static int gold = 0, arrows = 0, kills = 0;
    public static List<InvEntry> inv = new();
    public static string eqWeapon = "", eqArmor = "";
    public static List<string> spells = new();
    public static int curSpell = 0;
    public static Dictionary<string, Quest> quests = new();
    public static string activeQuest = "";
    public static Dictionary<string, object> flags = new();
    public static float timeMin = 9 * 60;
    public static int day = 1;
    public static float timeScale = 1f; // oyun dakikası / gerçek saniye

    public static void Msg(string t) => Message?.Invoke(t);
    public static void Changed_() => Changed?.Invoke();

    // sol ele alınan büyü; sağ tıkla yapılır
    public static string LeftSpell
    {
        get => flags.TryGetValue("lh_spell", out var v) && v is int i && i > 0 && i <= spells.Count ? spells[i - 1] : "";
        set => flags["lh_spell"] = value == "" ? 0 : spells.IndexOf(value) + 1;
    }
    static int Pick(string k) => flags.TryGetValue("lv_" + k, out var v) && v is int i ? i : 0;
    public static float SpellCost(string id) { var s = Data.SPELLS[id]; return s.cost * (Perks.Has(s.skill + "1") ? 0.75f : 1); }

    public static bool Flag(string k) => flags.TryGetValue(k, out var v) && v is bool b && b;
    public static void SetFlag(string k, object v = null) { flags[k] = v ?? true; }

    public static string HeroModel()
    {
        var arr = sex == 0 ? Data.HERO_MODELS_M : Data.HERO_MODELS_F;
        return "mini/" + arr[Mathf.Clamp(look, 0, arr.Length - 1)];
    }

    public static void NewCharacter()
    {
        Craft.buffs.Clear();
        attrs.Clear();
        var c = Data.CLASSES[cls];
        foreach (var a in Data.ATTRS)
        {
            Data.RACES[race].bonus.TryGetValue(a, out int rb);
            attrs[a] = c.st[a] * 5 + 10 + rb * 5;
        }
        majors = new List<string>(c.major);
        skills.Clear();
        foreach (var s in Data.SKILLS)
        {
            float b = 5f + attrs[Data.SKILL_ATTR[s]] * 0.1f;
            if (majors.Contains(s)) b += 20f;
            skills[s] = Mathf.Floor(b);
        }
        level = 1; levelProgress = 0; pendingLevels = 0;
        inv.Clear(); eqWeapon = ""; eqArmor = ""; arrows = 0; gold = 0;
        spells = new List<string>(c.spells); curSpell = 0;
        quests.Clear(); activeQuest = ""; flags.Clear();
        timeMin = 21.5f * 60; day = 1; kills = 0;
        AddItem("rags", 1, true);
        Equip("rags");
        Recalc();
        hp = hpMax * 0.6f; mp = mpMax; sp = spMax;
    }

    public static void GiveClassKit()
    {
        foreach (var id in Data.CLASSES[cls].items) AddItem(id, 1, true);
        foreach (var id in Data.CLASSES[cls].items)
        {
            var it = Data.ITEMS[id];
            if (it.type == "weapon" && eqWeapon == "") Equip(id);
            if (it.type == "armor" && (eqArmor == "" || eqArmor == "rags")) Equip(id);
        }
        Changed_();
    }

    public static void Recalc()
    {
        hpMax = 60 + attrs["CON"] * 1.2f + attrs["STR"] * 0.3f + (level - 1) * 10;
        mpMax = 20 + attrs["INT"] * 1.1f + attrs["WIS"] * 0.4f;
        spMax = 70 + attrs["CON"] * 0.6f + attrs["DEX"] * 0.3f;
        if (eqArmor != "") mpMax += Data.ITEMS[eqArmor].mana;
        hpMax += Pick("CAN") * 8 + (Perks.Has("athletics3") ? 30 : 0); mpMax += Pick("MANA") * 8; spMax += Pick("DAYANIKLILIK") * 8;
        hp = Mathf.Min(hp, hpMax); mp = Mathf.Min(mp, mpMax); sp = Mathf.Min(sp, spMax);
        Changed_();
    }

    public const int LEVEL_NEED = 12;   // ana beceri 2, öteki 1 sayılır
    public static int Skill(string s) => skills.TryGetValue(s, out var v) ? (int)v : 5;

    // Beceri kullanım ile gelişir (Daggerfall/Oblivion mantığı).
    public static void UseSkill(string s, float amount = 1f)
    {
        int before = Skill(s);
        if (before >= 100) return;
        // düzey arttıkça daha çok kullanım ister: 20. düzeyde yaklaşık 9, 50. düzeyde 19 gerçek kullanım
        float gain = amount / (2.5f + before * 0.33f);
        if (majors.Contains(s)) gain *= 1.25f;
        skills[s] += gain;
        int after = Skill(s);
        if (after > before)
        {
            Msg($"{Data.SKILL_NAMES[s]} becerin yükseldi: {after}");
            {
                levelProgress += majors.Contains(s) ? 2 : 1;
                if (levelProgress >= LEVEL_NEED)
                {
                    levelProgress -= LEVEL_NEED; pendingLevels++;
                    UI.I?.Banner("SEVİYE ATLADIN", Cfg.Keys("Beceriler menüsünü aç  [L]"));
                    LevelReady?.Invoke();
                }
            }
            Changed_();
        }
    }

    public static void DoLevelUp(string a, string b)
    {
        if (pendingLevels <= 0) return;
        pendingLevels--; level++;
        attrs[a] += 5; attrs[b] += 3;
        Recalc(); hp = hpMax;
        Changed_();
    }

    // ---------------- envanter ----------------
    public static void AddItem(string id, int n = 1, bool silent = false)
    {
        if (!Data.ITEMS.TryGetValue(id, out var it)) return;
        if (it.type == "ammo")
        {
            arrows += it.count * n;
            if (!silent) Msg($"+{it.count * n} ok");
            Changed_(); return;
        }
        var e = inv.Find(x => x.id == id);
        if (e != null) e.n += n; else inv.Add(new InvEntry { id = id, n = n });
        if (!silent) Msg($"Alındı: {it.name}{(n > 1 ? " x" + n : "")}");
        Changed_();
    }

    public static int Count(string id) { var e = inv.Find(x => x.id == id); return e?.n ?? 0; }

    public static bool RemoveItem(string id, int n = 1)
    {
        var e = inv.Find(x => x.id == id);
        if (e == null) return false;
        e.n -= n;
        if (e.n <= 0)
        {
            inv.Remove(e);
            if (eqWeapon == id) eqWeapon = "";
            if (eqArmor == id) eqArmor = "";
        }
        Changed_();
        return true;
    }

    public static void Equip(string id)
    {
        var it = Data.ITEMS[id];
        if (it.type == "weapon") eqWeapon = eqWeapon == id ? "" : id;
        else if (it.type == "armor") eqArmor = eqArmor == id ? "" : id;
        Recalc();
    }

    public static void UseItem(string id)
    {
        var it = Data.ITEMS[id];
        switch (it.type)
        {
            case "weapon": case "armor": Equip(id); break;
            case "potion":
                hp = Mathf.Min(hpMax, hp + it.heal); mp = Mathf.Min(mpMax, mp + it.mana); sp = Mathf.Min(spMax, sp + it.stam);
                Craft.Drink(it); RemoveItem(id); Msg($"{it.name} kullanıldı.");
                Sfx.Play("drink"); break;
            case "ingr": Craft.Taste(id); break;
            case "tome":
                { string sid = id.Substring(5); if (spells.Contains(sid)) { Msg("Bu büyüyü zaten biliyorsun."); break; } spells.Add(sid); RemoveItem(id); Msg("Öğrendin: " + Data.SPELLS[sid].name); Sfx.Play("book"); Sfx.Play("level", 1.2f, 0.7f); break; }
            case "note":
                SetFlag("read_" + id);
                UI.I?.ShowNote(id); break;
        }
        Changed_();
    }

    static readonly ItemDef Fist = new() { id = "", name = "Yumruk", type = "weapon", kind = "fist", dmg = 3, speed = 1.4f, reach = 1.8f };
    public static ItemDef Weapon() => eqWeapon == "" ? Fist : Data.ITEMS[eqWeapon];
    public static float ArmorValue() => (eqArmor == "" ? 0 : Data.ITEMS[eqArmor].armor + Craft.UpArmor(eqArmor)) + Craft.Get("deri");

    public static float MeleeDamage(bool power)
    {
        var w = Weapon();
        float d = (w.dmg + Craft.UpDmg(eqWeapon)) * (1 + Craft.Get("guc")) * (0.6f + attrs["STR"] / 120f) * (0.75f + Skill("melee") / 100f);
        if (Perks.Has("melee1")) d *= 1.2f; if (Perks.Has("melee2")) d *= 1.2f;
        return power ? d * 1.9f : d;
    }
    public static float BowDamage(float draw) =>
        (Perks.Has("archery1") ? 1.2f : 1) * (Weapon().dmg + Craft.UpDmg(eqWeapon)) * (0.5f + attrs["DEX"] / 140f) * (0.75f + Skill("archery") / 100f) * Mathf.Lerp(0.35f, 1.2f, draw);

    public static float SpellPower(string sid)
    {
        var s = Data.SPELLS[sid];
        float m = Weapon().magic;
        if (s.dmg > 0) return s.dmg * (0.6f + attrs["INT"] / 110f) * (0.75f + Skill("destruction") / 100f) * m * (Perks.Has("destruction2") ? 1.25f : 1);
        return s.heal * (0.6f + attrs["WIS"] / 110f) * (0.75f + Skill("restoration") / 100f) * m * (Perks.Has("restoration3") ? 1.5f : 1);
    }

    public static float CarryWeight() { float t = 0; foreach (var e in inv) t += Data.ITEMS[e.id].w * e.n; return t; }
    public static float CarryMax() => (Perks.Has("athletics1") ? 40 : 0) + 60 + attrs["STR"] * 1.5f;

    // ---------------- görevler ----------------
    public static void SetQuest(string id, string title, string text, Vector3? target = null, bool done = false)
    {
        if (!quests.ContainsKey(id)) { quests[id] = new Quest { title = title }; Msg("Yeni görev: " + title); }
        var q = quests[id];
        q.title = title; q.log.Add(text); q.target = target; q.done = done;
        if (done) { Msg("Görev tamamlandı: " + title); if (activeQuest == id) activeQuest = ""; }
        else activeQuest = id;
        QuestChanged?.Invoke();
    }

    public static string Objective() => activeQuest != "" && quests.TryGetValue(activeQuest, out var q) ? q.log[^1] : "";
    public static Vector3? QuestTarget() => activeQuest != "" && quests.TryGetValue(activeQuest, out var q) ? q.target : null;

    // ---------------- zaman ----------------
    public static void Advance(float minutes)
    {
        timeMin += minutes;
        while (timeMin >= 1440) { timeMin -= 1440; day++; }
    }
    public static void SetTime(float hour)
    {
        if (hour * 60 < timeMin) day++;
        timeMin = hour * 60;
    }
    public static float Hour => timeMin / 60f;
    public static string ClockText() => $"{day}. Gün  {(int)(timeMin / 60):00}:{(int)timeMin % 60:00}";
    public static bool IsNight() { float h = Hour; return h < 5.5f || h > 20f; }
}
