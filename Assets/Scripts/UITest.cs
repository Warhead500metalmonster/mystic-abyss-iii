using System.Collections;
using UnityEngine;

// --auto=ui: bütün ekranların görüntüsünü alır; ayar ve tuş değiştirmeyi dener.
public static class UITest
{
    public static IEnumerator Run(string dir)
    {
        var u = UI.I; IEnumerator S(string n) { yield return new WaitForSecondsRealtime(0.35f); Main.Shot($"{dir}/ui_{n}.png"); yield return new WaitForSecondsRealtime(0.2f); }
        foreach (var id in Data.ITEMS.Keys) if (id != "stick") Game.AddItem(id, id.StartsWith("potion") ? 3 : 1);
        Game.gold = 240; Game.pendingLevels = 1; if (Game.spells.Count == 0) Game.spells.Add("firebolt");
        Game.SetQuest("main", "Yabancı", "Halden Geçidi'ne vardın. Yorgun Ejder hanındaki Greta'yla konuş.", World.VARNHOLD);
        yield return new WaitForSecondsRealtime(1); u.Subtitle("Isolde", "Yürüyüşün benimkine benziyor. Daha sakarı.", 4); yield return S("hud");
        u.OpenPause(); yield return S("pause");
        foreach (var t in new[] { "gorsel", "grafik", "ses", "kontrol", "oyun" }) { u.OpenSettings(false, t); yield return S("set_" + t); }
        u.CloseMenu();
        u.OpenCross(); yield return S("cross"); u.OpenItems(); yield return S("inv"); u.OpenMagic(); yield return S("magic"); Game.pendingLevels = 0; Perks.Points = 2; Game.skills["melee"] = 40; Perks.Learn(Perks.ALL[0]); u.OpenSkills(); yield return S("char"); u.OpenJournal("quests"); yield return S("journal"); u.OpenMap(); yield return S("map"); Game.pendingLevels = 1;
        u.CloseMenu(); u.ShowDialog("Hancı Greta", "Yorgun Ejder'e hoş geldin, yolcu. Yüzün yorgun, ellerin titriyor. Ne istersin?", new System.Collections.Generic.List<string> { "Uçurum hakkında ne biliyorsun?", "Bir oda istiyorum. (10 altın)", "Yiyecek bir şey. (3 altın)", "Hoşça kal." }, _ => { }); yield return S("dialog"); u.HideDialog(); Game.SetFlag("c1_sealed"); Game.SetFlag("c1_hami_maren"); u.DemoEnd(); yield return new WaitForSecondsRealtime(5.6f); yield return S("end"); u.CloseMenu(); yield return new WaitForSecondsRealtime(3); Game.Msg("Görev tamamlandı: Kuledeki Ölüler"); yield return new WaitForSecondsRealtime(1.6f); yield return S("banner");
        PlayerController.I.crouch = true; Game.hp *= 0.5f; Game.mp *= 0.4f; Game.sp *= 0.5f; var fo = Enemy.Spawn("wolf", PlayerController.I.transform.position + PlayerController.I.transform.forward * 5, Main.I.world.transform, 1); yield return new WaitForSecondsRealtime(0.8f); fo.Hurt(10, PlayerController.I.transform.position, false); u.HitFoe(fo); yield return S("combat"); Object.Destroy(fo.gameObject); PlayerController.I.crouch = false;
        u.OpenTrade(Main.I.world.npcs["fenwick"]); yield return S("trade"); u.OpenLevelUp(); yield return S("level"); u.ShowNote("note_dead"); yield return S("note"); u.CloseMenu();
        // ayarlar gerçekten uygulanıyor mu
        Cfg.Set("fov", 90); yield return new WaitForSecondsRealtime(1.5f); float fov = PlayerController.I.cam.fieldOfView; Cfg.Set("fov", 70);
        int c0 = Main.I.world.ChunkCount; Cfg.Set("view", 2); yield return new WaitForSecondsRealtime(1); int c1 = Main.I.world.ChunkCount; Cfg.Set("view", 5);
        var old = Cfg.KeyOf("use"); Cfg.Bind("use", UnityEngine.InputSystem.Key.R); bool swap = Cfg.KeyOf("use") == UnityEngine.InputSystem.Key.R && Cfg.KeyOf("cast") == old; string txt = Cfg.Keys("[E] Konuş"); Cfg.ResetKeys();
        for (int p = 0; p < 4; p++) { Cfg.Preset(p); if (Cfg.CurrentPreset() != p) Debug.Log("[test] HATA hazır düzey " + p); yield return new WaitForSecondsRealtime(0.4f); }
        Debug.Log($"[test] ui fov={fov:F0} parça {c0}->{c1} tuş değişimi={swap} metin='{txt}'");
        foreach (var f in new[] { 1, 3, 4 }) { Cfg.Set("fsr", f); yield return new WaitForSecondsRealtime(0.5f); Debug.Log($"[test] fsr {f} iç çözünürlük {PlayerController.I.cam.targetTexture.width}x{PlayerController.I.cam.targetTexture.height} ekran {Screen.width}x{Screen.height}"); yield return S("fsr" + f); }
        Application.Quit();
    }
}
