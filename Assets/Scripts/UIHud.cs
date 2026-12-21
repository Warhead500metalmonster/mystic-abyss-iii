using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Oyun içi ekran: sade beyaz yazı, ince çizgi süsler, yalnızca gerektiğinde görünen çubuklar.
// Süslerin hepsi kendi çizimimizdir: Uçurum'un gözü ve kırık kristal.
public partial class UI
{
    static readonly Color WHITE = new(0.95f, 0.95f, 0.94f), GREY = new(0.63f, 0.6f, 0.64f), LINE = new(0.78f, 0.68f, 0.52f), EMBER = new(1f, 0.66f, 0.32f), ABYSS = new(0.72f, 0.5f, 1f), GREEN = new(0.5f, 0.85f, 0.5f), BONE = WHITE, PURPLE = new(0.78f, 0.6f, 1f);

    // ================================================================= çizgi süsler
    static readonly Dictionary<string, Sprite> orn = new();
    static Sprite Lines(string key, int w, int h, float th, (float, float, float, float)[] seg, Vector4 border = default, float bg = 0, int inset = 0)
    {
        if (orn.TryGetValue(key, out var sp) && sp) return sp;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float a = 0; var p = new Vector2(x + 0.5f, y + 0.5f);
                foreach (var (x0, y0, x1, y1) in seg) { Vector2 q = new(x0, y0), d = new Vector2(x1, y1) - q; float k = d.sqrMagnitude < 0.01f ? 0 : Mathf.Clamp01(Vector2.Dot(p - q, d) / d.sqrMagnitude); a = Mathf.Max(a, Mathf.Clamp01(th * 0.5f + 0.5f - (p - q - d * k).magnitude)); }
                float b = bg > 0 && x >= inset && y >= inset && x < w - inset && y < h - inset ? bg : 0, o = a + b * (1 - a), c = o > 0 ? a / o : 1; t.SetPixel(x, y, new Color(c * LINE.r, c * LINE.g, c * LINE.b, o));
            }
        t.Apply(); sp = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, border); orn[key] = sp; return sp;
    }

    // köşeleri örgülü pencere
    static Sprite PanelFrame(float alpha = 0.9f)
    {
        const int N = 64; var s = new List<(float, float, float, float)>();
        foreach (var (fx, fy) in new[] { (false, false), (true, false), (false, true), (true, true) })
        {
            // kırık köşe: kenar çizgisi köşede çatlar, içinde küçük bir kristal durur
            float X(float v) => fx ? N - v : v; float Y(float v) => fy ? N - v : v; void L(float a, float b, float c, float d) => s.Add((X(a), Y(b), X(c), Y(d)));
            L(22, 5, 32, 5); L(5, 22, 5, 32); L(22, 5, 14, 9); L(5, 22, 9, 14); L(5, 5, 14, 9); L(5, 5, 9, 14); L(14, 9, 9, 14); L(5, 5, 17, 17);
        }
        return Lines("panel" + alpha, N, N, 1.3f, s.ToArray(), new Vector4(24, 24, 24, 24), alpha, 5);
    }
    // çubuk ucu: iki ok ve aralarında kare
    static Sprite Cap() => Lines("cap", 46, 26, 1.6f, new[] { (2f, 13f, 12f, 5f), (12f, 5f, 24f, 3f), (24f, 3f, 36f, 8f), (36f, 8f, 45f, 13f), (2f, 13f, 12f, 21f), (12f, 21f, 24f, 23f), (24f, 23f, 36f, 18f), (36f, 18f, 45f, 13f), (23f, 6f, 20f, 13f), (20f, 13f, 23f, 20f), (23f, 6f, 26f, 13f), (26f, 13f, 23f, 20f) });
    static Sprite SmallCap() => Lines("scap", 24, 16, 1.4f, new[] { (1f, 8f, 7f, 3f), (7f, 3f, 15f, 4f), (15f, 4f, 23f, 8f), (1f, 8f, 7f, 13f), (7f, 13f, 15f, 12f), (15f, 12f, 23f, 8f), (10f, 4f, 10f, 12f) });
    static Sprite Mark() => Lines("mark", 34, 34, 1.8f, new[] { (3f, 17f, 13f, 9f), (13f, 9f, 31f, 17f), (3f, 17f, 13f, 25f), (13f, 25f, 31f, 17f), (13f, 9f, 11f, 17f), (11f, 17f, 13f, 25f), (13f, 9f, 16f, 17f), (16f, 17f, 13f, 25f) });
    static Sprite Tri() => Lines("tri", 22, 22, 2.4f, new[] { (3f, 17f, 19f, 17f), (3f, 17f, 11f, 3f), (19f, 17f, 11f, 3f), (7f, 14f, 15f, 14f), (9f, 11f, 13f, 11f), (11f, 14f, 11f, 6f) });
    static Sprite House() => Lines("house", 22, 22, 1.8f, new[] { (3f, 11f, 11f, 19f), (11f, 19f, 19f, 11f), (5f, 11f, 5f, 3f), (17f, 11f, 17f, 3f), (5f, 3f, 17f, 3f) });
    static Sprite Tower() => Lines("tower", 22, 22, 1.8f, new[] { (6f, 3f, 6f, 15f), (16f, 3f, 16f, 15f), (4f, 15f, 18f, 15f), (4f, 15f, 4f, 19f), (18f, 15f, 18f, 19f), (11f, 15f, 11f, 19f), (6f, 3f, 16f, 3f) });
    static Sprite Cave() => Lines("cave", 22, 22, 1.8f, new[] { (3f, 4f, 5f, 12f), (5f, 12f, 11f, 18f), (11f, 18f, 17f, 12f), (17f, 12f, 19f, 4f), (3f, 4f, 19f, 4f), (8f, 4f, 9f, 9f), (9f, 9f, 13f, 9f), (13f, 9f, 14f, 4f) });
    static Sprite Eye(int k) => Lines("eye" + k, 56, 28, 1.9f, k == 0 ? new[] { (4f, 14f, 28f, 10f), (28f, 10f, 52f, 14f) } : k == 1 ? new[] { (4f, 14f, 16f, 9f), (16f, 9f, 40f, 9f), (40f, 9f, 52f, 14f), (4f, 14f, 16f, 18f), (16f, 18f, 40f, 18f), (40f, 18f, 52f, 14f), (26f, 14f, 30f, 14f) }
        : new[] { (4f, 14f, 16f, 5f), (16f, 5f, 40f, 5f), (40f, 5f, 52f, 14f), (4f, 14f, 16f, 23f), (16f, 23f, 40f, 23f), (40f, 23f, 52f, 14f), (23f, 14f, 28f, 9f), (28f, 9f, 33f, 14f), (33f, 14f, 28f, 19f), (28f, 19f, 23f, 14f), (28f, 13f, 28f, 15f) });

    static Sprite gradH, gradV;
    // yumuşak geçişli zemin: H ortası dolu, V altı dolu
    static Sprite Grad(bool vertical)
    {
        ref var g = ref gradH; if (vertical) g = ref gradV; if (g) return g;
        int w = vertical ? 1 : 64, h = vertical ? 64 : 1; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < 64; i++) { float k = vertical ? 1 - (i + 0.5f) / 64 : 1 - Mathf.Abs((i + 0.5f) / 32 - 1); t.SetPixel(vertical ? 0 : i, vertical ? i : 0, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, k))); }
        t.Apply(); g = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f)); return g;
    }

    static Image Framed(Image i, Sprite s, float px = 1) { i.sprite = s; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1 / px; i.color = Color.white; return i; }
    static Image Sprt(Transform p, Sprite s, Vector2 anchor, Vector2 pos, Vector2 size, bool flip = false, float a = 1) { var i = Img(p, OnPaper(p) ? new Color(0.42f, 0.27f, 0.16f, a) : new Color(1, 1, 1, a), "Orn"); i.sprite = s; i.raycastTarget = false; Place(i.rectTransform, anchor, pos, size, new Vector2(0.5f, 0.5f)); if (flip) i.rectTransform.localScale = new Vector3(-1, 1, 1); return i; }
    static Image HLine(Transform p, float y, float x0 = 0, float x1 = 1, float a = 0.55f, float anchorY = 0) { var i = Img(p, OnPaper(p) ? new Color(SEPIA.r, SEPIA.g, SEPIA.b, a) : new Color(LINE.r, LINE.g, LINE.b, a), "Line"); i.raycastTarget = false; Anchor(i.rectTransform, new Vector2(x0, anchorY), new Vector2(x1, anchorY), new Vector2(0, y - 0.75f), new Vector2(0, y + 0.75f)); return i; }
    static Image VLine(Transform p, float x, float a = 0.5f) { var i = Img(p, new Color(LINE.r, LINE.g, LINE.b, a), "Line"); i.raycastTarget = false; Anchor(i.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(x - 0.75f, 0), new Vector2(x + 0.75f, 0)); return i; }

    static Sprite hoverBar, litBar, clearBar;
    static Sprite BtnFrame(int k)
    {
        Sprite Flat(ref Sprite s, float a, Color c) { if (s) return s; var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 64; i++) { float e = 1 - Mathf.Abs((i + 0.5f) / 32 - 1); t.SetPixel(i, 0, new Color(c.r, c.g, c.b, a * Mathf.SmoothStep(0, 1, e * 1.6f))); } t.Apply(); return s = Sprite.Create(t, new Rect(0, 0, 64, 1), new Vector2(0.5f, 0.5f)); }
        return k is 1 or 2 ? Flat(ref hoverBar, 0.42f, new Color(0.5f, 0.24f, 0.1f)) : k == 4 ? Flat(ref litBar, 0.3f, new Color(0.5f, 0.24f, 0.1f)) : Flat(ref clearBar, 0, Color.black);
    }
    static void Lit(Button b) { b.GetComponent<Image>().sprite = BtnFrame(4); BtnText(b).color = Color.white; BtnText(b).fontSize += 2; }

    static void Title(Transform v, string t) { var x = Label((RectTransform)v, t, 29, WHITE, Gfx.fontTitle); x.alignment = TextAnchor.MiddleCenter; Divider(v); }
    static void Divider(Transform v)
    {
        var r = Node(v, "Divider"); r.gameObject.AddComponent<LayoutElement>().minHeight = 14;
        HLine(r, 0, 0.04f, 0.46f, 0.5f, 0.5f); HLine(r, 0, 0.54f, 0.96f, 0.5f, 0.5f); Sprt(r, SmallCap(), new Vector2(0.48f, 0.5f), Vector2.zero, new Vector2(20, 16), true); Sprt(r, SmallCap(), new Vector2(0.52f, 0.5f), Vector2.zero, new Vector2(20, 16));
    }

    void Backdrop(float dark)
    {
        var bgt = Resources.Load<Texture2D>("UI/menu");
        if (bgt) { var ri = Node(menuLayer, "Backdrop").gameObject.AddComponent<RawImage>(); ri.texture = bgt; ri.color = new Color(0.7f, 0.72f, 0.8f); Fill(ri.rectTransform); }
        FullBg(new Color(0.01f, 0.012f, 0.02f, dark));
    }

    static readonly Dictionary<string, Sprite> icons = new();
    static Sprite Icon(string id) { if (icons.TryGetValue(id, out var s) && s) return s; var t = Resources.Load<Texture2D>("UI/Icons/" + (Data.ITEMS.TryGetValue(id, out var di) && di.icon != null ? di.icon : id)); return t ? icons[id] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 34) : null; }
    static Image IconImg(Transform p, string id, float size) { var i = Img(p, Color.white, "Icon"); i.sprite = Icon(id); i.enabled = i.sprite; i.preserveAspect = true; i.raycastTarget = false; i.rectTransform.sizeDelta = new Vector2(size, size); return i; }

    // ================================================================= çubuklar
    class Bar
    {
        public RectTransform root, fill; public CanvasGroup cg; public int align; public float shown, last = 1, hold, fl; public Image fimg; Color fc; public void Flash() { fl = 0.5f; }
        public void Set(float v, bool force, float dt)
        {
            v = Mathf.Clamp01(v); if (Mathf.Abs(v - last) > 0.0005f || v < 0.995f || force) hold = 2.2f; last = v; hold -= dt; shown = Mathf.Lerp(shown, v, 1 - Mathf.Exp(-dt * 14));
            cg.alpha = Mathf.MoveTowards(cg.alpha, hold > 0 ? 1 : 0, dt * 1.6f); float g = 1 - shown;
            fill.anchorMin = new Vector2(align == 0 ? g / 2 : align > 0 ? g : 0, 0); fill.anchorMax = new Vector2(align == 0 ? 1 - g / 2 : align > 0 ? 1 : shown, 1); if (fimg) { if (fc.a == 0) fc = fimg.color; fl -= dt; fimg.color = fl > 0 && Mathf.Repeat(fl, 0.16f) > 0.08f ? Color.white : fc; } fill.offsetMin = new Vector2(0, 3); fill.offsetMax = new Vector2(0, -3);
        }
    }
    Bar MakeBar(Transform p, Vector2 anchor, Vector2 pos, float w, float h, Color c, int align, bool caps = true)
    {
        var b = new Bar { root = Node(p, "Bar"), align = align, shown = 1 }; Place(b.root, anchor, pos, new Vector2(w, h)); b.cg = b.root.gameObject.AddComponent<CanvasGroup>(); b.cg.alpha = 0;
        var bg = Img(b.root, new Color(0.01f, 0.01f, 0.012f, 0.82f)); Fill(bg.rectTransform); var f = Img(b.root, c, "Fill"); b.fill = f.rectTransform; b.fimg = f; Fill(b.fill);
        var hi = Img(f.transform, new Color(1, 1, 1, 0.22f)); Anchor(hi.rectTransform, new Vector2(0, 0.55f), new Vector2(1, 0.9f), Vector2.zero, Vector2.zero);
        HLine(b.root, 0, 0, 1, 0.75f); HLine(b.root, 0, 0, 1, 0.75f, 1);
        if (caps) { Sprt(b.root, SmallCap(), new Vector2(0, 0.5f), new Vector2(-13, 0), new Vector2(28, 19), true); Sprt(b.root, SmallCap(), new Vector2(1, 0.5f), new Vector2(13, 0), new Vector2(28, 19)); }
        return b;
    }

    // ================================================================= ekran
    Bar hpB, mpB, spB, foeB, lvB, brB; RectTransform foeRoot, crossBox, banner, bannerEye; CanvasGroup hudGroup, bannerG; Text buffTxt, foeName, promptAct, promptName, ammoTxt, spellTxt, fpsLbl, bannerHead, bannerSub, objTxt; Image eye; Enemy foe; float foeT, slowT, fpsT, objT, lvT; int fpsN;
    readonly Queue<(string, string)> banners = new(); bool bannerBusy;

    void BuildHud()
    {
        hud = Node(root, "HUD"); Fill(hud); hud.gameObject.SetActive(false); hudGroup = hud.gameObject.AddComponent<CanvasGroup>();
        dmgFlash = Img(hud, new Color(0.5f, 0, 0, 0), "DamageFlash"); Fill(dmgFlash.rectTransform); dmgFlash.raycastTarget = false;
        crossBox = Node(hud, "Cross"); Place(crossBox, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
        foreach (var (p, s) in new[] { (new Vector2(0, -7), new Vector2(1.6f, 5)), (new Vector2(7, 2), new Vector2(5, 1.6f)), (new Vector2(-7, 2), new Vector2(5, 1.6f)) }) Place(Img(crossBox, new Color(0.95f, 0.95f, 0.95f, 0.7f)).rectTransform, new Vector2(0.5f, 0.5f), p, s);
        eye = Sprt(hud, Eye(0), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(62, 31)); eye.enabled = false;
        sneak = Txt(hud, "", 16, WHITE, null, TextAnchor.MiddleCenter); Place(sneak.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(300, 24));
        prompt = promptAct = Txt(hud, "", 20, EMBER, null, TextAnchor.MiddleCenter); Place(promptAct.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -118), new Vector2(600, 26));
        promptName = Txt(hud, "", 27, WHITE, Gfx.fontTitle, TextAnchor.MiddleCenter); Place(promptName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -146), new Vector2(700, 36));

        compass = Node(hud, "Compass"); Place(compass, new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(420, 26));
        var cb = Img(compass, new Color(0.05f, 0.035f, 0.02f, 0.9f)); cb.sprite = Grad(false); cb.raycastTarget = false; Anchor(cb.rectTransform, Vector2.zero, Vector2.one, new Vector2(-70, 0), new Vector2(70, 0));
        var cl = Img(compass, new Color(0.7f, 0.56f, 0.36f, 0.9f)); cl.sprite = Grad(false); cl.raycastTarget = false; Anchor(cl.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(-40, -1), new Vector2(40, 1));
        Sprt(compass, Cap(), new Vector2(0.5f, 0), new Vector2(0, -8), new Vector2(34, 19)).color = EMBER;

        foeRoot = Node(hud, "Foe"); Place(foeRoot, new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(340, 40)); foeB = MakeBar(foeRoot, new Vector2(0.5f, 1), Vector2.zero, 330, 10, new Color(0.66f, 0.1f, 0.08f), 0, false);
        foeName = Txt(foeRoot, "", 19, WHITE, Gfx.fontTitle, TextAnchor.MiddleCenter); Place(foeName.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 2), new Vector2(400, 26)); foeRoot.gameObject.SetActive(false);

        hpB = MakeBar(hud, new Vector2(0, 0), new Vector2(40, 66), 250, 17, new Color(0.62f, 0.09f, 0.07f), -1); mpB = MakeBar(hud, new Vector2(0, 0), new Vector2(40, 44), 205, 13, new Color(0.2f, 0.28f, 0.66f), -1); spB = MakeBar(hud, new Vector2(0, 0), new Vector2(40, 24), 205, 13, new Color(0.3f, 0.48f, 0.2f), -1); BuildBelt();
        brB = MakeBar(hud, new Vector2(0.5f, 0), new Vector2(0, 62), 180, 8, new Color(0.35f, 0.75f, 0.85f), 0, false);
        ammoTxt = Txt(hud, "", 19, WHITE, null, TextAnchor.LowerRight); Place(ammoTxt.rectTransform, new Vector2(1, 0), new Vector2(-24, 76), new Vector2(260, 26));
        buffTxt = Txt(hud, "", 16, new Color(1, 0.82f, 0.55f), null, TextAnchor.LowerLeft); Place(buffTxt.rectTransform, Vector2.zero, new Vector2(40, 92), new Vector2(520, 24), Vector2.zero);
        spellTxt = Txt(hud, "", 18, WHITE, null, TextAnchor.LowerRight); Place(spellTxt.rectTransform, new Vector2(1, 0), new Vector2(-24, 76), new Vector2(260, 26)); weap = spellTxt;

        msgBox = Node(hud, "Messages"); Place(msgBox, new Vector2(0, 1), new Vector2(30, -26), new Vector2(460, 240)); VList(msgBox, 1).childAlignment = TextAnchor.UpperLeft;
        fpsLbl = Txt(hud, "", 16, GREEN, null, TextAnchor.UpperRight); Place(fpsLbl.rectTransform, new Vector2(1, 1), new Vector2(-14, -10), new Vector2(120, 22));
        objective = objTxt = Txt(hud, "", 20, WHITE, null, TextAnchor.UpperCenter); Place(objTxt.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -222), new Vector2(640, 80));

        // duyuru: açılan göz, altında ad; yanlara doğru sönen koyu zemin
        banner = Node(hud, "Banner"); Place(banner, new Vector2(0.5f, 1), new Vector2(0, -122), new Vector2(700, 96)); bannerG = banner.gameObject.AddComponent<CanvasGroup>(); bannerG.alpha = 0;
        var bb = Img(banner, new Color(0.04f, 0.025f, 0.015f, 0.8f)); bb.sprite = Grad(false); bb.raycastTarget = false; Anchor(bb.rectTransform, Vector2.zero, Vector2.one, new Vector2(-60, 0), new Vector2(60, 0));
        foreach (int y in new[] { 0, 1 }) { var bl = Img(banner, new Color(0.7f, 0.56f, 0.36f, 0.5f)); bl.sprite = Grad(false); bl.raycastTarget = false; Anchor(bl.rectTransform, new Vector2(0, y), new Vector2(1, y), new Vector2(0, -0.8f), new Vector2(0, 0.8f)); }
        bannerEye = Sprt(banner, Cap(), new Vector2(0.5f, 1), Vector2.zero, new Vector2(62, 35)).rectTransform; bannerEye.GetComponent<Image>().enabled = false;
        bannerHead = Txt(banner, "", 18, EMBER, Gfx.fontTitle, TextAnchor.MiddleCenter); Anchor(bannerHead.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -50), new Vector2(0, -22)); bannerSub = Txt(banner, "", 36, WHITE, Gfx.fontTitle, TextAnchor.MiddleCenter); bannerSub.resizeTextForBestFit = true; bannerSub.resizeTextMinSize = 20; bannerSub.resizeTextMaxSize = 37; Anchor(bannerSub.rectTransform, Vector2.zero, Vector2.one, new Vector2(60, 8), new Vector2(-60, -48));
        lvB = MakeBar(hud, new Vector2(0.5f, 1), new Vector2(0, -216), 300, 8, new Color(0.8f, 0.66f, 0.4f), -1, false);

        subPanel = Node(hud, "Sub").gameObject; Place((RectTransform)subPanel.transform, new Vector2(0.5f, 0), new Vector2(0, 82), new Vector2(860, 70));
        subText = Txt(subPanel.transform, "", 23, WHITE, null, TextAnchor.LowerCenter); subText.supportRichText = true; Fill(subText.rectTransform); subPanel.SetActive(false);
        hintPanel = Panel(hud, new Color(0, 0, 0, 0.82f)).gameObject; Place((RectTransform)hintPanel.transform, new Vector2(0, 0.5f), new Vector2(26, 60), new Vector2(360, 96));
        hintText = Txt(hintPanel.transform, "", 18, WHITE, null, TextAnchor.MiddleCenter); Anchor(hintText.rectTransform, Vector2.zero, Vector2.one, new Vector2(20, 12), new Vector2(-20, -12)); hintPanel.SetActive(false);
        Game.QuestChanged += () => { if (objTxt) objT = 7; };
    }

    public void ApplyCfg()
    {
        GetComponent<CanvasScaler>().referenceResolution = new Vector2(1280, 720) / Cfg.Get("uiscale");
        compass.gameObject.SetActive(Cfg.On("compass")); crossBox.gameObject.SetActive(Cfg.On("cross")); fpsLbl.gameObject.SetActive(Cfg.On("fpsc"));
        if (!Cfg.subs) subPanel.SetActive(false); if (!Cfg.On("hints")) hintPanel.SetActive(false); slowT = 0;
    }

    // büyük ortalı duyuru: yeni görev, keşif, seviye
    public void Banner(string head, string sub) { banners.Enqueue((head, sub)); if (!bannerBusy) StartCoroutine(BannerCo()); }
    IEnumerator BannerCo()
    {
        bannerBusy = true;
        while (banners.Count > 0)
        {
            var (h, s) = banners.Dequeue(); bannerHead.text = h; bannerSub.text = s;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.5f) { bannerG.alpha = t; bannerEye.localScale = new Vector3(1, Mathf.SmoothStep(0.05f, 1, t), 1); banner.localScale = new Vector3(Mathf.Lerp(0.94f, 1, t), 1, 1); yield return null; }
            bannerG.alpha = 1; yield return new WaitForSeconds(banners.Count > 0 ? 1.7f : 2.8f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.6f) { bannerG.alpha = 1 - t; yield return null; }
            bannerG.alpha = 0;
        }
        bannerBusy = false;
    }

    void OnMessage(string t)
    {
        foreach (var (pre, head) in new[] { ("Yeni görev: ", "YENİ GÖREV"), ("Görev tamamlandı: ", "GÖREV TAMAMLANDI"), ("Keşfedildi: ", "KEŞFEDİLDİ") }) if (t.StartsWith(pre)) { Banner(head, t.Substring(pre.Length).ToUpper(TR)); return; }
        if (t.Contains("becerin yükseldi")) t = $"<color=#ffb45a>{t}</color>";
        var l = Txt(msgBox, Cfg.Keys(t), 19, WHITE); l.gameObject.AddComponent<LayoutElement>().minHeight = 25; msgs.Add((l, 4.5f));
        while (msgs.Count > 6) { if (msgs[0].t) Destroy(msgs[0].t.gameObject); msgs.RemoveAt(0); }
    }
    public static readonly System.Globalization.CultureInfo TR = new("tr-TR");
    public void HitFoe(Enemy e) { foe = e; foeT = 6; }

    static readonly string[][] POTS = { new[] { "potion_heal" }, new[] { "potion_mana" }, new[] { "potion_stam", "bread", "apple" } };
    static string PotFor(int i) { foreach (var id in POTS[i]) if (Game.Count(id) > 0) return id; return POTS[i][0]; }
    void UsePot(int i) { var id = PotFor(i); if (Game.Count(id) > 0) PlayerController.I.Drink(id); else Game.Msg(Data.ITEMS[id].name + " kalmadı."); }

    void UpdateHud(PlayerController p)
    {
        float dt = Time.unscaledDeltaTime; bool menu = curMenu != "" || dlgPanel.activeSelf; hudGroup.alpha = Mathf.MoveTowards(hudGroup.alpha, menu || !Cfg.On("hud") ? 0 : 1, menu ? 1 : dt * 4);
        bool fight = false; foreach (var e in Enemy.All) if (e.aggro && !e.dead && (e.transform.position - p.transform.position).sqrMagnitude < 900) { fight = true; break; }
        hpB.Set(Game.hp / Game.hpMax, true, dt); mpB.Set(Game.mp / Game.mpMax, true, dt); spB.Set(Game.sp / Game.spMax, true, dt); TickBelt(dt); lvT -= dt; lvB.Set((Game.levelProgress + 0.02f) / Game.LEVEL_NEED, false, dt); lvB.cg.alpha = lvT > 0 ? bannerG.alpha : 0; bool arms = curMenu == "" && !p.tp && !p.swimming; brB.Set(WaterFx.breath, false, dt); if (WaterFx.Under) brB.hold = 1; if (p.vm.gameObject.activeSelf != arms) p.vm.gameObject.SetActive(arms);
        fpsN++; fpsT += dt; if (fpsT > 0.5f) { if (fpsLbl.gameObject.activeSelf) fpsLbl.text = $"{fpsN / fpsT:F0} FPS"; fpsN = 0; fpsT = 0; }
        if (compass.gameObject.activeSelf) DrawCompass(p);
        // düşman adı ve canı: son vurulan ya da nişangâhtaki saldırgan
        foeT -= dt; if (foe && foe.dead && foeT > 1.2f) foeT = 1.2f;
        if (fight && (foeT < 4 || !foe || foe.dead)) foreach (var e in Enemy.All) { if (!e.aggro || e.dead) continue; var d = e.transform.position + Vector3.up - p.head.position; if (d.magnitude < 22 && Vector3.Angle(p.head.forward, d) < 9) { foe = e; foeT = 4; break; } }
        bool sf = foe && foeT > 0; if (foeRoot.gameObject.activeSelf != sf) foeRoot.gameObject.SetActive(sf); if (sf) { foeName.text = foe.ShownName.ToUpper(TR); foeB.Set(foe.hp / foe.hpMax, true, dt); foeB.cg.alpha = 1; }
        objT -= dt; string ob = Game.Objective(); objTxt.text = ob != "" && (objT > 0 || Cfg.On("obj")) && !lvBShown ? "◇  " + ob : ""; var oc = objTxt.color; oc.a = Cfg.On("obj") ? 0.9f : Mathf.Clamp01(objT); objTxt.color = oc;
        slowT -= dt; if (slowT > 0) return; slowT = 0.08f;
        var it = p.interactTarget; string pr = it != null && !(it is UnityEngine.Object o && o == null) && !p.frozen ? Cfg.Keys(it.Prompt()) : ""; int c = pr.IndexOf(": ");
        if (pr.StartsWith("[")) { int k = pr.IndexOf(']'); if (k > 0) { pr = pr.Substring(1, k - 1) + ")  " + pr.Substring(k + 1).Trim(); c = pr.IndexOf(": "); } }
        if (pr == "") { pr = p.KillPrompt(); if (pr != "") { pr = Pad.On ? Pad.Ico("atk") + "  " + pr : "Sol Tık)  " + pr; c = -1; } }
        promptAct.text = c > 0 ? pr.Substring(0, c) : pr; promptName.text = c > 0 ? pr.Substring(c + 2) : "";
        buffTxt.text = Craft.BuffText(); var w = Game.Weapon(); ammoTxt.text = ""; spellTxt.text = Game.spells.Count > 0 && (Game.mp < Game.mpMax - 0.5f || fight) ? Data.SPELLS[Game.spells[Game.curSpell % Game.spells.Count]].name + (Pad.On && Game.spells.Count > 1 ? "  " + Pad.Ico("spell") : "") : "";
        if (eye.enabled != p.crouch) eye.enabled = p.crouch; { bool cx = Cfg.On("cross") && (p.Aiming || p.act == PlayerController.Act.Cast || p.held) && !p.lockOn; if (crossBox.gameObject.activeSelf != cx) crossBox.gameObject.SetActive(cx); }
        if (p.crouch)
        {
            // göz, en yakın düşmanın seni duyma payına göre açılır
            float k = 0, n = p.Noise() * 1.6f; bool seen = false; foreach (var e in Enemy.All) { if (e.dead) continue; float d = Vector3.Distance(e.transform.position, p.transform.position); if (e.aggro && d < 45) seen = true; k = Mathf.Max(k, 1 - Mathf.Clamp01((d - n) / Mathf.Max(6, n * 1.3f))); }
            eye.sprite = Eye(seen ? 2 : k > 0.35f ? 1 : 0); sneak.text = seen ? "GÖRÜLDÜN" : "GİZLİ"; sneak.color = seen ? new Color(1, 0.5f, 0.42f) : WHITE;
        }
        else sneak.text = "";
    }
    bool lvBShown => lvT > 0 && bannerG.alpha > 0;

    void DrawCompass(PlayerController p)
    {
        const float W = 380, SPAN = 75; float head = p.yaw; int ti = 0, mi = 0; var pp = p.transform.position;
        float X(float b) => Mathf.DeltaAngle(head, b) / SPAN * W * 0.5f;
        foreach (var (n, b) in new[] { ("K", 0f), ("D", 90f), ("G", 180f), ("B", 270f) })
        {
            float x = X(b); if (Mathf.Abs(x) > W / 2) continue; if (ti >= compassTexts.Count) compassTexts.Add(Txt(compass, "", 21, WHITE, null, TextAnchor.MiddleCenter));
            var t = compassTexts[ti++]; t.gameObject.SetActive(true); t.text = n; var c = WHITE; c.a = Mathf.Clamp01((W / 2 - Mathf.Abs(x)) / 24); t.color = c; Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(30, 28));
        }
        void M(Vector3 pos, Sprite s, Color c, float size, float y = 0)
        {
            var d = pos - pp; float x = X(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); if (Mathf.Abs(x) > W / 2) return;
            if (mi >= compassMarks.Count) { var m0 = Img(compass, Color.white, "Mark"); m0.raycastTarget = false; compassMarks.Add(m0); }
            var m = compassMarks[mi++]; m.gameObject.SetActive(true); m.sprite = s; m.color = c; Place(m.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(size, size));
        }
        var w = Main.I.world;
        if (w && Main.I.levelName == "world") foreach (var po in w.pois.Values) { float d = Vector3.Distance(pp, po.pos); if (d < (World.Wild(po) ? 190 : 420) && d > 30) M(po.pos, po.kind is "town" or "village" ? House() : po.kind == "tower" ? Tower() : Cave(), Game.flags.ContainsKey("disc_" + po.id) ? WHITE : new Color(0.55f, 0.55f, 0.55f, 0.9f), World.Wild(po) ? 15 : 20); }
        foreach (var e in Enemy.All) if (e.aggro && !e.dead && (e.transform.position - pp).sqrMagnitude < 2500) M(e.transform.position, null, new Color(0.9f, 0.14f, 0.1f), 6);
        var tg = Game.QuestTarget(); if (tg.HasValue) M(tg.Value, Tri(), EMBER, 22, 4);
        for (int i = ti; i < compassTexts.Count; i++) compassTexts[i].gameObject.SetActive(false);
        for (int i = mi; i < compassMarks.Count; i++) compassMarks[i].gameObject.SetActive(false);
    }
}
