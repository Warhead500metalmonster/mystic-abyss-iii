using System.Collections.Generic;
using UnityEngine;

// Sabit oyun verisi: ırklar, sınıflar, beceriler, eşyalar, düşmanlar, notlar.
public class ItemDef
{
    public string id, name, type, kind = "";
    public float dmg, speed = 1f, reach, armor, heal, mana, stam, magic = 1f, w;
    public int value, count;
    public bool glow; public string icon; public string[] fx; public int tier;
    public Color col = Color.gray;
}

public class EnemyDef
{
    public string id, name, model;
    public float hp, dmg, speed, reach, rate, scale = 1f;
    public int goldMin, goldMax;
    public (string id, float chance)[] loot;
}

public class ClassDef
{
    public string id, name, desc;
    public Dictionary<string, int> st;
    public string[] major, items, spells;
}

public class RaceDef
{
    public string id, name, desc;
    public Dictionary<string, int> bonus;
    public float h = 1f, w = 1f;
}

public class SpellDef
{
    public string id, name, skill;
    public float cost, dmg, heal, cd;
    public Color col;
}

public static class Data
{
    public const string VERSION = "0.11.0";

    public static readonly string[] ATTRS = { "STR", "DEX", "CON", "INT", "WIS", "CHA" };
    public static readonly Dictionary<string, string> ATTR_NAMES = new() {
        { "STR", "Güç" }, { "DEX", "Çeviklik" }, { "CON", "Bünye" }, { "INT", "Zekâ" }, { "WIS", "Bilgelik" }, { "CHA", "Karizma" } };
    public static readonly Dictionary<string, string> ATTR_DESC = new() {
        { "STR", "Yakın dövüş hasarı ve taşıma gücü." }, { "DEX", "Ok hasarı, saldırı hızı, gizlilik." },
        { "CON", "Can ve dayanıklılık." }, { "INT", "Mana ve yıkım büyüsü gücü." },
        { "WIS", "Şifa büyüsü gücü ve mana yenilenmesi." }, { "CHA", "Konuşma, pazarlık ve insanların sana bakışı." } };

    public static readonly string[] SKILLS = { "melee", "archery", "destruction", "restoration", "block", "sneak", "athletics", "speech" };
    public static readonly Dictionary<string, string> SKILL_NAMES = new() {
        { "melee", "Yakın Dövüş" }, { "archery", "Okçuluk" }, { "destruction", "Yıkım" }, { "restoration", "Şifa" },
        { "block", "Blok" }, { "sneak", "Gizlilik" }, { "athletics", "Atletizm" }, { "speech", "Hitabet" } };
    public static readonly Dictionary<string, string> SKILL_ATTR = new() {
        { "melee", "STR" }, { "archery", "DEX" }, { "destruction", "INT" }, { "restoration", "WIS" },
        { "block", "CON" }, { "sneak", "DEX" }, { "athletics", "CON" }, { "speech", "CHA" } };

    public static readonly string[] RACE_ORDER = { "human", "elf", "dwarf" };
    public static readonly Dictionary<string, RaceDef> RACES = new() {
        { "human", new RaceDef { id = "human", name = "İnsan", desc = "Aethelgard'ın her köşesine yayılmış, uyumlu ve hırslı halk. +Karizma, +Güç.",
            bonus = new() { { "CHA", 2 }, { "STR", 1 }, { "CON", 1 } } } },
        { "elf", new RaceDef { id = "elf", name = "Orman Elfi", desc = "Uzun ömürlü, ince yapılı, büyüye yatkın. +Zekâ, +Çeviklik, -Bünye.",
            bonus = new() { { "INT", 2 }, { "DEX", 2 }, { "CON", -1 }, { "WIS", 1 } }, h = 1.07f, w = 0.92f } },
        { "dwarf", new RaceDef { id = "dwarf", name = "Cüce", desc = "Dağların altından gelen, taş gibi sağlam halk. +Bünye, +Güç, -Çeviklik.",
            bonus = new() { { "CON", 3 }, { "STR", 2 }, { "DEX", -1 } }, h = 0.82f, w = 1.15f } },
    };

    public static readonly string[] CLASS_ORDER = { "warrior", "rogue", "mage", "archer", "priest" };
    public static readonly Dictionary<string, ClassDef> CLASSES = new() {
        { "warrior", new ClassDef { id = "warrior", name = "Savaşçı", desc = "Kılıç ve kalkanla öne atılan, en sağlam sınıf.",
            st = new() { { "STR", 9 }, { "DEX", 5 }, { "CON", 8 }, { "INT", 3 }, { "WIS", 3 }, { "CHA", 4 } },
            major = new[] { "melee", "block", "athletics" }, items = new[] { "sword_iron", "armor_leather", "potion_heal", "potion_heal" }, spells = new string[0] } },
        { "rogue", new ClassDef { id = "rogue", name = "Düzenbaz", desc = "Gölgelerde dolaşır; fark edilmeden vurursa üç kat yaralar.",
            st = new() { { "STR", 5 }, { "DEX", 9 }, { "CON", 5 }, { "INT", 4 }, { "WIS", 3 }, { "CHA", 6 } },
            major = new[] { "sneak", "melee", "speech" }, items = new[] { "dagger_iron", "armor_leather", "potion_heal", "lockpick" }, spells = new string[0] } },
        { "mage", new ClassDef { id = "mage", name = "Büyücü", desc = "Ateş oklarıyla uzaktan savaşır, manası tükenirse savunmasızdır.",
            st = new() { { "STR", 3 }, { "DEX", 5 }, { "CON", 4 }, { "INT", 10 }, { "WIS", 7 }, { "CHA", 4 } },
            major = new[] { "destruction", "restoration", "speech" }, items = new[] { "staff_oak", "robe_blue", "potion_mana", "potion_heal" }, spells = new[] { "firebolt", "heal" } } },
        { "archer", new ClassDef { id = "archer", name = "Okçu", desc = "Yayı gererek uzaktan ölümcül oklar atar.",
            st = new() { { "STR", 5 }, { "DEX", 10 }, { "CON", 6 }, { "INT", 3 }, { "WIS", 5 }, { "CHA", 4 } },
            major = new[] { "archery", "sneak", "athletics" }, items = new[] { "bow_hunter", "dagger_iron", "armor_leather", "arrows", "potion_heal" }, spells = new string[0] } },
        { "priest", new ClassDef { id = "priest", name = "Ruhban", desc = "Topuzu ve şifa duasıyla hem vurur hem ayakta kalır.",
            st = new() { { "STR", 7 }, { "DEX", 3 }, { "CON", 7 }, { "INT", 4 }, { "WIS", 9 }, { "CHA", 6 } },
            major = new[] { "restoration", "melee", "block" }, items = new[] { "mace_iron", "robe_white", "potion_heal" }, spells = new[] { "heal", "smite" } } },
    };

    public static readonly Dictionary<string, SpellDef> SPELLS = new() {
        { "firebolt", new SpellDef { id = "firebolt", name = "Ateş Oku", cost = 14, skill = "destruction", dmg = 22, col = new Color(1f, 0.5f, 0.15f), cd = 0.7f } },
        { "smite", new SpellDef { id = "smite", name = "Kutsal Işık", cost = 18, skill = "destruction", dmg = 18, col = new Color(1f, 0.95f, 0.6f), cd = 0.9f } },
        { "frost", new SpellDef { id = "frost", name = "Buz Mızrağı", cost = 16, skill = "destruction", dmg = 19, col = new Color(0.45f, 0.75f, 1f), cd = 0.8f } },
        { "spark", new SpellDef { id = "spark", name = "Zincir Şimşek", cost = 26, skill = "destruction", dmg = 24, col = new Color(0.55f, 0.65f, 1f), cd = 1.1f } },
        { "heal", new SpellDef { id = "heal", name = "Şifa", cost = 20, skill = "restoration", heal = 30, col = new Color(0.5f, 1f, 0.6f), cd = 1.2f } },
    };

    // Kenney mini karakter modelleri: görünüm seçenekleri
    public static readonly string[] HERO_MODELS_M = { "character-male-a", "character-male-b", "character-male-c", "character-male-d", "character-male-e", "character-male-f", "character-knight", "character-soldier" };
    public static readonly string[] HERO_MODELS_F = { "character-female-a", "character-female-b", "character-female-c", "character-female-d", "character-female-e", "character-female-f" };
    public static readonly string[] HERO_MODEL_NAMES_M = { "Gezgin", "Avcı", "Kızıl Saçlı", "Esmer", "Sakallı", "Genç", "Şövalye", "Asker" };
    public static readonly string[] HERO_MODEL_NAMES_F = { "Gezgin", "Avcı", "Kızıl Saçlı", "Esmer", "Örgülü", "Genç" };

    public static readonly Dictionary<string, ItemDef> ITEMS = new();
    static void I(ItemDef d) { ITEMS[d.id] = d; }

    static Data()
    {
        I(new ItemDef { id = "sword_iron", name = "Demir Kılıç", type = "weapon", kind = "sword", dmg = 11, speed = 1f, reach = 2.6f, value = 40, w = 4 });
        I(new ItemDef { id = "sword_steel", name = "Çelik Uzun Kılıç", type = "weapon", kind = "sword", dmg = 15, speed = 0.95f, reach = 2.8f, value = 110, w = 5 });
        I(new ItemDef { id = "sword_abyss", name = "Uçurum Kesiği", type = "weapon", kind = "sword", dmg = 21, speed = 1.05f, reach = 2.8f, value = 400, w = 4, glow = true });
        I(new ItemDef { id = "dagger_iron", name = "Demir Hançer", type = "weapon", kind = "dagger", dmg = 7, speed = 1.55f, reach = 2.1f, value = 25, w = 1.5f });
        I(new ItemDef { id = "dagger_glass", name = "Cam Hançer", type = "weapon", kind = "dagger", dmg = 12, speed = 1.6f, reach = 2.2f, value = 180, w = 1 });
        I(new ItemDef { id = "mace_iron", name = "Demir Topuz", type = "weapon", kind = "mace", dmg = 12, speed = 0.85f, reach = 2.4f, value = 45, w = 6 });
        I(new ItemDef { id = "axe_war", name = "Savaş Baltası", type = "weapon", kind = "axe", dmg = 16, speed = 0.8f, reach = 2.6f, value = 90, w = 7 });
        I(new ItemDef { id = "staff_oak", name = "Meşe Asa", type = "weapon", kind = "staff", dmg = 6, speed = 0.9f, reach = 2.7f, value = 30, w = 3, magic = 1.15f });
        I(new ItemDef { id = "bow_hunter", name = "Avcı Yayı", type = "weapon", kind = "bow", dmg = 14, speed = 1f, value = 50, w = 2 });
        I(new ItemDef { id = "bow_long", name = "Uzun Yay", type = "weapon", kind = "bow", dmg = 20, speed = 0.85f, value = 140, w = 3 });
        I(new ItemDef { id = "armor_leather", name = "Deri Zırh", type = "armor", armor = 8, value = 35, w = 6, col = new Color32(0x6a, 0x4a, 0x2c, 255) });
        I(new ItemDef { id = "armor_chain", name = "Zincir Zırh", type = "armor", armor = 16, value = 120, w = 14, col = new Color32(0x8a, 0x8d, 0x92, 255) });
        I(new ItemDef { id = "robe_blue", name = "Mavi Cüppe", type = "armor", armor = 3, value = 30, w = 1, mana = 20, col = new Color32(0x2c, 0x3f, 0x78, 255) });
        I(new ItemDef { id = "robe_white", name = "Ak Cüppe", type = "armor", armor = 5, value = 30, w = 2, mana = 10, col = new Color32(0xd8, 0xd2, 0xc0, 255) });
        I(new ItemDef { id = "rags", name = "Paçavra", type = "armor", armor = 1, value = 0, w = 1, col = new Color32(0x5a, 0x53, 0x48, 255) });
        I(new ItemDef { id = "potion_heal", name = "Şifa İksiri", type = "potion", heal = 45, value = 25, w = 0.5f });
        I(new ItemDef { id = "potion_mana", name = "Mana İksiri", type = "potion", mana = 50, value = 30, w = 0.5f });
        I(new ItemDef { id = "potion_stam", name = "Diriliş Tonik", type = "potion", stam = 80, value = 15, w = 0.5f });
        I(new ItemDef { id = "arrows", name = "Ok (20)", type = "ammo", count = 20, value = 10 });
        I(new ItemDef { id = "lockpick", name = "Maymuncuk", type = "misc", value = 5, w = 0.1f });
        I(new ItemDef { id = "bread", name = "Çavdar Ekmeği", type = "potion", heal = 10, stam = 20, value = 2, w = 0.3f });
        I(new ItemDef { id = "apple", name = "Elma", type = "potion", heal = 5, stam = 10, value = 1, w = 0.2f });
        I(new ItemDef { id = "meat", name = "Av Eti", type = "potion", heal = 8, stam = 15, value = 4, w = 0.5f });
        I(new ItemDef { id = "bone", name = "Kemik Tozu", type = "misc", value = 4, w = 0.2f });
        I(new ItemDef { id = "pelt", name = "Hayvan Postu", type = "misc", value = 12, w = 2 });
        I(new ItemDef { id = "abyss_shard", name = "Uçurum Kristali", type = "misc", value = 60, w = 0.3f });
        I(new ItemDef { id = "gem_ruby", name = "Yakut", type = "misc", value = 90, w = 0.1f });
        I(new ItemDef { id = "stick", name = "Kuru Dal", type = "misc", value = 0, w = 0.5f });
        I(new ItemDef { id = "tome_frost", name = "Büyü Kitabı: Buz Mızrağı", type = "tome", w = 1, value = 170 });
        I(new ItemDef { id = "tome_spark", name = "Büyü Kitabı: Zincir Şimşek", type = "tome", w = 1, value = 240 });
        I(new ItemDef { id = "note_hermit", name = "Münzevinin Günlüğü", type = "note", w = 0.3f });
        I(new ItemDef { id = "note_bandit", name = "Buruşuk Not", type = "note", w = 0.1f });
        I(new ItemDef { id = "note_dead", name = "Kanlı Mektup", type = "note", w = 0.1f });

        Craft.Register(I);

        E(new EnemyDef { id = "rat", name = "Uçurum Sıçanı", hp = 18, dmg = 4, speed = 5.2f, reach = 1.4f, rate = 0.9f, model = "proc:rat", loot = new[] { ("bone", 0.2f) } });
        E(new EnemyDef { id = "skeleton", name = "İskelet", hp = 42, dmg = 9, speed = 3.2f, reach = 2.0f, rate = 1.4f, model = "graveyard/character-skeleton", goldMin = 2, goldMax = 9, loot = new[] { ("bone", 0.7f), ("potion_heal", 0.25f), ("sword_iron", 0.15f) } });
        E(new EnemyDef { id = "crawler", name = "Kalp Kurtçuğu", hp = 30, dmg = 7, speed = 4.2f, reach = 1.7f, rate = 1.1f, model = "proc:crawler", loot = new[] { ("abyss_shard", 0.35f), ("shell_dark", 0.5f) } });
        E(new EnemyDef { id = "wolf", name = "Kurt", hp = 34, dmg = 7, speed = 6.4f, reach = 1.7f, rate = 1.0f, model = "proc:wolf", loot = new[] { ("pelt", 0.8f), ("wolf_fang", 0.55f) } });
        E(new EnemyDef { id = "boar", name = "Yaban Domuzu", hp = 46, dmg = 9, speed = 5.6f, reach = 1.8f, rate = 1.2f, model = "proc:boar", loot = new[] { ("pelt", 0.6f), ("meat", 1f), ("meat", 0.6f) } });
        E(new EnemyDef { id = "bandit", name = "Haydut", hp = 55, dmg = 10, speed = 4.3f, reach = 2.2f, rate = 1.3f, model = "mini/character-raider", goldMin = 5, goldMax = 30, loot = new[] { ("potion_heal", 0.3f), ("bread", 0.4f), ("lockpick", 0.3f), ("ore_iron", 0.2f), ("axe_war", 0.12f), ("armor_chain", 0.06f), ("dagger_glass", 0.04f) } });
        E(new EnemyDef { id = "guard", name = "Kültepe Muhafızı", hp = 80, dmg = 12, speed = 5.0f, reach = 2.4f, rate = 1.3f, model = "mini/character-soldier", goldMin = 10, goldMax = 25, loot = new[] { ("sword_steel", 0.3f), ("armor_chain", 0.2f) } });
        E(new EnemyDef { id = "imperial", name = "İmparatorluk Askeri", hp = 62, dmg = 9, speed = 4.4f, reach = 2.3f, rate = 1.5f, model = "mini/character-knight", goldMin = 8, goldMax = 20, loot = new[] { ("sword_steel", 0.2f), ("potion_heal", 0.3f) } });
        E(new EnemyDef { id = "rahip", name = "Kara Rahip", hp = 70, dmg = 10, speed = 4.4f, reach = 2.1f, rate = 1.1f, model = "mini/character-rahip", goldMin = 60, goldMax = 90, loot = new[] { ("potion_mana", 1f), ("abyss_shard", 1f) } });
        E(new EnemyDef { id = "draugr", name = "Kule Muhafızı", hp = 120, dmg = 15, speed = 3.6f, reach = 2.4f, rate = 1.5f, model = "graveyard/character-vampire", goldMin = 30, goldMax = 60, scale = 1.3f, loot = new[] { ("sword_abyss", 1f), ("gem_ruby", 0.6f) } });
        E(new EnemyDef { id = "zombie", name = "Çürümüş Ölü", hp = 50, dmg = 9, speed = 2.6f, reach = 2.0f, rate = 1.6f, model = "graveyard/character-zombie", goldMin = 0, goldMax = 5, loot = new[] { ("bone", 0.5f) } });
    }

    public static readonly Dictionary<string, EnemyDef> ENEMIES = new();
    static void E(EnemyDef d) { ENEMIES[d.id] = d; }

    public static readonly Dictionary<string, string> NOTES = new() {
        { "note_dead", "Tobin'e,\n\nOtuzuncu kattayız. Kalp burada, duvarların içinde atıyor. Dördümüzden ikimiz kaldı.\n\nYaşlılar derdi ki: 'Kalp susarsa merdiven yeniden yüzeye açılır.' Eğer bu mektup sana ulaşırsa, ben başaramamışım demektir.\n\nKültepe'ye dönme. Oradakiler Uçurumdan dönen hiç kimseyi affetmez.\n\n— Ardan" },
        { "note_bandit", "Muhtar'ın adamlarına söyle: yolda uçurumdan çıkan biri görülürse dokunmasınlar, BİZE getirsinler. Kara Rahip iyi altın veriyor.\n— K." },
        { "note_hermit", "Yüz yıl önce Kral Aldren'in büyücüleri kuyuyu açmış derler. Meclis arşivinde yirmi yıl çalıştım. O yıla ait tek bir kazı kaydı yok. Bir tane bile.\n\nKapının taşı ise en az bin dokuz yüz yaşında. Harç yok, oyuk yok. Taşın kendisi bir cümle. Onu yazan halkın adı: SERETH.\n\nBirisi hepimize yalan söylüyor.\n\nAşağıdaki Kalp bir canavar değil. Bir şeyi TUTUYOR.\n\nAynaya bakma. Kırdım, yine de orada.\n\n(Son sayfa yırtılmış.)" },
    };
}
