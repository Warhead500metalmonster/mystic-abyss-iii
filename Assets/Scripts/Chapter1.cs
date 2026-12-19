using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Bölüm I: Yabancı. Halden Geçidi, Kuledeki Ölüler, Kara Rahip'in Altını, Sesi Duyan Çocuk, Üç El, İlk Gedik.
// Kalıcı durum yalnızca Game.flags (c1_*) içindedir; kayıtla birlikte gelir.
public partial class Story
{
    static readonly Dictionary<string, string> NAMES = new() { { "isolde", "Isolde" }, { "kael", "Kael" }, { "maren", "Maren Varenne" }, { "rahip", "Kara Rahip" }, { "mira", "Mira" }, { "elci", "Kül Elçisi" } };
    static readonly Vector3 STABLE = new(-30.5f, 0, -8.2f), GRETA = new(0, 0, 7);
    static bool F(string k) => Game.Flag(k);
    static Vector3 T(Vector3 l) => World.VARNHOLD + l;

    Transform rift;
    readonly List<Enemy> riftFoes = new();
    Prop riftSeal;
    float corr, isoT = 70, whisperT, lastD;
    int lastHour = -1;
    bool c1busy, fieldSet;
    Vector3 field;

    // testlerin okuduğu durum
    public float Corrosion => corr;
    public IReadOnlyList<Enemy> RiftFoes => riftFoes;
    public Prop RiftSeal => riftSeal;

    void IsoSay(string t, float d = 5)
    {
        if (!F("c1_isolde")) return;
        U.Subtitle("Isolde", t, d);
        Sfx.Play("whisper", 1.15f, 0.35f);
    }

    static string Any(params string[] a) => a[UnityEngine.Random.Range(0, a.Length)];

    // =================================================================== dünya kurulurken eklenenler
    public void C1Town(Transform root)
    {
        if (F("c1_mira_koy") || F("c1_mira_maren")) return;
        bool inn = F("c1_mira_greta");
        W.MakeNpc(root, "mira", "Mira", "mini/character-female-b", inn ? new Vector3(2.2f, 0, 8.4f) : STABLE, inn ? 1.5f : 0).height = 1.28f;
    }

    public void C1Camp(Transform root)
    {
        if (!F("c1_rahip")) W.MakeNpc(root, "rahip", "Kara Rahip", "mini/character-rahip", new Vector3(5.2f, 0, 5.4f), 0);
    }

    // kırık ayna: çerçeve, kara cam, çatlaklar
    public void C1Tower(Transform root)
    {
        var f = new GameObject("Ayna").transform;
        f.SetParent(root, false);
        f.position = W.Ground(root.position + new Vector3(13.5f, 0, 2));
        f.rotation = Quaternion.Euler(0, -90, 0);
        var wood = Gfx.DM("planks", new Color(0.5f, 0.38f, 0.3f));
        foreach (var s in new[] { -1, 1 }) Gfx.Box(f, new Vector3(0.14f, 2.3f, 0.14f), new Vector3(s * 0.62f, 1.15f, 0), wood);
        Gfx.Box(f, new Vector3(1.4f, 0.16f, 0.16f), new Vector3(0, 2.3f, 0), wood);
        Gfx.Box(f, new Vector3(1.4f, 0.14f, 0.3f), new Vector3(0, 0.12f, 0), wood);
        Gfx.Box(f, new Vector3(1.12f, 2.1f, 0.03f), new Vector3(0, 1.2f, 0), new Color(0.09f, 0.08f, 0.14f), default, 0.25f);
        foreach (var (x, y, l, a) in new[] { (0.05f, 1.5f, 0.9f, 35f), (-0.12f, 1.35f, 0.7f, -50f), (0.2f, 1.2f, 0.6f, 80f), (-0.05f, 1.7f, 0.5f, 100f) })
            Gfx.Box(f, new Vector3(l, 0.014f, 0.005f), new Vector3(x, y, 0.02f), new Color(0.6f, 0.6f, 0.75f), new Vector3(0, 0, a), 0.5f);
        HaloFx.Make(f, new Vector3(0, 1.3f, 0.1f), new Color(0.5f, 0.35f, 1f), 2.4f, 0.16f);
        Prop.Make(root, f.position, new Vector3(1.8f, 2.4f, 1.8f), "use", "[E] Kırık aynaya bak", () => Mirror(f)).once = false;
    }

    // =================================================================== her kare
    void C1Tick()
    {
        if (stage != "free" || W == null || busy || c1busy) return;
        var pp = P.transform.position;
        var gate = N("vguard0");
        if (gate && !F("c1_gate") && Game.quests.ContainsKey("main") && Vector3.Distance(pp, gate.transform.position) < 6.5f) { GateTalk(gate); return; }
        Bell(pp);
        IsoldeTalks();
        Rift(pp);
    }

    // kasaba çanı: saat kaç olursa olsun dokuz kez çalar
    void Bell(Vector3 pp)
    {
        int h = (int)Game.Hour;
        bool turned = lastHour >= 0 && h != lastHour;
        lastHour = h;
        if (turned && Vector3.Distance(pp, World.VARNHOLD) < 130) StartCoroutine(BellCo(h));
    }

    IEnumerator BellCo(int h)
    {
        for (int i = 0; i < 9; i++) { Sfx.PlayAt("bell", W.Ground(T(new Vector3(24, 0, 18))) + Vector3.up * 12); yield return new WaitForSeconds(2.2f); }
        if (F("c1_bell")) yield break;
        Game.SetFlag("c1_bell");
        if (F("c1_isolde")) IsoSay($"Saat {h}. Çan dokuz kez çaldı. Saymayı mı bilmiyorlar, yoksa biri onlara bir şey mi söylüyor?", 6);
        else U.Subtitle("", $"Saat {h}. Ama çan dokuz kez çaldı.", 5);
    }

    static readonly string[] ISO_DAY = {
        "Güneş. Ne kadar gürültülü olduğunu unutmuşum.", "Yürüyüşün benimkine benziyor. Daha sakarı.", "Bir elma yesen de tadını hatırlasam.",
        "Bana bakma, sen nereye gidersen oraya geliyorum.", "Bu insanlar birinin onları izlediğini sanıyor. İzleyen yok. Ben de baktım.", "Arkana bak. Şaka. ...Ya da bakma." };
    static readonly string[] ISO_NIGHT = {
        "Karanlıktan korkma. Karanlık en azından yalan söylemiyor.", "Uyumayacak mısın? İstersen senin yerine ben uyurum.", "Yıldızlar yerinde duruyor. Bir tek onlar.", "Duyuyor musun? Hayır mı? İyi. Duymamaya devam et." };

    void IsoldeTalks()
    {
        if (!F("c1_isolde")) return;
        isoT -= Time.deltaTime;
        if (isoT > 0) return;
        isoT = UnityEngine.Random.Range(150f, 260f);
        if (!Cfg.On("iso")) return;
        foreach (var e in Enemy.All) if (!e.dead && e.aggro) { isoT = 20; return; }
        IsoSay(Any(Game.IsNight() ? ISO_NIGHT : ISO_DAY));
    }

    // =================================================================== 1. Nehrin Öte Yakası
    void GateTalk(Npc g)
    {
        Game.SetFlag("c1_gate");
        RunDialog(new() {
            { "a", Ask("vguard0", "Dur. Halden Geçidi'ne giren herkes adını söyler. Kültepe'den haber geldi: uçurumdan çıkan biri aranıyormuş. Başına iki yüz altın koymuşlar. Adın ne?",
                ($"{Game.pname}.", "dogru", () => Game.SetFlag("c1_known")),
                ("Tomas. Kuzeyden, yün tüccarıyım.", "yalan", () => { Game.SetFlag("c1_lied"); Game.UseSkill("speech", 3); }),
                ("(15 altın uzat) Adımın bir önemi var mı?", Game.gold >= 15 ? "rusvet" : "yok", null)) },
            { "dogru", Line("vguard0", "...Dürüstsün. Ya da aptal. Kültepe'nin ödülü Kültepe'nin derdi; burada kimseyi yakmayız. Ama adını ben duyduysam başkaları da duyar. Geç.") },
            { "yalan", Line("vguard0", "Yün tüccarı. Yünsüz. ...Bugün yorgunum, Tomas. Geç, ama hana uğra; Greta yabancıları sever.") },
            { "rusvet", Line("vguard0", "Bak sen, birden hiçbir şey hatırlamaz oldum. Han içeride, tabelası ejderhalı. Greta'ya sor, her şeyi bilir.", "", () => { Game.gold -= 15; Game.SetFlag("c1_bribe"); Sfx.Play("coins"); Game.Changed_(); }) },
            { "yok", Line("vguard0", "Kesen benimkinden boş. Geç hadi, acıdım. Hana uğra, Greta'ya sor.") },
        }, "a", g, () =>
        {
            if (!F("c1_leads")) Game.SetQuest("main", "Yabancı", "Halden Geçidi'ne vardın. Yorgun Ejder hanındaki Greta'yla konuş.", T(GRETA));
            Save.Auto();
        });
    }

    // Greta'nın verdiği üç iz; sırası serbest
    void C1Leads()
    {
        if (F("c1_leads")) return;
        Game.SetFlag("c1_leads"); Game.SetFlag("greta_tower");
        Sfx.Play("quest");
        Game.SetQuest("main", "Yabancı", "Greta üç iz verdi: kuledeki münzevi, haydutlara altın dağıtan Kara Rahip ve ahırda saklanan çocuk. Üçüne de bak, sonra Greta'ya dön.");
        if (!F("c1_tower")) Game.SetQuest("q_kule", "Kuledeki Ölüler", "Münzevi Theron ömrünü Uçurum'a adamıştı. Bir aydır haber yok. Batıdaki Gözcü Kulesi'ne git.", World.TOWER);
        if (!F("c1_rahip")) Game.SetQuest("q_rahip", "Kara Rahip'in Altını", "Biri haydutlara 'uçurumdan çıkanı bize getirin' diye altın veriyor. Yol ayrımının doğusundaki kampa git.", World.CAMP);
        if (!F("c1_mira")) Game.SetQuest("q_mira", "Sesi Duyan Çocuk", "Hanın ahırında, araba ile samanların arasında bir çocuk saklanıyor. Uykusunda konuşuyormuş.", T(STABLE));
        C1LeadDone();
    }

    void C1LeadDone()
    {
        if (F("c1_leads") && F("c1_tower") && F("c1_rahip") && F("c1_mira") && !F("c1_raid"))
            Game.SetQuest("main", "Yabancı", "Üç izin de sonuna geldin. Halden Geçidi'ne dön ve Greta'yla konuş.", T(GRETA));
        Save.Auto();
    }

    void Finished(string flag, string how, string id, string title, string log)
    {
        Game.SetFlag(flag);
        if (how != "") Game.SetFlag(flag + "_" + how);
        Sfx.Play("quest");
        Game.SetQuest(id, title, log, null, true);
        C1LeadDone();
    }

    // =================================================================== 2. Kuledeki Ölüler
    void TowerNote()
    {
        if (!F("c1_tower")) Finished("c1_tower", "", "q_kule", "Kuledeki Ölüler", "Theron ölmüş. Günlüğüne göre Kral Aldren hikâyesi bir yalan; kapıyı çok daha eski bir halk yapmış: Sereth.");
    }

    void Mirror(Transform frame)
    {
        if (busy || c1busy) return;
        if (F("c1_isolde")) U.Subtitle("Isolde", Any("Yine mi? Saçların hâlâ kötü.", "Aynaya ihtiyacın yok artık. Ben buradayım.", "Ben bir şey görmüyorum. Sen?"), 4);
        else StartCoroutine(MirrorCo(frame));
    }

    IEnumerator MirrorCo(Transform frame)
    {
        c1busy = true;
        P.frozen = true; P.cineLook = frame.position + Vector3.up * 1.45f;
        Sfx.Play("ghost", 0.8f, 0.9f);
        U.Subtitle("", "Aynada kendini arıyorsun. Cam kararıyor. Yansımanın yerinde başka biri duruyor.", 4.5f);
        yield return new WaitForSeconds(1.8f);
        yield return U.FadeCo(1, 0.6f);
        P.Teleport(W.Ground(frame.position + frame.forward * 2.9f) + Vector3.up * 0.1f, frame.eulerAngles.y + 180);
        P.pitch = 0;
        var at = W.Ground(frame.position + frame.forward * 0.6f);
        var n = Npc.Spawn(W.transform, "isolde", "Isolde", "mini/character-female-isolde", at + Vector3.up * 0.05f, 0);
        n.height = 1.66f; n.talkable = false; n.faceNode = P.transform; n.transform.rotation = frame.rotation;
        W.npcs["isolde"] = n;
        P.cineLook = at + Vector3.up * 1.45f;
        var l = Gfx.PointLight(n.transform, new Vector3(0, 1.7f, 0.5f), new Color(0.6f, 0.4f, 1f), 3.2f, 6, false, 1.2f);
        yield return new WaitForSeconds(0.3f);
        Sfx.Play("whisper");
        yield return U.FadeCo(0, 0.7f);
        yield return new WaitForSeconds(0.6f);
        c1busy = false;
        RunDialog(new() {
            { "a", Ask("isolde", "...Beni görüyorsun.", ("Sen kimsin?", "kim", null), ("Bu benim yansımam değil.", "degil", null), ("(Elini uzat.)", "cam", null)) },
            { "degil", Line("isolde", "Değil. Seninki daha yorgun olurdu.", "kim") },
            { "cam", Line("isolde", "Soğuk, değil mi? Ben de öyle hatırlıyorum.", "kim") },
            { "kim", Ask("isolde", "Adım Isolde. Gerisini sorma, sevmem.", ("Neredesin? Camın içinde mi?", "nere", null), ("Öldün mü?", "oldu", null)) },
            { "nere", Line("isolde", "Cam mı? Hayır. Cam yalnızca dürüst bir yüzey. Ben senin içindeyim. Uçurum'dan beri. Kira ödemiyorum, baştan söyleyeyim.", "son") },
            { "oldu", Line("isolde", "Keşke. Son hatırladığım bir kapı. Sonra uzun bir karanlık. Sonra sen, gürültüyle nefes alarak.", "son") },
            { "son", Ask("isolde", "Merak etme, seni incitmem. Yalnızca konuşurum. Çoğunlukla.", ("Ne istiyorsun?", "ne", null), ("Kafamdan çık.", "cik", null)) },
            { "ne", Line("isolde", "Sessizlik. Gerçek olanından. ...Neyse, boş ver. Yürü hadi, burası toz kokuyor.") },
            { "cik", Line("isolde", "Yolu bilsem ilk ben çıkardım. Yürü hadi, burası toz kokuyor.") },
        }, "a", n, () => StartCoroutine(IsoldeGone(n, l)));
    }

    IEnumerator IsoldeGone(Npc n, Light l)
    {
        Game.SetFlag("c1_isolde");
        Sfx.Play("ghost", 1.1f, 0.8f);
        float i0 = l.intensity;
        for (float t = 0; t < 1 && n; t += Time.deltaTime / 0.7f)
        {
            l.intensity = i0 * (1 - t);
            n.transform.localScale = new Vector3(1 - t * 0.96f, 1 + t * 0.12f, 1 - t * 0.96f);
            yield return null;
        }
        Remove("isolde");
        Game.Msg("Isolde artık seninle.");
        Save.Auto();
    }

    void Remove(string id)
    {
        var n = N(id);
        W.npcs.Remove(id);
        if (n) Destroy(n.gameObject);
    }

    IEnumerator WalkOff(string id)
    {
        yield return new WaitForSeconds(1.2f);
        var n = N(id);
        if (!n) yield break;
        n.talkable = false; n.faceNode = null;
        var away = n.transform.position - P.transform.position; away.y = 0;
        n.WalkTo(n.transform.position + away.normalized * 30, 3);
        yield return new WaitForSeconds(9);
        Remove(id);
    }

    // =================================================================== 3. Kara Rahip'in Altını
    void RahipTalk(Npc n)
    {
        const string Q = "Kara Rahip'in Altını";
        foreach (var e in Enemy.All)
            if (!e.dead && e.kind == "bandit" && Vector3.Distance(e.transform.position, n.transform.position) < 28) { n.Say("Önce köpekler, Dönen. Sonra konuşuruz.", 3); return; }
        bool fight = false;
        RunDialog(new() {
            { "a", Ask("rahip", "(Diz çöküyor. Elleri kül içinde.) Dönen... Aşağıdan bilincinle döndün. Yüzyıllardır yazılı olan sensin.", ("Kalk. Kimsin sen?", "kim", null), ("Adamlarına beni niye arattın?", "niye", null), ("[Kılıcını çek] Yeter.", "kes", null)) },
            { "kim", Line("rahip", "Kül Antlaşması'nın bir elçisi. Adımı verdim, geri almadım. Doğuda, külün hiç durmadığı ovada bir ailemiz var. Aç gelen doyar, kovulan yatar.", "niye") },
            { "niye", Ask("rahip", "Kilise seni yakmak için arıyor. İmparatorluk daha kötüsü için. Haydutlar ucuzdu ve hızlıydı. Seni incitmesinler diye iki kat ödedim.", ("Seni dinliyorum.", "dinle", null), ("Ben kimsenin Dönen'i değilim. Git.", "kov", null), ("[Kılıcını çek] Beni sattın.", "kes", null)) },
            { "dinle", Line("rahip", "Kapının altında bir şey uyanıyor ve sen onu duyuyorsun, değil mi? Morwen Ana sana anlatır. Vakti gelince Halden'de olacağım. ...Teşekkür ederim. Konuştuğun için.", "", () => Finished("c1_rahip", "dinle", "q_rahip", Q, "Kara Rahip seni Dönen sanıyor: Uçurum'dan bilinciyle geri gelen ilk insan. Kül Antlaşması seni bekliyor.")) },
            { "kov", Line("rahip", "Dönen 'git' dedi. Gideceğim. Bunu da yazacağız.", "", () => Finished("c1_rahip", "kov", "q_rahip", Q, "Kara Rahip'i kovdun. Sözünü kutsal bir emir gibi kabul etti.")) },
            { "kes", Line("rahip", "Dönen böyle istiyorsa... Ama beden korkak, bilirsin. Kendiliğinden savaşır.", "", () => fight = true) },
        }, "a", n, () =>
        {
            if (fight)
            {
                var at = n.transform.position;
                Remove("rahip");
                Enemy.Spawn("rahip", at, W.transform, 1).alwaysAggro = true;
                return;
            }
            IsoSay(F("c1_rahip_kov") ? "Söylediğin kelimeyi yazdılar bile. Bundan sonra dikkatli konuş." : "Mutlu insanlar. En korkuncu onlardır.");
            StartCoroutine(WalkOff("rahip"));
        });
    }

    public void OnEnemyKilled(Enemy e)
    {
        if (e.kind != "rahip" || F("c1_rahip")) return;
        Finished("c1_rahip", "oldu", "q_rahip", "Kara Rahip'in Altını", "Kara Rahip öldü. Son nefesinde sana teşekkür etti.");
        IsoSay("Sana teşekkür etti. Bunu bir süre unutamayacaksın.");
    }

    // =================================================================== 4. Sesi Duyan Çocuk
    void MiraTalk(Npc n)
    {
        const string Q = "Sesi Duyan Çocuk";
        if (F("c1_mira")) { n.Say(Any("Greta bana çorba verdi. İçinde havuç vardı.", "Ses bu gece sustu. Sen buradayken hep susuyor.", "Kadın bana el salladı. Senin arkandaki."), 4); return; }
        RunDialog(new() {
            { "a", Line("mira", "Vurma! Ben... seni biliyorum. Köydeydin. Babam Bram seni götürdü. Özür dilerim, seni ilk ben duydum.", "b") },
            { "b", Ask("mira", "İçinde bir ses var. Bende de var. Geceleri hep aynı şeyi söylüyor: \"Senin orada olmaman gerekiyordu.\"", ("...Bunu nereden biliyorsun?", "c", null), ("Bu cümleyi ben de rüyamda duydum.", "c", null)) },
            { "c", Line("mira", "Bilmiyorum. Sen çıktığın gece başladı. Babama söyledim, beni Rahip Edwin'e götürmek istedi. Ben de kaçtım. Beni geri mi götüreceksin?", "d") },
            { "d", Ask("mira", "Buradaki at beni seviyor. Kalabilir miyim?", ("Babana dönmelisin. Seni özlemiştir.", "koy", null), ("Greta sana bakar. Burada kal.", "greta", null), ("Maren diye bir bilgin varmış. O seni anlar.", "maren", null)) },
            { "koy", Line("mira", "...Peki. Ama Rahip Edwin'e söyleme. Süt arabasıyla dönerim.", "", () => Finished("c1_mira", "koy", "q_mira", Q, "Mira'yı Kültepe'ye, babası Bram'ın yanına gönderdin.")) },
            { "greta", Line("mira", "Gerçekten mi? Bulaşık yıkayabilirim! Sen de gel bazen. Sen gelince ses susuyor.", "", () => Finished("c1_mira", "greta", "q_mira", Q, "Mira'yı hancı Greta'ya emanet ettin.")) },
            { "maren", Line("mira", "Bilgin mi? Kitapları var mı? ...Olur. Ama beni görmeye geleceksin, söz ver.", "", () => Finished("c1_mira", "maren", "q_mira", Q, "Mira'yı Meclis bilgini Maren Varenne'e yolladın.")) },
        }, "a", n, () =>
        {
            IsoSay("Bu çocuk beni görüyor. Bana el salladı. ...Ben de ona salladım.");
            if (!F("c1_mira_greta")) { StartCoroutine(WalkOff("mira")); return; }
            n.home = W.Ground(T(new Vector3(2.2f, 0, 8.4f))); n.wander = 1.5f;
            n.WalkTo(n.home, 2.6f);
        });
    }

    // =================================================================== 5. Üç El
    IEnumerator ThreeHandsCo()
    {
        if (c1busy) yield break;
        c1busy = true; P.frozen = true;
        yield return U.FadeCo(1, 0.8f);
        var root = N("greta").transform.parent;
        P.Teleport(W.Ground(T(new Vector3(0, 0, 4.2f))) + Vector3.up * 0.3f, 180); P.pitch = 0;
        bool killed = F("c1_rahip_oldu");
        var maren = W.MakeNpc(root, "maren", "Maren Varenne", "mini/character-female-maren", new Vector3(-3.2f, 0, 0.6f), 0);
        var elci = W.MakeNpc(root, "elci", killed ? "Kül Elçisi" : "Kara Rahip", "mini/character-rahip", new Vector3(3.2f, 0, 0.6f), 0);
        var kael = W.MakeNpc(root, "kael", "Kael", "mini/character-male-kael", new Vector3(0.6f, 0, -5.5f), 0, "sword");
        var men = new List<Npc>();
        for (int i = 0; i < 4; i++) men.Add(W.MakeNpc(root, "imp" + i, "İmparatorluk Askeri", "mini/character-knight", new Vector3(-4.5f + i * 3, 0, -8 - i % 2), 0, "sword", true));
        foreach (var n in new List<Npc>(men) { maren, elci, kael }) { n.talkable = false; n.faceNode = P.transform; }
        yield return new WaitForSeconds(0.6f);
        yield return U.FadeCo(0, 0.8f);
        c1busy = false;
        string plea = killed ? "Kardeşimi öldürdün, Dönen. Adını yazdık ve seni affettik. Gel."
            : F("c1_rahip_kov") ? "Bana 'git' dedin, gittim. Ama onlar gitmedi. Şimdi gel, Dönen." : "Vakti geldi, Dönen. Külün yolu açık. Ailen bekliyor.";
        RunDialog(new() {
            { "a", Line("maren", "Beni tanımıyorsun. Maren Varenne, Meclis'ten. Uçurum'un taşlarındaki yazıyı okuyabilen birkaç kişiden biriyim. Seni almaya geliyorlar. Buradan hemen gitmeliyiz.", "b") },
            { "b", Line("elci", plea, "c") },
            { "c", Line("kael", "Kimse bir yere gitmiyor. İmparator adına.", "d") },
            { "d", Ask("kael", "...Sen. Demek gerçekten sensin.", ("Beni tanıyor musun?", "e", null), ("Yolumdan çekil.", "e", null)) },
            { "e", Line("kael", "Tanıyordum. Adını senden almadan önce. Hatırlamıyorsun, değil mi? ...Elbette hatırlamıyorsun.", "f") },
            { "f", Ask("maren", "Kılıcı titriyor. Karar ver, şimdi!", ("Maren'le git.", "maren", () => Game.SetFlag("c1_hami_maren")), ("Kül Elçisi'yle git.", "kul", () => Game.SetFlag("c1_hami_kul")), ("Kimseye güvenme. Tek başına kaç.", "yalniz", () => Game.SetFlag("c1_hami_yok"))) },
            { "maren", Line("maren", "Gözlerini kapa, sonra batı kapısına koş! Tarlaların ardındaki yanık değirmende buluşuruz.", "k") },
            { "kul", Line("elci", "Kül gözlerini yakacak, kızma. Batı kapısından çık, tarlalara koş. Ardındaki değirmende bekleyen var.", "k") },
            { "yalniz", Line("kael", "Hep böyle yapardın. Tek başına.", "k") },
            { "k", Line("kael", "Canlı istiyorum onu! CANLI!") },
        }, "a", null, () => StartCoroutine(RaidCo(maren, elci, kael, men)));
    }

    IEnumerator RaidCo(Npc maren, Npc elci, Npc kael, List<Npc> men)
    {
        Game.SetFlag("c1_raid");
        Game.SetQuest("main", "Yabancı", "İmparatorluk baskın yaptı. Batı kapısından çık ve tarlalara ulaş.", Field());
        U.Hint("Dövüşebilir ya da koşabilirsin. [Shift]");
        int helped = F("c1_hami_yok") ? 0 : 2;   // hami seçtiysen iki askeri o oyalar
        if (helped > 0)
        {
            Sfx.Play("cast"); P.Shake(0.5f);
            var fl = Gfx.PointLight(W.transform, kael.transform.position + Vector3.up * 2, F("c1_hami_maren") ? new Color(0.5f, 0.7f, 1f) : new Color(1, 0.5f, 0.3f), 10, 18, false, 2);
            Destroy(fl.gameObject, 0.5f);
        }
        for (int i = 0; i < men.Count; i++)
        {
            var at = men[i].transform.position;
            Remove(men[i].npcId);
            if (i < helped) continue;
            var e = Enemy.Spawn("imperial", at + Vector3.up * 0.1f, W.transform, 1);
            e.alwaysAggro = true; e.leash = 160;
        }
        foreach (var n in new[] { maren, elci }) { n.faceNode = null; n.WalkTo(n.transform.position + new Vector3(-30, 0, n == maren ? 8 : -8), 5); }
        cp = ("world", P.transform.position, 270);
        yield return new WaitForSeconds(7);
        foreach (var id in new[] { "maren", "elci", "kael" }) Remove(id);
        IsoSay("O genç... Kael. Sana bakarken ağlayacak gibiydi. Fark ettin mi?");
        Save.Auto();
    }

    // =================================================================== 6. İlk Gedik
    // kasabanın batısındaki en düz yer; ilk istendiğinde tarla orada kurulur
    public Vector3 Field()
    {
        if (fieldSet) return field;
        float best = 1e9f;
        for (int i = 0; i < 60; i++)
        {
            var c = World.VARNHOLD + Quaternion.Euler(0, 250 + i % 10 * 5, 0) * Vector3.forward * (120 + i / 10 * 9);
            float h = W.Height(c.x, c.z), s = h < World.WATER_Y + 2 ? 60 : 0;
            for (int k = 0; k < 8; k++) { var o = Quaternion.Euler(0, k * 45, 0) * Vector3.forward * (k % 2 == 0 ? 7 : 15); s += Mathf.Abs(W.Height(c.x + o.x, c.z + o.z) - h); }
            if (s < best) { best = s; field = c; }
        }
        field = W.Ground(field); fieldSet = true;
        var root = new GameObject("Tarla").transform; root.SetParent(W.transform, false); root.position = field;
        W.Crops(root, field + new Vector3(-11, 0, 0)); W.Crops(root, field + new Vector3(11, 0, 0));
        return field;
    }

    static readonly string[] WHISPERS = { "...geri dön...", "...seni görüyoruz...", "...bu düşünce senin değil...", "...her adım seni biraz daha unutuyor...", "...çok yaklaştın...", "...nefesini sayıyoruz..." };

    void Rift(Vector3 pp)
    {
        if (!F("c1_raid") || F("c1_done")) return;
        var f = Field();
        float d = Vector3.Distance(pp, f), before = lastD, dt = Time.deltaTime;
        lastD = d;
        if (!rift) { if (d < 34) StartCoroutine(RiftOpenCo(f)); return; }
        // Korozyon yalnızca Gediğin çevresinde işler
        corr = Mathf.Clamp(corr + (d < 16 ? 3.2f * (1.3f - d / 16) : -9) * dt, 0, 100);
        U.Corrosion(corr / 100);
        if (corr > 25 && (whisperT -= dt) <= 0)
        {
            whisperT = UnityEngine.Random.Range(6f, 11f);
            Sfx.Play("whisper", UnityEngine.Random.Range(0.8f, 1.1f), 0.5f, UnityEngine.Random.Range(-0.8f, 0.8f));
            U.Subtitle("", Any(WHISPERS), 3);
        }
        if (corr > 75 && Game.hp > 8) Game.hp -= 3 * dt;
        // yürüyerek uzaklaşmak çiftçileri bırakmaktır; ölüp kasabada uyanmak (ani sıçrama) değildir
        if (d > 90 && before <= 90 && before > 80) { StartCoroutine(C1End(false)); return; }
        if (!riftSeal && riftFoes.Count > 3 && riftFoes.TrueForAll(e => !e || e.dead))
        {
            Game.SetQuest("main", "Yabancı", "Yaratıklar durdu ama Gedik hâlâ açık. Elini uzat ve kapat.", f);
            riftSeal = Prop.Make(W.transform, f, new Vector3(3.4f, 4, 3.4f), "use", "[E] Elini Gediğe uzat", () => StartCoroutine(C1End(true)));
        }
    }

    void RiftFoe(string kind, Vector3 at)
    {
        var e = Enemy.Spawn(kind, W.Ground(at) + Vector3.up * 0.4f, W.transform, 1);
        e.alwaysAggro = true;
        riftFoes.Add(e);
    }

    // dikey mor çatlak, çevresinde kristaller, yukarı süzülen hüzme
    Transform MakeRift(Vector3 f)
    {
        var root = new GameObject("Gedik").transform;
        root.SetParent(W.transform, false); root.position = f;
        var rng = new System.Random(9);
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f * Mathf.PI * 2, r = 1.5f + (float)rng.NextDouble() * 1.6f, h = 0.7f + (float)rng.NextDouble() * 1.9f;
            Gfx.Box(root, new Vector3(0.28f, h, 0.28f), new Vector3(Mathf.Cos(a) * r, h * 0.4f, Mathf.Sin(a) * r), new Color(0.5f, 0.2f, 0.8f), new Vector3(Mathf.Sin(a) * 24, i * 40, -Mathf.Cos(a) * 24), 0.8f);
        }
        for (int i = 0; i < 6; i++)
            Gfx.Box(root, new Vector3(0.16f - i * 0.012f, 0.95f, 0.16f - i * 0.012f), new Vector3(Mathf.Sin(i * 2.1f) * 0.2f, 0.45f + i * 0.72f, 0), new Color(0.95f, 0.4f, 1f), new Vector3(0, 45, Mathf.Cos(i * 2.7f) * 26), 1.1f);
        var l = Gfx.PointLight(root, Vector3.up * 2.2f, new Color(0.75f, 0.25f, 1f), 5.5f, 22, false, 0.5f);
        HaloFx.Make(root, Vector3.up * 2, new Color(1f, 0.35f, 0.9f), 5.5f, 0.35f, l);
        HaloFx.Shaft(root, Vector3.up * 0.2f, new Vector3(1.5f, 26, 0), 2.6f, 5, new Color(0.35f, 0.12f, 0.5f));
        Sfx.Loop3D(root.gameObject, "rift", 34);
        return root;
    }

    IEnumerator RiftOpenCo(Vector3 f)
    {
        rift = MakeRift(f);
        riftFoes.Clear(); corr = 0;
        P.Shake(1.4f); Sfx.Play("rift_open", 0.7f); Sfx.Play("stone_door", 0.6f);
        P.cineLook = f + Vector3.up * 2;
        for (int i = 0; i < 2; i++)
        {
            var n = W.MakeNpc(W.transform, "ciftci" + i, i == 0 ? "Çiftçi Anselm" : "Çiftçi Ruta", i == 0 ? "mini/character-male-a" : "mini/character-female-c", Vector3.zero, 0);
            n.Place(W.Ground(f + new Vector3(-5 + i * 3, 0, 8 + i)) + Vector3.up * 0.1f);
            n.talkable = false; n.faceNode = rift;
        }
        Game.SetQuest("main", "Yabancı", "Tarlanın ortasında bir Gedik açıldı. Çiftçiler tam yanında. Onları kurtar ya da yoluna devam et.", f);
        yield return null;
        N("ciftci0")?.Say("Yer... yer açıldı! Yardım edin!", 4);
        yield return new WaitForSeconds(1.4f);
        P.cineLook = null;
        RiftFoe("crawler", f + new Vector3(3, 0, 1)); RiftFoe("crawler", f + new Vector3(-3, 0, 2)); RiftFoe("skeleton", f + new Vector3(1, 0, -3));
        yield return new WaitForSeconds(3);
        IsoSay("Aşağısı buraya sızıyor. Kalp sustuğu için... Bunu biz yaptık, değil mi?");
        yield return new WaitForSeconds(5);
        if (!rift) yield break;
        P.Shake(0.5f); Sfx.Play("rift_open", 0.85f, 0.6f);
        RiftFoe("crawler", f + new Vector3(0, 0, 3)); RiftFoe("skeleton", f + new Vector3(-2, 0, -2));
    }

    IEnumerator C1End(bool closed)
    {
        if (F("c1_done")) yield break;
        Game.SetFlag("c1_done"); Game.SetFlag(closed ? "c1_sealed" : "c1_left");
        c1busy = true;
        var root = rift; rift = null;
        if (riftSeal) Destroy(riftSeal.gameObject);
        P.invuln = true;
        if (closed)
        {
            P.frozen = true; P.cineLook = root.position + Vector3.up * 2;
            Sfx.Play("rift_close", 0.8f); P.Shake(1);
            for (float t = 0; t < 1; t += Time.deltaTime / 1.6f) { root.localScale = new Vector3(1 - t * 0.97f, 1 + t * 0.5f, 1 - t * 0.97f); corr *= 0.97f; U.Corrosion(corr / 100); yield return null; }
            Destroy(root.gameObject);
            Game.gold += 60; Sfx.Play("coins"); Game.Changed_();
            var a = N("ciftci0");
            if (a) { P.cineLook = a.transform.position + Vector3.up * 1.6f; a.Say("Elinle... elinle kapattın. Sen onların anlattığı şey değilsin. Al, bu bütün birikimimiz.", 5); }
            yield return new WaitForSeconds(5.2f);
            IsoSay("Kapanırken canını yaktı, biliyorum. Benimkini de.", 4);
            yield return new WaitForSeconds(3.5f);
        }
        else
        {
            U.Subtitle("", "Arkanda bir çığlık yükseldi ve kesildi. Gedik kendi kendine kapandı.", 5);
            foreach (var e in riftFoes) if (e && !e.dead) Destroy(e.gameObject);
            Destroy(root.gameObject);
            yield return new WaitForSeconds(5);
            IsoSay("Dönüp bakmadın. Ben baktım.");
            yield return new WaitForSeconds(3);
        }
        P.cineLook = null; P.frozen = true;
        yield return U.FadeCo(1, 1.2f);
        corr = 0; U.Corrosion(0);
        Remove("ciftci0"); Remove("ciftci1");
        yield return U.CenterLines(new[] { "BÖLÜM I  ·  YABANCI", closed ? "Halden Geçidi o gece senin adını konuştu." : "Halden Geçidi o gece iki kişi eksildi.",
            F("c1_hami_maren") ? "Ve değirmende bir bilgin seni bekliyordu." : F("c1_hami_kul") ? "Ve değirmende külden bir işaret seni bekliyordu." : "Ve değirmende seni kimse beklemiyordu." }, 3.4f);
        cp = ("world", P.transform.position, P.yaw);
        Game.SetQuest("main", "Yabancı", (closed ? "İlk Gediği kapattın. " : "İlk Gediği geride bıraktın. ") + "Uçurum'un Kalbi'ni öldürmenin bir bedeli var ve bu yalnızca başlangıç. (Bölüm II yakında)", null, true);
        Game.SetFlag("demo_end");
        U.Fade(0, 1.5f);
        P.frozen = false; P.invuln = M.HasArg("god"); c1busy = false;
        Save.Auto();
        yield return new WaitForSeconds(1.5f);
        U.DemoEnd();
    }
}
