using System.Collections.Generic;
using UnityEngine;

// Simya, demircilik ve iksir etkileri. Malzemelerin ikişer etkisi var; iki malzemede ortak olan etki iksire geçer.
public static class Craft
{
    public static readonly (string id, string name, string col)[] FX = { ("heal", "Şifa", "red"), ("mana", "Mana", "blue"), ("stam", "Diriliş", "green"), ("guc", "Güç", "orange"), ("deri", "Taş Deri", "white"), ("golge", "Gölge", "pink"), ("cev", "Çeviklik", "yellow") };
    public static string FxName(string f) { foreach (var x in FX) if (x.id == f) return x.name; return f; }
    // (kimlik, ad, simge, etki 1, etki 2, değer)
    public static readonly (string id, string name, string icon, string a, string b, int v)[] INGR = {
        ("herb_leaf", "Yara Otu", "I_Leaf", "heal", "stam", 3), ("herb_clover", "Dörtyaprak", "I_Clover", "stam", "cev", 4), ("mush_red", "Kan Mantarı", "I_C_Mushroom", "heal", "guc", 4), ("mush_pale", "Solgun Mantar", "mush_pale", "mana", "golge", 5),
        ("berry_dark", "Kara Dut", "I_C_Mulberry", "mana", "heal", 3), ("feather", "Karga Tüyü", "I_Feather01", "golge", "cev", 4), ("wolf_fang", "Kurt Dişi", "I_Fang", "guc", "cev", 8), ("shell_dark", "Kurtçuk Kabuğu", "I_SolidShell", "deri", "golge", 9),
        ("salt_blue", "Mavi Tuz", "I_Crystal01", "deri", "mana", 7) };
    public static readonly Dictionary<string, string[]> EFF = new() { { "bone", new[] { "deri", "guc" } }, { "abyss_shard", new[] { "mana", "golge" } } };
    static Craft() { foreach (var g in INGR) EFF[g.id] = new[] { g.a, g.b }; }

    public static void Register(System.Action<ItemDef> I)
    {
        foreach (var g in INGR) I(new ItemDef { id = g.id, name = g.name, type = "ingr", value = g.v, w = 0.1f, icon = g.icon });
        I(new ItemDef { id = "ore_iron", name = "Demir Cevheri", type = "misc", value = 6, w = 1, icon = "I_Rock02" });
        I(new ItemDef { id = "ingot_iron", name = "Demir Külçesi", type = "misc", value = 22, w = 1, icon = "I_SilverBar" });
        // kaynatılan iksirler: 1-3 etki, 3 derece
        var ids = new List<string>(); foreach (var f in FX) ids.Add(f.id); var combos = new List<string[]>();
        for (int i = 0; i < 7; i++) { combos.Add(new[] { ids[i] }); for (int j = i + 1; j < 7; j++) { combos.Add(new[] { ids[i], ids[j] }); for (int k = j + 1; k < 7; k++) combos.Add(new[] { ids[i], ids[j], ids[k] }); } }
        foreach (var c in combos) for (int t = 1; t <= 3; t++)
            {
                var names = new List<string>(); foreach (var f in c) names.Add(FxName(f)); string n = names.Count == 1 ? names[0] : string.Join(", ", names.GetRange(0, names.Count - 1)) + " ve " + names[^1];
                var d = new ItemDef { id = Id(c, t), name = (t == 1 ? "Zayıf " : t == 3 ? "Güçlü " : "") + n + " İksiri", type = "potion", w = 0.4f, fx = c, tier = t, value = (12 + 10 * c.Length) * t, icon = $"pot_{Col(c[0])}_{t}" };
                foreach (var f in c) { if (f == "heal") d.heal = Pow("heal", t); if (f == "mana") d.mana = Pow("mana", t); if (f == "stam") d.stam = Pow("stam", t); }
                I(d);
            }
    }
    static string Col(string f) { foreach (var x in FX) if (x.id == f) return x.col; return "red"; }
    public static string Id(string[] fx, int t) => "b_" + string.Join("-", fx) + "_" + t;
    // etki gücü: can/mana/dayanıklılık miktarı ya da süreli etkinin oranı
    public static float Pow(string f, int t) => f switch { "heal" => new[] { 0, 30, 55, 85 }[t], "mana" => new[] { 0, 30, 55, 85 }[t], "stam" => new[] { 0, 40, 70, 110 }[t], "guc" => new[] { 0, 0.2f, 0.3f, 0.42f }[t], "deri" => new[] { 0, 15, 25, 40 }[t], "golge" => new[] { 0, 0.4f, 0.55f, 0.7f }[t], "cev" => new[] { 0, 0.08f, 0.12f, 0.18f }[t], _ => 0 };
    static float Dur(int t) => new[] { 0, 45, 75, 120 }[t];

    // ---------------------------------------------------------------- süreli etkiler
    public static readonly Dictionary<string, (float pow, float left)> buffs = new();
    public static void Drink(ItemDef it)
    {
        if (it.fx == null) return; foreach (var f in it.fx) if (f is "guc" or "deri" or "golge" or "cev") buffs[f] = (Pow(f, it.tier), Dur(it.tier));
    }
    public static void Tick(float dt) { if (buffs.Count == 0) return; foreach (var k in new List<string>(buffs.Keys)) { var b = buffs[k]; b.left -= dt; if (b.left <= 0) { buffs.Remove(k); Game.Msg(FxName(k) + " etkisi geçti."); } else buffs[k] = b; } }
    public static float Get(string f) => buffs.TryGetValue(f, out var b) ? b.pow : 0;
    public static string BuffText() { if (buffs.Count == 0) return ""; var l = new List<string>(); foreach (var kv in buffs) l.Add($"{FxName(kv.Key)} {(int)kv.Value.left / 60}:{(int)kv.Value.left % 60:00}"); return string.Join("   ", l); }

    // ---------------------------------------------------------------- malzeme bilgisi
    public static bool Known(string id, int i) => Game.Flag($"ak_{id}_{i}");
    public static void Learn(string id, string f) { if (!EFF.TryGetValue(id, out var e)) return; for (int i = 0; i < 2; i++) if (e[i] == f) Game.SetFlag($"ak_{id}_{i}"); }
    public static string Effects(string id) { if (!EFF.TryGetValue(id, out var e)) return ""; return (Known(id, 0) ? FxName(e[0]) : "?") + " · " + (Known(id, 1) ? FxName(e[1]) : "?"); }
    // tadına bakınca ilk bilinmeyen etki öğrenilir
    public static void Taste(string id)
    {
        if (!EFF.TryGetValue(id, out var e)) return; Game.RemoveItem(id); Game.hp = Mathf.Min(Game.hpMax, Game.hp + 3); Sfx.Play("eat", 1, 0.6f);
        for (int i = 0; i < 2; i++) if (!Known(id, i)) { Game.SetFlag($"ak_{id}_{i}"); Game.Msg($"{Data.ITEMS[id].name}: {FxName(e[i])}"); return; }
        Game.Msg(Data.ITEMS[id].name + " yendi.");
    }
    public static List<string> Common(List<string> sel)
    {
        var c = new Dictionary<string, int>(); foreach (var s in sel) if (EFF.TryGetValue(s, out var e)) foreach (var f in e) c[f] = c.GetValueOrDefault(f) + 1;
        var r = new List<string>(); foreach (var x in FX) if (c.GetValueOrDefault(x.id) >= 2) r.Add(x.id); return r;
    }
    public static int Tier() { float s = Game.Skill("restoration") + (Perks.Has("restoration2") ? 15 : 0); return s >= 60 ? 3 : s >= 30 ? 2 : 1; }
    // kaynat: ortak etki yoksa malzeme harcanmaz
    public static string Brew(List<string> sel)
    {
        var fx = Common(sel); if (fx.Count == 0) return null; if (fx.Count > 3) fx = fx.GetRange(0, 3);
        foreach (var s in sel) { Game.RemoveItem(s); foreach (var f in fx) Learn(s, f); }
        string id = Id(fx.ToArray(), Tier()); Game.AddItem(id, 1, true); Game.UseSkill("restoration", 1.2f + fx.Count * 0.4f); Sfx.Play("bubble", 0.8f); Sfx.Play("drink", 1.3f, 0.5f); return id;
    }

    // ---------------------------------------------------------------- demircilik
    public static int Up(string id) => id != "" && Game.flags.TryGetValue("up_" + id, out var v) && v is int i ? i : 0;
    public static string UpName(string id) { int u = Up(id); return Data.ITEMS[id].name + (u > 0 ? " +" + u : ""); }
    public static int UpCost(string id) => Up(id) + (Data.ITEMS[id].type == "armor" ? 2 : 1);
    public static bool Upgrade(string id)
    {
        int u = Up(id), c = UpCost(id); if (u >= 3 || Game.Count("ingot_iron") < c) return false; Game.RemoveItem("ingot_iron", c); Game.flags["up_" + id] = u + 1; Game.UseSkill("melee", 0.8f); Sfx.Play("anvil"); Sfx.Play("anvil", 1.2f, 0.6f); Game.Changed_(); return true;
    }
    public static float UpDmg(string id) => Up(id) * 2.5f;
    public static float UpArmor(string id) => Up(id) * 3;
    // dövülebilenler: (eşya, külçe, post, dal)
    public static readonly (string id, int ingot, int pelt, int stick, int n)[] FORGE = { ("dagger_iron", 1, 0, 0, 1), ("sword_iron", 2, 1, 0, 1), ("mace_iron", 3, 0, 1, 1), ("axe_war", 3, 1, 1, 1), ("armor_leather", 0, 3, 0, 1), ("armor_chain", 5, 1, 0, 1), ("arrows", 1, 0, 2, 1), ("lockpick", 1, 0, 0, 3) };
    public static bool Make((string id, int ingot, int pelt, int stick, int n) r)
    {
        if (Game.Count("ingot_iron") < r.ingot || Game.Count("pelt") < r.pelt || Game.Count("stick") < r.stick) return false;
        if (r.ingot > 0) Game.RemoveItem("ingot_iron", r.ingot); if (r.pelt > 0) Game.RemoveItem("pelt", r.pelt); if (r.stick > 0) Game.RemoveItem("stick", r.stick);
        if (r.id == "arrows") Game.arrows += 20; else Game.AddItem(r.id, r.n, true); Game.UseSkill("melee", 0.6f); Sfx.Play("anvil"); return true;
    }
    public static bool Smelt() { if (Game.Count("ore_iron") < 2) return false; Game.RemoveItem("ore_iron", 2); Game.AddItem("ingot_iron", 1, true); Sfx.Play("fire", 1.2f, 0.7f); return true; }
}
