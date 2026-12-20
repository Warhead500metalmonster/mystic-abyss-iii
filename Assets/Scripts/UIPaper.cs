using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

// Parşömen görünüşü: parşömen üstündeki yazılar kendiliğinden mürekkep rengine döner.
public class Paper : MonoBehaviour { }
public class InkText : Text
{
    public static Color Ink(Color c)
    {
        float v = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), m = Mathf.Min(c.r, Mathf.Min(c.g, c.b)); if (v <= 0.52f) return c; Color r;
        if (v - m < 0.22f * v) r = Color.Lerp(new Color(0.36f, 0.25f, 0.17f), new Color(0.11f, 0.06f, 0.04f), Mathf.InverseLerp(0.55f, 0.9f, v)); else { Color.RGBToHSV(c, out float h, out float s, out _); r = Color.HSVToRGB(h < 0.14f ? h * 0.45f : h, Mathf.Min(1, s + 0.4f), 0.5f); }
        r.a = c.a; return r;
    }
    static string Map(string s) => string.IsNullOrEmpty(s) || s.IndexOf("<color=#", StringComparison.Ordinal) < 0 ? s : Regex.Replace(s.Replace("#f2ece0ff", "#4a3020ff").Replace("#7cc442ff", "#3f8a1cff").Replace("#e8523fff", "#b3271aff").Replace("#4a9de8ff", "#1f6bb5ff").Replace("#f4bd35ff", "#b07a08ff"), "<color=(#[0-9a-fA-F]{6})>", m => ColorUtility.TryParseHtmlString(m.Groups[1].Value, out var c) ? $"<color=#{ColorUtility.ToHtmlStringRGB(Ink(c))}>" : m.Value);
    public override Color color { get => base.color; set => base.color = Ink(value); }
    public override string text { get => base.text; set => base.text = Map(value); }
}

public partial class UI
{
    static readonly Color SEPIA = new(0.3f, 0.19f, 0.12f), RUST = new(0.55f, 0.2f, 0.08f);
    static Sprite paperS, borderS;
    static Sprite PaperSprite() { if (paperS) return paperS; var t = Resources.Load<Texture2D>("UI/paper"); float b = t.width * 0.12f; return paperS = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b)); }
    static Sprite Border() { if (borderS) return borderS; var t = Resources.Load<Texture2D>("UI/border"); t.filterMode = FilterMode.Point; float b = t.width / 3f; return borderS = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b)); }
    static bool OnPaper(Transform p) => p && p.GetComponentInParent<Paper>(true);

    // parşömen zemin + içte ince süslü çerçeve
    static Image PaperBg(Image i, bool frame = true)
    {
        i.sprite = PaperSprite(); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.4f; i.color = Color.white; i.gameObject.AddComponent<Paper>(); if (!frame) return i;
        var f = new GameObject("Frame", typeof(RectTransform)).AddComponent<Image>(); f.transform.SetParent(i.transform, false); f.sprite = Border(); f.type = Image.Type.Sliced; f.pixelsPerUnitMultiplier = 1.1f; f.color = new Color(SEPIA.r, SEPIA.g, SEPIA.b, 0.6f); f.raycastTarget = false; f.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; Anchor(f.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 12), new Vector2(-12, -12)); return i;
    }

    // sol kenarda kitap ayracı gibi duran sekmeler
    static string lastBook = "items";
    void Bookmarks(string cur)
    {
        lastBook = cur; float y = 170; foreach (var (id, n, ic, a) in new (string, string, string, Action)[] { ("items", "Eşyalar", "sword_steel", OpenItems), ("magic", "Büyüler", "firebolt", OpenMagic), ("skills", "Beceriler", "eye", OpenSkills), ("journal", "Günlük", "note_hermit", () => OpenJournal("quests")), ("map", "Harita", "map", OpenMap), ("favs", "Favoriler", "gem_ruby", OpenFavs) })
        {
            bool on = id == cur; var r = Node(menuLayer, "Bookmark"); Anchor(r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(-14, y - 27), new Vector2(on ? 58 : 46, y + 27)); y -= 60; var im = PaperBg(r.gameObject.AddComponent<Image>(), false); im.pixelsPerUnitMultiplier = 3; im.color = on ? new Color(1, 0.8f, 0.62f) : new Color(0.72f, 0.66f, 0.6f); im.raycastTarget = true;
            var ico = IconImg(r, ic, on ? 34 : 28); Place(ico.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(6, 0), Vector2.one * (on ? 34 : 28), new Vector2(0.5f, 0.5f)); var tip = Txt(menuLayer, n, 20, WHITE, Gfx.fontTitle, TextAnchor.MiddleLeft); Place(tip.rectTransform, new Vector2(0, 0.5f), new Vector2(66, y + 60), new Vector2(200, 30), new Vector2(0, 0.5f)); tip.enabled = false; tip.transform.SetAsLastSibling();
            Hook(r.gameObject, () => { tip.transform.SetAsLastSibling(); }, () => { if (!on) { Sfx.Play("book", 1.2f, 0.7f); a(); } }, null);
        }
    }
    public void OpenCross() { Sfx.Play("book", 1, 0.8f); switch (lastBook) { case "magic": OpenMagic(); break; case "skills": OpenSkills(); break; case "journal": OpenJournal("quests"); break; case "map": OpenMap(); break; case "favs": OpenFavs(); break; default: OpenItems(); break; } }

    // sağ altta hızlı kuşak: silah, büyü, üç iksir
    readonly System.Collections.Generic.List<(Image ic, Text n)> belt = new(); readonly System.Collections.Generic.List<Text> beltK = new(); float beltT;
    void BuildBelt()
    {
        for (int i = 0; i < 5; i++)
        {
            float s = i < 2 ? 50 : 36, x = i < 2 ? -24 - i * 58 : -144 - (i - 2) * 42; var r = Node(hud, "Slot"); Place(r, new Vector2(1, 0), new Vector2(x, 22), new Vector2(s, s), new Vector2(1, 0)); var bg = r.gameObject.AddComponent<Image>(); bg.color = new Color(0.06f, 0.04f, 0.03f, 0.72f); bg.raycastTarget = false;
            var f = Img(r, new Color(0.72f, 0.6f, 0.42f, 0.8f), "F"); f.sprite = Border(); f.type = Image.Type.Sliced; f.pixelsPerUnitMultiplier = 1.6f; f.raycastTarget = false; Fill(f.rectTransform); var ic = IconImg(r, "sword_steel", s - 14); Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (s - 14), new Vector2(0.5f, 0.5f)); var t = Txt(r, "", 15, WHITE, null, TextAnchor.LowerRight); Anchor(t.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-3, 0)); belt.Add((ic, t)); var k = Txt(r, "", i < 2 ? 22 : 19, WHITE, Gfx.fontUI, TextAnchor.LowerCenter); k.horizontalOverflow = HorizontalWrapMode.Overflow; k.verticalOverflow = VerticalWrapMode.Overflow; Anchor(k.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(-10, -6), new Vector2(10, 22)); beltK.Add(k);
        }
    }
    void TickBelt(float dt)
    {
        if ((beltT -= dt) > 0) return; beltT = 0.2f; void S(int i, string id, string n, bool dim) { var (ic, t) = belt[i]; var sp = id == "" ? null : Icon(id); ic.sprite = sp; ic.enabled = sp; ic.color = dim ? new Color(0.45f, 0.42f, 0.4f, 0.6f) : Color.white; t.text = n; }
        S(0, Game.eqWeapon, Game.Weapon().kind == "bow" ? Game.arrows.ToString() : "", false); string sp2 = Game.spells.Count > 0 ? Game.spells[Game.curSpell % Game.spells.Count] : ""; S(1, sp2, "", sp2 != "" && Game.mp < Game.SpellCost(sp2)); for (int i = 0; i < 3; i++) { string id = PotFor(2 - i); int c = Game.Count(id); S(2 + i, id, c > 0 ? c.ToString() : "", c == 0); } for (int i = 0; i < 5; i++) beltK[i].text = !Pad.On ? "" : Pad.Ico(i switch { 0 => "atk", 1 => "cast", 2 => "pot3", 3 => "pot2", _ => "pot1" });
    }
}
