using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Kayıt dosyası biçimi. JsonUtility sözlük ve null bilmediği için her şey liste olarak tutulur.
[Serializable] public class KV { public string k; public float v; public bool isInt; }
[Serializable] public class QuestSave { public string id, title; public List<string> log = new(); public bool done, hasTarget; public Vector3 target; }
[Serializable] public class ObjSave { public string id; public bool gone, dead, used, looted; public float hp, yaw; public Vector3 pos; public int gold; public List<InvEntry> loot = new(); }
[Serializable] public class WolfSave { public Vector3 pos; public float hp, mult; }

[Serializable]
public class SaveData
{
    public int version; public string when, place; public float played;
    public string pname, race, cls; public int sex, look;
    public List<KV> attrs = new(), skills = new(), flags = new();
    public List<string> majors = new(), spells = new();
    public int level, levelProgress, pendingLevels, gold, arrows, kills, curSpell, day;
    public float hp, mp, sp, timeMin;
    public List<InvEntry> inv = new(); public string eqWeapon, eqArmor, activeQuest;
    public List<QuestSave> quests = new();
    public List<ObjSave> objs = new();
    public string levelName, stage; public Vector3 pos; public float yaw, pitch; public bool tp, crouch;
    public bool gearTaken, wolvesSent, hasFire, fireLit;
    public string cpLevel; public Vector3 cpPos, firePos; public float cpYaw;
    public List<Vector3> sticks = new(); public List<WolfSave> wolves = new();
}

// Kayıt / yükleme: yuvalar, otomatik kayıt, sandık-düşman-eşya durumları.
public static class Save
{
    const int VERSION = 1;
    public const string AUTO = "auto", QUICK = "quick", PREV = "onceki";
    public static readonly string[] SLOTS = { "slot1", "slot2", "slot3" };
    public static string dir;               // testler kendi klasörünü kullanır, oyuncunun kayıtlarına dokunmaz
    public static SaveData pending;         // sahne yeniden yüklenince açılacak kayıt
    static float played, autoT;
    static bool autoWanted;

    static string Dir => dir ??= Path.Combine(Application.persistentDataPath, "saves");
    static string FileOf(string slot) => Path.Combine(Dir, slot + ".json");

    public static string SlotName(string s) => s switch { AUTO => "Otomatik kayıt", QUICK => "Hızlı kayıt", PREV => "Önceki yolculuk", "slot1" => "Kayıt 1", "slot2" => "Kayıt 2", _ => "Kayıt 3" };

    // ------------------------------------------------------------------ nesne kimlikleri
    // Zindan ve yerleşimler her seferinde aynı sırayla kurulur: kimlik = bölge + sıra numarası.
    static string scope; static int scopeN;
    public static readonly Dictionary<string, ObjSave> world = new();
    public static float Played => played;
    public static void Begin(string s) { scope = s; scopeN = 0; }
    public static string NextId() => scope == null ? "" : scope + ":" + scopeN++;
    public static void End(Transform root)
    {
        scope = null;
        foreach (var e in root.GetComponentsInChildren<Enemy>()) if (e.sid != "" && world.TryGetValue(e.sid, out var o)) e.Restore(o);
        foreach (var p in root.GetComponentsInChildren<Prop>()) if (p.sid != "" && world.TryGetValue(p.sid, out var o)) p.Restore(o);
    }

    // ------------------------------------------------------------------ kaydetme
    public static bool Can()
    {
        var m = Main.I; var p = PlayerController.I;
        if (!m || m.state != "play" || !p || p.dead || m.loading || m.story.busy) return false;
        if (p.frozen && !UI.I.AnyMenuOpen()) return false;
        return m.story.stage is "dungeon" or "surface" or "to_hall" or "escape" or "night_sticks" or "camp" or "free";
    }

    static SaveData Capture()
    {
        var m = Main.I; var p = PlayerController.I;
        foreach (var e in UnityEngine.Object.FindObjectsByType<Enemy>()) if (e.sid != "") world[e.sid] = e.Capture();
        foreach (var pr in UnityEngine.Object.FindObjectsByType<Prop>()) if (pr.sid != "") world[pr.sid] = pr.Capture();
        var d = new SaveData
        {
            version = VERSION, when = DateTime.Now.ToString("dd.MM.yyyy HH:mm"), played = played, place = m.PlaceName(),
            pname = Game.pname, race = Game.race, cls = Game.cls, sex = Game.sex, look = Game.look,
            majors = new(Game.majors), spells = new(Game.spells), curSpell = Game.curSpell,
            level = Game.level, levelProgress = Game.levelProgress, pendingLevels = Game.pendingLevels, gold = Game.gold, arrows = Game.arrows, kills = Game.kills,
            hp = Game.hp, mp = Game.mp, sp = Game.sp, timeMin = Game.timeMin, day = Game.day,
            inv = new(Game.inv), eqWeapon = Game.eqWeapon, eqArmor = Game.eqArmor, activeQuest = Game.activeQuest,
            objs = new(world.Values), levelName = m.levelName, pos = p.transform.position, yaw = p.yaw, pitch = p.pitch, tp = p.tp, crouch = p.crouch,
        };
        foreach (var kv in Game.attrs) d.attrs.Add(new KV { k = kv.Key, v = kv.Value });
        foreach (var kv in Game.skills) d.skills.Add(new KV { k = kv.Key, v = kv.Value });
        foreach (var kv in Game.flags)
            if (kv.Value is bool b) d.flags.Add(new KV { k = kv.Key, v = b ? 1 : 0 });
            else if (kv.Value is int i) d.flags.Add(new KV { k = kv.Key, v = i, isInt = true });
            else Debug.LogError($"Kaydedilemeyen bayrak türü: {kv.Key} = {kv.Value}");
        foreach (var kv in Game.quests) d.quests.Add(new QuestSave { id = kv.Key, title = kv.Value.title, log = new(kv.Value.log), done = kv.Value.done, hasTarget = kv.Value.target.HasValue, target = kv.Value.target ?? default });
        m.story.Capture(d);
        return d;
    }

    public static bool Write(string slot)
    {
        if (!Can()) { if (slot != AUTO) Game.Msg("Şu anda kaydedilemez."); return false; }
        try
        {
            Directory.CreateDirectory(Dir);
            string f = FileOf(slot), tmp = f + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(Capture()));
            if (File.Exists(f)) File.Replace(tmp, f, f + ".bak"); else File.Move(tmp, f);
        }
        catch (Exception e) { Debug.LogException(e); Game.Msg("Kayıt yazılamadı: " + e.Message); return false; }
        if (slot == AUTO) { autoWanted = false; autoT = 0; }
        Game.Msg(slot == AUTO ? "Otomatik kaydedildi." : "Kaydedildi: " + SlotName(slot));
        return true;
    }

    // önemli anlarda istenir, ilk uygun anda (savaş dışında) yazılır; ayrıca 5 dakikada bir
    public static void Auto() => autoWanted = true;
    public static void Tick(float dt)
    {
        played += dt; autoT += dt;
        if (!autoWanted && autoT < 300) return;
        if (!Can() || UI.I.AnyMenuOpen()) return;
        var pp = PlayerController.I.transform.position;
        foreach (var e in Enemy.All) if (e.aggro && !e.dead && Vector3.Distance(e.transform.position, pp) < 40) return;
        if (!Write(AUTO)) { autoWanted = false; autoT = 0; } // her karede yeniden deneme
    }

    // ------------------------------------------------------------------ yükleme
    public static SaveData Read(string slot) => ReadFile(FileOf(slot)) ?? ReadFile(FileOf(slot) + ".bak");
    static SaveData ReadFile(string f)
    {
        if (!File.Exists(f)) return null;
        try
        {
            var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(f));
            if (d == null || d.version != VERSION || string.IsNullOrEmpty(d.stage) || !Data.CLASSES.ContainsKey(d.cls ?? "") || !Data.RACES.ContainsKey(d.race ?? "")) return null;
            return d;
        }
        catch (Exception e) { Debug.LogWarning("Bozuk kayıt: " + f + " " + e.Message); return null; }
    }
    public static bool Exists(string slot) => File.Exists(FileOf(slot)) || File.Exists(FileOf(slot) + ".bak");

    public static string Latest()
    {
        string best = null; var bt = DateTime.MinValue;
        foreach (var s in new[] { AUTO, QUICK, SLOTS[0], SLOTS[1], SLOTS[2], PREV })
        {
            if (Read(s) == null) continue;
            var t = File.GetLastWriteTimeUtc(File.Exists(FileOf(s)) ? FileOf(s) : FileOf(s) + ".bak");
            if (t > bt) { bt = t; best = s; }
        }
        return best;
    }

    public static bool Load(string slot)
    {
        var d = Read(slot);
        if (d == null) { Game.Msg(Exists(slot) ? "Kayıt okunamadı (bozuk dosya)." : "Yüklenecek kayıt yok."); return false; }
        pending = d;
        Time.timeScale = 1;
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        return true;
    }

    // yeni oyun: önceki karakterin otomatik kaydı ezilmesin
    public static void NewGame()
    {
        world.Clear(); played = 0; autoT = 0; autoWanted = false;
        try { if (File.Exists(FileOf(AUTO))) File.Copy(FileOf(AUTO), FileOf(PREV), true); }
        catch (Exception e) { Debug.LogException(e); }
    }

    public static void RestoreGame(SaveData d)
    {
        Game.pname = d.pname; Game.race = d.race; Game.cls = d.cls; Game.sex = d.sex; Game.look = d.look;
        Game.attrs.Clear(); foreach (var k in d.attrs) Game.attrs[k.k] = (int)k.v;
        Game.skills.Clear(); foreach (var k in d.skills) Game.skills[k.k] = k.v;
        Craft.buffs.Clear(); Game.flags.Clear(); foreach (var k in d.flags) Game.flags[k.k] = k.isInt ? (object)(int)k.v : k.v > 0;
        Game.majors = d.majors; Game.spells = d.spells; Game.curSpell = d.curSpell;
        Game.level = d.level; Game.levelProgress = d.levelProgress; Game.pendingLevels = d.pendingLevels;
        Game.gold = d.gold; Game.arrows = d.arrows; Game.kills = d.kills;
        Game.inv = d.inv; Game.eqWeapon = d.eqWeapon; Game.eqArmor = d.eqArmor;
        Game.quests.Clear();
        foreach (var q in d.quests) Game.quests[q.id] = new Quest { title = q.title, log = q.log, done = q.done, target = q.hasTarget ? q.target : (Vector3?)null };
        Game.activeQuest = d.activeQuest; Game.timeMin = d.timeMin; Game.day = d.day;
        Game.Recalc(); Game.hp = Mathf.Max(1, d.hp); Game.mp = d.mp; Game.sp = d.sp;
        world.Clear(); foreach (var o in d.objs) world[o.id] = o;
        played = d.played; autoT = 0; autoWanted = false;
    }
}
