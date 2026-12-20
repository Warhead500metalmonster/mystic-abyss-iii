using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Diyalog düğümü: kim konuşuyor, metin, seçenekler (metin, sonraki, çağrı), sonraki, giriş çağrısı
public class DNode
{
    public string who = "", text = "", next = "";
    public List<(string t, string go, Action act)> opts;
    public Action enter;
}

// Hikâye yönetmeni: prologue akışı, diyaloglar, kontrol noktaları, demo sonu.
public partial class Story : MonoBehaviour
{
    public string stage = "none";
    public bool busy;
    public bool gearTaken;
    public (string level, Vector3 pos, float yaw) cp;
    Dictionary<string, DNode> dlg;
    DNode cur;
    Npc dlgNpc;
    Action dlgEnd;
    public List<Prop> sticks = new();
    public Prop fireProp;
    float arriveT;
    bool wolvesSent;

    Main M => Main.I;
    PlayerController P => PlayerController.I;
    UI U => UI.I;
    World W => M.world;
    Npc N(string id) => W != null && W.npcs.TryGetValue(id, out var n) && n ? n : null;
    Vector3 D(Vector3 local) => W != null ? W.DunmereRoot + local : Vector3.zero;

    static DNode Line(string who, string text, string next = "", Action enter = null) => new() { who = who, text = text, next = next, enter = enter };
    static DNode Ask(string who, string text, params (string, string, Action)[] o) => new() { who = who, text = text, opts = new List<(string, string, Action)>(o) };

    // =================================================================== zindan
    public void StartNew() => StartCoroutine(StartNewCo());

    IEnumerator StartNewCo()
    {
        stage = "dungeon_wake";
        M.LoadLevel("dungeon");
        var p = P;
        p.frozen = true; p.pitch = 34; p.yaw += 150; p.model.Do("u_rise", 9999, 0.1f, 0.11f);
        cp = ("dungeon", p.transform.position, p.yaw);
        U.SetBlack(1);
        Sfx.Ambient("amb_cave");
        yield return U.CenterLines(new[] { "Uçurumun Kalbi sustu.", "Son darbenin yankısı otuzuncu katın duvarlarında söndü...", "...ve sen karanlığa yığıldın." }, 3.2f);
        yield return new WaitForSeconds(0.6f);
        U.Fade(0, 3);
        yield return new WaitForSeconds(2.2f);
        U.Subtitle("", "Ne kadar baygın kaldığını bilmiyorsun. Her kemiğin sızlıyor.", 4);
        float t = 0;
        float y0 = p.yaw; p.model.Do("u_rise", 2.6f, 0.1f, 1); while (t < 1) { t += Time.deltaTime / 3f; float k = Mathf.SmoothStep(0, 1, t); p.yaw = Mathf.Lerp(y0, y0 - 150, k); p.pitch = Mathf.Lerp(34, 10, k); yield return null; }
        yield return new WaitForSeconds(0.5f);
        p.frozen = false;
        stage = "dungeon";
        Game.SetQuest("prologue", "Uçurumdan Çıkış", "Etrafa saçılmış eşyalarını topla ve yüzeye giden yolu bul.");
        U.Hint((Pad.On ? "[Sol Tık] saldır · [Ağır] ağır saldırı (basılı tutunca güçlenir) · " : "[Sol Tık] saldır (basılı tut: ağır) · ") + "[Sağ Tık] blok, tam zamanında savuşturur · [Boşluk] takla · [F] tekme · [Q] kilitlen");
    }

    public void ExamineHeart()
    {
        if (busy) return;
        RunDialog(new() {
            { "a", Line("", "Kalbin çatlağında, mor bir ışık hâlâ zayıfça atıyor. Her atış bir öncekinden daha uzun bir sessizlikle bölünüyor.", "b") },
            { "b", Ask("", "Onu sen yendin. Ama gerçekten öldü mü... yoksa yalnızca uyuyor mu?", ("Kılıcını çatlağa sapla.", "c", null), ("Bırak. Burada daha fazla kalmak istemiyorsun.", "", null)) },
            { "c", Line("", "Kılıç ete gömülüyor, ama hiçbir şey olmuyor. Yalnızca ışık bir an için... sana bakıyormuş gibi parlıyor. Tüylerin diken diken oluyor.") },
        }, "a", null);
    }

    public void OnGearTaken()
    {
        if (gearTaken) return;
        gearTaken = true;
        foreach (var id in Data.CLASSES[Game.cls].items)
        {
            var it = Data.ITEMS[id];
            if (it.type == "weapon" && Game.Weapon().kind == "fist") Game.Equip(id);
            if (it.type == "armor" && (Game.eqArmor == "" || Game.eqArmor == "rags")) Game.Equip(id);
        }
        Game.RemoveItem("rags"); Save.Auto();
        Game.SetQuest("prologue", "Uçurumdan Çıkış", "Eşyalarını topladın. Şimdi yüzeye giden yolu bul.");
        if (Game.spells.Count > 0) U.Hint("[R] büyü yap · [T] büyü değiştir · [I] eşyalar");
        else if (Game.Weapon().kind == "bow") U.Hint("[Sol Tık] basılı tutup yayı ger, bırakınca atış · [Ctrl] eğil (gizli atış x2)");
        else U.Hint("[Ctrl] eğil ve gizlen: fark edilmeden vurursan çok daha fazla hasar · [I] envanter");
    }

    public void NearExit() { if (stage == "dungeon") U.Subtitle("", "Yukarıdan ılık bir esinti iniyor... bu, gün ışığı mı?", 4); }

    public void DungeonExit() { if (stage == "dungeon") StartCoroutine(DungeonExitCo()); }

    IEnumerator DungeonExitCo()
    {
        stage = "surface_load";
        P.frozen = true;
        U.Tint(new Color(1, 0.97f, 0.9f)); yield return U.FadeCo(1, 1.6f);
        if (!gearTaken) { Game.GiveClassKit(); OnGearTaken(); }
        Game.SetTime(7.25f);
        M.LoadLevel("world");
        var sp = W.Ground(new Vector3(0, 0, 8)) + Vector3.up * 0.3f;
        var p = P;
        p.Teleport(sp, 0); p.pitch = -8; p.frozen = true;
        yield return W.WaitReady(sp);
        p.Teleport(W.Ground(sp) + Vector3.up * 0.3f);
        cp = ("world", p.transform.position, 0);
        Sfx.Ambient("amb_forest", "amb_wind");
        yield return new WaitForSeconds(0.8f);
        U.Fade(0, 4);
        yield return U.CenterLines(new[] { "Yüzey." }, 2f); U.Tint(Color.black);
        U.Subtitle("", "Güneş. Yıllardır ilk kez güneşi görüyorsun. Gözlerin yanıyor.", 4.5f);
        float t = 0;
        while (t < 1) { t += Time.deltaTime / 3f; p.pitch = Mathf.Lerp(-8, 8, Mathf.SmoothStep(0, 1, t)); yield return null; }
        yield return new WaitForSeconds(0.5f);
        p.frozen = false;
        stage = "surface"; Save.Auto();
        Game.SetQuest("prologue", "Uçurumdan Çıkış", "Uçurumdan çıktın. Kuzeyde, ağaçların ardından bir duman yükseliyor. Dumanı takip et.", World.DUNMERE);
        U.Hint("[Shift] koş · [Alt] zıpla · [F10] geliştirici menüsü · Pusuladaki işaret hedefini gösterir");
    }

    // =================================================================== köy
    void Update()
    {
        var p = P;
        if (p == null || p.dead) return;
        C1Tick();
        switch (stage)
        {
            case "surface":
                if (W != null && W.DunmereBuilt && Vector3.Distance(p.transform.position, D(Vector3.zero)) < 70)
                {
                    stage = "village_arrive"; arriveT = 0;
                    var b = N("bram");
                    if (b) { b.wander = 0; b.Say("Hey! Sen! Orada dur!", 3); }
                    Game.SetQuest("prologue", "Uçurumdan Çıkış", "Bir köye vardın. Köylülerle konuş.", D(new Vector3(0, 0, -10)));
                }
                break;
            case "village_arrive":
                var b2 = N("bram");
                arriveT += Time.deltaTime;
                if (b2)
                {
                    float d = Vector3.Distance(b2.transform.position, p.transform.position);
                    if (d > 2.8f && arriveT < 7) b2.WalkTo(p.transform.position, 3.2f);
                    else
                    {
                        if (d > 2.8f) { var fw = p.transform.forward; fw.y = 0; b2.Place(W.Ground(p.transform.position + fw.normalized * 2.4f) + Vector3.up * 0.1f); }
                        b2.target = null;
                        BramTalk();
                    }
                }
                break;
            case "to_hall":
                if (Vector3.Distance(p.transform.position, D(new Vector3(0, 0, 13))) < 5.5f) Judgment();
                break;
            case "escape":
                if (Vector3.Distance(p.transform.position, D(Vector3.zero)) > 170) StartCoroutine(EscapeDoneCo());
                break;
            case "night_sticks":
                UpdateSticks();
                break;
        }
    }

    public void OnTalk(Npc n)
    {
        if (busy) return;
        if ((stage == "surface" || stage == "village_arrive") && W != null && W.InVillage(n))
        {
            var b = N("bram");
            if (n != b && b && n.npcId != "mira") n.Say("Bram! Buraya gel, bir yabancı var!", 2.5f);
            BramTalk();
            return;
        }
        switch (n.npcId)
        {
            case "greta": Greta(n); return;
            case "fenwick": Fenwick(n); return;
            case "mira": if (stage == "free") { MiraTalk(n); return; } break;
            case "rahip": RahipTalk(n); return;
        }
        if (n.npcId.StartsWith("peddler~")) { U.OpenTrade(n); return; }
        StartCoroutine(SmallTalk(n));
    }

    static readonly string[] RUMORS = {
        "Kültepe'de bir günahkâr aranıyormuş, uçurumdan çıkmış diyorlar. Masal işte.",
        "Gece yolda yürüme. Kurtlar bu yıl çok aç.",
        "Batıdaki kuleden geceleri mavi ışıklar görünüyor.",
        "Halden Geçidi, Muhtar Halvik'in sözünü dinlemez. Burada herkes kendi işine bakar.",
        "Haydutlar yol ayrımının doğusunda kamp kurmuş. Muhafızlar korkudan gitmiyor.",
        "Kara Çukur yüz yıldır sessiz değildi. Ama son haftalarda... yer sarsılmaz oldu.",
        "Yol ayrımındaki sunakta dua etmeyi unutma. Yaralarını sarar.",
    };

    IEnumerator SmallTalk(Npc n)
    {
        n.faceNode = P.transform;
        n.Say((W ? W.WildTalk(n) : null) ?? RUMORS[UnityEngine.Random.Range(0, RUMORS.Length)], 4);
        Game.UseSkill("speech", 0.2f);
        yield return new WaitForSeconds(4);
        if (n) n.faceNode = null;
    }

    void BramTalk()
    {
        if (stage != "village_arrive" && stage != "surface") return;
        stage = "bram_talk";
        string nm = Game.pname;
        RunDialog(new() {
            { "a", Ask("bram", "Dur orada, yabancı! Seni daha önce hiç görmedim. Üstün başın toz toprak, gözlerin... Alev aşkına, sen nereden geliyorsun?",
                ("Güneydeki ormandan, taşlık bir mağaradan çıktım.", "cave", null), ("Uçurumdan çıktım. Kara Çukur'dan.", "truth", null), ("Bu seni ilgilendirmez.", "rude", null)) },
            { "rude", Ask("bram", "Bu köyde her yabancı beni ilgilendirir. Elimdeki balta ağaç kesmek için ama başka işlere de yarar. Soruyorum yine: nereden geldin?",
                ("Güneydeki bir mağaradan.", "cave", null), ("Uçurumdan.", "truth", null)) },
            { "cave", Ask("bram", "Güneyde mağara mı? Güneyde mağara yok ki... Orada yalnızca... dikili taşlar var. Ve onların ortasında Kara Çukur.",
                ("Evet. O çukurun ta dibinden geliyorum. Otuz kat aşağıdan.", "truth", null), ("Hatırlamıyorum. Uzun süre baygın kaldım.", "forget", null)) },
            { "forget", Line("bram", "Hatırlamıyor musun? Bana bak... Gözlerinin içinde mor bir ışık dönüyor. Aynı Kara Çukur'un taşlarındaki gibi!", "truth2") },
            { "truth", Line("bram", "Ne... ne dedin sen? Uçurumdan mı? Kimse Uçurumdan geri dönmez! Yüz yıldır tek bir kişi bile!", "truth2") },
            { "truth2", Ask("bram", "Adın ne senin, yabancı?", ($"Adım {nm}.", "name", null), ("Adımın bir önemi yok.", "noname", null)) },
            { "name", Line("bram", $"{nm}... Uçurumdan çıkan {nm}. Marta! Osric! Tilda! Rahip Edwin! Çabuk buraya gelin!") },
            { "noname", Line("bram", "Adı bile olmayan biri, demek. Marta! Osric! Tilda! Rahip Edwin! Çabuk buraya gelin!") },
            { "m", Line("mira", "Baba! Baba, dinle. İçinde... aynı ses var.", "a") },
        }, N("mira") ? "m" : "a", N("bram"), () => StartCoroutine(DebateCo()));
    }

    IEnumerator DebateCo()
    {
        stage = "debate"; busy = true;
        var p = P; p.frozen = true;
        string[] ids = { "marta", "osric", "tilda", "edwin" };
        Vector3 fwd = p.transform.forward;
        int i = 0;
        foreach (var id in ids)
        {
            var n = N(id); if (!n) continue;
            n.wander = 0;
            Vector3 spot = p.transform.position + Quaternion.Euler(0, -69 + i * 46, 0) * fwd * 3.6f;
            n.WalkTo(spot, 3.2f); n.faceNode = p.transform; i++;
        }
        var b = N("bram"); if (b) b.faceNode = p.transform;
        var os = N("osric"); if (os) p.cineLook = os.transform.position + Vector3.up * 1.6f;
        yield return new WaitForSeconds(3);
        foreach (var id in ids) { var n = N(id); if (n && n.target.HasValue && Vector3.Distance(n.transform.position, n.target.Value) > 1) n.Place(W.Ground(n.target.Value)); }
        busy = false;
        RunDialog(new() {
            { "1", Line("marta", "Uçurumdan mı? Saçmalık! Oraya inenlerin kemikleri bile geri gelmedi. Kocamın kemikleri bile...", "2") },
            { "2", Line("osric", "Ama şu teçhizata bak Marta. Bu çelik bizim topraklarda dövülmemiş. Bu kadar ince bir işçiliği ömrümde görmedim.", "3") },
            { "3", Line("tilda", "Gözlerine bakın! O mor ışık... Kara Çukur'un taşlarındaki ışığın aynısı!", "4") },
            { "4", Line("marta", "Belki de bir hayalettir. Uçurum onu bize bir uyarı olarak göndermiştir!", "5") },
            { "5", Ask("edwin", "Susun! Kutsal Tabletler açıktır: \"Uçurumdan dönen, Uçurumu da yanında getirir.\"",
                ("Sakin olun. Kimseye zarar vermek istemiyorum.", "6a", null), ("Uçurumun Kalbi öldü. Onu ben öldürdüm.", "6b", null), ("(Sessiz kal ve dinle.)", "6c", null)) },
            { "6a", Line("edwin", "Zarar vermek istemeyenler kılıç taşımaz, yabancı.", "7") },
            { "6b", Line("osric", "Kalp mi öldü? ...Duydunuz mu? Son haftalarda sarsıntılar kesildi! Kuyunun suyu bile durulmaya başladı!", "6b2") },
            { "6b2", Line("edwin", "Ya da Kalp, kendi elçisini yukarıya gönderecek kadar güçlendi! Bunu hiç düşündün mü, demirci?", "7") },
            { "6c", Line("osric", "Fark etmediniz mi? Son haftalarda yer sarsılmaz oldu. Belki de bu yabancının bununla bir ilgisi vardır.", "7") },
            { "7", Line("tilda", "Sarsıntılar kesildi, evet... ama koyunlarım üç gecedir ahırdan çıkmıyor! Hayvanlar bir şey seziyor!", "8") },
            { "8", Line("marta", "Onu buradan kovalım, hemen! Çocuklarımızı uzak tutalım!", "9") },
            { "9", Line("osric", "Ya doğru söylüyorsa? Ya bize yüz yıllık bir laneti bitirdiğini söylemeye geldiyse?", "10") },
            { "10", Line("bram", "Yeter! Bu karar bizim değil. Onu Muhtar Halvik'e götürelim. Muhtar karar versin.", "11") },
            { "11", Line("edwin", "Evet. Muhtar karar versin. Yabancı, bizimle geleceksin. Kılıcını kınında tut.") },
        }, "1", null, ToHall);
    }

    public void ToHall()
    {
        stage = "to_hall";
        P.cineLook = null;
        HallWalk();
        Game.SetQuest("prologue", "Uçurumdan Çıkış", "Köylülerle birlikte Muhtar Halvik'in konağına git.", D(new Vector3(0, 0, 13)));
    }

    void HallWalk()
    {
        var spots = new Dictionary<string, Vector3> { { "bram", new(-3, 0, 11) }, { "marta", new(3, 0, 10) }, { "osric", new(-5, 0, 9) }, { "tilda", new(5, 0, 8) }, { "edwin", new(1.5f, 0, 15) } };
        foreach (var kv in spots) { var n = N(kv.Key); if (n) { n.faceNode = null; n.WalkTo(W.Ground(D(kv.Value)), 2.2f); } }
        for (int i = 0; i < 5; i++) { var v = N("vil" + i); if (v) { v.wander = 0; v.WalkTo(W.Ground(D(new Vector3(-8 + i * 4, 0, 6 - (i % 2) * 2))), 1.8f); } }
    }

    void Judgment()
    {
        stage = "judgment";
        var p = P;
        var h = N("halvard");
        if (h) { h.WalkTo(W.Ground(D(new Vector3(0, 0, 18.2f))), 1.2f); h.faceNode = p.transform; }
        foreach (var n in W.npcs.Values) if (n && W.InVillage(n)) n.faceNode = p.transform;
        int spch = Game.Skill("speech") + Game.attrs["CHA"] / 5 + (Perks.Has("speech2") ? 15 : 0);
        string nm = Game.pname;
        RunDialog(new() {
            { "1", Ask("halvard", "Demek Bram'ın bahsettiği yabancı sensin. Uçurumdan geldiğini söylüyorlar.",
                ("Doğru. Uçurumun Kalbi'ni öldürdüm ve yüzeye çıktım.", "2", null), ("Ben yalnızca bir yolcuyum. Yiyecek ve dinlenecek bir yer istiyorum.", "2b", null)) },
            { "2b", Line("halvard", "Yolcular Kara Çukur'un taşlarının arasından çıkmaz, evlat. Bram seni oradan gelirken gördü. Yalan, durumunu daha da kötüleştirir.", "3") },
            { "2", Line("halvard", "O şey öldürülemez. Büyükbabam söylerdi, onun büyükbabası da: kapının dibinde bekleyen, öldürülemeyendir. Sen ne söylediğini bilmiyorsun.", "3") },
            { "3", Line("halvard", "Yüz yıl önce Kral Aldren'in büyücüleri o kuyuyu açtı. O günden beri Kültepe, Uçurumun gölgesinde yaşıyor. Oraya inen yüzlerce kişiden tek biri bile geri dönmedi.", "4") },
            { "4", Ask("halvard", "...Ta ki bugüne kadar.",
                ("Belki de artık her şey değişecek. Kalp öldü, laneti bitti.", "5", null),
                ("[Hitabet] Kültepe halkı! Yüz yıllık korkunuz bitti, beni dinleyin!", "5s", () => Game.UseSkill("speech", 2)),
                ("Ne demek istiyorsun?", "5", null)) },
            { "5s", Line("halvard", spch < 45 ? "..." : "Sözlerin... tatlı, yabancı. Bir an için sana inanmak istedim. Halkın yüzünde bir umut gördüm.", "5s2") },
            { "5s2", Line("edwin", "Muhtar! Onun diline kanma! Uçurumun sesi hep tatlı konuşur, Tabletler böyle yazar!", "5") },
            { "5", Line("halvard", "Soyumun bir yemini var, yabancı. Nedenini kimse hatırlamaz, sözlerini hepimiz biliriz: \"Kapıdan çıkanı ateşe ver. Yüzüne bakma. Adını sorma.\" Bugüne kadar o kapıdan kimse çıkmamıştı.", "6") },
            { "6", Line("halvard", $"Kültepe halkı! Ebedî Alev'in huzurunda ilan ediyorum: Bu yabancı, {nm}, GÜNAHKÂRDIR! Bedeni yakılmalı, külleri Kara Çukur'a geri saçılmalıdır!", "7") },
            { "7", Line("marta", "Günahkâr! Günahkâr!", "8", CrowdChant) },
            { "8", Ask("halvard", "Muhafızlar! Yakalayın onu!", ("[Kaç!]", "", null), ("[Kılıcını çek]", "", null)) },
        }, "1", h, Escape);
    }

    void CrowdChant()
    {
        foreach (var id in new[] { "tilda", "edwin", "vil0", "vil1", "vil2", "vil3", "vil4" })
        { var n = N(id); if (n) n.Say(new[] { "Günahkâr!", "Yakın onu!", "Uçurumun elçisi!", "Günahkâr!" }[UnityEngine.Random.Range(0, 4)], 3); }
    }

    void Escape()
    {
        stage = "escape";
        Game.SetFlag("dunmere_hostile");
        W.MakeDunmereHostile();
        Sfx.Play("draw", 0.8f);
        Game.SetQuest("prologue", "Uçurumdan Çıkış", "Kültepe'den kaç! Muhafızlardan uzaklaş ve ormana dal.");
        U.Hint("Muhafızlar güçlü. Koş! [Shift]");
    }

    public IEnumerator EscapeDoneCo()
    {
        if (stage != "escape") yield break;
        stage = "night_load";
        var p = P; p.frozen = true;
        yield return U.FadeCo(1, 1.2f);
        foreach (var e in Enemy.All.ToArray()) if (e.kind == "guard") { e.transform.position = e.home; e.aggro = false; }
        yield return U.CenterLines(new[] { "Ağaçların arasında saatlerce koştun.", "Muhafızların meşaleleri arkanda tek tek söndü...", "...ve karanlık çöktü." }, 3);
        Game.SetTime(21.6f);
        Vector3 dir = p.transform.position - D(Vector3.zero); dir.y = 0; dir.Normalize();
        if (dir == Vector3.zero) dir = Vector3.back;
        Vector3 target = NightSpot(dir);
        W.Prebuild(target, 1);
        p.Teleport(W.Ground(target) + Vector3.up * 0.6f);
        yield return W.WaitReady(target);
        p.Teleport(W.Ground(target) + Vector3.up * 0.3f);
        cp = ("world", p.transform.position, p.yaw);
        Game.hp = Mathf.Max(Game.hp, Game.hpMax * 0.5f);
        p.dead = false;
        Sfx.Ambient("amb_night", "amb_wind");
        U.Fade(0, 2.5f);
        p.frozen = false;
        stage = "night_sticks"; wolvesSent = false; Save.Auto();
        U.Subtitle("", "Ormanda kayboldun. Soğuk kemiklerine işliyor. Bir ateş yakman gerek.", 5);
        Game.SetQuest("prologue", "Uçurumdan Çıkış", "Kamp ateşi için kuru dal topla (0/3).");
        ScatterSticks();
    }

    void ScatterSticks()
    {
        sticks.Clear(); var c = P.transform.position;
        for (int i = 0; i < 6; i++) { float a = UnityEngine.Random.value * Mathf.PI * 2, r = UnityEngine.Random.Range(6f, 18f); AddStick(W.Ground(c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r))); }
    }

    // en yakın mekâna (haydut kampı, harabe, kasaba...) uzaklık
    public float PlaceDist(Vector3 c) { float b = 1e9f; foreach (var po in W.pois.Values) b = Mathf.Min(b, Vector2.Distance(new Vector2(c.x, c.z), new Vector2(po.pos.x, po.pos.z)) + (World.Wild(po) ? 60 : 0)); return b; }   // küçük yerler yalnız 50 m ister

    // gece kampı: kaçış yönünde, bütün mekânlardan uzak, kuru ve düz bir yer; bulunmazsa yön genişler
    public const float CAMP_CLEAR = 110;
    public Vector3 NightSpot(Vector3 dir)
    {
        Vector3 best = D(Vector3.zero) + dir * 260; float bestS = 1e9f;
        for (int i = 0; i < 600 && !(i >= 120 && bestS < 50 && i % 120 == 0); i++)
        {
            float wide = i < 120 ? 50 : i < 240 ? 100 : 180; var c = D(Vector3.zero) + Quaternion.Euler(0, UnityEngine.Random.Range(-wide, wide), 0) * dir * UnityEngine.Random.Range(230f, 330f);
            if (PlaceDist(c) < CAMP_CLEAR) continue;
            float h0 = W.Height(c.x, c.z), sl = 0;
            for (int k = 0; k < 8; k++) { var o = Quaternion.Euler(0, k * 45, 0) * Vector3.forward * (k % 2 == 0 ? 6 : 14); sl += Mathf.Abs(W.Height(c.x + o.x, c.z + o.z) - h0); }
            if (h0 < World.WATER_Y + 2) sl += 50;
            if (sl < bestS) { bestS = sl; best = c; }
        }
        return best;
    }

    // 0.4.0 ve öncesi: gece kampı haydut kampına kurulmuş olabilir; o kayıtlar güvenli bir yere taşınır
    IEnumerator RescueCampCo()
    {
        var p = P; p.frozen = true; p.invuln = true; U.SetBlack(1); var dir = p.transform.position - D(Vector3.zero); dir.y = 0; var t = NightSpot(dir.sqrMagnitude > 1 ? dir.normalized : Vector3.back);
        foreach (var e in Enemy.All.ToArray()) if (e.alwaysAggro && e.kind == "wolf") Destroy(e.gameObject);
        W.Prebuild(t, 1); p.Teleport(W.Ground(t) + Vector3.up * 0.6f); yield return W.WaitReady(t); p.Teleport(W.Ground(t) + Vector3.up * 0.3f); foreach (var e in Enemy.All) e.aggro = false;
        cp = ("world", p.transform.position, p.yaw); Game.hp = Mathf.Max(Game.hp, Game.hpMax * 0.5f); foreach (var s in sticks) if (s) Destroy(s.gameObject);
        if (stage == "night_sticks") ScatterSticks(); else { if (fireProp) Destroy(fireProp.gameObject); var fp = W.Ground(t + p.transform.forward * 2.2f); MakeFire(fp); Game.SetQuest("prologue", "Uçurumdan Çıkış", "Dalları yığdın. Ateşi yak.", fp); }
        U.Fade(0, 1.5f); p.frozen = false; p.invuln = M.HasArg("god"); Save.Auto();
    }

    void AddStick(Vector3 sp)
    {
        var pr = Prop.Pickup(W.transform, sp, "stick");
        Gfx.PointLight(pr.transform, Vector3.up * 0.4f, new Color(0.7f, 0.8f, 1f), 0.6f, 2.5f);
        sticks.Add(pr);
    }

    // ------------------------------------------------------------------ kayıt
    public void Capture(SaveData d)
    {
        d.stage = stage; d.gearTaken = gearTaken; d.wolvesSent = wolvesSent;
        d.cpLevel = cp.level; d.cpPos = cp.pos; d.cpYaw = cp.yaw;
        if (stage == "night_sticks") foreach (var s in sticks) if (s) d.sticks.Add(s.transform.position);
        if (fireProp) { d.hasFire = true; d.firePos = fireProp.transform.position; d.fireLit = fireProp.used; }
        foreach (var e in Enemy.All) if (e.kind == "wolf" && e.alwaysAggro && !e.dead) d.wolves.Add(new WolfSave { pos = e.transform.position, hp = e.hp, mult = e.levelMult });
    }

    // dünya kurulduktan sonra çağrılır
    public void Restore(SaveData d)
    {
        stage = d.stage; gearTaken = d.gearTaken; wolvesSent = d.wolvesSent; cp = (d.cpLevel, d.cpPos, d.cpYaw);
        sticks.Clear();
        foreach (var s in d.sticks) AddStick(s);
        if (d.hasFire) { MakeFire(d.firePos); if (d.fireLit) { fireProp.used = true; FireBurning(); } }
        foreach (var w in d.wolves) { var e = Enemy.Spawn("wolf", w.pos + Vector3.up * 0.2f, W.transform, w.mult); e.hp = w.hp; e.alwaysAggro = true; e.leash = 200; }
        if (stage == "to_hall") HallWalk();
        if (stage == "free") W.freeRoam = true;
        if (stage == "free" && cp.level == "world" && Vector3.Distance(cp.pos, W.pois["camp"].pos) < 60) { var v = cp.pos - D(Vector3.zero); v.y = 0; cp.pos = W.Ground(NightSpot(v.normalized)) + Vector3.up * 0.3f; Debug.Log($"[test] yeniden dogma tasindi mekan={PlaceDist(cp.pos):F0}"); }
        if ((stage == "night_sticks" || stage == "camp") && Mathf.Min(PlaceDist(d.pos), PlaceDist(d.cpPos)) < 60) StartCoroutine(RescueCampCo());
        if (d.levelName == "dungeon") Sfx.Ambient("amb_cave"); else Sfx.Ambient(Game.IsNight() ? "amb_night" : "amb_forest", "amb_wind");
    }

    public void TestBed(Vector3 at) { MakeFire(at); FireBurning(); }
    void MakeFire(Vector3 fp)
    {
        fireProp = Prop.Make(W.transform, fp, new Vector3(1.6f, 1, 1.6f), "use", "[E] Ateşi yak", LightFire);
        W.Campfire(fireProp.transform, false);
    }

    // yanan ateş + yatak
    Prop FireBurning()
    {
        W.Campfire(fireProp.transform, true);
        var fp = fireProp.transform.position;
        var bed = Prop.Make(W.transform, W.Ground(fp + new Vector3(2.1f, 0, 0.8f)), new Vector3(1.2f, 0.7f, 2.3f), "use", "[E] Uyu (sabaha kadar)", () => StartCoroutine(SleepCampCo()));
        bed.once = false;
        foreach (var (n, x, y, z, yw, w, c) in new[] { ("pelt", 0f, 0.02f, 0f, 12f, 1.75f, new Color(0.62f, 0.5f, 0.4f)), ("pelt", 0.03f, 0.09f, -0.35f, 188f, 1.35f, new Color(0.45f, 0.38f, 0.36f)) }) { var pe = Ext.Make(n, bed.transform, new Vector3(x, y, z), yw, 0, c); var bs = Ext.Size(n).size; pe.transform.localScale = new Vector3(w * 0.72f / bs.x, 1.6f, w * 1.25f / bs.z); } var pil = Ext.Make("sack_2", bed.transform, new Vector3(0, 0.02f, 0.92f), 84, 0.26f, new Color(0.7f, 0.62f, 0.52f), 0, "tavern");
        return bed;
    }

    void UpdateSticks()
    {
        int n = Game.Count("stick");
        var p = P;
        Vector3? best = null; float bd = 1e9f;
        foreach (var s in sticks) if (s) { float d = Vector3.Distance(s.transform.position, p.transform.position); if (d < bd) { bd = d; best = s.transform.position; } }
        string curT = $"Kamp ateşi için kuru dal topla ({Mathf.Min(n, 3)}/3).";
        if (Game.Objective() != curT) Game.SetQuest("prologue", "Uçurumdan Çıkış", curT, best);
        else if (best.HasValue) Game.quests["prologue"].target = best;
        if (n >= 2 && !wolvesSent)
        {
            wolvesSent = true;
            U.Subtitle("", "Uzaktan bir uluma... sonra bir tane daha. Yakındalar.", 4);
            Sfx.Play("howl", 1f, 0.9f);
            for (int i = 0; i < 2; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2;
                var e = Enemy.Spawn("wolf", W.Ground(p.transform.position + new Vector3(Mathf.Cos(a) * 30, 0, Mathf.Sin(a) * 30)) + Vector3.up * 0.5f, W.transform, 0.8f);
                e.alwaysAggro = true; e.leash = 200;
            }
        }
        if (n >= 3)
        {
            stage = "camp";
            Game.RemoveItem("stick", n);
            foreach (var s in sticks) if (s) Destroy(s.gameObject);
            var fp = W.Ground(p.transform.position + p.transform.forward * 2.2f);
            MakeFire(fp);
            Game.SetQuest("prologue", "Uçurumdan Çıkış", "Dalları yığdın. Ateşi yak.", fp);
        }
    }

    void LightFire()
    {
        Sfx.Play("cast", 0.6f);
        var bed = FireBurning();
        Game.SetQuest("prologue", "Uçurumdan Çıkış", "Ateş çatırdıyor. Biraz dinlen.", bed.transform.position);
        U.Subtitle("", "Alevlerin sıcaklığı yüzüne vuruyor. Uçurumda unuttuğun bir his.", 4);
    }

    public IEnumerator SleepCampCo()
    {
        if (stage != "camp") yield break;
        foreach (var e in Enemy.All)
            if (e.aggro && Vector3.Distance(e.transform.position, P.transform.position) < 30) { Game.Msg("Yakında düşmanlar varken uyuyamazsın."); yield break; }
        stage = "title";
        var p = P; p.frozen = true;
        yield return U.FadeCo(1, 2);
        Sfx.Play("whisper", 0.8f);
        yield return U.CenterLines(new[] { "Karanlıkta dev bir göz açılıyor.", "Çevresinde, kıpırdamadan duran dokuz gölge.", "\"Senin orada olmaman gerekiyordu.\"" }, 3);
        Game.SetTime(6.4f);
        Game.hp = Game.hpMax; Game.mp = Game.mpMax; Game.sp = Game.spMax;
        cp = ("world", p.transform.position, p.yaw);
        Game.SetQuest("prologue", "Uçurumdan Çıkış", "Uçurumdan çıktın, Kültepe'den kaçtın ve geceyi atlattın.", null, true);
        p.yaw = 90; p.pitch = -7;
        Sfx.Ambient("amb_forest", "amb_wind");
        U.Fade(0, 3);
        yield return new WaitForSeconds(1.5f);
        Sfx.Play("sting", 1, 1);
        yield return U.TitleCard();
        p.frozen = false;
        stage = "free"; Save.Auto();
        W.freeRoam = true;
        Game.SetQuest("main", "Yabancı", "Uçurum nasıl açıldı? Sen oraya nasıl girdin? Ve kapı nasıl kapanır? Kültepe artık sana kapalı. Gece duyduğun muhafız konuşmalarına göre doğudaki Halden Geçidi, Muhtar'ın sözünün geçmediği bir yer. Oraya git.", World.VARNHOLD);
        U.Hint(Pad.On ? "Artık özgürsün. [Tab] eşyalar, beceriler, günlük ve harita" : "Artık özgürsün. [Tab] Menü · [I] Eşyalar · [J] Günlük · [M] Harita · [L] Beceriler");
    }

    // =================================================================== Varnhold
    void Greta(Npc n)
    {
        if (F("c1_tower") && F("c1_rahip") && F("c1_mira") && !F("c1_raid")) { C1Leads(); StartCoroutine(ThreeHandsCo()); return; }
        Game.SetFlag("c1_gate");
        bool told = F("c1_leads");
        var opts = new List<(string, string, Action)>();
        opts.Add(told ? ("Münzevi hakkında başka ne biliyorsun?", "abyss2", null) : ("Uçurum hakkında ne biliyorsun?", "abyss", null));
        if (told) opts.Add(("Kara Rahip ve çocuk hakkında?", "izler", null));
        opts.Add(("Bir oda istiyorum. (10 altın)", "room", null));
        opts.Add(("Yiyecek bir şey. (3 altın)", "food", null));
        opts.Add(("Son zamanlarda neler oluyor?", "rumor", null));
        opts.Add(("Hoşça kal.", "", null));
        string[] rum = { "Kültepe'nin muhtarı bir 'günahkâr' için ödül koymuş. Uçurumdan çıkmış diyorlar. Sen bir şey duydun mu?",
            "Haydutlar yol ayrımının doğusunda. Kara Rahip denen biri onlara altın dağıtıyormuş.",
            "Gümüş Tepe'nin ötesindeki Taçsız Şehir'e kimse gitmez artık. Kral Aldren'in sarayı oradaydı." };
        RunDialog(new() {
            { "a", new DNode { who = "greta", text = "Yorgun Ejder'e hoş geldin, yolcu. Yüzün yorgun, ellerin titriyor. Ne istersin?", opts = opts } },
            { "abyss", Line("greta", "Kara Çukur'u mu? Hıh. Herkes ondan korkar, kimse hakkında bir şey bilmez. Ama batıdaki eski Gözcü Kulesi'nde bir münzevi yaşardı. Ömrünü Uçurumu çalışmaya adamıştı.", "abyss_b") },
            { "abyss_b", Line("greta", "Bir aydır kimse onu görmedi. Avcılar kulede ölülerin dolaştığını söylüyor. Gidersen... kılıcını keskin tut.", "abyss_c") },
            { "abyss_c", Line("greta", "Bir de yol ayrımındaki haydutlar var. Kara cübbeli biri onlara altın veriyor. Aradığı kişinin tarifini duydum: sana benziyor.", "abyss_d") },
            { "abyss_d", Line("greta", "Ha, ahırımda da bir çocuk saklanıyor, onu görmedim sanıyor. Uykusunda konuşuyor. Dün gece... senin geleceğini söyledi.", "", C1Leads) },
            { "izler", Line("greta", "Kara Rahip kampta, yol ayrımının doğusunda. Çocuk ahırda; arabanın yanına bak, samanların arasına. Ürkütme.") },
            { "abyss2", Line("greta", "Adı Theron'du sanırım. Gümüş Tepe'nin ötesinden gelmişti. Hep Kral Aldren'den, 'o hikâye tutmuyor' der dururdu. Bana sorarsan biraz kaçıktı.") },
            { "room", Line("greta", "Yukarıdaki oda senin. Temiz çarşaf, sıcak su.", "", () => StartCoroutine(InnSleepCo())) },
            { "food", Line("greta", "Taze çavdar ekmeği. Fırından yeni çıktı.", "", BuyFood) },
            { "rumor", Line("greta", rum[UnityEngine.Random.Range(0, rum.Length)]) },
        }, "a", n);
    }

    void BuyFood()
    {
        if (Game.gold >= 3) { Game.gold -= 3; Game.AddItem("bread"); Sfx.Play("coins"); }
        else Game.Msg("Yeterli altının yok.");
    }

    IEnumerator InnSleepCo()
    {
        if (Game.gold < 10) { Game.Msg("Yeterli altının yok."); yield break; }
        Game.gold -= 10; Sfx.Play("coins");
        yield return null;
        var p = P; p.frozen = true;
        yield return U.FadeCo(1, 1);
        Game.Advance(8 * 60);
        Game.hp = Game.hpMax; Game.mp = Game.mpMax; Game.sp = Game.spMax;
        cp = ("world", p.transform.position, p.yaw);
        Game.Msg("8 saat uyudun. Dinlendin."); Save.Auto();
        yield return new WaitForSeconds(0.6f);
        U.Fade(0, 1);
        p.frozen = false;
        Game.Changed_();
    }

    void Fenwick(Npc n)
    {
        bool diary = F("c1_tower") && Game.Count("note_hermit") > 0;
        RunDialog(new() {
            { "a", Ask("fenwick", "Fenwick'in tezgâhı! Kılıç, yay, iksir... ve evet, kemik tozu da alırım, sorma nedenini. Ne lazım?",
                ("Ticaret yapalım.", "", () => U.OpenTrade(n)), ("Uçurum kristali alır mısın?", "crystal", null), diary ? ("Bu günlüğe ne verirsin?", "gunluk", null) : ("Burada ne satılmaz?", "satilmaz", null), ("Hoşça kal.", "", null)) },
            { "satilmaz", Line("fenwick", "Çan. Üç kez teklif verdim. Saat kaç olursa olsun dokuz kez çalan bir çan, düşünsene! Rahip 'hep böyleydi' diyor, başka bir şey demiyor.", "a") },
            { "gunluk", Ask("fenwick", "Theron'un el yazısı mı bu? Altmış altın. Şimdi. Soru da sormam.", ("Anlaştık.", "", () => { Game.RemoveItem("note_hermit"); Game.gold += 60; Game.SetFlag("c1_journal_sold"); Sfx.Play("coins"); Game.Changed_(); }), ("Vazgeçtim.", "a", null)) },
            { "crystal", Line("fenwick", "Mor taşlar mı? Ah... onlar için iyi para veririm. Nereden bulduğunu sormam. Ama kimseye gösterme; Kültepeliler görürse seni ateşe atarlar.", "a") },
        }, "a", n);
    }

    // =================================================================== not / düşman / ölüm
    public void OnNoteRead(string id)
    {
        if (id == "note_hermit") TowerNote();
        else if (id == "note_bandit") Game.SetFlag("bandit_note");
    }

    public void OnDeath() => StartCoroutine(DeathCo());
    IEnumerator DeathCo() { yield return new WaitForSeconds(2.5f); U.DeathScreen(true); }

    public void Respawn() => StartCoroutine(RespawnCo());
    IEnumerator RespawnCo()
    {
        U.DeathScreen(false);
        var p = P;
        if (stage == "escape") { p.dead = false; Game.hp = Game.hpMax * 0.4f; yield return EscapeDoneCo(); yield break; }
        yield return U.FadeCo(1, 0.5f);
        if (cp.level != M.levelName) { M.LoadLevel(cp.level); p = P; }
        p.dead = false;
        p.Teleport(cp.pos, cp.yaw);
        p.pitch = 0;
        p.head.localPosition = new Vector3(0, 1.62f * Data.RACES[Game.race].h, 0);
        Game.hp = Game.hpMax; Game.sp = Game.spMax;
        int lost = (int)(Game.gold * 0.1f);
        Game.gold -= lost;
        foreach (var e in Enemy.All.ToArray()) { if (e.alwaysAggro && e.kind == "wolf") Destroy(e.gameObject); else e.aggro = false; }
        Game.Changed_();
        U.Fade(0, 1.5f);
        M.UpdateCursor();
        U.Subtitle("", "Uçurum seni bir kez daha geri itti. Ölüm bile seni kabul etmiyor." + (lost > 0 ? $" ({lost} altın kaybettin)" : ""), 5);
    }

    // =================================================================== diyalog motoru
    public void RunDialog(Dictionary<string, DNode> nodes, string start, Npc npc, Action onEnd = null)
    {
        if (busy) return;
        busy = true;
        dlg = nodes; dlgNpc = npc; dlgEnd = onEnd;
        P.frozen = true;
        if (npc) { npc.faceNode = P.transform; npc.target = null; }
        Show(start);
    }

    void Show(string id)
    {
        if (string.IsNullOrEmpty(id) || !dlg.ContainsKey(id)) { Finish(); return; }
        var nd = dlg[id];
        cur = nd;
        nd.enter?.Invoke();
        string nm = "";
        if (nd.who != "")
        {
            var n = N(nd.who);
            if (n)
            {
                nm = n.npcName;
                P.cineLook = n.transform.position + Vector3.up * n.height * 0.92f;
                n.Gesture = 1; n.HideBubble();
            }
            else if (NAMES.TryGetValue(nd.who, out var fixedName)) nm = fixedName;
            else if (dlgNpc) nm = dlgNpc.npcName;
        }
        var opts = new List<string>();
        if (nd.opts != null) foreach (var o in nd.opts) opts.Add(o.t);
        U.ShowDialog(nm, nd.text, opts, OnChoice);
    }

    void OnChoice(int idx)
    {
        Sfx.Play("ui");
        var nd = cur;
        if (nd.opts != null)
        {
            var o = nd.opts[Mathf.Clamp(idx, 0, nd.opts.Count - 1)];
            o.act?.Invoke();
            Show(o.go);
        }
        else Show(nd.next);
    }

    void Finish()
    {
        U.HideDialog();
        busy = false;
        P.cineLook = null;
        P.frozen = U.AnyMenuOpen();
        if (dlgNpc) dlgNpc.faceNode = null;
        dlgNpc = null;
        var e = dlgEnd; dlgEnd = null;
        e?.Invoke();
        M.UpdateCursor();
    }
}
