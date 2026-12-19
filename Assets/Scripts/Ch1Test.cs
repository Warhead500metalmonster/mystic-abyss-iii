using System.Collections;
using UnityEngine;

// --auto=ch1: Bölüm I'i baştan sona oynar. --path=0|1|2 seçenekleri değiştirir (2: rahip öldürülür, çiftçiler bırakılır).
public static class Ch1Test
{
    static string dir; static int path;
    static Story S => Main.I.story; static World W => Main.I.world; static PlayerController P => PlayerController.I;
    static void Log(string s) => Debug.Log("[test] ch1 " + s);
    static void Shot(string n) => Main.Shot($"{dir}/c{path}_{n}.png");

    static IEnumerator Talk(string shot = null)
    {
        for (float t = 0; t < 8 && !UI.I.DialogOpen; t += Time.deltaTime) yield return null;
        if (!UI.I.DialogOpen) { Log("HATA diyalog açılmadı: " + shot); yield break; }
        yield return new WaitForSeconds(0.7f);
        if (shot != null) { Shot(shot); yield return new WaitForSeconds(0.2f); }
        for (int i = 0; i < 20 && UI.I.DialogOpen; i++) { UI.I.Pick(Mathf.Clamp(path, 0, Mathf.Max(0, UI.I.DialogOptionCount - 1))); yield return new WaitForSeconds(0.2f); }
        if (UI.I.DialogOpen) Log("HATA diyalog kapanmadı: " + shot);
    }

    static IEnumerator Go(Vector3 p, Vector3 look)
    {
        var d = look - p;
        W.Prebuild(p, 1);
        P.Teleport(W.Ground(p) + Vector3.up * 0.5f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); P.pitch = 0;
        yield return W.WaitReady(p);
        yield return new WaitForSeconds(1);
        P.Teleport(W.Ground(p) + Vector3.up * 0.3f);
        yield return new WaitForSeconds(0.5f);
    }

    static void Kill(string kind) { foreach (var e in Enemy.All.ToArray()) if (!e.dead && e.kind == kind) e.Hurt(9999, P.transform.position, false); }

    public static IEnumerator Run(string d)
    {
        dir = d; path = Main.I.HasArg("path") ? int.Parse(Main.I.Arg("path")) : 0;
        P.invuln = true; Game.gold = 100;
        Game.SetFlag("dunmere_hostile");
        Game.SetQuest("main", "Yabancı", "Halden Geçidi'ne git.", World.VARNHOLD);
        // kapı
        yield return Go(World.VARNHOLD + new Vector3(-62, 0, 0), World.VARNHOLD);
        yield return Talk("1gate"); Log($"kapı={Game.Flag("c1_gate")} altın={Game.gold}");
        // Greta: ilk seçenek üç izi açar
        yield return Go(World.VARNHOLD + new Vector3(0, 0, 4.8f), World.VARNHOLD + new Vector3(0, 0, 8));
        S.OnTalk(W.npcs["greta"]); yield return new WaitForSeconds(0.4f); UI.I.Pick(0);
        for (int i = 0; i < 8 && UI.I.DialogOpen; i++) { yield return new WaitForSeconds(0.2f); UI.I.Pick(0); }
        Log($"izler={Game.Flag("c1_leads")} görev={Game.quests.Count}");
        // Mira
        var mira = W.npcs["mira"];
        yield return Go(mira.transform.position + new Vector3(2.2f, 0, 1.2f), mira.transform.position);
        Shot("2stable"); yield return new WaitForSeconds(0.2f);
        S.OnTalk(mira); yield return Talk("2mira"); Log($"mira={Game.Flag("c1_mira")}");
        // kule: not ve ayna
        yield return Go(World.TOWER + new Vector3(9.5f, 0, 2), World.TOWER + new Vector3(13.5f, 0, 2));
        foreach (var e in Enemy.All) e.aggro = false;
        Shot("3mirror"); yield return new WaitForSeconds(0.2f);
        Game.AddItem("note_hermit"); UI.I.ShowNote("note_hermit"); yield return new WaitForSeconds(0.5f); Shot("3note"); yield return new WaitForSeconds(0.2f); UI.I.CloseMenu(); S.OnNoteRead("note_hermit");
        foreach (var p in Object.FindObjectsByType<Prop>()) if (p.text.Contains("ayna")) { p.Interact(P); break; }
        yield return new WaitForSeconds(4.6f); Shot("3isolde"); yield return new WaitForSeconds(0.2f);
        yield return Talk("3isotalk"); yield return new WaitForSeconds(1.2f); Log($"kule={Game.Flag("c1_tower")} isolde={Game.Flag("c1_isolde")} kaldı={W.npcs.ContainsKey("isolde")}");
        // haydut kampı
        yield return Go(World.CAMP + new Vector3(3, 0, 2.6f), World.CAMP + new Vector3(5.2f, 0, 5.4f));
        S.OnTalk(W.npcs["rahip"]); yield return new WaitForSeconds(0.3f); Log($"haydutlar varken diyalog={UI.I.DialogOpen}");
        Kill("bandit"); yield return new WaitForSeconds(0.6f);
        S.OnTalk(W.npcs["rahip"]); yield return Talk("4rahip"); yield return new WaitForSeconds(0.5f);
        if (path == 2) { Shot("4fight"); yield return new WaitForSeconds(0.3f); Kill("rahip"); yield return new WaitForSeconds(0.5f); }
        Log($"rahip={Game.Flag("c1_rahip")} dinle={Game.Flag("c1_rahip_dinle")} kov={Game.Flag("c1_rahip_kov")} öldü={Game.Flag("c1_rahip_oldu")} hedef='{Game.quests["main"].log[^1]}'");
        // üç el
        yield return Go(World.VARNHOLD + new Vector3(0, 0, 4.8f), World.VARNHOLD + new Vector3(0, 0, 8));
        S.OnTalk(W.npcs["greta"]); yield return new WaitForSeconds(2.2f); Shot("5hands"); yield return new WaitForSeconds(0.2f);
        yield return Talk("5talk"); yield return new WaitForSeconds(0.6f); Shot("5raid"); yield return new WaitForSeconds(0.2f);
        int imp = 0; foreach (var e in Enemy.All) if (!e.dead && e.kind == "imperial") imp++;
        Log($"baskın={Game.Flag("c1_raid")} asker={imp}"); Kill("imperial");
        yield return new WaitForSeconds(7);
        // gedik
        var f = S.Field(); Log($"tarla uzaklık={Vector3.Distance(f, World.VARNHOLD):F0} m yükseklik={f.y:F1}");
        yield return Go(f + new Vector3(0, 0, 27), f); yield return new WaitForSeconds(1.6f); Shot("6rift"); yield return new WaitForSeconds(0.2f);
        if (path == 2)
        {
            for (float z = 60; z < 110; z += 2) { P.Teleport(W.Ground(f + new Vector3(0, 0, z)) + Vector3.up * 0.3f); yield return null; yield return null; }
        }
        else
        {
            yield return Go(f + new Vector3(0, 0, 6), f); yield return new WaitForSeconds(9); Shot("6close"); Log($"korozyon={S.Corrosion:F0} yaratık={S.RiftFoes.Count}"); yield return new WaitForSeconds(0.2f);
            foreach (var e in S.RiftFoes) if (e && !e.dead) e.Hurt(9999, P.transform.position, false);
            yield return new WaitForSeconds(0.8f); Log($"mühür={(bool)S.RiftSeal}"); if (S.RiftSeal) S.RiftSeal.Interact(P);
            yield return new WaitForSeconds(1); Shot("6seal");
        }
        yield return new WaitForSeconds(14); Shot("7title");
        for (float t = 0; t < 14 && UI.I.curMenu != "demo"; t += Time.deltaTime) yield return null;
        yield return new WaitForSeconds(0.5f); Shot("7end");
        Log($"BİTTİ done={Game.Flag("c1_done")} kapandı={Game.Flag("c1_sealed")} bırakıldı={Game.Flag("c1_left")} menü={UI.I.curMenu} donuk={P.frozen}");
        yield return new WaitForSeconds(0.4f); Application.Quit();
    }
}
