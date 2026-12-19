using System.Collections;
using System.IO;
using UnityEngine;

// --auto=save: bir duruma gel, kaydet, belleği boz, sahneyi yeniden yükle, aynı mı diye karşılaştır (iki tur).
public static class SaveTest
{
    static SaveData before; static string stage; static int round;

    static string Norm(SaveData d)
    {
        var c = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
        c.when = ""; c.played = 0; c.hp = c.mp = c.sp = c.timeMin = 0; c.pos = default; c.yaw = c.pitch = 0;
        c.objs.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        foreach (var o in c.objs) // canlı düşman dolaşır; yalnızca cesedin yeri karşılaştırılır
        {
            o.yaw = 0;
            o.pos = o.dead ? new Vector3(Mathf.Round(o.pos.x * 10), 0, Mathf.Round(o.pos.z * 10)) : default;
        }
        foreach (var w in c.wolves) w.pos = default;
        return JsonUtility.ToJson(c, true);
    }

    public static IEnumerator Run(string st)
    {
        stage = st; var m = Main.I; var p = PlayerController.I; p.invuln = true;
        if (st == "dungeon2") // sandık yarım, iksir alındı, bir düşman öldü, biri yaralı
        {
            Prop chest = null, pick = null;
            foreach (var x in Object.FindObjectsByType<Prop>()) { if (x.LootName == "Eski Sandık") chest = x; if (x.itemId == "potion_heal") pick = x; }
            pick.Interact(p); chest.looted = true; chest.Loot.RemoveAt(0); chest.LootGold = 0;
            Enemy.All[0].Hurt(9999, p.transform.position, false); Enemy.All[1].Hurt(3, p.transform.position, false);
            p.Teleport(Enemy.All[0].transform.position + new Vector3(0, 0.3f, 2), 180);
        }
        if (st == "varnhold")
        {
            Game.SetQuest("main", "Uçurumun Sırrı", "Kuleye git.", World.TOWER); Game.SetFlag("greta_tower"); Game.flags["shrine_day"] = 3;
            Game.gold = 77; Game.AddItem("bow_long"); Game.arrows = 9; Game.Equip("bow_long"); Game.UseSkill("archery", 30); p.SetTp(true);
        }
        if (st == "world") // konağa yürüyüş sırasında
        {
            m.story.stage = "to_hall"; var at = m.world.Ground(World.DUNMERE + new Vector3(0, 0, -15)) + Vector3.up * 0.4f;
            m.world.Prebuild(at, 1); p.Teleport(at, 0); yield return new WaitForSeconds(3); m.story.ToHall();
        }
        if (st == "camp") Enemy.All[0].Hurt(9999, p.transform.position, false);
        if (st == "village") // kaçış -> gece dal toplama
        {
            p.Teleport(m.world.Ground(World.DUNMERE + new Vector3(0, 0, -150)) + Vector3.up);
            yield return new WaitForSeconds(1);
            m.story.stage = "escape"; Game.SetFlag("dunmere_hostile"); m.world.MakeDunmereHostile();
            Game.SetQuest("prologue", "Uçurumdan Çıkış", "Kaç!");
            yield return m.story.EscapeDoneCo();
            m.story.sticks[0].Interact(p); m.story.sticks[1].Interact(p);
        }
        yield return new WaitForSeconds(2);
        yield return Cycle();
    }

    static IEnumerator Cycle()
    {
        if (round == 0)
        {
            UI.I.OpenPause(); yield return new WaitForSecondsRealtime(0.4f);
            if (stage == "varnhold") { Shot("pause"); yield return new WaitForSecondsRealtime(0.4f); }
            UI.I.OpenSaves(true);
        }
        bool ok = Save.Write("slot1"); before = Save.Read("slot1");
        if (stage == "varnhold" && round == 0) { Save.Write(Save.QUICK); UI.I.OpenSaves(false, "slot1"); yield return new WaitForSecondsRealtime(0.4f); Shot("saves"); yield return new WaitForSecondsRealtime(0.4f); }
        UI.I.CloseMenu(); yield return null; Shot(stage + round + "_a"); yield return new WaitForSecondsRealtime(0.3f);
        Debug.Log($"[test] {stage} tur {round}: kaydedildi={ok} asama={before?.stage} nesne={before?.objs.Count}");
        Game.gold += 1000; Game.inv.Clear(); Game.level = 50; Game.flags.Clear(); Save.world.Clear();
        if (!Save.Load("slot1")) { Debug.Log("[test] YUKLEME BASARISIZ"); Application.Quit(); }
    }

    public static IEnumerator AfterLoad()
    {
        var p = PlayerController.I; p.invuln = true;
        yield return new WaitForSeconds(1.2f);
        Shot(stage + round + "_b");
        float moved = Vector3.Distance(p.transform.position, before.pos);
        bool w = Save.Write("slot2"); var after = Save.Read("slot2");
        string a = Norm(before), b = w ? Norm(after) : "";
        Debug.Log($"[test] {stage} tur {round}: ayni={a == b} konum farki={moved:F2} m, can {before.hp:F0}->{Game.hp:F0}, serbest={!p.frozen}");
        if (a != b) { var la = a.Split('\n'); var lb = b.Split('\n'); int n = 0; for (int i = 0; i < Mathf.Min(la.Length, lb.Length) && n < 6; i++) if (la[i] != lb[i]) { n++; Debug.Log($"[test] FARK {i} {la[i].Trim()} | {lb[i].Trim()}"); } }
        if (round++ == 0) { yield return Cycle(); yield break; }
        // bozuk dosya: yedeğe düşmeli; yedek de bozuksa kayıt yok sayılmalı
        string d = Save.dir; File.WriteAllText(d + "/slot1.json", "{bozuk"); bool bak = Save.Read("slot1") != null;
        File.WriteAllText(d + "/slot1.json.bak", ""); Debug.Log($"[test] bozuk dosya yedekten={bak} ikisi bozuk->yok={Save.Read("slot1") == null} son={Save.Latest()}");
        var st = Main.I.story;
        if (st.stage == "to_hall")
        {
            yield return new WaitForSeconds(8); var bram = Main.I.world.npcs["bram"]; Debug.Log($"[test] bram konaga uzaklik {Vector3.Distance(bram.transform.position, Main.I.world.Ground(Main.I.world.DunmereRoot + new Vector3(-3, 0, 11))):F1} m");
            p.Teleport(Main.I.world.Ground(Main.I.world.DunmereRoot + new Vector3(0, 0, 10)) + Vector3.up, 0); yield return new WaitForSeconds(1); Debug.Log($"[test] yargi basladi={st.stage} diyalog={UI.I.DialogOpen}"); Shot("hall"); yield return new WaitForSecondsRealtime(0.4f); Application.Quit(); yield break;
        }
        if (st.stage == "night_sticks")
        {
            foreach (var s in st.sticks.ToArray()) if (s && Game.Count("stick") < 3) s.Interact(p);
            yield return new WaitForSeconds(0.5f); st.fireProp.Interact(p); Debug.Log($"[test] dal sonrasi asama={st.stage} ates={st.fireProp.used}");
        }
        yield return new WaitForSecondsRealtime(0.4f);
        // ölünce kayıt yapılamamalı, ölüm ekranında yükleme seçeneği olmalı
        p.invuln = false; p.TakeDamage(9999, null, true); yield return new WaitForSeconds(3); Debug.Log($"[test] oluyken kayit={Save.Can()} menu={UI.I.curMenu}"); Shot(stage + "_dead");
        yield return new WaitForSecondsRealtime(0.4f); Application.Quit();
    }

    // --savedir=... --auto=continue: oyun kapanıp açıldıktan sonra ana menüden devam
    public static IEnumerator Continue(bool loaded)
    {
        yield return new WaitForSecondsRealtime(2);
        if (!loaded) { Shot("menu"); yield return new WaitForSecondsRealtime(0.4f); Debug.Log("[test] menuden devam: " + Save.Latest()); Save.Load(Save.Latest()); yield break; }
        Shot("continue"); Debug.Log($"[test] devam edildi asama={Main.I.story.stage} altin={Game.gold} silah={Game.Weapon().name} gorev={Game.Objective()}"); if (Main.I.world) { yield return new WaitForSecondsRealtime(6); int near = 0; foreach (var e in Enemy.All) if (!e.dead && Vector3.Distance(e.transform.position, PlayerController.I.transform.position) < 60) near++; Debug.Log($"[test] devam mekan={Main.I.story.PlaceDist(PlayerController.I.transform.position):F0} m yakin dusman={near} can={Game.hp:F0} dal={Main.I.story.sticks.Count} donuk={PlayerController.I.frozen}"); Shot("continue2"); }
        yield return new WaitForSecondsRealtime(0.4f); Application.Quit();
    }

    // gece kampı hiçbir kaçış yönünde bir mekâna denk gelmemeli
    public static IEnumerator Camps()
    {
        var st = Main.I.story; var p = PlayerController.I; float min = 1e9f; int bad = 0; var d0 = Main.I.world.pois["dunmere"].pos;
        for (int a = 0; a < 360; a += 5) for (int k = 0; k < 6; k++) { float d = st.PlaceDist(st.NightSpot(Quaternion.Euler(0, a, 0) * Vector3.forward)); min = Mathf.Min(min, d); if (d < Story.CAMP_CLEAR) bad++; if (k == 0) yield return null; }
        Debug.Log($"[test] kamp yeri 432 deneme en yakin mekan={min:F0} m kotu={bad}");
        var camp = Main.I.world.pois["camp"].pos - d0; camp.y = 0;
        foreach (float a in new[] { 0f, 180f })
        {
            var dir = Quaternion.Euler(0, a, 0) * camp.normalized; p.dead = false; p.Teleport(Main.I.world.Ground(d0 + dir * 130) + Vector3.up * 0.4f); st.stage = "escape"; yield return st.EscapeDoneCo(); yield return new WaitForSeconds(5);
            int near = 0; foreach (var e in Enemy.All) if (!e.dead && Vector3.Distance(e.transform.position, p.transform.position) < 60) near++; Debug.Log($"[test] gercek kacis {a}: asama={st.stage} mekan={st.PlaceDist(p.transform.position):F0} m yakin dusman={near} can={Game.hp:F0}/{Game.hpMax:F0} olu={p.dead}");
        }
        Application.Quit();
    }

    static void Shot(string n)
    {
        string dir = "."; foreach (var a in System.Environment.GetCommandLineArgs()) if (a.StartsWith("--shotdir=")) dir = a.Substring(10);
        Main.Shot($"{dir}/s_{n}.png");
    }
}
