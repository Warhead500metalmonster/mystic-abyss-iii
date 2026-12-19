using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Tüm arayüz (uGUI, koddan kurulur): ana menü, karakter yaratma, HUD, pusula, diyalog, sekmeler, ganimet, ticaret,
// not, seviye atlama, ölüm, başlık kartı, duraklatma, ayarlar.
public class UI : MonoBehaviour
{
    public static UI I;
    public static readonly Color GOLD = new(0.86f, 0.72f, 0.42f), INK = new(0.93f, 0.89f, 0.8f), DIM = new(0.62f, 0.58f, 0.52f);
    Canvas canvas;
    RectTransform root, hud, menuLayer;
    Image black, dmgFlash;
    Text centerLbl, prompt, sneak, objective, clock, weap, subText, hintText, cross;
    GameObject subPanel, hintPanel, dlgPanel;
    Text dlgName, dlgText;
    RectTransform dlgOpts, msgBox, compass;
    Image hpBar, mpBar, spBar;
    Action<int> dlgCb;
    int dlgN;
    float subT, hintT;
    public string curMenu = "", curTab = "";
    readonly List<(Text t, float life)> msgs = new();
    readonly List<Text> compassTexts = new();
    readonly List<Image> compassMarks = new();
    Camera previewCam; Transform previewRoot; RenderTexture previewRT;
    string[] levelChoice = { "", "" };

    public static UI Create()
    {
        var g = new GameObject("UI");
        I = g.AddComponent<UI>();
        I.Build();
        return I;
    }

    // ================================================================= temel yapı taşları
    static RectTransform RT(GameObject g) => g.GetComponent<RectTransform>() ?? g.AddComponent<RectTransform>();

    static RectTransform Node(Transform parent, string name)
    {
        var g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        return (RectTransform)g.transform;
    }

    static void Anchor(RectTransform r, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
    {
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = offMin; r.offsetMax = offMax;
    }

    static void Fill(RectTransform r) => Anchor(r, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

    // anchor noktasına göre sabit boyutlu yerleşim
    static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        r.anchorMin = r.anchorMax = anchor; r.pivot = pivot ?? anchor; r.anchoredPosition = pos; r.sizeDelta = size;
    }

    static Image Img(Transform parent, Color c, string name = "Img")
    {
        var r = Node(parent, name);
        var i = r.gameObject.AddComponent<Image>(); i.color = c;
        return i;
    }

    public static Text Txt(Transform parent, string text, int size, Color c, Font font = null, TextAnchor align = TextAnchor.UpperLeft)
    {
        var r = Node(parent, "Text");
        var t = r.gameObject.AddComponent<Text>();
        t.text = text; t.fontSize = size; t.color = c; t.font = font ? font : Gfx.fontBody; t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.8f); sh.effectDistance = new Vector2(1, -1);
        return t;
    }

    static Image Panel(Transform parent, Color? bg = null, bool border = true)
    {
        var i = Img(parent, bg ?? new Color(0.06f, 0.05f, 0.07f, 0.92f), "Panel");
        if (border) { var o = i.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.55f, 0.43f, 0.25f, 0.9f); o.effectDistance = new Vector2(2, -2); }
        return i;
    }

    public static Button Btn(Transform parent, string text, Action cb, int size = 19, float h = 36)
    {
        var img = Img(parent, new Color(0.14f, 0.11f, 0.1f, 0.95f), "Button");
        img.raycastTarget = true;
        var o = img.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.45f, 0.35f, 0.2f); o.effectDistance = new Vector2(1, -1);
        var b = img.gameObject.AddComponent<Button>();
        var cs = b.colors; cs.normalColor = Color.white; cs.highlightedColor = new Color(1.9f, 1.6f, 1.2f); cs.pressedColor = new Color(2.4f, 1.9f, 1.2f); cs.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f); cs.colorMultiplier = 1.5f; b.colors = cs;
        b.onClick.AddListener(() => { Sfx.Play("ui"); cb?.Invoke(); });
        var t = Txt(img.transform, text, size, INK, null, TextAnchor.MiddleCenter);
        Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 2), new Vector2(-12, -2));
        var le = img.gameObject.AddComponent<LayoutElement>(); le.minHeight = h; le.preferredHeight = h;
        return b;
    }

    static Text BtnText(Button b) => b.GetComponentInChildren<Text>();

    static VerticalLayoutGroup VList(RectTransform r, float spacing = 6, int pad = 0, bool fitHeight = false)
    {
        var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing; v.padding = new RectOffset(pad, pad, pad, pad);
        v.childControlHeight = true; v.childControlWidth = true; v.childForceExpandHeight = false; v.childForceExpandWidth = true;
        if (fitHeight) { var f = r.gameObject.AddComponent<ContentSizeFitter>(); f.verticalFit = ContentSizeFitter.FitMode.PreferredSize; }
        return v;
    }

    static HorizontalLayoutGroup HList(RectTransform r, float spacing = 6)
    {
        var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing; h.childControlHeight = true; h.childControlWidth = true; h.childForceExpandHeight = false; h.childForceExpandWidth = false;
        return h;
    }

    static RectTransform Row(Transform parent, float h = 36)
    {
        var r = Node(parent, "Row"); HList(r);
        var le = r.gameObject.AddComponent<LayoutElement>(); le.minHeight = h;
        return r;
    }

    // kaydırılabilir dikey liste
    static RectTransform Scroll(Transform parent, out ScrollRect sr)
    {
        var view = Node(parent, "Scroll");
        var mask = view.gameObject.AddComponent<Image>(); mask.color = new Color(0, 0, 0, 0.01f);
        view.gameObject.AddComponent<RectMask2D>();
        sr = view.gameObject.AddComponent<ScrollRect>();
        sr.horizontal = false; sr.scrollSensitivity = 30; sr.movementType = ScrollRect.MovementType.Clamped;
        var content = Node(view, "Content");
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
        content.offsetMin = content.offsetMax = Vector2.zero;
        VList(content, 4, 2, true);
        sr.content = content; sr.viewport = view;
        return content;
    }

    static Text Label(Transform list, string t, int size = 18, Color? c = null, Font f = null)
    {
        var x = Txt(list, t, size, c ?? INK, f);
        var le = x.gameObject.AddComponent<LayoutElement>(); le.minHeight = size + 8;
        return x;
    }

    // ================================================================= kurulum
    void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var cs = gameObject.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        if (!FindAnyObjectByType<EventSystem>())
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();
            DontDestroyOnLoad(es);
        }
        root = Node(transform, "Root"); Fill(root);
        BuildHud();
        menuLayer = Node(root, "Menus"); Fill(menuLayer);
        BuildDialog();
        black = Img(root, new Color(0, 0, 0, 0), "Black"); Fill(black.rectTransform); black.raycastTarget = false;
        centerLbl = Txt(root, "", 32, INK, Gfx.fontTitle, TextAnchor.MiddleCenter);
        Anchor(centerLbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(120, 0), new Vector2(-120, 0));
        centerLbl.color = new Color(INK.r, INK.g, INK.b, 0);
        Game.Message += OnMessage;
        Game.LevelReady += () => Sfx.Play("level");
        Game.QuestChanged += () => Sfx.Play("quest", 1, 0.6f);
    }

    void OnDestroy() { Game.Message -= OnMessage; }

    void BuildHud()
    {
        hud = Node(root, "HUD"); Fill(hud);
        hud.gameObject.SetActive(false);
        dmgFlash = Img(hud, new Color(0.6f, 0, 0, 0), "DamageFlash"); Fill(dmgFlash.rectTransform); dmgFlash.raycastTarget = false;
        cross = Txt(hud, "·", 30, new Color(1, 1, 1, 0.8f), null, TextAnchor.MiddleCenter);
        Place(cross.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
        prompt = Txt(hud, "", 21, new Color(1, 0.95f, 0.8f), Gfx.fontSC, TextAnchor.MiddleCenter);
        Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(700, 30));
        sneak = Txt(hud, "", 17, new Color(0.8f, 0.85f, 1f), Gfx.fontSC, TextAnchor.MiddleCenter);
        Place(sneak.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(300, 24));
        Image Bar(float y, Color c)
        {
            var bg = Img(hud, new Color(0, 0, 0, 0.6f), "Bar");
            Place(bg.rectTransform, Vector2.zero, new Vector2(24, y), new Vector2(260, 16), Vector2.zero);
            bg.gameObject.AddComponent<Outline>().effectColor = new Color(0.5f, 0.4f, 0.25f, 0.8f);
            var fg = Img(bg.transform, c, "Fill"); Fill(fg.rectTransform);
            fg.type = Image.Type.Filled; fg.fillMethod = Image.FillMethod.Horizontal; fg.sprite = WhiteSprite();
            return fg;
        }
        hpBar = Bar(76, new Color(0.72f, 0.12f, 0.1f)); mpBar = Bar(54, new Color(0.18f, 0.32f, 0.8f)); spBar = Bar(32, new Color(0.2f, 0.6f, 0.25f));
        weap = Txt(hud, "", 17, INK, null, TextAnchor.LowerRight);
        Place(weap.rectTransform, new Vector2(1, 0), new Vector2(-24, 24), new Vector2(460, 90));
        compass = Node(hud, "Compass");
        Place(compass, new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(600, 34));
        var cbg = Panel(compass, new Color(0, 0, 0, 0.45f)); Fill(cbg.rectTransform);
        clock = Txt(hud, "", 15, DIM, null, TextAnchor.UpperCenter);
        Place(clock.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(300, 22));
        objective = Txt(hud, "", 17, new Color(1, 0.9f, 0.65f), null, TextAnchor.UpperRight);
        Place(objective.rectTransform, new Vector2(1, 1), new Vector2(-24, -60), new Vector2(360, 140));
        msgBox = Node(hud, "Messages");
        Place(msgBox, new Vector2(0, 1), new Vector2(20, -16), new Vector2(520, 220));
        var v = VList(msgBox, 2); v.childAlignment = TextAnchor.UpperLeft;
        subPanel = Panel(hud, new Color(0, 0, 0, 0.55f), false).gameObject;
        Place(subPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(780, 64));
        subText = Txt(subPanel.transform, "", 20, INK, null, TextAnchor.MiddleCenter); subText.supportRichText = true;
        Anchor(subText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 4), new Vector2(-12, -4));
        subPanel.SetActive(false);
        hintPanel = Panel(hud).gameObject;
        Place(hintPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(660, 44));
        hintText = Txt(hintPanel.transform, "", 16, new Color(0.85f, 0.85f, 0.95f), null, TextAnchor.MiddleCenter);
        Anchor(hintText.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 2), new Vector2(-10, -2));
        hintPanel.SetActive(false);
    }

    static Sprite white;
    static Sprite WhiteSprite()
    {
        if (white) return white;
        var t = new Texture2D(2, 2); t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); t.Apply();
        white = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        return white;
    }

    public void ShowHud(bool on) => hud.gameObject.SetActive(on);

    // ================================================================= her kare
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (subT > 0) { subT -= dt; if (subT <= 0) subPanel.SetActive(false); }
        if (hintT > 0) { hintT -= dt; if (hintT <= 0) hintPanel.SetActive(false); }
        var fc = dmgFlash.color; fc.a = Mathf.Max(0, fc.a - dt * 1.2f); dmgFlash.color = fc;
        for (int i = msgs.Count - 1; i >= 0; i--)
        {
            var (t, life) = msgs[i];
            life -= dt; msgs[i] = (t, life);
            if (t) { var c = t.color; c.a = Mathf.Clamp01(life); t.color = c; }
            if (life <= 0) { if (t) Destroy(t.gameObject); msgs.RemoveAt(i); }
        }
        HandleKeys();
        if (curMenu == "create" && previewRoot) previewRoot.Rotate(0, dt * 35, 0);
        var p = PlayerController.I;
        if (!hud.gameObject.activeSelf || p == null) return;
        hpBar.fillAmount = Game.hp / Game.hpMax; mpBar.fillAmount = Game.mp / Game.mpMax; spBar.fillAmount = Game.sp / Game.spMax;
        var w = Game.Weapon();
        string wt = w.name;
        if (w.kind == "bow") wt += $"   Ok: {Game.arrows}";
        if (Game.spells.Count > 0) { var s = Data.SPELLS[Game.spells[Game.curSpell]]; wt += $"\nBüyü [R]: {s.name} ({(int)s.cost} mana)"; }
        if (Game.pendingLevels > 0) wt += "\n[L] SEVİYE ATLA!";
        weap.text = wt;
        clock.text = Main.I.levelName == "world" ? Game.ClockText() : "Uçurum · 30. Kat";
        var ob = Game.Objective();
        objective.text = ob != "" ? "◆ " + ob : "";
        prompt.text = p.interactTarget != null && !(p.interactTarget is UnityEngine.Object o && o == null) && !p.frozen ? p.interactTarget.Prompt() : "";
        if (p.crouch)
        {
            bool seen = false; foreach (var e in Enemy.All) if (e.aggro) seen = true;
            sneak.text = seen ? "[ TESPİT EDİLDİN ]" : "[ GİZLİ ]";
            sneak.color = seen ? new Color(1, 0.4f, 0.3f) : new Color(0.75f, 0.8f, 1f);
        }
        else sneak.text = "";
        DrawCompass(p);
    }

    void DrawCompass(PlayerController p)
    {
        float wdt = 600, span = 100;
        float heading = p.yaw;
        int ti = 0, mi = 0;
        Text NextText() { if (ti >= compassTexts.Count) { var t = Txt(compass, "", 20, new Color(1, 0.92f, 0.75f), Gfx.fontSC, TextAnchor.MiddleCenter); compassTexts.Add(t); } var x = compassTexts[ti++]; x.gameObject.SetActive(true); return x; }
        Image NextMark() { if (mi >= compassMarks.Count) { var m = Img(compass, Color.white, "Mark"); m.raycastTarget = false; compassMarks.Add(m); } var x = compassMarks[mi++]; x.gameObject.SetActive(true); return x; }
        for (int i = 0; i < 24; i++)
        {
            float b = i * 15f;
            float rel = Mathf.DeltaAngle(heading, b);
            if (Mathf.Abs(rel) > span) continue;
            float x = rel / span * wdt * 0.5f;
            string txt = i switch { 0 => "K", 6 => "D", 12 => "G", 18 => "B", _ => "" };
            if (txt != "") { var t = NextText(); t.text = txt; Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(30, 30)); }
            else { var m = NextMark(); m.color = new Color(0.8f, 0.75f, 0.65f, 0.7f); Place(m.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, i % 3 == 0 ? -4 : -7), new Vector2(1.5f, i % 3 == 0 ? 12 : 7)); }
        }
        var pp = p.transform.position;
        void Mark(Vector3 pos, Color c, int shape)
        {
            var d = pos - pp;
            float b = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float rel = Mathf.DeltaAngle(heading, b);
            if (Mathf.Abs(rel) > span) return;
            float x = rel / span * wdt * 0.5f;
            var m = NextMark(); m.color = c;
            if (shape == 0) { Place(m.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, -2), new Vector2(12, 12)); m.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); }
            else if (shape == 1) { Place(m.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 11), new Vector2(7, 7)); m.rectTransform.localRotation = Quaternion.identity; }
            else { Place(m.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 11), new Vector2(8, 8)); m.rectTransform.localRotation = Quaternion.identity; }
        }
        var w = Main.I.world;
        if (w != null && Main.I.levelName == "world")
            foreach (var po in w.pois.Values)
            {
                float dd = Vector3.Distance(pp, po.pos);
                if (Game.flags.ContainsKey("disc_" + po.id) && dd < 600 && dd > 30) Mark(po.pos, new Color(0.8f, 0.8f, 0.85f, 0.8f), 2);
            }
        foreach (var e in Enemy.All) if (e.aggro && Vector3.Distance(pp, e.transform.position) < 50) Mark(e.transform.position, new Color(1, 0.25f, 0.2f), 1);
        var tg = Game.QuestTarget();
        if (tg.HasValue) Mark(tg.Value, GOLD, 0);
        for (int i = ti; i < compassTexts.Count; i++) compassTexts[i].gameObject.SetActive(false);
        for (int i = mi; i < compassMarks.Count; i++) compassMarks[i].gameObject.SetActive(false);
    }

    void HandleKeys()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (dlgPanel.activeSelf)
        {
            if (dlgN == 0 && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) Pick(0);
            for (int i = 0; i < Mathf.Min(9, dlgN); i++) if (kb[Key.Digit1 + i].wasPressedThisFrame) Pick(i);
            return;
        }
        if (Main.I == null || Main.I.state != "play" || Main.I.loading) return;
        if (kb.f9Key.wasPressedThisFrame) { Save.Load(Save.QUICK); return; }
        if (PlayerController.I && PlayerController.I.dead) return;
        if (kb.f5Key.wasPressedThisFrame && curMenu == "") { Save.Write(Save.QUICK); return; }
        if (kb.escapeKey.wasPressedThisFrame) { if (curMenu != "") CloseMenu(); else OpenPause(); return; }
        var p = PlayerController.I;
        if (p == null || p.dead || Main.I.story.busy) return;
        if (kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) ToggleTab("inv");
        else if (kb.jKey.wasPressedThisFrame) ToggleTab("journal");
        else if (kb.mKey.wasPressedThisFrame) ToggleTab("map");
        else if (kb.lKey.wasPressedThisFrame && Game.pendingLevels > 0 && curMenu == "") OpenLevelUp();
    }

    // ================================================================= mesajlar / alt yazı / geçişler
    void OnMessage(string t)
    {
        var l = Txt(msgBox, t, 17, INK);
        l.gameObject.AddComponent<LayoutElement>().minHeight = 24;
        msgs.Add((l, 5));
        while (msgs.Count > 6) { if (msgs[0].t) Destroy(msgs[0].t.gameObject); msgs.RemoveAt(0); }
    }

    public void FlashDamage(float a) { var c = dmgFlash.color; c.a = Mathf.Clamp(0.15f + a / 60f, 0.15f, 0.5f); dmgFlash.color = c; }

    public void Subtitle(string nm, string t, float dur)
    {
        subText.text = nm != "" ? $"<color=#dcb86a>{nm}:</color> {t}" : $"<i>{t}</i>";
        subPanel.SetActive(!dlgPanel.activeSelf);
        subT = dur;
    }

    public void Hint(string t) { hintText.text = t; hintPanel.SetActive(true); hintT = 9; }
    public void SetBlack(float a) { var c = black.color; c.a = a; black.color = c; }
    public void Fade(float a, float dur) => StartCoroutine(FadeCo(a, dur));

    public IEnumerator FadeCo(float a, float dur)
    {
        float s = black.color.a, t = 0;
        while (t < 1) { t += Time.unscaledDeltaTime / Mathf.Max(0.01f, dur); SetBlack(Mathf.Lerp(s, a, t)); yield return null; }
        SetBlack(a);
    }

    public IEnumerator CenterLines(string[] lines, float each)
    {
        foreach (var l in lines)
        {
            centerLbl.text = l;
            float t = 0;
            while (t < 1) { t += Time.unscaledDeltaTime / 0.8f; SetAlpha(centerLbl, t); yield return null; }
            yield return new WaitForSecondsRealtime(Mathf.Max(0.5f, each - 1.6f));
            t = 0;
            while (t < 1) { t += Time.unscaledDeltaTime / 0.8f; SetAlpha(centerLbl, 1 - t); yield return null; }
        }
    }

    static void SetAlpha(Graphic g, float a) { var c = g.color; c.a = Mathf.Clamp01(a); g.color = c; }

    public IEnumerator TitleCard()
    {
        hud.gameObject.SetActive(false);
        var bg = Img(root, new Color(0, 0, 0, 0.35f), "TitleBg"); Fill(bg.rectTransform);
        var box = Node(root, "Title"); Fill(box);
        var t1 = Txt(box, "MYSTIC ABYSS III", 84, new Color(0.95f, 0.88f, 0.7f), Gfx.fontTitle, TextAnchor.MiddleCenter);
        Anchor(t1.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(0, 110));
        t1.GetComponent<Shadow>().effectColor = new Color(0.3f, 0.1f, 0.45f, 0.9f); t1.GetComponent<Shadow>().effectDistance = new Vector2(0, -4);
        var t2 = Txt(box, "AETHELGARD  ·  ÜÇÜNCÜ KİTAP", 26, new Color(0.8f, 0.7f, 0.95f), Gfx.fontTitle, TextAnchor.MiddleCenter);
        Anchor(t2.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -60), new Vector2(0, -10));
        var t3 = Txt(box, "Serinin büyük finali", 20, DIM, Gfx.fontBody, TextAnchor.MiddleCenter);
        Anchor(t3.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -100), new Vector2(0, -60));
        var cg = box.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0;
        float t = 0;
        while (t < 1) { t += Time.unscaledDeltaTime / 2.5f; cg.alpha = t; SetAlpha(bg, t * 0.35f); yield return null; }
        yield return new WaitForSecondsRealtime(3.5f);
        t = 0;
        while (t < 1) { t += Time.unscaledDeltaTime / 2f; cg.alpha = 1 - t; SetAlpha(bg, (1 - t) * 0.35f); yield return null; }
        Destroy(box.gameObject); Destroy(bg.gameObject);
        hud.gameObject.SetActive(true);
    }

    // ================================================================= diyalog
    void BuildDialog()
    {
        var p = Panel(root);
        dlgPanel = p.gameObject;
        var r = p.rectTransform;
        r.anchorMin = new Vector2(0.5f, 0); r.anchorMax = new Vector2(0.5f, 0); r.pivot = new Vector2(0.5f, 0);
        r.anchoredPosition = new Vector2(0, 16); r.sizeDelta = new Vector2(880, 200);
        VList(r, 8, 16, true);
        var f = r.GetComponent<ContentSizeFitter>(); f.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        dlgName = Label(r, "", 24, GOLD, Gfx.fontSC);
        dlgText = Label(r, "", 21);
        dlgText.supportRichText = true;
        var sep = Img(r, new Color(0.55f, 0.43f, 0.25f, 0.6f), "Sep"); sep.gameObject.AddComponent<LayoutElement>().minHeight = 1;
        dlgOpts = Node(r, "Options"); VList(dlgOpts, 4, 0, true);
        dlgPanel.SetActive(false);
    }

    public void ShowDialog(string nm, string text, List<string> opts, Action<int> cb)
    {
        dlgPanel.SetActive(true);
        subPanel.SetActive(false);
        dlgName.text = nm; dlgName.gameObject.SetActive(nm != "");
        dlgText.text = nm != "" ? text : $"<i>{text}</i>";
        dlgCb = cb; dlgN = opts.Count;
        foreach (Transform c in dlgOpts) Destroy(c.gameObject);
        if (opts.Count == 0) { var b = Btn(dlgOpts, "Devam ▸   [Boşluk]", () => Pick(0), 19, 34); BtnText(b).alignment = TextAnchor.MiddleLeft; }
        else for (int i = 0; i < opts.Count; i++)
            {
                int idx = i;
                var b = Btn(dlgOpts, $"{i + 1}.  {opts[i]}", () => Pick(idx), 19, 34);
                BtnText(b).alignment = TextAnchor.MiddleLeft;
            }
        Main.I.UpdateCursor();
    }

    int pickFrame = -1;
    public void Pick(int i)
    {
        if (!dlgPanel.activeSelf || Time.frameCount == pickFrame) return;
        pickFrame = Time.frameCount;
        dlgCb?.Invoke(i);
    }

    public int DialogOptionCount => dlgN;
    public bool DialogOpen => dlgPanel.activeSelf;
    public void HideDialog() { dlgPanel.SetActive(false); Main.I.UpdateCursor(); }
    public bool AnyMenuOpen() => curMenu != "" || dlgPanel.activeSelf;

    // ================================================================= menü altyapısı
    void ClearMenu()
    {
        foreach (Transform c in menuLayer) Destroy(c.gameObject);
        curMenu = ""; curTab = "";
        if (previewCam) { Destroy(previewCam.gameObject); Destroy(previewRoot.gameObject); previewRT.Release(); previewCam = null; }
    }

    public void CloseMenu()
    {
        ClearMenu();
        Time.timeScale = 1;
        if (PlayerController.I) PlayerController.I.frozen = Main.I.story && Main.I.story.busy;
        Main.I.UpdateCursor();
    }

    RectTransform Open(string name, bool dim = true)
    {
        ClearMenu();
        curMenu = name;
        if (PlayerController.I) PlayerController.I.frozen = true;
        Main.I.UpdateCursor();
        if (dim) { var d = Img(menuLayer, new Color(0, 0, 0, 0.45f), "Dim"); Fill(d.rectTransform); d.raycastTarget = true; }
        return menuLayer;
    }

    RectTransform CenterPanel(Vector2 size)
    {
        var p = Panel(menuLayer);
        Place(p.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        var inner = Node(p.transform, "Inner");
        Anchor(inner, Vector2.zero, Vector2.one, new Vector2(16, 16), new Vector2(-16, -16));
        VList(inner, 8);
        return inner;
    }

    RectTransform FullBg(Color c)
    {
        var bg = Img(menuLayer, c, "Bg"); Fill(bg.rectTransform); bg.raycastTarget = true;
        return bg.rectTransform;
    }

    // ================================================================= ana menü
    public void ShowMainMenu()
    {
        hud.gameObject.SetActive(false);
        Open("main", false);
        var bgt = Resources.Load<Texture2D>("UI/menu");
        if (bgt) { var ri = Node(menuLayer, "Backdrop").gameObject.AddComponent<RawImage>(); ri.texture = bgt; ri.color = new Color(0.8f, 0.75f, 0.85f); Fill(ri.rectTransform); FullBg(new Color(0.03f, 0.01f, 0.06f, 0.35f)); }
        else FullBg(new Color(0.02f, 0.01f, 0.03f));
        // yükselen mor kıvılcımlar
        var sparks = Node(menuLayer, "Sparks"); Fill(sparks);
        sparks.gameObject.AddComponent<MenuSparks>();
        var col = Node(menuLayer, "Col");
        Place(col, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(900, 560));
        var v = VList(col, 12); v.childAlignment = TextAnchor.MiddleCenter; v.childControlWidth = false;
        var t1 = Txt(col, "MYSTIC ABYSS III", 78, new Color(0.95f, 0.88f, 0.7f), Gfx.fontTitle, TextAnchor.MiddleCenter);
        t1.rectTransform.sizeDelta = new Vector2(900, 100); t1.GetComponent<Shadow>().effectColor = new Color(0.35f, 0.1f, 0.5f, 0.9f); t1.GetComponent<Shadow>().effectDistance = new Vector2(0, -4);
        var t2 = Txt(col, "AETHELGARD  ·  ÜÇÜNCÜ KİTAP", 24, new Color(0.78f, 0.68f, 0.95f), Gfx.fontTitle, TextAnchor.MiddleCenter);
        t2.rectTransform.sizeDelta = new Vector2(900, 40);
        Node(col, "Space").sizeDelta = new Vector2(10, 30);
        var items = new List<(string, Action)>();
        string last = Save.Latest();
        if (last != null) { items.Add(("Devam Et", () => Save.Load(last))); items.Add(("Kayıt Yükle", () => OpenSaves(false))); }
        items.Add(("Yeni Yolculuk", ShowCreate)); items.Add(("Ayarlar", () => OpenSettings(true))); items.Add(("Çıkış", Application.Quit));
        foreach (var (label, act) in items)
        {
            var b = Btn(col, label, act, 24, 48);
            b.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 48);
        }
        var ver = Txt(menuLayer, $"Sürüm {Data.VERSION}   ·   Kenney ve OpenGameArt CC0 asset'leriyle", 15, DIM, null, TextAnchor.LowerCenter);
        Anchor(ver.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 12), new Vector2(0, 40));
    }

    // ================================================================= karakter yaratma
    public void ShowCreate()
    {
        Open("create", false);
        FullBg(new Color(0.03f, 0.02f, 0.04f));
        // 3B önizleme
        previewRT = new RenderTexture(220, 320, 24) { filterMode = FilterMode.Point };
        var cg = new GameObject("PreviewCam");
        previewCam = cg.AddComponent<Camera>();
        previewCam.targetTexture = previewRT; previewCam.clearFlags = CameraClearFlags.SolidColor; previewCam.backgroundColor = new Color(0.05f, 0.03f, 0.07f);
        previewCam.transform.position = new Vector3(0, -4999.75f, 3.7f); previewCam.transform.LookAt(new Vector3(0, -4999.98f, 0));
        previewCam.fieldOfView = 35; previewCam.farClipPlane = 30;
        previewRoot = new GameObject("PreviewRoot").transform; previewRoot.position = new Vector3(0, -5000, 0);
        Gfx.PointLight(previewRoot.parent ? previewRoot.parent : null, new Vector3(1.5f, -4997.5f, 2.5f), new Color(1, 0.95f, 0.85f), 7, 14).transform.SetParent(cg.transform, true);
        Gfx.PointLight(null, new Vector3(-1.5f, -4998.5f, -1f), new Color(0.65f, 0.5f, 1f), 5, 10).transform.SetParent(cg.transform, true);
        var raw = Node(menuLayer, "Preview").gameObject.AddComponent<RawImage>();
        raw.texture = previewRT;
        Place(raw.rectTransform, new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(440, 640), new Vector2(0, 0.5f));
        var right = Node(menuLayer, "Options");
        Anchor(right, Vector2.zero, Vector2.one, new Vector2(500, 24), new Vector2(-30, -24));
        var list = Scroll(right, out _); Fill((RectTransform)list.parent);
        Label(list, "KAHRAMANINI YARAT", 34, GOLD, Gfx.fontTitle);
        Label(list, "Uçurumun otuz katını aşan, Kalbi yere seren kişi... Kimdi o?", 17, DIM);
        var nameRow = Row(list, 40);
        Txt(nameRow, "Adın:", 20, INK, null, TextAnchor.MiddleLeft).gameObject.AddComponent<LayoutElement>().preferredWidth = 70;
        var inBg = Img(nameRow, new Color(0.1f, 0.08f, 0.08f), "Input"); inBg.raycastTarget = true;
        inBg.gameObject.AddComponent<LayoutElement>().preferredWidth = 320;
        var input = inBg.gameObject.AddComponent<InputField>();
        var it = Txt(inBg.transform, Game.pname, 20, INK, null, TextAnchor.MiddleLeft); it.supportRichText = false;
        Anchor(it.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 2), new Vector2(-10, -2));
        input.textComponent = it; input.text = Game.pname; input.characterLimit = 18;
        input.onValueChanged.AddListener(s => Game.pname = string.IsNullOrWhiteSpace(s) ? "Gezgin" : s.Trim());
        Text desc = null, stats = null;
        void Refresh()
        {
            var c = Data.CLASSES[Game.cls]; var r = Data.RACES[Game.race];
            desc.text = $"{r.name} — {r.desc}\n{c.name} — {c.desc}";
            var parts = new List<string>();
            foreach (var a in Data.ATTRS) { r.bonus.TryGetValue(a, out int rb); parts.Add($"{Data.ATTR_NAMES[a]} {c.st[a] * 5 + 10 + rb * 5}"); }
            var mj = new List<string>(); foreach (var s in c.major) mj.Add(Data.SKILL_NAMES[s]);
            stats.text = "Özellikler:  " + string.Join("  ·  ", parts) + "\nAna beceriler:  " + string.Join(", ", mj);
            RebuildPreview();
        }
        void Choice(string title, string[] items, Func<int> get, Action<int> set)
        {
            Label(list, title, 18, GOLD, Gfx.fontSC);
            var row = Node(list, "Choices");
            var gl = row.gameObject.AddComponent<GridLayoutGroup>(); gl.cellSize = new Vector2(132, 34); gl.spacing = new Vector2(6, 6);
            var btns = new List<Button>();
            for (int i = 0; i < items.Length; i++)
            {
                int idx = i;
                var b = Btn(row, items[i], null, 17, 34);
                b.onClick.AddListener(() => { set(idx); for (int j = 0; j < btns.Count; j++) BtnText(btns[j]).color = j == idx ? GOLD : INK; Refresh(); });
                BtnText(b).color = get() == i ? GOLD : INK;
                btns.Add(b);
            }
            var le = row.gameObject.AddComponent<LayoutElement>(); le.minHeight = Mathf.Ceil(items.Length / 5f) * 40;
        }
        var raceNames = new List<string>(); foreach (var r in Data.RACE_ORDER) raceNames.Add(Data.RACES[r].name);
        Choice("Irk", raceNames.ToArray(), () => Array.IndexOf(Data.RACE_ORDER, Game.race), i => Game.race = Data.RACE_ORDER[i]);
        var clsNames = new List<string>(); foreach (var c in Data.CLASS_ORDER) clsNames.Add(Data.CLASSES[c].name);
        Choice("Sınıf", clsNames.ToArray(), () => Array.IndexOf(Data.CLASS_ORDER, Game.cls), i => Game.cls = Data.CLASS_ORDER[i]);
        Choice("Beden", new[] { "Erkek", "Kadın" }, () => Game.sex, i => { Game.sex = i; Game.look = 0; ShowCreate(); });
        Choice("Görünüş", Game.sex == 0 ? Data.HERO_MODEL_NAMES_M : Data.HERO_MODEL_NAMES_F, () => Game.look, i => Game.look = i);
        desc = Label(list, "", 16, DIM); stats = Label(list, "", 16);
        var hb = Row(list, 50);
        Btn(hb, "◂ Geri", ShowMainMenu, 19, 44).gameObject.AddComponent<LayoutElement>().preferredWidth = 160;
        var sp = Node(hb, "Space"); sp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        Btn(hb, "Uyan  ▸", () => { Game.NewCharacter(); CloseMenu(); Main.I.StartGame(); }, 26, 50).gameObject.AddComponent<LayoutElement>().preferredWidth = 260;
        Refresh();
    }

    void RebuildPreview()
    {
        if (!previewRoot) return;
        foreach (Transform c in previewRoot) Destroy(c.gameObject);
        var r = Data.RACES[Game.race];
        var cm = CharModel.Spawn(Game.HeroModel(), previewRoot, 1.75f * r.h, r.w);
        string wk = "";
        foreach (var id in Data.CLASSES[Game.cls].items) if (Data.ITEMS[id].type == "weapon" && wk == "") wk = Data.ITEMS[id].kind;
        cm.SetWeapon(wk);
        cm.SetShield(Game.cls == "warrior" || Game.cls == "priest");
        cm.transform.localPosition = new Vector3(0, -0.85f, 0);
    }

    // ================================================================= duraklatma / ayarlar
    public void OpenPause()
    {
        Open("pause");
        Time.timeScale = 0;
        var v = CenterPanel(new Vector2(440, 400));
        Label(v, "DURAKLATILDI", 28, GOLD, Gfx.fontTitle).alignment = TextAnchor.MiddleCenter;
        Btn(v, "Devam Et", CloseMenu);
        Btn(v, "Kaydet", () => OpenSaves(true)).interactable = Save.Can();
        Btn(v, "Yükle", () => OpenSaves(false));
        Btn(v, "Ayarlar", () => OpenSettings(false));
        Btn(v, "Ana Menüye Dön", () => { if (Save.Can()) Save.Write(Save.AUTO); Time.timeScale = 1; UnityEngine.SceneManagement.SceneManager.LoadScene(0); });
        Btn(v, "Oyundan Çık", Application.Quit);
        Label(v, Save.Can() ? "Çıkarken otomatik kaydedilir.  [F5] hızlı kayıt · [F9] hızlı yükle" : "Şu anda kaydedilemez; son kayıttan devam edersin.", 14, DIM).alignment = TextAnchor.MiddleCenter;
    }

    // kaydet / yükle ekranı; confirm = onay bekleyen yuva
    public void OpenSaves(bool save, string confirm = null)
    {
        bool fromMenu = Main.I.state != "play", fromDeath = PlayerController.I && PlayerController.I.dead;
        Open("saves", !fromMenu);
        if (fromMenu || fromDeath) FullBg(new Color(0.02f, 0.01f, 0.03f));
        var slots = new List<string>();
        if (!save) foreach (var s in new[] { Save.AUTO, Save.QUICK, Save.PREV }) if (Save.Exists(s)) slots.Add(s);
        slots.AddRange(Save.SLOTS);
        var v = CenterPanel(new Vector2(760, 130 + slots.Count * 66));
        Label(v, save ? "KAYDET" : "YÜKLE", 28, GOLD, Gfx.fontTitle).alignment = TextAnchor.MiddleCenter;
        foreach (var s in slots)
        {
            var d = Save.Read(s); bool broken = d == null && Save.Exists(s);
            string t = d != null ? $"{d.pname} · {Data.CLASSES[d.cls].name} · Seviye {d.level} · {d.place}\n{Save.SlotName(s)}  —  {d.when}  ·  {d.day}. gün  ·  {(int)(d.played / 3600)} sa {(int)(d.played / 60) % 60} dk"
                : $"{Save.SlotName(s)}  —  {(broken ? "okunamıyor" : "boş")}";
            if (confirm == s) t = (save ? "Bu kaydın üzerine yazılsın mı?" : "Son kayıttan sonraki ilerlemen kaybolur. Yüklensin mi?") + "\nOnaylamak için yeniden tıkla";
            var b = Btn(v, t, () =>
            {
                if (save) { if ((d != null || broken) && confirm != s) OpenSaves(true, s); else if (Save.Write(s)) CloseMenu(); }
                else if (!fromMenu && !fromDeath && confirm != s) OpenSaves(false, s);
                else Save.Load(s);
            }, 17, 56);
            if (confirm == s) BtnText(b).color = GOLD;
            if (!save && d == null) b.interactable = false;
        }
        Btn(v, "Geri", () => { if (fromMenu) ShowMainMenu(); else if (fromDeath) DeathScreen(true); else OpenPause(); });
    }

    public void OpenSettings(bool fromMenu)
    {
        Open("settings", !fromMenu);
        if (fromMenu) FullBg(new Color(0.02f, 0.01f, 0.03f));
        var v = CenterPanel(new Vector2(560, 610));
        Label(v, "AYARLAR", 28, GOLD, Gfx.fontTitle);
        Label(v, "Fare hassasiyeti", 18);
        MakeSlider(v, 0.03f, 0.4f, Main.I.sens, x => { Main.I.sens = x; if (PlayerController.I) PlayerController.I.sens = x; PlayerPrefs.SetFloat("sens", x); });
        Label(v, "Ses", 18);
        MakeSlider(v, 0, 1, Sfx.volume, x => { Sfx.volume = x; PlayerPrefs.SetFloat("vol", x); });
        Label(v, "Müzik", 18);
        MakeSlider(v, 0, 1, Sfx.musicVol, x => { Sfx.musicVol = x; PlayerPrefs.SetFloat("mus", x); });
        Label(v, "Piksel boyutu", 18);
        var row = Row(v, 36);
        foreach (var (nm, ln) in new[] { ("İri (240)", 240), ("Orta (360)", 360), ("İnce (540)", 540) })
        {
            var pb = Btn(row, nm, () => { Main.I.SetLines(ln); OpenSettings(fromMenu); }, 15, 32); pb.gameObject.AddComponent<LayoutElement>().preferredWidth = 130;
            if (Main.lowLines == ln) BtnText(pb).color = GOLD;
        }
        var fs = Btn(row, Screen.fullScreen ? "Pencere" : "Tam ekran", () =>
        {
            if (Screen.fullScreen) Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }, 15, 32); fs.gameObject.AddComponent<LayoutElement>().preferredWidth = 110;
        Label(v, "Retro ekran filtresi", 18);
        MakeSlider(v, 0, 1, Main.I.retro, x => Main.I.SetRetro(x));
        Btn(v, "Geri", () => { if (fromMenu) ShowMainMenu(); else OpenPause(); });
    }

    static void MakeSlider(Transform parent, float min, float max, float val, Action<float> cb)
    {
        var bg = Img(parent, new Color(0.15f, 0.12f, 0.1f), "Slider");
        bg.gameObject.AddComponent<LayoutElement>().minHeight = 22;
        var s = bg.gameObject.AddComponent<Slider>();
        var fillArea = Node(bg.transform, "FillArea"); Fill(fillArea);
        var fill = Img(fillArea, GOLD * 0.8f, "Fill"); Fill(fill.rectTransform);
        var handleArea = Node(bg.transform, "HandleArea"); Fill(handleArea);
        var handle = Img(handleArea, INK, "Handle"); handle.rectTransform.sizeDelta = new Vector2(14, 0);
        s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
        s.minValue = min; s.maxValue = max; s.value = val;
        s.onValueChanged.AddListener(x => cb(x));
    }

    // ================================================================= sekmeler
    void ToggleTab(string tab)
    {
        if (curMenu == "tabs" && curTab == tab) { CloseMenu(); return; }
        if (curMenu != "" && curMenu != "tabs") return;
        OpenTabs(tab);
    }

    public void OpenTabs(string tab)
    {
        Open("tabs"); curTab = tab;
        var v = CenterPanel(new Vector2(1040, 620));
        var hb = Row(v, 38);
        foreach (var (id, nm) in new[] { ("inv", "Envanter [I]"), ("char", "Karakter"), ("journal", "Günlük [J]"), ("map", "Harita [M]") })
        {
            var b = Btn(hb, nm, () => OpenTabs(id), 18, 36);
            b.gameObject.AddComponent<LayoutElement>().preferredWidth = 150;
            if (id == tab) BtnText(b).color = GOLD;
        }
        Node(hb, "Space").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        Btn(hb, "Kapat ✕", CloseMenu, 18, 36).gameObject.AddComponent<LayoutElement>().preferredWidth = 120;
        var body = Node(v, "Body"); body.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
        switch (tab)
        {
            case "inv": TabInv(body); break;
            case "char": TabChar(body); break;
            case "journal": TabJournal(body); break;
            case "map": TabMap(body); break;
        }
    }

    void TabInv(RectTransform body)
    {
        var left = Node(body, "Left"); Anchor(left, Vector2.zero, new Vector2(0.58f, 1), Vector2.zero, Vector2.zero);
        var list = Scroll(left, out _); Fill((RectTransform)list.parent);
        var order = new Dictionary<string, int> { { "weapon", 0 }, { "armor", 1 }, { "potion", 2 }, { "ammo", 3 }, { "note", 4 }, { "misc", 5 } };
        var items = new List<InvEntry>(Game.inv);
        items.Sort((a, b) => order[Data.ITEMS[a.id].type].CompareTo(order[Data.ITEMS[b.id].type]));
        if (items.Count == 0) Label(list, "Hiçbir şeyin yok.", 18, DIM);
        foreach (var e in items)
        {
            var it = Data.ITEMS[e.id];
            bool eq = Game.eqWeapon == e.id || Game.eqArmor == e.id;
            string info = it.type switch { "weapon" => $"hasar {(int)it.dmg}", "armor" => $"zırh {(int)it.armor}", "potion" => "kullan", "note" => "oku", _ => "" };
            string id = e.id;
            var b = Btn(list, $"{(eq ? "◆ " : "")}{it.name}{(e.n > 1 ? " x" + e.n : "")}   — {info}", () => { Game.UseItem(id); if (Data.ITEMS[id].type != "note") OpenTabs("inv"); }, 18, 34);
            BtnText(b).alignment = TextAnchor.MiddleLeft;
            if (eq) BtnText(b).color = GOLD;
        }
        var right = Node(body, "Right"); Anchor(right, new Vector2(0.6f, 0), Vector2.one, Vector2.zero, Vector2.zero);
        VList(right, 6);
        var w = Game.Weapon();
        Label(right, Game.pname, 28, GOLD, Gfx.fontTitle);
        Label(right, $"{Data.RACES[Game.race].name} {Data.CLASSES[Game.cls].name} · {Game.level}. seviye", 18, DIM);
        Label(right, $"Silah: {w.name} (hasar {(w.kind == "bow" ? (int)Game.BowDamage(1) : (int)Game.MeleeDamage(false))})", 18);
        Label(right, $"Zırh: {(Game.eqArmor != "" ? Data.ITEMS[Game.eqArmor].name : "Yok")} ({(int)Game.ArmorValue()})", 18);
        Label(right, $"Ok: {Game.arrows}", 18);
        Label(right, $"Altın: {Game.gold}", 18, GOLD);
        Label(right, $"Yük: {Game.CarryWeight():F1} / {Game.CarryMax():F0}", 18, Game.CarryWeight() > Game.CarryMax() ? new Color(1, 0.5f, 0.4f) : INK);
        Label(right, "Tıkla: kuşan / çıkar / kullan / oku", 15, DIM);
    }

    void TabChar(RectTransform body)
    {
        var a = Node(body, "A"); Anchor(a, Vector2.zero, new Vector2(0.45f, 1), Vector2.zero, Vector2.zero); VList(a, 4);
        Label(a, Game.pname, 30, GOLD, Gfx.fontTitle);
        Label(a, $"{Data.RACES[Game.race].name} {Data.CLASSES[Game.cls].name}", 18, DIM);
        Label(a, $"Seviye {Game.level}   (sonraki: {Game.levelProgress}/6 ana beceri artışı)", 18);
        if (Game.pendingLevels > 0) Btn(a, "Seviye Atla!", OpenLevelUp);
        Label(a, $"Can {(int)Game.hp}/{(int)Game.hpMax}   Mana {(int)Game.mp}/{(int)Game.mpMax}   Dayanıklılık {(int)Game.sp}/{(int)Game.spMax}", 17);
        Label(a, "ÖZELLİKLER", 18, GOLD, Gfx.fontSC);
        foreach (var at in Data.ATTRS) Label(a, $"{Data.ATTR_NAMES[at]}   {Game.attrs[at]}     <size=14><color=#9e9484>{Data.ATTR_DESC[at]}</color></size>", 18);
        Label(a, $"Öldürülen: {Game.kills}", 16, DIM);
        var b = Node(body, "B"); Anchor(b, new Vector2(0.5f, 0), Vector2.one, Vector2.zero, Vector2.zero); VList(b, 4);
        Label(b, "BECERİLER  (kullandıkça gelişir)", 18, GOLD, Gfx.fontSC);
        foreach (var s in Data.SKILLS)
        {
            bool maj = Game.majors.Contains(s);
            float frac = Game.skills[s] - Mathf.Floor(Game.skills[s]);
            int bars = Mathf.RoundToInt(frac * 20);
            Label(b, $"{(maj ? "★ " : "   ")}{Data.SKILL_NAMES[s],-14} {Game.Skill(s),3}   <color=#6b5a3a>{new string('|', bars)}</color>", 18, maj ? GOLD : INK);
        }
        Label(b, "★ ana beceriler seviye atlamanı sağlar.", 15, DIM);
    }

    void TabJournal(RectTransform body)
    {
        var list = Scroll(body, out _); Fill((RectTransform)list.parent);
        if (Game.quests.Count == 0) Label(list, "Günlüğün boş.", 18, DIM);
        var ids = new List<string>(Game.quests.Keys);
        ids.Sort((a, b) => Game.quests[a].done.CompareTo(Game.quests[b].done));
        foreach (var id in ids)
        {
            var q = Game.quests[id];
            Label(list, (q.done ? "✓ " : "◆ ") + q.title, 24, q.done ? DIM : GOLD, Gfx.fontSC);
            for (int i = q.log.Count - 1; i >= Mathf.Max(0, q.log.Count - 5); i--)
                Label(list, (i == q.log.Count - 1 ? "• " : "   ") + q.log[i], i == q.log.Count - 1 ? 17 : 15, i == q.log.Count - 1 ? INK : DIM);
        }
        var notes = Game.inv.FindAll(e => Data.ITEMS[e.id].type == "note");
        if (notes.Count > 0)
        {
            Label(list, "NOTLAR", 20, GOLD, Gfx.fontSC);
            foreach (var n in notes) { var nid = n.id; Btn(list, Data.ITEMS[nid].name, () => ShowNote(nid)); }
        }
    }

    Texture2D mapTex;
    void TabMap(RectTransform body)
    {
        var w = Main.I.world;
        var mapR = Node(body, "Map"); Anchor(mapR, Vector2.zero, new Vector2(0.64f, 1), Vector2.zero, Vector2.zero);
        var raw = mapR.gameObject.AddComponent<RawImage>();
        var right = Node(body, "Right"); Anchor(right, new Vector2(0.66f, 0), Vector2.one, Vector2.zero, Vector2.zero); VList(right, 5);
        Label(right, "BİLİNEN YERLER", 20, GOLD, Gfx.fontSC);
        if (w == null || Main.I.levelName != "world") { raw.color = new Color(0.78f, 0.7f, 0.52f); Label(right, "Uçurumun içinde harita işe yaramaz.", 16, DIM); return; }
        // harita dokusu (bir kez)
        Vector2 center = new(150, -50); float size = 2000;
        if (mapTex == null)
        {
            int N = 200;
            mapTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float wx = center.x + (x / (float)N - 0.5f) * size, wz = center.y + (y / (float)N - 0.5f) * size;
                    float h = w.RawHeight(wx, wz);
                    Color c = new(0.78f, 0.7f, 0.52f);
                    if (h < World.WATER_Y) c = new Color(0.45f, 0.55f, 0.6f);
                    else if (h > 30) c = Color.Lerp(c, new Color(0.5f, 0.45f, 0.38f), Mathf.Clamp01((h - 30) / 40));
                    mapTex.SetPixel(x, y, c);
                }
            foreach (var road in w.roads)
                for (int i = 0; i < road.Count - 1; i++)
                    for (float t = 0; t <= 1; t += 0.05f)
                    {
                        var pnt = Vector2.Lerp(road[i], road[i + 1], t);
                        int px = (int)((pnt.x - center.x) / size * N + N / 2), py = (int)((pnt.y - center.y) / size * N + N / 2);
                        if (px >= 0 && py >= 0 && px < N && py < N) mapTex.SetPixel(px, py, new Color(0.45f, 0.3f, 0.15f));
                    }
            mapTex.Apply();
        }
        raw.texture = mapTex;
        Vector2 ToUi(Vector3 p) => new((p.x - center.x) / size, (p.z - center.y) / size);
        void Marker(Vector3 p, Color c, float s, string label = null, float rot = 0)
        {
            var m = Img(mapR, c, "M"); var uv = ToUi(p);
            m.rectTransform.anchorMin = m.rectTransform.anchorMax = new Vector2(0.5f + uv.x, 0.5f + uv.y);
            m.rectTransform.sizeDelta = new Vector2(s, s); m.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
            if (label != null)
            {
                var t = Txt(m.transform, label, 14, new Color(0.2f, 0.12f, 0.05f), Gfx.fontSC);
                t.GetComponent<Shadow>().enabled = false;
                Place(t.rectTransform, new Vector2(1, 0.5f), new Vector2(6, 0), new Vector2(240, 20), new Vector2(0, 0.5f));
            }
        }
        foreach (var po in w.pois.Values)
        {
            bool known = Game.flags.ContainsKey("disc_" + po.id) || (po.id == "varnhold" && Game.quests.ContainsKey("main")) || (po.id == "tower" && Game.Flag("greta_tower"));
            if (known) Marker(po.pos, po.id == "abyss" ? new Color(0.5f, 0.15f, 0.6f) : new Color(0.25f, 0.15f, 0.08f), 9, po.name);
        }
        var tg = Game.QuestTarget();
        if (tg.HasValue) Marker(tg.Value, new Color(0.8f, 0.55f, 0.1f), 12, null, 45);
        var pl = PlayerController.I;
        if (pl) Marker(pl.transform.position, new Color(0.8f, 0.1f, 0.1f), 12, null, -pl.yaw + 45);
        Label(right, Main.I.story.stage == "free" ? "Hızlı yolculuk için tıkla." : "Şimdilik hızlı yolculuk yapamazsın.", 15, DIM);
        foreach (var po in w.pois.Values)
        {
            if (!Game.flags.ContainsKey("disc_" + po.id)) continue;
            var p = po;
            var b = Btn(right, po.name, () => Main.I.FastTravel(p.pos, p.name), 17, 32);
            b.interactable = Main.I.story.stage == "free" && po.id != "abyss" && !(po.id == "dunmere" && Game.Flag("dunmere_hostile"));
        }
    }

    // ================================================================= ganimet
    public void OpenLoot(ILootable target)
    {
        Open("loot");
        var v = CenterPanel(new Vector2(540, 460));
        Label(v, target.LootName, 26, GOLD, Gfx.fontSC);
        var listHolder = Node(v, "ListHolder"); listHolder.gameObject.AddComponent<LayoutElement>().minHeight = 290;
        var list = Scroll(listHolder, out _); Fill((RectTransform)list.parent);
        if (target.LootGold > 0) Btn(list, $"Altın x{target.LootGold}", () => { Game.gold += target.LootGold; Game.Msg($"+{target.LootGold} altın"); target.LootGold = 0; Sfx.Play("coins"); AfterLoot(target); });
        foreach (var e in new List<InvEntry>(target.Loot))
        {
            var it = Data.ITEMS[e.id];
            var en = e;
            Btn(list, $"{it.name}{(e.n > 1 ? " x" + e.n : "")}", () => { Game.AddItem(en.id, en.n); target.Loot.Remove(en); Sfx.Play("pickup"); AfterLoot(target); });
        }
        if (target.Loot.Count == 0 && target.LootGold == 0) Label(list, "Boş.", 18, DIM);
        var hb = Row(v, 38);
        Btn(hb, "Hepsini Al", () =>
        {
            if (target.LootGold > 0) { Game.gold += target.LootGold; Game.Msg($"+{target.LootGold} altın"); Sfx.Play("coins"); }
            target.LootGold = 0;
            foreach (var e2 in target.Loot) Game.AddItem(e2.id, e2.n);
            target.Loot.Clear();
            Sfx.Play("pickup");
            AfterLoot(target);
            CloseMenu();
        }).gameObject.AddComponent<LayoutElement>().preferredWidth = 180;
        Btn(hb, "Kapat", CloseMenu).gameObject.AddComponent<LayoutElement>().preferredWidth = 140;
        Label(v, $"Altın: {Game.gold}", 16, DIM);
    }

    void AfterLoot(ILootable t)
    {
        if (t.IsGear && t.Loot.Count == 0) Main.I.story.OnGearTaken();
        if (curMenu == "loot") OpenLoot(t);
    }

    // ================================================================= ticaret
    static readonly string[] STOCK = { "potion_heal", "potion_mana", "potion_stam", "arrows", "sword_steel", "dagger_glass", "axe_war", "bow_long", "armor_chain", "bread" };

    static int Price(string id, bool buy)
    {
        float v = Data.ITEMS[id].value;
        float k = 1f - (Game.Skill("speech") + Game.attrs["CHA"] * 0.2f) / 400f;
        return buy ? Mathf.Max(1, Mathf.RoundToInt(v * (1.2f * k + 0.3f))) : Mathf.Max(0, Mathf.RoundToInt(v * (0.45f / k)));
    }

    public void OpenTrade(Npc n)
    {
        Open("trade");
        var v = CenterPanel(new Vector2(940, 560));
        Label(v, $"{n.npcName}     —     Altının: {Game.gold}", 24, GOLD, Gfx.fontSC);
        var hb = Node(v, "Cols"); hb.gameObject.AddComponent<LayoutElement>().minHeight = 400;
        var a = Node(hb, "Buy"); Anchor(a, Vector2.zero, new Vector2(0.49f, 1), Vector2.zero, Vector2.zero);
        var b = Node(hb, "Sell"); Anchor(b, new Vector2(0.51f, 0), Vector2.one, Vector2.zero, Vector2.zero);
        var la = Scroll(a, out _); Fill((RectTransform)la.parent);
        var lb = Scroll(b, out _); Fill((RectTransform)lb.parent);
        Label(la, "SATIN AL", 18, GOLD, Gfx.fontSC);
        Label(lb, "SAT", 18, GOLD, Gfx.fontSC);
        foreach (var id in STOCK)
        {
            int pr = Price(id, true); string iid = id;
            var bt = Btn(la, $"{Data.ITEMS[id].name}  —  {pr} altın", () => { if (Game.gold < pr) { Game.Msg("Yeterli altının yok."); return; } Game.gold -= pr; Game.AddItem(iid); Game.UseSkill("speech", 0.6f); Sfx.Play("coins"); OpenTrade(n); });
            bt.interactable = Game.gold >= pr; BtnText(bt).alignment = TextAnchor.MiddleLeft;
        }
        foreach (var e in new List<InvEntry>(Game.inv))
        {
            var it = Data.ITEMS[e.id];
            if (it.type == "note" || it.value <= 0) continue;
            if ((Game.eqWeapon == e.id || Game.eqArmor == e.id) && e.n <= 1) continue;
            int pr = Price(e.id, false); string iid = e.id;
            var bt = Btn(lb, $"{it.name}{(e.n > 1 ? " x" + e.n : "")}  —  {pr} altın", () => { Game.RemoveItem(iid); Game.gold += pr; Game.UseSkill("speech", 0.6f); Sfx.Play("coins"); OpenTrade(n); });
            BtnText(bt).alignment = TextAnchor.MiddleLeft;
        }
        Btn(v, "Kapat", CloseMenu);
    }

    // ================================================================= not
    public void ShowNote(string id)
    {
        Open("note");
        Sfx.Play("book");
        var p = Img(menuLayer, new Color(0.86f, 0.79f, 0.62f), "Parchment");
        Place(p.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 480));
        p.gameObject.AddComponent<Outline>().effectColor = new Color(0.45f, 0.32f, 0.15f);
        var v = Node(p.transform, "Inner"); Anchor(v, Vector2.zero, Vector2.one, new Vector2(30, 24), new Vector2(-30, -24)); VList(v, 10);
        var t = Label(v, Data.ITEMS[id].name, 26, new Color(0.3f, 0.15f, 0.05f), Gfx.fontSC); t.GetComponent<Shadow>().enabled = false;
        Data.NOTES.TryGetValue(id, out var body);
        var bt = Label(v, body ?? "...", 19, new Color(0.18f, 0.1f, 0.04f)); bt.GetComponent<Shadow>().enabled = false;
        bt.GetComponent<LayoutElement>().flexibleHeight = 1;
        Btn(v, "Kapat", () => { CloseMenu(); Main.I.story.OnNoteRead(id); });
    }

    // ================================================================= seviye atlama
    public void OpenLevelUp()
    {
        Open("level");
        levelChoice = new[] { "", "" };
        var v = CenterPanel(new Vector2(580, 500));
        Label(v, $"SEVİYE {Game.level + 1}", 32, GOLD, Gfx.fontTitle);
        Label(v, "Uçurumun karanlığı içinde bir şey daha güçlendi. Birincil özelliğini (+5) ve ikincil özelliğini (+3) seç.", 16, DIM);
        var info = Label(v, "", 18, GOLD);
        var btns = new Dictionary<string, Text>();
        foreach (var a in Data.ATTRS)
        {
            var row = Row(v, 34);
            Txt(row, $"{Data.ATTR_NAMES[a]} ({Game.attrs[a]})", 18, INK, null, TextAnchor.MiddleLeft).gameObject.AddComponent<LayoutElement>().preferredWidth = 260;
            for (int k = 0; k < 2; k++)
            {
                int kk = k; string aa = a;
                var b = Btn(row, k == 0 ? "+5" : "+3", () =>
                {
                    levelChoice[kk] = aa;
                    foreach (var a2 in Data.ATTRS) btns[a2 + kk].color = a2 == aa ? GOLD : INK;
                    info.text = $"Birincil: {(levelChoice[0] != "" ? Data.ATTR_NAMES[levelChoice[0]] : "—")}   ·   İkincil: {(levelChoice[1] != "" ? Data.ATTR_NAMES[levelChoice[1]] : "—")}";
                }, 18, 32);
                b.gameObject.AddComponent<LayoutElement>().preferredWidth = 90;
                btns[a + k] = BtnText(b);
            }
        }
        Btn(v, "Onayla", () =>
        {
            if (levelChoice[0] == "" || levelChoice[1] == "" || levelChoice[0] == levelChoice[1]) { info.text = "İki farklı özellik seçmelisin."; return; }
            Game.DoLevelUp(levelChoice[0], levelChoice[1]); Sfx.Play("level"); CloseMenu();
        });
    }

    // ================================================================= ölüm / demo sonu
    public void DeathScreen(bool on)
    {
        if (!on) { if (curMenu == "death") CloseMenu(); return; }
        Open("death", false);
        FullBg(new Color(0.15f, 0, 0.02f, 0.75f));
        var col = Node(menuLayer, "Col"); Place(col, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 320));
        var v = VList(col, 10); v.childAlignment = TextAnchor.MiddleCenter;
        Label(col, "ÖLDÜN", 72, new Color(0.85f, 0.2f, 0.15f), Gfx.fontTitle).alignment = TextAnchor.MiddleCenter;
        Label(col, "...ama karanlık seni bırakmıyor.", 20, DIM).alignment = TextAnchor.MiddleCenter;
        Btn(col, "Uyan", () => Main.I.story.Respawn(), 24, 48);
        if (Save.Latest() != null) Btn(col, "Kayıt Yükle", () => OpenSaves(false), 20, 44);
    }

    public void DemoEnd()
    {
        Open("demo");
        var v = CenterPanel(new Vector2(700, 420));
        Label(v, "DEMO SONU", 40, GOLD, Gfx.fontTitle).alignment = TextAnchor.MiddleCenter;
        Label(v, "Münzevinin günlüğü seni Kral Aldren'in mührüne ve Taçsız Şehir'e yönlendiriyor. Uçurumun kapısını kapatma yolculuğu tam oyunda devam edecek.\n\nMystic Abyss III demosunu oynadığın için teşekkürler! Açık dünyada dolaşmaya, harabeleri ve haydut kampını keşfetmeye devam edebilirsin.", 19);
        Label(v, $"Seviye {Game.level} · {Game.kills} düşman · {Game.ClockText()}", 16, DIM);
        Btn(v, "Keşfetmeye Devam Et", CloseMenu, 22, 44);
    }
}

// ana menüde yükselen mor kıvılcımlar
public class MenuSparks : MonoBehaviour
{
    readonly List<(RectTransform r, float speed, float phase)> sparks = new();
    void Start()
    {
        for (int i = 0; i < 80; i++)
        {
            var g = new GameObject("s", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(transform, false);
            var img = g.GetComponent<Image>(); img.color = new Color(0.65f, 0.35f, 1f, UnityEngine.Random.Range(0.3f, 0.8f)); img.raycastTarget = false;
            var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = Vector2.zero;
            float s = UnityEngine.Random.Range(2f, 5f); r.sizeDelta = new Vector2(s, s);
            r.anchoredPosition = new Vector2(UnityEngine.Random.Range(0, 1280f), UnityEngine.Random.Range(0, 720f));
            sparks.Add((r, UnityEngine.Random.Range(20f, 70f), UnityEngine.Random.value * 6));
        }
    }
    void Update()
    {
        foreach (var (r, sp, ph) in sparks)
        {
            var p = r.anchoredPosition; p.y += sp * Time.unscaledDeltaTime; p.x += Mathf.Sin(Time.unscaledTime + ph) * 0.3f;
            if (p.y > 740) p.y = -10;
            r.anchoredPosition = p;
        }
    }
}
