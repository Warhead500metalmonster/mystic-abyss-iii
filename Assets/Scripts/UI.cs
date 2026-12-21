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
public partial class UI : MonoBehaviour
{
    public static UI I;
    public static readonly Color GOLD = new(0.95f, 0.95f, 0.94f), INK = new(0.8f, 0.8f, 0.79f), DIM = new(0.6f, 0.6f, 0.59f);
    Canvas canvas;
    RectTransform root, hud, menuLayer;
    Image black, dmgFlash;
    Text centerLbl, prompt, sneak, objective, weap, subText, hintText;
    GameObject subPanel, hintPanel, dlgPanel;
    Text dlgName, dlgText;
    RectTransform dlgOpts, msgBox, compass;
    Action<int> dlgCb;
    int dlgN;
    float subT, hintT;
    public string curMenu = "", curTab = "";
    readonly List<(Text t, float life)> msgs = new();
    readonly List<Text> compassTexts = new();
    readonly List<Image> compassMarks = new();
    Camera previewCam; Transform previewRoot; RenderTexture previewRT;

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
        bool paper = OnPaper(parent); var t = paper ? r.gameObject.AddComponent<InkText>() : r.gameObject.AddComponent<Text>(); t.supportRichText = true;
        t.text = text; t.fontSize = size + 1; t.color = c; t.font = font ? font : Gfx.fontUI; t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.95f); sh.effectDistance = new Vector2(1.4f, -1.4f); if (paper) sh.enabled = false;
        return t;
    }

    static Image Panel(Transform parent, Color? bg = null, bool border = true)
    {
        var i = Img(parent, bg ?? new Color(0.06f, 0.05f, 0.07f, 0.92f), "Panel");
        if (border) PaperBg(i);
        i.raycastTarget = false;
        return i;
    }

    public static Button Btn(Transform parent, string text, Action cb, int size = 19, float h = 36)
    {
        var img = Img(parent, new Color(0.14f, 0.11f, 0.1f, 0.95f), "Button");
        img.raycastTarget = true;
        img.sprite = BtnFrame(0); img.color = Color.white; img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState { highlightedSprite = BtnFrame(1), pressedSprite = BtnFrame(2), selectedSprite = null, disabledSprite = BtnFrame(3) };
        b.navigation = new Navigation { mode = Navigation.Mode.None };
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

    static Sprite white;
    static Sprite WhiteSprite()
    {
        if (white) return white;
        var t = new Texture2D(2, 2); t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); t.Apply();
        white = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        return white;
    }

    public void OpenDev() { Open("dev", false); if (MenuPaused) Time.timeScale = 0; }
    float tiredT; public void Tired() { if (Time.unscaledTime < tiredT) return; tiredT = Time.unscaledTime + 0.6f; spB?.Flash(); Sfx.Play("tired", 1, 0.5f); }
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
        UpdateHud(p);
    }

    public int openFrame;
    void HandleKeys()
    {
        Pad.Tick(); var kb = Keyboard.current;
        Legend(); if (CaptureKey()) return; if (PadMenus()) return;
        if (dlgPanel.activeSelf) { if (kb != null) DialogKeys(kb); return; }
        if (Main.I == null || Main.I.state != "play" || Main.I.loading) return;
        if (Cfg.Down("qload")) { Save.Load(Save.QUICK); return; }
        if (PlayerController.I && PlayerController.I.dead) return;
        if (Cfg.Down("qsave") && curMenu == "") { Save.Write(Save.QUICK); return; }
        if (kb != null && kb.escapeKey.wasPressedThisFrame) { if (curMenu is "settings" or "saves") OpenPause(); else if (curMenu != "") CloseMenu(); else OpenPause(); return; }
        var p = PlayerController.I;
        if (p == null || p.dead || Main.I.story.busy) return;
        if (kb != null && kb.tabKey.wasPressedThisFrame) { if (curMenu == "") OpenCross(); else if (curMenu is not "dev" and not "settings" and not "saves" and not "note" and not "level" and not "demo") CloseMenu(); return; }
        if (Cfg.Down("inv")) Toggle("list", OpenItems);
        else if (Cfg.Down("journal")) Toggle("journal", () => OpenJournal("quests"));
        else if (Cfg.Down("map")) Toggle("map", OpenMap);
        else if (Cfg.Down("level")) Toggle("skills", OpenSkills);
        else if (Cfg.Down("fav")) Toggle("list", OpenFavs);
        else if (curMenu != "") UpdateMenus(kb);
        else if (!p.frozen) for (int i = 0; i < 3; i++) if (Cfg.Down("pot" + (i + 1))) UsePot(i);
        if (curMenu == "list" && viewRoot) UpdateMenus(null);
    }

    // ================================================================= mesajlar / alt yazı / geçişler
    public void FlashDamage(float a) { var c = dmgFlash.color; c.a = Mathf.Clamp(0.15f + a / 60f, 0.15f, 0.5f); dmgFlash.color = c; }

    public void Subtitle(string nm, string t, float dur)
    {
        subText.text = nm != "" ? $"<color=#b5b5b2>{nm}:</color> {t}" : $"<i>{t}</i>";
        subPanel.SetActive(!dlgPanel.activeSelf && Cfg.subs);
        subT = dur;
    }

    Image corrBg, corrFill;
    public void Corrosion(float k)
    {
        if (!corrBg)
        {
            if (k <= 0) return;
            corrBg = Img(hud, new Color(0.05f, 0.02f, 0.08f, 0.85f), "Korozyon");
            Anchor(corrBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-150, -92), new Vector2(150, -78));
            corrFill = Img(corrBg.transform, new Color(0.66f, 0.3f, 0.95f), "Fill");
            var t = Txt(corrBg.transform, "KOROZYON", 15, new Color(0.82f, 0.66f, 1f), Gfx.fontUI, TextAnchor.MiddleCenter);
            Anchor(t.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, -24), new Vector2(0, -2));
        }
        corrBg.gameObject.SetActive(k > 0.005f);
        Anchor(corrFill.rectTransform, Vector2.zero, new Vector2(Mathf.Clamp01(k), 1), Vector2.one, -Vector2.one);
    }

    public void Hint(string t) { hintRaw = t; hintText.text = Cfg.Keys(t); hintPanel.SetActive(Cfg.On("hints")); hintT = 9; }
    public void Tint(Color c) { c.a = black.color.a; black.color = c; }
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

    public static (Image black, Image dim, CanvasGroup logo, CanvasGroup year, Image eye) TeaserCards(Transform root)
    {
        var dim = Img(root, Color.clear, "Dim"); Fill(dim.rectTransform); var lo = Node(root, "Logo"); Place(lo, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1100, 260)); var g = lo.gameObject.AddComponent<CanvasGroup>(); var ey = Sprt(lo, Cap(), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(150, 85));
        var t = Txt(lo, "MYSTIC ABYSS III", 92, new Color(0.96f, 0.95f, 0.97f), Gfx.fontTitle, TextAnchor.MiddleCenter); Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -70)); HLine(lo, 34, 0.12f, 0.88f, 0.6f);
        var ye = Node(root, "Year"); Place(ye, new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(600, 90)); var y = ye.gameObject.AddComponent<CanvasGroup>(); var yt = Txt(ye, "2027", 54, EMBER, Gfx.fontTitle, TextAnchor.MiddleCenter); Fill(yt.rectTransform);
        var bl = Img(root, Color.black, "Black"); Fill(bl.rectTransform); return (bl, dim, g, y, ey);
    }

    public IEnumerator TitleCard()
    {
        hud.gameObject.SetActive(false);
        var bg = Img(root, new Color(0, 0, 0, 0.35f), "TitleBg"); Fill(bg.rectTransform);
        var box = Node(root, "Title"); Fill(box);
        var t1 = Txt(box, "MYSTIC ABYSS III", 84, new Color(0.93f, 0.93f, 0.92f), Gfx.fontTitle, TextAnchor.MiddleCenter);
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
        Unfocus(); navRoot = null; kbFor = null; mapPin = null; barTxt = null; foreach (Transform c in menuLayer) Destroy(c.gameObject);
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
        curMenu = name; openFrame = Time.frameCount;
        if (PlayerController.I) PlayerController.I.frozen = true;
        Main.I.UpdateCursor();
        if (dim) { var d = Img(menuLayer, new Color(0, 0, 0, 0.45f), "Dim"); Fill(d.rectTransform); d.raycastTarget = true; }
        return menuLayer;
    }

    RectTransform CenterPanel(Vector2 size)
    {
        var p = Panel(menuLayer);
        Place(p.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size + new Vector2(44, 40));
        var inner = Node(p.transform, "Inner");
        Anchor(inner, Vector2.zero, Vector2.one, new Vector2(34, 28), new Vector2(-34, -28));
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
        Backdrop(0.3f);
        // yükselen mor kıvılcımlar
        var sparks = Node(menuLayer, "Sparks"); Fill(sparks);
        sparks.gameObject.AddComponent<MenuSparks>();
        var logo = Node(menuLayer, "Logo"); Place(logo, new Vector2(0.36f, 0.56f), Vector2.zero, new Vector2(760, 180), new Vector2(0.5f, 0.5f));
        var eyeBig = Sprt(logo, Cap(), new Vector2(0.5f, 1), new Vector2(0, 44), new Vector2(150, 85)); eyeBig.color = ABYSS;
        var t1 = Txt(logo, "MYSTIC ABYSS III", 74, new Color(0.93f, 0.93f, 0.92f), Gfx.fontTitle, TextAnchor.MiddleCenter); Anchor(t1.rectTransform, Vector2.zero, Vector2.one, new Vector2(-100, 40), new Vector2(100, 0));
        var t2 = Txt(logo, "AETHELGARD", 27, new Color(0.7f, 0.71f, 0.73f), Gfx.fontTitle, TextAnchor.MiddleCenter); Anchor(t2.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 56));
        HLine(logo, 66, 0.1f, 0.47f, 0.6f); HLine(logo, 66, 0.53f, 0.9f, 0.6f); Sprt(logo, SmallCap(), new Vector2(0.485f, 0), new Vector2(0, 66), new Vector2(24, 19), true); Sprt(logo, SmallCap(), new Vector2(0.515f, 0), new Vector2(0, 66), new Vector2(24, 19));
        var items = new List<(string, Action)>(); string last = Save.Latest();
        if (last != null) { items.Add(("DEVAM ET", () => Save.Load(last))); items.Add(("YÜKLE", () => OpenSaves(false))); }
        items.Add(("YENİ", ShowCreate)); items.Add(("AYARLAR", () => OpenSettings(true))); items.Add(("ÇIKIŞ", Application.Quit));
        var col = Node(menuLayer, "Col"); Place(col, new Vector2(1, 0.5f), new Vector2(-110, -40), new Vector2(330, items.Count * 58)); VList(col, 6);
        foreach (var (label, act) in items) { var b = Btn(col, label, act, 31, 52); BtnText(b).alignment = TextAnchor.MiddleRight; BtnText(b).font = Gfx.fontTitle; BtnText(b).fontSize = 28; BtnText(b).color = new Color(0.86f, 0.83f, 0.88f); }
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
            Label(list, title, 18, GOLD, Gfx.fontUI);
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
    // kaydet / yükle ekranı; confirm = onay bekleyen yuva
    public void OpenSaves(bool save, string confirm = null)
    {
        bool fromMenu = Main.I.state != "play", fromDeath = PlayerController.I && PlayerController.I.dead;
        Open("saves", !fromMenu);
        if (fromMenu || fromDeath) Backdrop(0.62f);
        var slots = new List<string>();
        if (!save) foreach (var s in new[] { Save.AUTO, Save.QUICK, Save.PREV }) if (Save.Exists(s)) slots.Add(s);
        slots.AddRange(Save.SLOTS);
        var v = CenterPanel(new Vector2(780, 170 + slots.Count * 66));
        Title(v, save ? "KAYDET" : "YÜKLE");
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

    static void MakeSlider(Transform parent, float min, float max, float val, Action<float> cb)
    {
        var bg = Img(parent, Color.white, "Slider"); bg.color = new Color(0.02f, 0.02f, 0.025f, 1); var bl = bg.gameObject.AddComponent<Outline>(); bl.effectColor = new Color(0.6f, 0.6f, 0.6f, 0.6f); bl.effectDistance = new Vector2(1, -1);
        bg.gameObject.AddComponent<LayoutElement>().minHeight = 22;
        var s = bg.gameObject.AddComponent<Slider>();
        var fillArea = Node(bg.transform, "FillArea"); Fill(fillArea);
        Anchor(fillArea, Vector2.zero, Vector2.one, new Vector2(2, 3), new Vector2(-2, -3)); var fill = Img(fillArea, new Color(0.5f, 0.52f, 0.54f), "Fill"); Fill(fill.rectTransform);
        var handleArea = Node(bg.transform, "HandleArea"); Fill(handleArea);
        var handle = Img(handleArea, Color.white, "Handle"); handle.rectTransform.sizeDelta = new Vector2(9, 8);
        s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
        s.minValue = min; s.maxValue = max; s.value = val;
        s.onValueChanged.AddListener(x => cb(x));
    }

    // ================================================================= not
    public void ShowNote(string id)
    {
        Open("note");
        Sfx.Play("book");
        var p = PaperBg(Img(menuLayer, Color.white, "Parchment"));
        Place(p.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 480));
        var v = Node(p.transform, "Inner"); Anchor(v, Vector2.zero, Vector2.one, new Vector2(46, 36), new Vector2(-46, -34)); VList(v, 10);
        var t = Label(v, Data.ITEMS[id].name, 26, new Color(0.3f, 0.15f, 0.05f), Gfx.fontSC); t.GetComponent<Shadow>().enabled = false;
        Data.NOTES.TryGetValue(id, out var body);
        var bt = Label(v, body ?? "...", 20, new Color(0.18f, 0.1f, 0.04f), Gfx.fontBody); bt.GetComponent<Shadow>().enabled = false;
        bt.GetComponent<LayoutElement>().flexibleHeight = 1;
        Btn(v, "Kapat", () => { CloseMenu(); Main.I.story.OnNoteRead(id); });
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

    // bölüm sonu: göz açılır, bölüm adı belirir, seçimlerin sonucu ve düğme ardından gelir
    public void DemoEnd()
    {
        Open("demo", false); FullBg(new Color(0.01f, 0.003f, 0.02f, 0.72f)); Sfx.Play("bell", 0.8f, 0.8f); var seq = new List<CanvasGroup>();
        RectTransform Part(float y, float h, float w = 1100) { var r = Node(menuLayer, "Part"); Place(r, new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(w, h)); var g = r.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; seq.Add(g); return r; }
        void T(RectTransform p, string s, int size, Color c, Font f) { var t = Txt(p, s, size, c, f, TextAnchor.MiddleCenter); Fill(t.rectTransform); }
        var gl = Part(190, 300); var hi = Img(gl, new Color(0.45f, 0.2f, 0.8f, 0.4f)); hi.sprite = HaloSprite(); hi.raycastTarget = false; Fill(hi.rectTransform); endEye = Sprt(gl, Cap(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 96)).rectTransform; endEye.GetComponent<Image>().color = ABYSS;
        T(Part(112, 30), "B Ö L Ü M   I", 21, EMBER, Gfx.fontTitle); T(Part(52, 96), "YABANCI", 78, WHITE, Gfx.fontTitle);
        var ln = Part(-8, 20, 620); HLine(ln, 0, 0, 0.46f, 0.6f, 0.5f); HLine(ln, 0, 0.54f, 1, 0.6f, 0.5f); Sprt(ln, SmallCap(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 20)).color = EMBER;
        T(Part(-44, 34), "Kalp sustu. Çan hâlâ dokuz kez çalıyor.", 23, new Color(0.84f, 0.82f, 0.87f), null);
        string hand = Game.Flag("c1_hami_maren") ? "Maren'in eli" : Game.Flag("c1_hami_kul") ? "Külün eli" : "Hiç kimse";
        var row = Part(-118, 64, 760); int i = 0; foreach (var (k, v) in new[] { ("İLK GEDİK", Game.Flag("c1_sealed") ? "Kapandı" : "Açık kaldı"), ("SEÇTİĞİN EL", hand), ("SEVİYE", Game.level.ToString()) }) { var c = Node(row, "C"); Anchor(c, new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1), Vector2.zero, Vector2.zero); var a = Txt(c, k, 16, GREY, null, TextAnchor.UpperCenter); Fill(a.rectTransform); var b = Txt(c, v, 24, WHITE, Gfx.fontTitle, TextAnchor.LowerCenter); Fill(b.rectTransform); i++; }
        var bt = Part(-212, 50, 420); var btn = Btn(bt, "Dünyaya dön", CloseMenu, 25, 46); Fill((RectTransform)btn.transform); T(Part(-264, 26), "Bölüm II yolda", 17, GREY, null); StartCoroutine(EndCo(seq));
    }
    RectTransform endEye;
    IEnumerator EndCo(List<CanvasGroup> seq)
    {
        for (float t = 0; t < 5.5f; t += Time.unscaledDeltaTime)
        {
            if (curMenu != "demo" || !endEye) yield break; endEye.localScale = new Vector3(1, Mathf.SmoothStep(0.03f, 1, (t - 0.3f) / 1.1f), 1);
            for (int i = 0; i < seq.Count; i++) if (seq[i]) seq[i].alpha = Mathf.SmoothStep(0, 1, (t - (i == 0 ? 0 : 0.7f + i * 0.42f)) / 0.9f); yield return null;
        }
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
