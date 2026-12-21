using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Gamepad ile bütün menüler: odak çerçevesi en yakın düğmeye atlar, sekmeler LB / RB, kitap sayfaları LT / RT.
public partial class UI
{
    GameObject navGo; Image navBox; string navMenu = ""; Vector2 navAt; RectTransform navRoot; Text barTxt; string barRaw = ""; bool barPages; string hintRaw = ""; InputField kbFor; int navF; float kbSkip;
    static readonly string[] BOOK = { "items", "magic", "skills", "journal", "map", "favs" };

    public void PadChanged()
    {
        if (barTxt) barTxt.text = Pad.Bar(barRaw, barPages); if (hintPanel.activeSelf) hintText.text = Cfg.Keys(hintRaw); if (!Pad.On) Unfocus(); if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }
    void Unfocus() { if (navGo) Point(navGo, false); navGo = null; if (navBox) navBox.enabled = false; }
    static void Point(GameObject g, bool on) { var e = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }; if (on) ExecuteEvents.Execute(g, e, ExecuteEvents.pointerEnterHandler); else ExecuteEvents.Execute(g, e, ExecuteEvents.pointerExitHandler); }
    static void Click(GameObject g, bool right = false) { ExecuteEvents.Execute(g, new PointerEventData(EventSystem.current) { button = right ? PointerEventData.InputButton.Right : PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler); }

    static Rect RectOf(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y); }
    // seçenek satırlarında bütün satır, diğerlerinde düğmenin kendisi çerçevelenir
    static RectTransform Box(GameObject g) => g.name == "NavNext" || g.GetComponent<Slider>() ? (RectTransform)(g.name == "NavNext" ? g.transform.parent : g.transform.parent.parent) : (RectTransform)g.transform;
    public string NavText { get { var t = navGo ? navGo.GetComponentInChildren<Text>() : null; return t ? t.text : ""; } } public bool NavInput => navGo && navGo.GetComponent<InputField>(); public string SetTab => setTab;
    List<GameObject> NavItems()
    {
        var l = new List<GameObject>(); Transform rt = navRoot ? navRoot : menuLayer;
        foreach (var s in rt.GetComponentsInChildren<Selectable>()) if (s.interactable && s.name is not "NavPrev" and not "NavTab") l.Add(s.gameObject);
        if (!navRoot) foreach (var e in rt.GetComponentsInChildren<EventTrigger>()) if (e.name is not "Bookmark" and not "Tab" and not "Map") l.Add(e.gameObject);
        return l;
    }
    void Focus(GameObject g)
    {
        if (navGo == g) return; if (navGo) Point(navGo, false); navGo = g; if (!g) return; Point(g, true); navAt = RectOf(Box(g)).center;
        // görünmeyen satır kaydırılarak getirilir
        var sr = g.GetComponentInParent<ScrollRect>(); if (sr && sr.content && sr.viewport)
        {
            var v = RectOf(sr.viewport); var r = RectOf(Box(g)); float over = sr.content.rect.height - sr.viewport.rect.height; float sc = canvas.scaleFactor; float dy = r.yMax > v.yMax - 8 ? r.yMax - v.yMax + 14 : r.yMin < v.yMin + 8 ? r.yMin - v.yMin - 14 : 0;
            if (over > 1 && dy != 0) { sr.verticalNormalizedPosition = Mathf.Clamp01(sr.verticalNormalizedPosition + dy / sc / over); Canvas.ForceUpdateCanvases(); navAt = RectOf(Box(g)).center; }
        }
    }
    void Step(Vector2Int d)
    {
        var from = navGo ? RectOf(Box(navGo)) : new Rect(navAt, Vector2.zero); GameObject b = null; float bs = 1e9f;
        foreach (var g in NavItems())
        {
            if (g == navGo) continue; var r = RectOf(Box(g)); var v = r.center - from.center; float al = v.x * d.x + v.y * d.y; if (al < 4) continue;
            // yana kayma yalnız kenarlar örtüşmüyorsa sayılır
            float off = d.x != 0 ? Mathf.Max(0, Mathf.Max(r.yMin - from.yMax, from.yMin - r.yMax)) + Mathf.Abs(v.y) * 0.25f : Mathf.Max(0, Mathf.Max(r.xMin - from.xMax, from.xMin - r.xMax)) + Mathf.Abs(v.x) * 0.12f; if (d.x != 0 && off > al * 2.5f) continue;
            float s = al + off * 2.6f; if (s < bs) { bs = s; b = g; }
        }
        if (b) { Focus(b); Sfx.Play("ui", 1.2f, 0.35f); }
    }

    // alt çubuğu olmayan menülerde (ana menü, duraklatma, ayarlar, kayıt, karakter, konuşma) tuş açıklaması
    Text padLeg;
    void Legend()
    {
        string s = ""; if (Pad.On && curMenu != "dev")
        {
            string a = Pad.Ico(Pad.B.A), b = Pad.Ico(Pad.B.B), gap = "      "; if (dlgPanel.activeSelf) s = dlgN == 0 ? a + " Devam" : Pad.UD + " Gez" + gap + a + " Seç";
            else if (curMenu != "" && !(barTxt && barTxt.gameObject.activeInHierarchy))
            {
                if (navRoot) s = a + " Yaz" + gap + Pad.Ico(Pad.B.X) + " Sil" + gap + b + " Tamam"; else { s = Pad.UD + " Gez" + gap; if (curMenu == "settings") s += capture != "" ? Pad.Ico(Pad.B.Start) + " Vazgeç" : Pad.LR + " Değiştir" + gap + Pad.Ico(Pad.B.LB) + " " + Pad.Ico(Pad.B.RB) + " Sekme" + gap + a + " Seç"; else if (curMenu == "lock") s = a + " Pimi oturt"; else s += a + " Seç"; if (capture == "" && curMenu is not "death" and not "demo" and not "main" and not "level") s += gap + b + " Geri"; }
            }
        }
        if (!padLeg) { if (s == "") return; padLeg = Txt(root, "", 22, WHITE, Gfx.fontBody, TextAnchor.LowerRight); padLeg.raycastTarget = false; padLeg.name = "PadLegend"; Place(padLeg.rectTransform, new Vector2(1, 0), new Vector2(-34, 20), new Vector2(900, 34), new Vector2(1, 0)); }
        if (padLeg.text != s) padLeg.text = s; padLeg.enabled = s != ""; if (s != "") padLeg.transform.SetAsLastSibling();
    }
    public string LegendText => padLeg && padLeg.enabled ? padLeg.text : "";

    // true: girdi burada tüketildi
    bool PadMenus()
    {
        if (!Pad.On) return false; if (EventSystem.current && EventSystem.current.currentSelectedGameObject) EventSystem.current.SetSelectedGameObject(null);
        bool A = Pad.Hit(Pad.B.A), B = Pad.Hit(Pad.B.B), X = Pad.Hit(Pad.B.X), Y = Pad.Hit(Pad.B.Y), L = Pad.Hit(Pad.B.LB), R = Pad.Hit(Pad.B.RB), L2 = Pad.Hit(Pad.B.LT), R2 = Pad.Hit(Pad.B.RT), st = Pad.Hit(Pad.B.Start), bk = Pad.Hit(Pad.B.Back); var nav = Pad.Nav;
        if (dlgPanel.activeSelf)
        {
            Unfocus(); if (dlgN == 0) { if (A || B || X) Pick(0); return true; }
            if (nav.y > 0) SelOpt((dlgSel + dlgN - 1) % dlgN); else if (nav.y < 0) SelOpt((dlgSel + 1) % dlgN); else if (A) Pick(dlgSel); return true;
        }
        bool play = Main.I && Main.I.state == "play" && !Main.I.loading; var p = PlayerController.I;
        if (curMenu == "")
        {
            Unfocus(); navMenu = ""; if (!play || !p || p.dead) return false; if (st && Pad.Hold(Pad.B.Back) || bk && Pad.Hold(Pad.B.Start)) { if (Dev.ON) OpenDev(); return true; }
            if (st) { OpenPause(); return true; } if (bk && !Main.I.story.busy) { OpenCross(); return true; } return false;
        }
        if (curMenu == "dev") { Unfocus(); return true; }
        if (openFrame == Time.frameCount) return true;
        if (navRoot) { Generic(nav, A, X, B); return true; }
        if (st && play && curMenu is not "death" and not "level" and not "demo") { CloseMenu(); return true; }
        string book = curMenu switch { "list" => lmKind is "items" or "magic" or "favs" ? lmKind : "", "skills" => "skills", "journal" => "journal", "map" => "map", _ => "" };
        if (book != "" && (L2 || R2)) { int i = Array.IndexOf(BOOK, book); lastBook = BOOK[(i + (R2 ? 1 : 5)) % 6]; OpenCross(); return true; }
        if (B) { PadBack(); return true; }
        switch (curMenu)
        {
            case "list":
                Unfocus(); UpdateMenus(null); if (nav.y > 0) PickRow(lmRow - 1, true); else if (nav.y < 0) PickRow(lmRow + 1, true); else if (nav.x < 0 || L) PickCat((lmCat + lmCats.Count - 1) % lmCats.Count); else if (nav.x > 0 || R) PickCat((lmCat + 1) % lmCats.Count); else if (A) Act(false); else if (X) Act(true); else if (Y) { if (lmKind == "loot") lootAll?.Invoke(); else ToggleFav(); } return true;
            case "skills":
                Unfocus(); BeatHeart(); if (nav.x < 0 || L) TurnVein(-1); else if (nav.x > 0 || R) TurnVein(1); else if (nav.y > 0) StepGem(1); else if (nav.y < 0) StepGem(-1); else if (A && skP != null) { if (Perks.Learn(skP)) OpenSkills(); else Sfx.Play("block", 1.5f, 0.3f); } return true;
            case "map": PadMap(A); return true;
            case "journal": if (L || R) { var t = new[] { "quests", "stats", "system" }; OpenJournal(t[(Array.IndexOf(t, jrTab) + (R ? 1 : 2)) % 3]); return true; } break;
            case "settings": if (L || R) { var t = new[] { "gorsel", "grafik", "ses", "kontrol", "oyun" }; OpenSettings(Main.I.state != "play", t[(Array.IndexOf(t, setTab) + (R ? 1 : 4)) % 5]); Sfx.Play("ui"); navGo = null; navMenu = ""; return true; } break;
        }
        Generic(nav, A, X, false); return true;
    }
    void ToggleFav() { if (lmKind is not "items" and not "magic") return; var rows = lmCats[lmCat].rows; if (rows.Count == 0) return; string f = "fav_" + rows[lmRow].id; if (Game.Flag(f)) Game.flags.Remove(f); else Game.SetFlag(f); Sfx.Play("ui"); Relist(); }

    void Generic(Vector2Int nav, bool a, bool x, bool b)
    {
        if (navRoot && (b || x)) { if (b) CloseKeyboard(); else if (kbFor && kbFor.text.Length > 0) { kbFor.text = kbFor.text[..^1]; Sfx.Play("ui"); } return; }
        if (!navGo || !navGo.activeInHierarchy || navMenu != curMenu)
        {
            if (navF == Time.frameCount) return; var l = NavItems(); if (l.Count == 0) { Unfocus(); return; } bool fresh = navMenu != curMenu; navMenu = curMenu; GameObject best = l[0];
            if (!fresh) { float bs = 1e9f; foreach (var g in l) { float d = (RectOf(Box(g)).center - navAt).sqrMagnitude; if (d < bs) { bs = d; best = g; } } }
            navGo = null; Focus(best);
        }
        var sl = navGo.GetComponent<Slider>();
        if (nav.y != 0) Step(nav); else if (nav.x != 0)
        {
            if (sl) { sl.value += nav.x * (sl.maxValue - sl.minValue) * 0.05f; Sfx.Play("ui", 1.3f, 0.25f); }
            else if (navGo.name == "NavNext") { if (nav.x > 0) Click(navGo); else foreach (Transform c in navGo.transform.parent) if (c.name == "NavPrev") Click(c.gameObject); }
            else Step(nav);
        }
        else if (a && !sl) { navF = Time.frameCount; if (navGo.TryGetComponent<InputField>(out var f)) OpenKeyboard(f); else { var g = navGo; Click(g); } }
        // çerçeve
        if (!navGo) return; if (!navBox) { navBox = Img(root, EMBER, "NavBox"); navBox.sprite = Border(); navBox.type = Image.Type.Sliced; navBox.pixelsPerUnitMultiplier = 1.6f; navBox.raycastTarget = false; }
        var r = RectOf(Box(navGo)); navBox.enabled = true; navBox.transform.SetAsLastSibling(); var rt = navBox.rectTransform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.one * 0.5f; rt.position = r.center; float s = canvas.scaleFactor; rt.sizeDelta = new Vector2(r.width / s + 10, r.height / s + 8); var col = EMBER; col.a = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5); navBox.color = col;
    }

    void PadBack()
    {
        Sfx.Play("ui", 0.8f, 0.6f); if (curMenu is "death" or "demo" or "main") return;
        foreach (var b in menuLayer.GetComponentsInChildren<Button>()) { var t = BtnText(b); if (t && (t.text.Contains("Geri") || t.text == "Kapat")) { b.onClick.Invoke(); Unfocus(); return; } }
        if (curMenu is "create" or "level") return; Unfocus(); CloseMenu();
    }

    // harita: sol çubuk gezdirir, sağ çubuk yakınlaştırır, ortaya en yakın işaret seçilir
    GameObject mapPin;
    void PadMap(bool a)
    {
        Unfocus(); if (!mapR) return; float dt = Time.unscaledDeltaTime; var g = Pad.G; var m = g.leftStick.ReadValue() + g.dpad.ReadValue(); var z = g.rightStick.ReadValue().y; if (m.sqrMagnitude > 0.02f) mapOff -= m * 620 * dt / mapZoom; if (Mathf.Abs(z) > 0.15f) mapZoom = Mathf.Clamp(mapZoom * Mathf.Exp(z * 1.8f * dt), 0.75f, 3.2f); MapMove();
        GameObject b = null; float bs = 60 * 60; var c = (Vector2)RectOf(menuLayer).center; float s = canvas.scaleFactor; foreach (Transform t in mapR) if (t.TryGetComponent<EventTrigger>(out _)) { float d = (((Vector2)t.position - c) / s).sqrMagnitude; if (d < bs) { bs = d; b = t.gameObject; } }
        if (b != mapPin) { if (mapPin) Point(mapPin, false); mapPin = b; if (b) Point(b, true); } if (a && mapPin) Click(mapPin);
        if (b) { if (!navBox) return; navBox.enabled = true; navBox.transform.SetAsLastSibling(); navBox.rectTransform.position = b.transform.position; navBox.rectTransform.sizeDelta = Vector2.one * 46; }
    }

    // ---------------------------------------------------------------- ekran klavyesi (ad yazmak için)
    void OpenKeyboard(InputField f)
    {
        kbFor = f; var bg = PaperBg(Img(menuLayer, Color.white, "Klavye")); Place(bg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 330)); navRoot = bg.rectTransform; navGo = null; navMenu = ""; var v = Node(navRoot, "V"); Anchor(v, Vector2.zero, Vector2.one, new Vector2(40, 34), new Vector2(-40, -30)); VList(v, 6);
        void Key(Transform r, string s, Action a, float w) { var b = Btn(r, s, a, 21, 42); var le = b.GetComponent<LayoutElement>(); le.preferredWidth = w; le.flexibleWidth = 0; }
        void Add(string s) { if (kbFor && kbFor.text.Length < 18) kbFor.text += kbFor.text.Length == 0 || kbFor.text.EndsWith(" ") ? s : s.ToLower(TR); }
        foreach (var line in new[] { "ABCÇDEFGĞH", "IİJKLMNOÖP", "QRSŞTUÜVWX", "YZ0123456789" }) { var r = Row(v, 44); r.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter; foreach (char ch in line) { string s = ch.ToString(); Key(r, s, () => Add(s), 52); } }
        var e = Row(v, 44); e.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter; Key(e, "Boşluk", () => { if (kbFor.text.Length is > 0 and < 18) kbFor.text += " "; }, 150); Key(e, "Sil", () => { if (kbFor.text.Length > 0) kbFor.text = kbFor.text[..^1]; }, 110); Key(e, "Tamam", CloseKeyboard, 150);
    }
    void CloseKeyboard() { if (navRoot) Destroy(navRoot.gameObject); navRoot = null; kbFor = null; navGo = null; navF = Time.frameCount; }
}
