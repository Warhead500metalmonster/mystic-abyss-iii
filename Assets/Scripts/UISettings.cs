using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ayarlar ekranı: beş sekme. Her satır Cfg'deki bir değere bağlıdır ve hemen uygulanır.
public partial class UI
{
    string setTab = "gorsel", capture = "";
    Text captureLbl;
    float setScroll = 1;

    static readonly string[] YN = { "Kapalı", "Açık" };

    public void OpenSettings(bool fromMenu) => OpenSettings(fromMenu, setTab);

    public void OpenSettings(bool fromMenu, string tab)
    {
        if (tab != setTab) setScroll = 1;
        setTab = tab; capture = "";
        Open("settings", !fromMenu);
        if (fromMenu) Backdrop(0.62f); else Time.timeScale = 0;
        var v = CenterPanel(new Vector2(960, 640));
        Title(v, "AYARLAR");
        var tabs = Row(v, 38); tabs.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
        foreach (var (id, nm) in new[] { ("gorsel", "Görüntü"), ("grafik", "Grafik"), ("ses", "Ses"), ("kontrol", "Kontroller"), ("oyun", "Oynanış") })
        {
            var b = Btn(tabs, nm, () => OpenSettings(fromMenu, id), 19, 38);
            b.name = "NavTab"; if (id == tab) Lit(b);
        }
        var body = Node(v, "Body"); body.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
        var list = Scroll(body, out var sr); Fill((RectTransform)list.parent);
        list.GetComponent<VerticalLayoutGroup>().spacing = 5; list.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 16, 6, 6);
        void Re() { setScroll = sr.verticalNormalizedPosition; OpenSettings(fromMenu, tab); }
        switch (tab)
        {
            case "gorsel": SetDisplay(list, Re); break;
            case "grafik": SetGraphics(list, Re); break;
            case "ses":
                Slide(list, "Ana ses", "master", 0, 1, Pct); Slide(list, "Efektler", "vol", 0, 1, Pct); Slide(list, "Müzik", "mus", 0, 1, Pct); Slide(list, "Ortam (rüzgâr, orman, mağara)", "amb", 0, 1.5f, Pct);
                Pick(list, "Oyun arka plandayken", "mute", new[] { "Ses açık", "Sesi kıs" }, null, "Başka pencereye geçince");
                ResetBtn(list, Re, "master", "vol", "mus", "amb", "mute"); break;
            case "kontrol": SetControls(list, Re); break;
            case "oyun":
                Pick(list, "Zorluk", "diff", new[] { "Kolay", "Normal", "Zor", "Uçurum" }, null, "Aldığın ve verdiğin hasarı değiştirir; istediğin an değiştir");
                Pick(list, "Gün hızı", "dayspd", new[] { "Durgun", "Normal", "Hızlı" }, new[] { 0.5f, 1, 2 });
                Head(list, "EKRAN");
                Pick(list, "Arayüz", "hud", new[] { "Gizli", "Göster" }); Pick(list, "Pusula", "compass", YN); Pick(list, "Görev hedefi", "obj", new[] { "Değişince", "Sürekli" }); Pick(list, "Nişangâh", "cross", YN); Pick(list, "İpuçları", "hints", YN); Pick(list, "Hasar sayıları", "dmgn", YN);
                Head(list, "KONUŞMA VE KAMERA");
                Pick(list, "Altyazılar", "subs", YN); Pick(list, "Isolde'nin yol sohbetleri", "iso", YN, null, "Hikâye konuşmaları her zaman duyulur");
                Slide(list, "Ekran sarsıntısı", "shake", 0, 1.5f, Pct); Slide(list, "Yürürken baş sallanması", "bob", 0, 1.5f, Pct);
                ResetBtn(list, Re, "diff", "dayspd", "hud", "compass", "obj", "cross", "hints", "dmgn", "subs", "iso", "shake", "bob"); break;
        }
        Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = setScroll;
        Btn(v, "Geri", () => { capture = ""; PlayerPrefs.Save(); if (fromMenu) ShowMainMenu(); else OpenPause(); }, 20, 40);
    }

    static string Pct(float x) => $"%{Mathf.RoundToInt(x * 100)}";

    void SetDisplay(RectTransform list, Action re)
    {
        Pick(list, "Pencere", "mode", new[] { "Tam ekran", "Kenarlıksız", "Pencere" }, null, null, Cfg.ApplyWindow);
        var res = new List<(int w, int h)> { (0, 0) };
        foreach (var r in Screen.resolutions) if (r.height >= 600 && !res.Contains((r.width, r.height))) res.Add((r.width, r.height));
        int cur = Mathf.Max(0, res.IndexOf(((int)Cfg.Get("resW"), (int)Cfg.Get("resH"))));
        var names = new string[res.Count]; for (int i = 0; i < names.Length; i++) names[i] = i == 0 ? "Otomatik" : $"{res[i].w} × {res[i].h}";
        Cycle(list, "Çözünürlük", names, cur, i => { Cfg.Set("resW", res[i].w, false); Cfg.Set("resH", res[i].h, false); Cfg.ApplyWindow(); });
        Pick(list, "Dikey eşitleme (VSync)", "vsync", YN, null, "Yırtılmayı önler, FPS'i ekranın hızına sabitler");
        Pick(list, "FPS sınırı", "cap", new[] { "30", "60", "90", "120", "144", "240", "Sınırsız" }, new[] { 30f, 60, 90, 120, 144, 240, 0 }, "VSync kapalıyken çalışır");
        Pick(list, "FPS sayacı", "fpsc", YN);
        Head(list, "GÖRÜNÜM");
        Slide(list, "Görüş açısı (FOV)", "fov", 55, 105, x => $"{x:F0}°", 1); Slide(list, "Parlaklık", "bright", 0.6f, 1.6f, Pct); Slide(list, "Karşıtlık", "contrast", 0.7f, 1.4f, Pct);
        Pick(list, "Arayüz boyutu", "uiscale", new[] { "Küçük", "Normal", "Büyük", "Çok büyük" }, new[] { 0.85f, 1, 1.12f, 1.25f }, null, () => re());
        ResetBtn(list, re, "vsync", "cap", "fpsc", "fov", "bright", "contrast", "uiscale");
    }

    void SetGraphics(RectTransform list, Action re)
    {
        int p = Cfg.CurrentPreset();
        Cycle(list, "Hazır düzey", p < 0 ? new[] { "Düşük", "Orta", "Yüksek", "Ultra", "Özel" } : new[] { "Düşük", "Orta", "Yüksek", "Ultra" }, p < 0 ? 4 : p, i => { if (i < 4) Cfg.Preset(i); re(); });
        Head(list, "ÇÖZÜNÜRLÜK VE ÖLÇEKLEME");
        bool fsr = Cfg.On("fsr");
        Pick(list, "AMD FSR 1", "fsr", new[] { "Kapalı", "Performans", "Dengeli", "Kalite", "Ultra kalite" }, null, "Düşük çözünürlükte çizip yumuşak büyütür; iri pikseller kaybolur", () => re());
        if (fsr) Slide(list, "FSR keskinliği", "sharp", 0, 1, Pct);
        else Pick(list, "Piksel boyutu", "lines", new[] { "Çok iri (240)", "Normal (360)", "İnce (540)", "Çok ince (720)", "Tam" }, new[] { 240f, 360, 540, 720, 4320 }, "PS1 görünümünün iriliği");
        Head(list, "IŞIK VE HAVA");
        Slide(list, "Parıltı (bloom)", "bloom", 0, 1.5f, Pct); Slide(list, "Güneş ışınları", "rays", 0, 1.5f, Pct); Slide(list, "Işık haleleri", "halo", 0, 1.5f, Pct);
        Pick(list, "Hacimsel sis ve ışık huzmeleri", "vfog", new[] { "Kapalı", "Düşük", "Orta", "Yüksek" }); Pick(list, "Hacimsel bulutlar", "vcloud", new[] { "Kapalı", "Düşük", "Orta", "Yüksek" }); Pick(list, "Atmosfer saçılımı", "scat", YN); Slide(list, "Film tonu (ACES)", "aces", 0, 1, Pct);
        Pick(list, "Yer sisi", "mist", YN); Pick(list, "Bulut gölgeleri", "clouds", YN); Slide(list, "Uçuşan közler ve tozlar", "motes", 0, 1, Pct); Pick(list, "Işık kalitesi", "lights", new[] { "Düşük (4 ışık)", "Yüksek (8 ışık)" });
        Head(list, "DÜNYA");
        Pick(list, "Işın izleme (seken ışık)", "rt", new[] { "Kapalı", "Düşük", "Orta", "Yüksek" }); Pick(list, "Güneş gölgeleri", "shadow", new[] { "Kapalı", "Düşük", "Orta", "Yüksek" }); Pick(list, "Meşale gölgeleri", "lshadow", new[] { "Kapalı", "1 ışık", "2 ışık", "4 ışık" }, new[] { 0f, 1, 2, 4 }); Pick(list, "Köşe karartması (AO)", "ao", YN); Slide(list, "Köşe karartması gücü", "aos", 0, 1.4f, Pct);
        Pick(list, "Yer ve duvar kabartması", "disp", YN, null, "Taşların arası gerçekten içeri çöker"); Pick(list, "Yüksek poligonlu modeller", "poly", YN, null, "Yeni yüklenen karakterlerde geçerli olur"); Slide(list, "Yüzey yansıması (PBR)", "pbr", 0, 1.5f, Pct); Slide(list, "Göl dalgaları", "waves", 0, 1.5f, Pct); Slide(list, "Rüzgâr", "wind", 0, 1.5f, Pct);
        Pick(list, "Görüş uzaklığı", "view", new[] { "Çok yakın", "Yakın", "Normal", "Uzak", "Çok uzak" }, new[] { 2f, 3, 4, 5, 6 });
        Slide(list, "Çimen yoğunluğu", "grass", 0, 1, Pct, 0.05f); Slide(list, "Çimen uzaklığı", "grassd", 30, 120, x => $"{x:F0} m", 2); Slide(list, "3B ağaç uzaklığı", "tree", 20, 120, x => $"{x:F0} m", 5);
        Head(list, "RETRO");
        Slide(list, "Retro ekran filtresi", "retro", 0, 1, Pct); Pick(list, "PS1 titremesi", "jitter", YN, null, "Köşelerin ızgaraya oturması");
        ResetBtn(list, re, "lines", "fsr", "sharp", "bloom", "rays", "halo", "mist", "clouds", "motes", "lights", "shadow", "lshadow", "ao", "rt", "view", "grass", "grassd", "tree", "retro", "jitter", "aces", "pbr", "disp", "wind", "waves", "scat", "vcloud", "vfog", "aos", "poly");
    }

    void SetControls(RectTransform list, Action re)
    {
        Slide(list, "Fare hassasiyeti", "sens", 0.02f, 0.4f, x => $"{x * 100:F0}", 0.005f); Pick(list, "Dikey bakışı ters çevir", "inv", YN); Pick(list, "Fare yumuşatma", "smooth", YN);
        Pick(list, "Koşma", "trun", new[] { "Basılı tut", "Aç / kapat" }); Pick(list, "Eğilme", "hcrouch", new[] { "Aç / kapat", "Basılı tut" });
        if (Pad.On) { PadKeys(); Keys(); } else { Keys(); PadKeys(); }
        ResetBtn(list, re, "sens", "inv", "smooth", "trun", "hcrouch", "psens", "pdead", "rumble");
        void Keys()
        {
        Head(list, "TUŞLAR"); Label(list, "Değiştirmek için tuşa tıkla, sonra yeni tuşa bas. Vazgeçmek için Esc.", 15, DIM);
        foreach (var (id, nm, _) in Cfg.ACTIONS)
        {
            var aid = id; var r = SetRow(list, nm, null); Text lbl = null;
            var b = Btn(r, Cfg.KeyName(id), () => { if (captureLbl) captureLbl.text = Cfg.KeyName(capture); capture = aid; captureLbl = lbl; captF = Time.frameCount; lbl.text = "Klavyede bir tuşa bas..."; }, 18, 32);
            lbl = BtnText(b); var le = b.GetComponent<LayoutElement>(); le.preferredWidth = 250; le.flexibleWidth = 0;
        }
        Btn(list, "Tuşları varsayılana döndür", () => { Cfg.ResetKeys(); re(); }, 17, 34);
        }
        void PadKeys()
        {
        Head(list, "GAMEPAD"); Slide(list, "Kamera hızı", "psens", 0.3f, 2.5f, x => $"{x * 100:F0}", 0.05f); Slide(list, "Çubuk ölü bölgesi", "pdead", 0.05f, 0.4f, Pct); Pick(list, "Titreşim", "rumble", YN);
        foreach (var (id, nm, _) in Pad.ACTIONS)
        {
            var aid = id; var r = SetRow(list, nm, null); Text lbl = null; var b = Btn(r, Pad.Ico(id) + "   " + Pad.Name(id), () => { capture = "pad:" + aid; captureLbl = lbl; lbl.text = "Gamepad'de bir tuşa bas..."; captF = Time.frameCount; }, 18, 32);
            lbl = BtnText(b); var le = b.GetComponent<LayoutElement>(); le.preferredWidth = 250; le.flexibleWidth = 0;
        }
        Btn(list, "Gamepad tuşlarını varsayılana döndür", () => { Cfg.ResetPad(); re(); }, 17, 34);
        }
    }

    // tuş yakalama sürerken diğer kısayollar çalışmaz
    int captF; void ReOpen() { var sr = menuLayer.GetComponentInChildren<ScrollRect>(); if (sr) setScroll = sr.verticalNormalizedPosition; OpenSettings(Main.I.state != "play", "kontrol"); Sfx.Play("ui"); }
    bool CaptureKey()
    {
        if (capture == "") return false; var kbd = Keyboard.current;
        if (capture.StartsWith("pad:"))
        {
            var pb = captF == Time.frameCount ? Pad.B.None : Pad.AnyPressed(); bool esc = kbd != null && kbd.escapeKey.wasPressedThisFrame || Pad.Hit(Pad.B.Start); if (pb == Pad.B.None && !esc) return true; if (!esc) Cfg.BindPad(capture[4..], pb); capture = ""; ReOpen(); return true;
        }
        if (captF != Time.frameCount && Pad.AnyPressed() != Pad.B.None) { capture = ""; ReOpen(); return true; } if (kbd == null) return true;
        foreach (var k in kbd.allKeys)
        {
            if (k == null || !k.wasPressedThisFrame) continue;
            if (k.keyCode != Key.Escape) Cfg.Bind(capture, k.keyCode);
            capture = ""; ReOpen();
            return true;
        }
        return true;
    }

    // ------------------------------------------------------------------ satırlar
    static void Head(RectTransform list, string t) { var x = Label(list, t, 17, EMBER); x.alignment = TextAnchor.LowerLeft; x.GetComponent<LayoutElement>().minHeight = 34; }

    static RectTransform SetRow(RectTransform list, string name, string tip)
    {
        var r = Row(list, 36); var h = r.GetComponent<HorizontalLayoutGroup>(); h.childAlignment = TextAnchor.MiddleLeft; h.padding = new RectOffset(10, 6, 2, 2);
        var bg = r.gameObject.AddComponent<Image>(); bg.color = new Color(1, 1, 1, 0.03f);
        var t = Txt(r, tip == null ? name : $"{name}\n<size=13><color=#8f8f8d>{tip}</color></size>", 18, INK, null, TextAnchor.MiddleLeft);
        t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        return r;
    }

    void Slide(RectTransform list, string name, string key, float min, float max, Func<float, string> fmt, float step = 0.01f)
    {
        var r = SetRow(list, name, null);
        var box = Node(r, "Box"); var le = box.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 300; le.minHeight = 22;
        var val = Txt(r, fmt(Cfg.Get(key)), 17, GOLD, null, TextAnchor.MiddleRight); val.gameObject.AddComponent<LayoutElement>().preferredWidth = 64;
        MakeSlider(box, min, max, Cfg.Get(key), x => { x = Mathf.Clamp(Mathf.Round(x / step) * step, min, max); val.text = fmt(x); if (Mathf.Abs(x - Cfg.Get(key)) > step * 0.4f) Cfg.Set(key, x); });
        var s = (RectTransform)box.GetChild(0); Anchor(s, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -8), new Vector2(0, 8));
    }

    void Pick(RectTransform list, string name, string key, string[] names, float[] values = null, string tip = null, Action after = null)
    {
        int cur = 0; float best = 1e9f;
        for (int i = 0; i < names.Length; i++) { float d = Mathf.Abs((values != null ? values[i] : i) - Cfg.Get(key)); if (d < best) { best = d; cur = i; } }
        Cycle(list, name, names, cur, i => { Cfg.Set(key, values != null ? values[i] : i); after?.Invoke(); }, tip);
    }

    void Cycle(RectTransform list, string name, string[] names, int cur, Action<int> set, string tip = null)
    {
        var r = SetRow(list, name, tip); Text lbl = null; int c = cur;
        void Go(int d) { c = (c + d + names.Length) % names.Length; lbl.text = names[c]; set(c); }
        void Arrow(string s, int d) { var bt = Btn(r, s, () => Go(d), 18, 30); bt.name = d > 0 ? "NavNext" : "NavPrev"; var le = bt.GetComponent<LayoutElement>(); le.preferredWidth = 34; le.flexibleWidth = 0; }
        Arrow("◂", -1);
        lbl = Txt(r, names[cur], 18, GOLD, null, TextAnchor.MiddleCenter); lbl.gameObject.AddComponent<LayoutElement>().preferredWidth = 170;
        Arrow("▸", 1);
    }

    void ResetBtn(RectTransform list, Action re, params string[] keys) => Btn(list, "Bu sekmeyi varsayılana döndür", () => { Cfg.Reset(keys); re(); }, 17, 34);
}
