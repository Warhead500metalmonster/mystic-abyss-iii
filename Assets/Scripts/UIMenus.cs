using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Menüler: yön menüsü, sütunlu eşya/büyü/ganimet/ticaret listeleri, dönen 3B eşya, Kalbin damarları, harita, günlük, konuşma.
public partial class UI
{
    class Item { public string id = "", name, sub = "", desc = ""; public int n = 1; public bool on, off; public (string, string)[] stats; public Action act, alt; }
    class Cat { public string name; public List<Item> rows = new(); }

    Func<List<Cat>> lmBuild; List<Cat> lmCats; string lmKind = ""; int lmCat, lmRow; RectTransform lmCatBox, lmRowBox, lmCard; ScrollRect lmScroll; Text lmStats; RawImage lmView; Image lmIcon;
    (string key, string txt)[] lmHints; Func<string> lmRight; Action lmBack; readonly List<Text> lmRowTx = new(); readonly List<Image> lmMarks = new(), lmBg = new();
    bool MenuPaused => !Main.I.HasArg("auto");
    void Pause() { if (MenuPaused) Time.timeScale = 0; }

    // ================================================================= alt şerit ve sütunlar
    static string K(string a) => $"<color=#ffb45a>[{Cfg.KeyName(a)}]</color>";
    void BottomBar(string left, Func<string> right)
    {
        var b = Img(menuLayer, new Color(0, 0, 0, 0.88f), "Bottom"); b.raycastTarget = false; Anchor(b.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 58)); HLine(b.transform, 0, 0, 1, 0.7f, 1);
        var l = Txt(b.transform, left, 18, GREY, null, TextAnchor.MiddleLeft); Anchor(l.rectTransform, Vector2.zero, Vector2.one, new Vector2(30, 0), Vector2.zero);
        lmStats = Txt(b.transform, right?.Invoke() ?? "", 19, GREY, null, TextAnchor.MiddleRight); Anchor(lmStats.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-30, 0)); lmRight = right;
    }
    static string Stats() { var w = Game.Weapon(); return $"Hasar <color=#ffffff>{(w.kind == "bow" ? (int)Game.BowDamage(1) : (int)Game.MeleeDamage(false))}</color>     Zırh <color=#ffffff>{(int)Game.ArmorValue()}</color>     Yük <color={(Game.CarryWeight() > Game.CarryMax() ? "#ff7a6a" : "#ffffff")}>{Game.CarryWeight():0}/{Game.CarryMax():0}</color>     Altın <color=#ffffff>{Game.gold}</color>"; }

    RectTransform Column(float x, float w, float alpha)
    {
        var c = Img(menuLayer, new Color(0.012f, 0.005f, 0.02f, alpha), "Column"); Anchor(c.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(x, 0), new Vector2(x + w, 0)); c.raycastTarget = true; VLine(c.transform, 0); VLine(c.transform, 4, 0.2f); VLine(c.transform, w - 4, 0.2f); VLine(c.transform, w); return c.rectTransform;
    }

    static void Hook(GameObject g, Action enter, Action left, Action right)
    {
        var et = g.AddComponent<EventTrigger>(); void A(EventTriggerType t, Action<PointerEventData> a) { var e = new EventTrigger.Entry { eventID = t }; e.callback.AddListener(d => a((PointerEventData)d)); et.triggers.Add(e); }
        A(EventTriggerType.PointerEnter, _ => enter?.Invoke()); A(EventTriggerType.PointerClick, d => { if (d.button == PointerEventData.InputButton.Right) right?.Invoke(); else left?.Invoke(); });
        // liste üstünde tekerlek kaydırmayı engelleme
        A(EventTriggerType.Scroll, d => { var sr = g.GetComponentInParent<ScrollRect>(); if (sr) sr.OnScroll(d); });
    }

    void OpenList(string kind, Func<List<Cat>> build, (string, string)[] hints, Action back = null)
    {
        bool same = curMenu == "list" && lmKind == kind; float sc = same && lmScroll ? lmScroll.verticalNormalizedPosition : 1; if (!same) { lmCat = 0; lmRow = 0; }
        Open("list", false); Pause(); lmKind = kind; lmBuild = build; lmHints = hints; lmBack = back; lmCats = build(); if (lmCats.Count == 0) lmCats.Add(new Cat { name = "BOŞ" });
        FullBg(new Color(0.012f, 0.003f, 0.025f, 0.86f)); lmCat = Mathf.Clamp(lmCat, 0, lmCats.Count - 1);
        var win = Panel(menuLayer, new Color(0, 0, 0, 0.9f)).rectTransform; Anchor(win, Vector2.zero, new Vector2(0, 1), new Vector2(54, 84), new Vector2(634, -40));
        lmCatBox = Node(win, "Cats"); Anchor(lmCatBox, new Vector2(0, 1), Vector2.one, new Vector2(18, -104), new Vector2(-18, -14)); lmRowBox = Node(win, "Rows"); Anchor(lmRowBox, Vector2.zero, Vector2.one, new Vector2(14, 16), new Vector2(-14, -112)); HLine(win, -108, 0.04f, 0.96f, 0.6f, 1);
        var view = Node(menuLayer, "View"); Place(view, new Vector2(1, 1), new Vector2(-96, -30), new Vector2(430, 400)); lmView = view.gameObject.AddComponent<RawImage>(); lmView.raycastTarget = false;
        lmCard = Panel(menuLayer, new Color(0, 0, 0, 0.86f)).rectTransform; Place(lmCard, new Vector2(1, 0), new Vector2(-86, 84), new Vector2(480, 196));
        var h = new List<string>(); foreach (var (k, t) in hints) h.Add($"<color=#ffb45a>[{k}]</color> {t}"); h.Add("<color=#ffb45a>[Esc]</color> Kapat"); BottomBar(string.Join("      ", h), Stats);
        DrawCats(); DrawRows(sc);
    }

    static string CatIcon(string n) => n switch { "HEPSİ" => "map", "SİLAHLAR" => "sword_steel", "GİYSİLER" => "armor_chain", "İKSİRLER" => "potion_heal", "KİTAPLAR" => "note_hermit", "ÇEŞİTLİ" => "gem_ruby", "YIKIM" => "firebolt", "ŞİFA" => "heal", "SATIN AL" => "gold", "SAT" => "pelt", "FAVORİLER" => "eye", _ => "gold" };
    void DrawCats()
    {
        foreach (Transform t in lmCatBox) Destroy(t.gameObject);
        int n = lmCats.Count; float w = Mathf.Min(92, 540f / n), x0 = -w * (n - 1) / 2;
        for (int i = 0; i < n; i++)
        {
            int ci = i; bool on = i == lmCat; var r = Node(lmCatBox, "Cat"); Place(r, new Vector2(0.5f, 1), new Vector2(x0 + i * w, 0), new Vector2(w - 6, 58)); var hit = r.gameObject.AddComponent<Image>(); hit.sprite = on ? BtnFrame(4) : null; hit.color = on ? Color.white : new Color(0, 0, 0, 0.004f);
            var ic = IconImg(r, CatIcon(lmCats[i].name), on ? 46 : 36); Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (on ? 46 : 36)); ic.color = on ? Color.white : new Color(0.62f, 0.58f, 0.68f);
            Hook(r.gameObject, () => { if (!on) ic.color = Color.white; lmCatName.text = lmCats[ci].name; }, () => PickCat(ci), null);
        }
        lmCatName = Txt(lmCatBox, lmCats[lmCat].name, 21, EMBER, Gfx.fontTitle, TextAnchor.LowerCenter); Anchor(lmCatName.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 30));
    }
    Text lmCatName;
    void PickCat(int i) { if (i == lmCat) return; lmCat = Mathf.Clamp(i, 0, lmCats.Count - 1); lmRow = 0; Sfx.Play("ui", 1.1f, 0.5f); DrawCats(); DrawRows(1); }

    void DrawRows(float scroll)
    {
        foreach (Transform t in lmRowBox) if (t.name is "Scroll" or "Empty") Destroy(t.gameObject);
        lmRowTx.Clear(); lmMarks.Clear(); lmBg.Clear(); var rows = lmCats[lmCat].rows;
        var list = Scroll(lmRowBox, out lmScroll); Anchor((RectTransform)list.parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); list.GetComponent<VerticalLayoutGroup>().spacing = 1; list.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 6, 0, 0);
        if (rows.Count == 0) { var e = Txt(lmRowBox, "Boş", 19, GREY, null, TextAnchor.MiddleCenter); e.name = "Empty"; Fill(e.rectTransform); }
        for (int i = 0; i < rows.Count; i++)
        {
            int ri = i; var r = rows[i]; var n = Node(list, "Row"); n.gameObject.AddComponent<LayoutElement>().minHeight = 41; var hit = n.gameObject.AddComponent<Image>(); hit.sprite = BtnFrame(4); hit.color = new Color(1, 1, 1, 0.004f); lmBg.Add(hit);
            var t = Txt(n, (r.n > 1 ? $"{r.name} ({r.n})" : r.name), 21, GREY, null, TextAnchor.MiddleLeft); Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(74, 0), new Vector2(-10, 0)); var ri0 = IconImg(n, r.id, 32); Place(ri0.rectTransform, new Vector2(0, 0.5f), new Vector2(32, 0), new Vector2(32, 32)); t.horizontalOverflow = HorizontalWrapMode.Overflow; lmRowTx.Add(t);
            if (r.sub != "") { var s = Txt(n, r.sub, 18, GREY, null, TextAnchor.MiddleRight); Anchor(s.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-44, 0)); }
            if (r.on) { var d = Txt(n, "◆", 14, EMBER, null, TextAnchor.MiddleLeft); Anchor(d.rectTransform, Vector2.zero, Vector2.one, new Vector2(13, 0), Vector2.zero); }
            var m = Sprt(n, Mark(), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(30, 30), true); m.enabled = false; m.color = EMBER; lmMarks.Add(m);
            Hook(n.gameObject, () => PickRow(ri, false), () => { PickRow(ri, false); Act(false); }, () => { PickRow(ri, false); Act(true); });
        }
        lmRow = Mathf.Clamp(lmRow, 0, Mathf.Max(0, rows.Count - 1)); Canvas.ForceUpdateCanvases(); lmScroll.verticalNormalizedPosition = scroll; viewId = null; PickRow(lmRow, false);
    }

    void PickRow(int i, bool follow)
    {
        var rows = lmCats[lmCat].rows; if (rows.Count == 0) { lmCard.gameObject.SetActive(false); ShowModel(""); return; }
        lmRow = Mathf.Clamp(i, 0, rows.Count - 1); for (int k = 0; k < lmRowTx.Count; k++) { bool on = k == lmRow; lmRowTx[k].color = on ? Color.white : rows[k].off ? new Color(0.42f, 0.42f, 0.42f) : GREY; lmMarks[k].enabled = on; lmBg[k].color = new Color(1, 1, 1, on ? 1 : 0.004f); }
        if (follow && rows.Count > 12) lmScroll.verticalNormalizedPosition = 1 - lmRow / (float)(rows.Count - 1);
        var r = rows[lmRow]; foreach (Transform t in lmCard) Destroy(t.gameObject); lmCard.gameObject.SetActive(true);
        var nm = Txt(lmCard, r.name.ToUpper(TR), 25, WHITE, Gfx.fontTitle, TextAnchor.UpperCenter); Anchor(nm.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(10, -56), new Vector2(-10, -16)); HLine(lmCard, -60, 0.08f, 0.92f, 0.7f, 1);
        var st = r.stats ?? new (string, string)[0]; var s = new List<string>(); foreach (var (a, b) in st) s.Add($"<size=16><color=#9d9d9b>{a}</color></size>  <size=27><color=#ffb45a>{b}</color></size>");
        var sl = Txt(lmCard, string.Join("       ", s), 20, WHITE, null, TextAnchor.MiddleCenter); Anchor(sl.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(10, -102), new Vector2(-10, -64));
        var ds = Txt(lmCard, r.desc, 18, new Color(0.8f, 0.8f, 0.79f), null, TextAnchor.UpperCenter); Anchor(ds.rectTransform, Vector2.zero, Vector2.one, new Vector2(26, 14), new Vector2(-26, -108));
        ShowModel(r.id);
    }
    void Act(bool alt) { var rows = lmCats[lmCat].rows; if (rows.Count == 0) return; var r = rows[lmRow]; var a = alt ? r.alt : r.act; if (a == null) return; Sfx.Play("ui"); a(); }
    void Relist() { if (curMenu == "list") OpenList(lmKind, lmBuild, lmHints, lmBack); }

    // ================================================================= dönen 3B eşya
    string viewId; Transform viewRoot; float viewSpin;
    void ShowModel(string id)
    {
        if (viewId == id && viewRoot) return; viewId = id;
        if (!previewCam)
        {
            previewRT = new RenderTexture(320, 300, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point }; previewCam = new GameObject("ItemCam").AddComponent<Camera>(); previewCam.targetTexture = previewRT; previewCam.clearFlags = CameraClearFlags.SolidColor; previewCam.backgroundColor = new Color(0, 0, 0, 0); previewCam.allowHDR = false;
            previewCam.transform.position = new Vector3(0, -5000, -3); previewCam.fieldOfView = 30; previewCam.farClipPlane = 12; previewCam.nearClipPlane = 0.1f;
            Gfx.PointLight(null, new Vector3(1.4f, -4998.6f, -2f), new Color(1, 0.95f, 0.86f), 8, 9, false, 0).transform.SetParent(previewCam.transform, true); Gfx.PointLight(null, new Vector3(-1.6f, -4999.6f, -1.2f), new Color(0.6f, 0.7f, 1f), 5, 8, false, 0).transform.SetParent(previewCam.transform, true); previewRoot = new GameObject("ItemRoot").transform; previewRoot.position = new Vector3(0, -5000, 0);
        }
        lmView.texture = previewRT; foreach (Transform c in previewRoot) Destroy(c.gameObject); viewRoot = new GameObject("Spin").transform; viewRoot.SetParent(previewRoot, false); viewSpin = 20; lmView.enabled = id != ""; if (id == "") return;
        GameObject g = null; Data.ITEMS.TryGetValue(id, out var it);
        if (it != null && it.type == "weapon") { g = Gfx.PackWeapon(it.kind, it.glow); g.transform.rotation = Quaternion.Euler(0, 0, it.kind == "bow" ? 0 : 0); }
        else if (it != null && it.type == "armor") { var pl = new GameObject("Player"); string old = Game.eqArmor; Game.eqArmor = id; CharModel.Spawn(Game.HeroModel(), pl.transform, 1.75f); Game.eqArmor = old; g = pl; }
        else { g = new GameObject("Item"); Ext.Item(id).transform.SetParent(g.transform, false); if (id is "pelt" or "lockpick" or "note_bandit" or "note_dead" or "stick" or "meat" or "gold") g.transform.rotation = Quaternion.Euler(-62, 0, 0); }
        if (!g) { lmView.enabled = false; return; }
        g.transform.SetParent(viewRoot, false); var b = Gfx.RenderBounds(g); float s = (it != null && it.type == "armor" ? 1.45f : it != null && it.type == "weapon" ? 1.5f : 0.95f) / Mathf.Max(0.01f, it != null && it.type == "armor" ? 1.75f : Mathf.Max(b.size.y, Mathf.Max(b.size.x, b.size.z)));
        if (it != null && it.type == "armor") { g.transform.localScale = Vector3.one * s; g.transform.localPosition = new Vector3(0, -0.72f, 0); viewSpin = 160; }
        else { var c = viewRoot.InverseTransformPoint(b.center); g.transform.localScale *= s; g.transform.localPosition = (g.transform.localPosition - c) * s; if (it?.type == "weapon" && b.size.z > b.size.y * 1.3f) viewRoot.localRotation = Quaternion.identity; }
    }

    // ================================================================= eşyalar
    Item ItemRow(InvEntry e, Action act, Action alt)
    {
        var it = Data.ITEMS[e.id]; var st = new List<(string, string)>(); if (it.type == "weapon") st.Add(("HASAR", $"{it.dmg:0}")); if (it.type == "armor") st.Add(("ZIRH", $"{it.armor:0}")); st.Add(("AĞIRLIK", $"{it.w:0.#}")); if (it.value > 0) st.Add(("DEĞER", it.value.ToString()));
        return new Item { id = e.id, name = it.name, n = e.n, on = Game.eqWeapon == e.id || Game.eqArmor == e.id, stats = st.ToArray(), desc = Desc(it), act = act, alt = alt };
    }
    static string Desc(ItemDef it)
    {
        var l = new List<string>(); if (it.type == "weapon") l.Add(it.speed >= 1.3f ? "Çok hızlı savrulur." : it.speed >= 1 ? "Dengeli ve hızlıdır." : it.speed >= 0.9f ? "Ağırlığını hissettirir." : "Yavaş ama yıkıcıdır."); if (it.glow) l.Add("Namlusunda Uçurum'un ışığı dolaşır."); if (it.magic > 1) l.Add("Büyülerin gücünü artırır.");
        if (it.heal > 0) l.Add($"{it.heal:0} can yeniler."); if (it.mana > 0) l.Add(it.type == "armor" ? $"En çok manayı {it.mana:0} artırır." : $"{it.mana:0} mana yeniler."); if (it.stam > 0) l.Add($"{it.stam:0} dayanıklılık yeniler."); if (it.type == "note") l.Add("Okunabilir."); if (it.type == "misc") l.Add("Satılabilir.");
        if (Game.Flag("fav_" + it.id)) l.Add("\n★ Favorilerde"); return string.Join(" ", l);
    }
    static readonly (string, string)[] CATS = { ("SİLAHLAR", "weapon"), ("GİYSİLER", "armor"), ("İKSİRLER", "potion"), ("KİTAPLAR", "note"), ("ÇEŞİTLİ", "misc") };
    List<Cat> InvCats(Func<InvEntry, bool> ok, Func<InvEntry, Action> act, Func<InvEntry, Action> alt, bool all = true)
    {
        var r = new List<Cat>(); var inv = Game.inv.FindAll(e => ok(e)); inv.Sort((a, b) => string.Compare(Data.ITEMS[a.id].name, Data.ITEMS[b.id].name, TR, System.Globalization.CompareOptions.None)); var ac = new Cat { name = "HEPSİ" }; foreach (var e in inv) ac.rows.Add(ItemRow(e, act(e), alt?.Invoke(e))); if (all) r.Add(ac);
        foreach (var (n, t) in CATS) { var c = new Cat { name = n }; foreach (var e in inv) if (Data.ITEMS[e.id].type == t) c.rows.Add(ItemRow(e, act(e), alt?.Invoke(e))); if (c.rows.Count > 0) r.Add(c); }
        return r;
    }
    public void OpenItems() => OpenList("items", () => InvCats(_ => true, e => () => { var id = e.id; Game.UseItem(id); if (Data.ITEMS[id].type != "note") Relist(); }, e => () => Drop(e.id)), new[] { ("Sol tık", "Kuşan / kullan"), ("Sağ tık", "Bırak"), ("F", "Favori") });
    void Drop(string id)
    {
        var it = Data.ITEMS[id]; if (it.type == "note") { Game.Msg("Bunu bırakmak istemezsin."); return; }
        var p = PlayerController.I; Game.RemoveItem(id); if (Main.I.world) Prop.Pickup(Main.I.world.transform, Main.I.world.Ground(p.transform.position + p.transform.forward * 1.2f), id); else Prop.Pickup(Main.I.dungeon.transform, p.transform.position + p.transform.forward * 1.1f, id); Sfx.Play("cloth"); Relist();
    }
    public void OpenFavs() => OpenList("favs", () =>
    {
        var c = new Cat { name = "FAVORİLER" }; foreach (var e in Game.inv) if (Game.Flag("fav_" + e.id)) c.rows.Add(ItemRow(e, () => { Game.UseItem(e.id); CloseMenu(); }, () => { Game.flags.Remove("fav_" + e.id); Relist(); }));
        foreach (var s in Game.spells) if (Game.Flag("fav_" + s)) c.rows.Add(SpellRow(s, true)); return new List<Cat> { c };
    }, new[] { ("Sol tık", "Kuşan"), ("Sağ tık", "Çıkar") });

    // ================================================================= büyüler
    Item SpellRow(string id, bool close = false)
    {
        var s = Data.SPELLS[id]; int idx = Game.spells.IndexOf(id); bool r = Game.curSpell == idx, l = Game.LeftSpell == id;
        return new Item { id = id, name = s.name, on = r || l, sub = r && l ? "Sağ · Sol" : r ? "Hazır" : l ? "Sol el" : "", stats = new[] { ("MANA", $"{Game.SpellCost(id):0}"), (s.heal > 0 ? "ŞİFA" : "HASAR", $"{Game.SpellPower(id):0}") }, desc = s.heal > 0 ? "Yaralarını kapatır." : id == "smite" ? "Karanlıktan gelenleri yakan ak ışık." : "Elinden bir alev oku fırlatır.", act = () => { Game.curSpell = idx; Game.Changed_(); if (close) CloseMenu(); else Relist(); }, alt = () => { Game.LeftSpell = l ? "" : id; PlayerController.I.RebuildViewmodel(); PlayerController.I.RebuildModel(); if (close) CloseMenu(); else Relist(); } };
    }
    public void OpenMagic() => OpenList("magic", () =>
    {
        var all = new Cat { name = "HEPSİ" }; foreach (var s in Game.spells) all.rows.Add(SpellRow(s)); var r = new List<Cat> { all };
        foreach (var (n, k) in new[] { ("YIKIM", "destruction"), ("ŞİFA", "restoration") }) { var c = new Cat { name = n }; foreach (var s in Game.spells) if (Data.SPELLS[s].skill == k) c.rows.Add(SpellRow(s)); if (c.rows.Count > 0) r.Add(c); } return r;
    }, new[] { ("Sol tık", $"Hazırla ({Cfg.KeyName("cast")})"), ("Sağ tık", "Sol ele al"), ("F", "Favori") });

    // ================================================================= ganimet ve ticaret
    public void OpenLoot(ILootable t)
    {
        OpenList("loot", () =>
        {
            var c = new Cat { name = t.LootName.ToUpper(TR) };
            if (t.LootGold > 0) c.rows.Add(new Item { id = "gold", name = "Altın", n = t.LootGold, stats = new[] { ("DEĞER", t.LootGold.ToString()) }, act = () => { Game.gold += t.LootGold; Game.Msg($"+{t.LootGold} altın"); t.LootGold = 0; Sfx.Play("coins"); After(); } });
            foreach (var e in t.Loot) { var en = e; var r = ItemRow(e, () => { Game.AddItem(en.id, en.n); t.Loot.Remove(en); Sfx.Play("pickup"); After(); }, null); r.on = false; c.rows.Add(r); }
            return new List<Cat> { c };
        }, new[] { (Cfg.KeyName("use"), "Al"), (Cfg.KeyName("cast"), "Hepsini al") });
        lootAll = () => { if (t.LootGold > 0) { Game.gold += t.LootGold; Game.Msg($"+{t.LootGold} altın"); Sfx.Play("coins"); t.LootGold = 0; } foreach (var e in t.Loot) Game.AddItem(e.id, e.n); t.Loot.Clear(); Sfx.Play("pickup"); if (t.IsGear) Main.I.story.OnGearTaken(); CloseMenu(); };
        void After() { if (t.IsGear && t.Loot.Count == 0) Main.I.story.OnGearTaken(); if (curMenu != "list") return; if (t.Loot.Count == 0 && t.LootGold == 0) CloseMenu(); else Relist(); }
    }
    Action lootAll;

    static readonly string[] STOCK = { "potion_heal", "potion_mana", "potion_stam", "arrows", "bread", "sword_steel", "axe_war", "mace_iron", "bow_long", "armor_leather", "armor_chain" }, RARE = { "dagger_glass", "robe_blue", "staff_oak" };
    static int Price(string id, bool buy)
    {
        float v = Data.ITEMS[id].value, k = 1f - (Game.Skill("speech") + Game.attrs["CHA"] * 0.2f) / 400f, b = Perks.Has("speech1") ? 0.12f : 0;
        return buy ? Mathf.Max(1, Mathf.RoundToInt(v * (1.2f * k + 0.3f) * (1 - b))) : Mathf.Max(0, Mathf.RoundToInt(v * (0.45f / k) * (1 + b)));
    }
    public void OpenTrade(Npc n) => OpenList("trade", () =>
    {
        var buy = new Cat { name = "SATIN AL" }; var sell = new Cat { name = "SAT" }; var st = new List<string>(STOCK); if (Perks.Has("speech3")) st.AddRange(RARE);
        foreach (var id in st)
        {
            string iid = id; int pr = Price(id, true); var r = ItemRow(new InvEntry { id = id, n = 1 }, () => { if (Game.gold < pr) { Game.Msg("Yeterli altının yok."); Sfx.Play("block", 1.4f, 0.4f); return; } Game.gold -= pr; Game.AddItem(iid); Game.UseSkill("speech", 0.6f); Sfx.Play("coins"); Relist(); }, null); r.on = false; r.sub = pr.ToString(); r.off = Game.gold < pr; buy.rows.Add(r);
        }
        foreach (var e in Game.inv)
        {
            var it = Data.ITEMS[e.id]; if (it.type == "note" || it.value <= 0 || (Game.eqWeapon == e.id || Game.eqArmor == e.id) && e.n <= 1) continue;
            int pr = Price(e.id, false); string iid = e.id; var r = ItemRow(e, () => { Game.RemoveItem(iid); Game.gold += pr; Game.UseSkill("speech", 0.6f); Sfx.Play("coins"); Relist(); }, null); r.sub = pr.ToString(); sell.rows.Add(r);
        }
        return new List<Cat> { buy, sell };
    }, new[] { ("Sol tık", "Al / sat"), ("A / D", "Sütun değiştir") });

    // ================================================================= yön menüsü
    public void OpenCross()
    {
        Open("cross", false); Pause(); FullBg(new Color(0.012f, 0.003f, 0.025f, 0.9f)); var c = Node(menuLayer, "C"); Place(c, new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(10, 10)); ring.Clear(); ringI = -1;
        var gl = Img(c, new Color(0.45f, 0.2f, 0.8f, 0.35f)); gl.sprite = HaloSprite(); gl.raycastTarget = false; Place(gl.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 460)); Sprt(c, BigEye(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 320)); pupil = Sprt(c, Pupil(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 170)).rectTransform; pupil.GetComponent<Image>().color = EMBER;
        ringName = Txt(c, "", 30, WHITE, Gfx.fontTitle, TextAnchor.MiddleCenter); Place(ringName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -236), new Vector2(600, 40));
        foreach (var (t, ic, p, a) in new (string, string, Vector2, Action)[] { ("EŞYALAR", "sword_steel", new(232, 124), OpenItems), ("BÜYÜLER", "firebolt", new(-232, 124), OpenMagic), ("BECERİLER", "eye", new(0, 190), OpenSkills), ("HARİTA", "map", new(-232, -124), OpenMap), ("GÜNLÜK", "note_hermit", new(232, -124), () => OpenJournal("quests")), ("FAVORİLER", "gem_ruby", new(0, -176), OpenFavs) })
        {
            int i = ring.Count; var r = Node(c, "Opt"); Place(r, new Vector2(0.5f, 0.5f), p, new Vector2(84, 84)); var f = Framed(r.gameObject.AddComponent<Image>(), PanelFrame(0.94f)); f.raycastTarget = true; var im = IconImg(r, ic, 50); Place(im.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50, 50)); ring.Add((r, t, a, p)); Hook(r.gameObject, () => RingSel(i), () => { Sfx.Play("ui"); a(); }, null);
        }
        RingSel(0); BottomBar("<color=#ffb45a>[Yön tuşları]</color> Seç      <color=#ffb45a>[Enter]</color> Aç      <color=#ffb45a>[Esc]</color> Kapat", () => $"{Game.pname}     Seviye <color=#ffffff>{Game.level}</color>     {(Main.I.levelName == "world" ? Game.ClockText() : "Uçurum")}     Altın <color=#ffffff>{Game.gold}</color>");
    }
    readonly List<(RectTransform r, string n, Action a, Vector2 p)> ring = new(); int ringI; Text ringName; RectTransform pupil; Vector2 pupilAt;
    void RingSel(int i) { ringI = i; for (int k = 0; k < ring.Count; k++) { ring[k].r.localScale = Vector3.one * (k == i ? 1.18f : 1); ring[k].r.GetComponent<Image>().color = k == i ? new Color(1, 0.8f, 0.55f) : Color.white; } ringName.text = ring[i].n; pupilAt = new Vector2(ring[i].p.x * 0.17f, ring[i].p.y * 0.14f); }
    // seçime doğru bakan göz: en yakın yöndeki kutuya geç
    void RingMove(Vector2 d) { int best = -1; float bs = 1e9f; for (int k = 0; k < ring.Count; k++) { if (k == ringI) continue; var v = ring[k].p - ring[ringI].p; float al = Vector2.Dot(v, d); if (al < 20) continue; float sc = v.magnitude * (2 - al / v.magnitude); if (sc < bs) { bs = sc; best = k; } } if (best >= 0) { RingSel(best); Sfx.Play("ui", 1.2f, 0.4f); } }
    static Sprite BigEye()
    {
        var s = new List<(float, float, float, float)>(); const int W = 320, H = 160; Vector2 P(float t, float k) => new(W / 2f + (t - 0.5f) * 300, H / 2f + Mathf.Sin(t * Mathf.PI) * k); foreach (var k in new[] { 68f, -68f, 58f, -58f }) for (int i = 0; i < 22; i++) { var a = P(i / 22f, k); var b = P((i + 1) / 22f, k); s.Add((a.x, a.y, b.x, b.y)); }
        for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14, b = (i + 1) * Mathf.PI / 14; s.Add((W / 2f + Mathf.Cos(a) * 52, H / 2f + Mathf.Sin(a) * 52, W / 2f + Mathf.Cos(b) * 52, H / 2f + Mathf.Sin(b) * 52)); if (i % 2 == 0) s.Add((W / 2f + Mathf.Cos(a) * 40, H / 2f + Mathf.Sin(a) * 40, W / 2f + Mathf.Cos(a) * 49, H / 2f + Mathf.Sin(a) * 49)); } return Lines("bigeye", W, H, 1.5f, s.ToArray());
    }
    static Sprite Pupil() => Lines("pupil", 36, 84, 2.2f, new[] { (18f, 2f, 8f, 42f), (8f, 42f, 18f, 82f), (18f, 82f, 28f, 42f), (28f, 42f, 18f, 2f), (18f, 20f, 14f, 42f), (14f, 42f, 18f, 64f), (18f, 64f, 22f, 42f), (22f, 42f, 18f, 20f) });

    // ================================================================= Kalbin Damarları: her beceri Kalp'ten çıkan bir damar, her yetenek damarda bir kristal
    int skI; Perks.P skP; RectTransform heartR, selR; Text perkTxt, skName; Bar skBar; readonly Dictionary<string, RectTransform> gems = new();
    static readonly Color FLESH = new(0.56f, 0.12f, 0.23f), BLOOD = new(0.95f, 0.22f, 0.34f), GEM = new(0.78f, 0.5f, 1f);
    Vector2 VeinAt(int sk, float r, float off) { float a = (90 - sk * 45 - 22.5f + off) * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(a) * 392 * r, Mathf.Sin(a) * 268 * r); }
    Vector2 GemAt(Perks.P p) => VeinAt(Array.IndexOf(Data.SKILLS, p.skill), 0.44f + (p.at.y + 1) * 0.275f, p.at.x * 25);
    public void OpenSkills()
    {
        if (Game.pendingLevels > 0) { OpenLevelUp(); return; }
        var sk = Data.SKILLS; skI = (skI + sk.Length) % sk.Length; Open("skills", false); Pause(); FullBg(new Color(0.022f, 0.004f, 0.014f, 1)); gems.Clear();
        var c = Node(menuLayer, "Veins"); Place(c, new Vector2(0.5f, 0.5f), new Vector2(-188, 24), new Vector2(10, 10), new Vector2(0.5f, 0.5f));
        var gl = Img(c, new Color(0.5f, 0.06f, 0.16f, 0.4f)); gl.sprite = HaloSprite(); gl.raycastTarget = false; Place(gl.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1150, 860));
        // damar: iki nokta arasında kıvrılan, uca doğru incelen parçalar
        void Vein(Vector2 a, Vector2 b, float w0, float w1, Color col, int seed)
        {
            var d = b - a; var nr = new Vector2(-d.y, d.x).normalized; var pr = a; const int K = 7; for (int k = 1; k <= K; k++)
            {
                float t = k / (float)K; var q = a + d * t + nr * ((Mathf.PerlinNoise(seed * 3.7f, t * 2.6f) - 0.5f) * d.magnitude * 0.55f * Mathf.Sin(t * Mathf.PI)); var e = q - pr; var l = Img(c, col, "Vein"); l.raycastTarget = false;
                Place(l.rectTransform, new Vector2(0.5f, 0.5f), (pr + q) / 2, new Vector2(e.magnitude + 1.5f, Mathf.Lerp(w0, w1, t)), new Vector2(0.5f, 0.5f)); l.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(e.y, e.x) * Mathf.Rad2Deg); pr = q;
            }
        }
        for (int i = 0; i < sk.Length; i++)
        {
            bool cur = i == skI; float dim = cur ? 1 : 0.62f; int ii = i; var ps = Perks.ALL.FindAll(p => p.skill == sk[ii]); Color Col(bool on) { var k = on ? BLOOD : FLESH; return new Color(k.r * dim, k.g * dim, k.b * dim, 1); }
            foreach (var p in ps) { bool has = Perks.Has(p.id); if (p.need == "") Vein(VeinAt(i, 0.16f, 0), GemAt(p), cur ? 11 : 8, cur ? 6 : 4, Col(has), i * 10); else Vein(GemAt(ps.Find(x => x.id == p.need)), GemAt(p), cur ? 5.5f : 4, 2.5f, Col(has), i * 10 + p.lvl); }
            // ince kılcallar
            for (int h = 0; h < 3; h++) { float r = 0.3f + h * 0.2f, o = (h % 2 == 0 ? 1 : -1) * (13 + h * 2); Vein(VeinAt(i, r, 0), VeinAt(i, r + 0.17f, o), 2.2f, 1, new Color(0.24f * dim, 0.05f * dim, 0.11f * dim, 1), i * 31 + h); }
            foreach (var p in ps)
            {
                var pp = p; bool has = Perks.Has(p.id), can = Perks.Can(p); if (has) { var g = Img(c, new Color(0.62f, 0.3f, 1f, cur ? 0.55f : 0.3f)); g.sprite = HaloSprite(); g.raycastTarget = false; Place(g.rectTransform, new Vector2(0.5f, 0.5f), GemAt(p), new Vector2(92, 92), new Vector2(0.5f, 0.5f)); }
                var m = Img(c, has ? GEM : can ? EMBER : new Color(0.42f, 0.36f, 0.46f), "Gem"); m.sprite = Crystal(); var cl = m.color * (has || can ? Mathf.Lerp(1, dim, 0.5f) : dim); cl.a = 1; m.color = cl; Place(m.rectTransform, new Vector2(0.5f, 0.5f), GemAt(p), new Vector2(26, 40) * (has ? 1.12f : 1) * (cur ? 1.1f : 0.85f), new Vector2(0.5f, 0.5f)); m.rectTransform.localRotation = Quaternion.Euler(0, 0, (p.at.x * 37 + p.lvl) % 22 - 11); gems[p.id] = m.rectTransform;
                Hook(m.gameObject, () => ShowPerk(pp), () => { if (Perks.Learn(pp)) { skP = pp; OpenSkills(); } else { ShowPerk(pp); Sfx.Play("block", 1.5f, 0.3f); } }, null);
            }
            var lb = Txt(c, $"{Data.SKILL_NAMES[sk[i]]}  <color=#ffb45a>{Game.Skill(sk[i])}</color>", cur ? 21 : 18, cur ? Color.white : GREY, null, TextAnchor.MiddleCenter); Place(lb.rectTransform, new Vector2(0.5f, 0.5f), VeinAt(i, 1.12f, 0), new Vector2(190, 28), new Vector2(0.5f, 0.5f)); lb.raycastTarget = true; Hook(lb.gameObject, () => lb.color = Color.white, () => TurnVein(ii - skI), null);
        }
        var ht = Img(c, Color.white, "Heart"); ht.sprite = HeartSprite(); ht.raycastTarget = false; heartR = ht.rectTransform; Place(heartR, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150), new Vector2(0.5f, 0.5f)); selR = Sprt(c, Cap(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92, 64)).rectTransform; selR.GetComponent<Image>().color = EMBER;
        // sağda seçili yeteneğin kartı
        var card = Panel(menuLayer, new Color(0, 0, 0, 0.9f)).rectTransform; Anchor(card, new Vector2(1, 0), Vector2.one, new Vector2(-372, 92), new Vector2(-36, -44)); skName = Txt(card, "", 27, WHITE, Gfx.fontTitle, TextAnchor.MiddleCenter); Anchor(skName.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(12, -78), new Vector2(-12, -30)); skName.resizeTextForBestFit = true; skName.resizeTextMaxSize = 28; skName.resizeTextMinSize = 16;
        skBar = MakeBar(card, new Vector2(0.5f, 1), new Vector2(0, -92), 240, 9, BLOOD, -1); float fr = Game.skills[sk[skI]] - Mathf.Floor(Game.skills[sk[skI]]); skBar.shown = fr; skBar.Set(fr, true, 0); skBar.cg.alpha = 1;
        perkTxt = Txt(card, "", 20, new Color(0.84f, 0.82f, 0.86f), null, TextAnchor.UpperCenter); Anchor(perkTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(26, 20), new Vector2(-26, -138));
        skName.text = $"{Data.SKILL_NAMES[sk[skI]].ToUpper(TR)}  {Game.Skill(sk[skI])}"; if (skP == null || skP.skill != sk[skI]) skP = Perks.ALL.Find(p => p.skill == sk[skI] && Perks.Can(p)) ?? Perks.ALL.Find(p => p.skill == sk[skI]); ShowPerk(skP);
        BottomBar("<color=#ffb45a>[A / D]</color> Damar      <color=#ffb45a>[W / S]</color> Kristal      <color=#ffb45a>[Sol tık / Enter]</color> Aç      <color=#ffb45a>[Esc]</color> Kapat", () => $"Can <color=#ffffff>{(int)Game.hpMax}</color>     Mana <color=#ffffff>{(int)Game.mpMax}</color>     Seviye <color=#ffffff>{Game.level}</color> ({Game.levelProgress}/6)     Yetenek puanı <color=#ffb45a>{Perks.Points}</color>");
    }
    void ShowPerk(Perks.P p)
    {
        skP = p; selR.anchoredPosition = GemAt(p); bool own = p.skill == Data.SKILLS[skI]; perkTxt.text = (own ? "" : $"<size=16><color=#9d9d9b>{Data.SKILL_NAMES[p.skill]}</color></size>\n") + $"<size=27><color=#ffffff>{p.name}</color></size>\n\n{p.desc}\n\n<color={(Perks.Has(p.id) ? "#c79bff" : Perks.Can(p) ? "#ffb45a" : "#8a8a8a")}>{Perks.Why(p)}</color>";
    }
    void TurnVein(int d) { skI += d; skP = null; Sfx.Play("ui", 0.8f, 0.6f); OpenSkills(); }
    void StepGem(int d) { var ps = Perks.ALL.FindAll(p => p.skill == Data.SKILLS[skI]); ShowPerk(ps[(Mathf.Max(0, ps.IndexOf(skP)) + d + ps.Count) % ps.Count]); Sfx.Play("ui", 1.2f, 0.4f); }
    void BeatHeart() { if (!heartR) return; float t = Time.unscaledTime % 1.7f, b = Mathf.Exp(-t * 7) + (t > 0.28f ? 0.7f * Mathf.Exp(-(t - 0.28f) * 7) : 0); heartR.localScale = Vector3.one * (1 + b * 0.09f); heartR.GetComponent<Image>().color = Color.Lerp(new Color(0.72f, 0.62f, 0.7f), Color.white, b); }

    static Sprite halo, crystal, heartSp;
    static Sprite HaloSprite() { if (!halo) { const int N = 64; var t = new Texture2D(N, N); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float k = Mathf.Clamp01(1 - new Vector2(x - 31.5f, y - 31.5f).magnitude / 31); t.SetPixel(x, y, new Color(1, 1, 1, k * k)); } t.Apply(); halo = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f)); } return halo; }
    static Sprite Crystal()
    {
        if (crystal) return crystal; const int W = 26, H = 40; var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float v = (y + 0.5f) / H, u = (x + 0.5f) / W * 2 - 1, w = v < 0.3f ? v / 0.3f : v > 0.62f ? (1 - v) / 0.38f : 1; w *= 0.92f; float a = Mathf.Abs(u) < w ? 1 : 0, s = u < -0.32f * w ? 0.62f : u > 0.38f * w ? 0.4f : 0.9f; if (v > 0.62f) s *= 1.12f; else if (v < 0.3f) s *= 0.78f; if (Mathf.Abs(u + 0.32f * w) < 0.06f) s = 1; if (a > 0 && Mathf.Abs(u) > w - 0.13f) s *= 0.5f; t.SetPixel(x, y, new Color(s, s, s, a));
            }
        t.Apply(); return crystal = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f));
    }
    // Uçurumun Kalbi: kıvrımlı et yumrusu, ortasında dikey yarık
    static Sprite HeartSprite()
    {
        if (heartSp) return heartSp; const int N = 72; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2 - 1, v = (y + 0.5f) / N * 2 - 1, an = Mathf.Atan2(v, u), r = Mathf.Sqrt(u * u + v * v), e = 0.7f + 0.13f * Mathf.Sin(an * 3 + 0.6f) + 0.07f * Mathf.Sin(an * 7 + 2); if (r > e) { t.SetPixel(x, y, Color.clear); continue; }
                float n = Mathf.PerlinNoise(u * 4 + 9, v * 4 + 5), f = Mathf.Abs(Mathf.Sin((n * 5 + r * 3) * Mathf.PI)), l = Mathf.Clamp01(0.55f + v * 0.35f - u * 0.2f) * Mathf.Lerp(0.45f, 1, f) * Mathf.Clamp01((e - r) * 7 + 0.25f); var c = Color.Lerp(new Color(0.2f, 0.02f, 0.08f), new Color(0.86f, 0.17f, 0.3f), l);
                float sl = Mathf.Abs(u + 0.06f * Mathf.Sin(v * 7)) / Mathf.Max(0.02f, 0.15f * (1 - v * v * 5)); if (v * v < 0.2f && sl < 1) c = Color.Lerp(new Color(0.95f, 0.75f, 1f), new Color(0.6f, 0.2f, 0.95f), sl); else if (v * v < 0.24f && sl < 1.7f) c *= 0.4f; c.a = 1; t.SetPixel(x, y, c);
            }
        t.Apply(); return heartSp = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
    }

    public void OpenLevelUp()
    {
        Open("level"); Pause(); var v = CenterPanel(new Vector2(620, 380)); Title(v, $"SEVİYE {Game.level + 1}"); Label(v, "Güçlenecek yanını seç. Bir de yetenek puanı kazanacaksın.", 20, GREY).alignment = TextAnchor.MiddleCenter;
        foreach (var (n, a, b, d) in new[] { ("CAN", "CON", "STR", "Daha çok darbeye dayanırsın"), ("MANA", "INT", "WIS", "Daha çok büyü yaparsın"), ("DAYANIKLILIK", "DEX", "CON", "Daha uzun koşar, daha çok vurursun") })
        {
            string aa = a, bb = b, nn = n; Btn(v, $"{n}     <size=17><color=#9d9d9b>{d}</color></size>", () => { string k = "lv_" + nn; Game.flags[k] = (Game.flags.TryGetValue(k, out var o) && o is int i ? i : 0) + 1; Perks.Points++; Game.DoLevelUp(aa, bb); Sfx.Play("level"); OpenSkills(); }, 26, 56);
        }
    }

    // ================================================================= harita
    Texture2D mapTex; RectTransform mapR; float mapZoom = 1.5f; Vector2 mapOff;
    public void OpenMap()
    {
        Open("map", false); Pause(); FullBg(new Color(0.01f, 0.012f, 0.018f, 1)); var w = Main.I.world;
        if (!w || Main.I.levelName != "world") { var t = Txt(menuLayer, "Uçurumun içinde harita işe yaramaz.", 26, GREY, null, TextAnchor.MiddleCenter); Fill(t.rectTransform); BottomBar("<color=#ffb45a>[Esc]</color> Kapat", null); return; }
        Vector2 center = new(150, -50); const float SIZE = 2000; if (!mapTex) mapTex = MapTexture(w, center, SIZE);
        mapR = Node(menuLayer, "Map"); Place(mapR, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280, 1280)); var raw = mapR.gameObject.AddComponent<RawImage>(); raw.texture = mapTex; var pl = PlayerController.I; Vector2 U(Vector3 p) => new((p.x - center.x) / SIZE * 1280, (p.z - center.y) / SIZE * 1280); mapOff = -U(pl.transform.position);
        var et = mapR.gameObject.AddComponent<EventTrigger>(); void A(EventTriggerType k, Action<PointerEventData> a) { var e = new EventTrigger.Entry { eventID = k }; e.callback.AddListener(d => a((PointerEventData)d)); et.triggers.Add(e); } A(EventTriggerType.Drag, d => { mapOff += d.delta / canvas.scaleFactor / mapZoom; MapMove(); }); A(EventTriggerType.Scroll, d => { mapZoom = Mathf.Clamp(mapZoom * (d.scrollDelta.y > 0 ? 1.15f : 0.87f), 0.75f, 3.2f); MapMove(); });
        string goName = null; var info = Txt(menuLayer, "", 24, WHITE, null, TextAnchor.LowerCenter); Place(info.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 76), new Vector2(900, 60)); bool free = Main.I.story.stage == "free";
        foreach (var po in w.pois.Values)
        {
            bool disc = Game.flags.ContainsKey("disc_" + po.id), known = disc || po.id == "varnhold" && Game.quests.ContainsKey("main") || po.id == "tower" && Game.Flag("greta_tower") || po.id == "camp" && Game.Flag("c1_leads") || Game.flags.ContainsKey("know_" + po.id); if (!known) continue; bool small = World.Wild(po);
            var p = po; string nm = po.name; var m = Sprt(mapR, po.kind is "town" or "village" ? House() : po.kind == "tower" ? Tower() : Cave(), new Vector2(0.5f, 0.5f), U(po.pos), small ? new Vector2(17, 17) : new Vector2(26, 26)); m.color = disc ? Color.white : new Color(0.1f, 0.1f, 0.1f, 0.8f); m.raycastTarget = true; m.name = "Pin"; bool can = disc && free && po.id != "abyss" && !(po.id == "dunmere" && Game.Flag("dunmere_hostile"));
            var lb = Txt(m.transform, small ? "" : nm, 17, WHITE, null, TextAnchor.UpperCenter); Place(lb.rectTransform, new Vector2(0.5f, 0), new Vector2(0, -4), new Vector2(240, 24), new Vector2(0.5f, 1));
            Hook(m.gameObject, () => { info.text = nm.ToUpper(TR) + (can ? "\n<size=18><color=#b8b8b6>Hızlı yolculuk için tıkla</color></size>" : ""); m.rectTransform.sizeDelta = small ? new Vector2(25, 25) : new Vector2(34, 34); }, () => { if (!can) return; if (goName == nm) Main.I.FastTravel(p.pos, p.name); else { goName = nm; info.text = $"{nm.ToUpper(TR)}\n<size=18><color=#ffffff>Yola çıkmak için yeniden tıkla</color></size>"; } }, null);
        }
        var tg = Game.QuestTarget(); if (tg.HasValue) { var q = Sprt(mapR, Tri(), new Vector2(0.5f, 0.5f), U(tg.Value) + new Vector2(0, 24), new Vector2(28, 28)); q.name = "Pin"; }
        var me = Sprt(mapR, Tri(), new Vector2(0.5f, 0.5f), U(pl.transform.position), new Vector2(24, 30)); me.name = "Pin"; me.color = new Color(1, 0.85f, 0.45f); me.rectTransform.localRotation = Quaternion.Euler(0, 0, 180 - pl.yaw);
        BottomBar("<color=#ffb45a>[Sürükle]</color> Gezdir      <color=#ffb45a>[Tekerlek]</color> Yakınlaş      <color=#ffb45a>[Esc]</color> Kapat", () => Game.ClockText()); MapMove();
    }
    void MapMove() { float lim = 640 - 300 / mapZoom; mapOff = new Vector2(Mathf.Clamp(mapOff.x, -lim, lim), Mathf.Clamp(mapOff.y, -lim, lim)); mapR.localScale = Vector3.one * mapZoom; mapR.anchoredPosition = mapOff * mapZoom; foreach (Transform t in mapR) if (t.name == "Pin") t.localScale = Vector3.one / mapZoom; }
    // kabartmalı harita: yamaç ışığı, orman, su ve yollar
    static Texture2D MapTexture(World w, Vector2 c, float size)
    {
        const int N = 400; var t = new Texture2D(N, N, TextureFormat.RGB24, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; var h = new float[N + 1, N + 1]; float st = size / N; for (int y = 0; y <= N; y++) for (int x = 0; x <= N; x++) h[x, y] = w.RawHeight(c.x + (x / (float)N - 0.5f) * size, c.y + (y / (float)N - 0.5f) * size);
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float a = h[x, y], s = Mathf.Clamp((h[x, y] - h[x + 1, y] + h[x, y + 1] - a) / st * 0.9f, -0.6f, 0.6f), wx = c.x + (x / (float)N - 0.5f) * size, wz = c.y + (y / (float)N - 0.5f) * size, f = Mathf.PerlinNoise(wx * 0.006f + 1031.7f, wz * 0.006f + 1017.3f); var k = Color.Lerp(new Color(0.3f, 0.34f, 0.24f), new Color(0.16f, 0.22f, 0.17f), Mathf.Clamp01((f - 0.45f) * 5)); k = Color.Lerp(k, new Color(0.42f, 0.4f, 0.37f), Mathf.Clamp01((a - 22) / 26)); k = Color.Lerp(k, new Color(0.82f, 0.85f, 0.88f), Mathf.Clamp01((a - 50) / 16));
                if (a < World.WATER_Y) k = new Color(0.1f, 0.17f, 0.23f); else k *= 1 + s; float ed = Mathf.Min(Mathf.Min(x, N - x), Mathf.Min(y, N - y)) / 40f; k = Color.Lerp(new Color(0.01f, 0.012f, 0.018f), k, Mathf.Clamp01(ed)); t.SetPixel(x, y, k);
            }
        foreach (var r in w.roads) for (int i = 0; i < r.Count - 1; i++) for (float q = 0; q <= 1; q += 0.03f) { var p = Vector2.Lerp(r[i], r[i + 1], q); int px = (int)((p.x - c.x) / size * N + N / 2), py = (int)((p.y - c.y) / size * N + N / 2); if (px > 8 && py > 8 && px < N - 8 && py < N - 8) t.SetPixel(px, py, new Color(0.55f, 0.47f, 0.34f)); }
        t.Apply(); return t;
    }

    // ================================================================= günlük: görevler / istatistik / sistem
    string jrTab = "quests", jrSel = "";
    public void OpenPause() => OpenJournal("system");
    public void OpenJournal(string tab)
    {
        jrTab = tab; Open("journal", false); Time.timeScale = tab == "system" || MenuPaused ? 0 : 1; FullBg(new Color(0.012f, 0.003f, 0.025f, 0.9f));
        var bar = Img(menuLayer, new Color(0, 0, 0, 0.85f), "Top"); Anchor(bar.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -74), Vector2.zero); HLine(bar.transform, 0, 0, 1, 0.7f); float x = -260;
        foreach (var (id, n) in new[] { ("quests", "GÖREVLER"), ("stats", "İSTATİSTİK"), ("system", "SİSTEM") }) { var iid = id; var r = Node(bar.transform, "Tab"); Place(r, new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(240, 60)); x += 260; r.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.004f); var t = Txt(r, n, tab == id ? 29 : 21, tab == id ? Color.white : GREY, Gfx.fontTitle, TextAnchor.MiddleCenter); Fill(t.rectTransform); Hook(r.gameObject, () => t.color = Color.white, () => { Sfx.Play("ui"); OpenJournal(iid); }, null); }
        BottomBar($"<color=#ffb45a>[A / D]</color> Sekme      <color=#ffb45a>[Esc]</color> Kapat", () => $"{Game.pname}     Seviye <color=#ffffff>{Game.level}</color>     {(Main.I.levelName == "world" ? Game.ClockText() : "Uçurum")}");
        if (tab == "quests") JrQuests(); else if (tab == "stats") JrStats(); else JrSystem();
    }
    void JrQuests()
    {
        var left = Column(60, 400, 0.92f); left.offsetMin = new Vector2(60, 58); left.offsetMax = new Vector2(460, -74); var right = Img(menuLayer, new Color(0.01f, 0.004f, 0.018f, 0.9f)).rectTransform; Anchor(right, Vector2.zero, Vector2.one, new Vector2(480, 58), new Vector2(-60, -74));
        var ids = new List<string>(Game.quests.Keys); ids.Sort((a, b) => Game.quests[a].done.CompareTo(Game.quests[b].done)); if (!ids.Contains(jrSel)) jrSel = Game.activeQuest != "" ? Game.activeQuest : ids.Count > 0 ? ids[0] : "";
        var list = Scroll(left, out _); Anchor((RectTransform)list.parent, Vector2.zero, Vector2.one, new Vector2(8, 10), new Vector2(-8, -20)); bool head = false;
        foreach (var id in ids)
        {
            var q = Game.quests[id]; if (q.done && !head) { head = true; Label(list, "   TAMAMLANAN", 17, GREY); } string i2 = id; var b = Btn(list, (Game.activeQuest == id ? "▸ " : "   ") + q.title, () => { jrSel = i2; if (!Game.quests[i2].done) Game.activeQuest = i2; OpenJournal("quests"); }, id == jrSel ? 24 : 21, 38); BtnText(b).alignment = TextAnchor.MiddleLeft; BtnText(b).color = id == jrSel ? Color.white : q.done ? new Color(0.45f, 0.45f, 0.45f) : GREY;
        }
        if (jrSel == "") { var e = Txt(right, "Günlüğün boş.", 22, GREY, null, TextAnchor.MiddleCenter); Fill(e.rectTransform); return; }
        var s = Game.quests[jrSel]; var v = Node(right, "V"); Anchor(v, Vector2.zero, Vector2.one, new Vector2(50, 20), new Vector2(-50, -34)); VList(v, 8); Title(v, s.title.ToUpper(TR));
        for (int i = s.log.Count - 1; i >= Mathf.Max(0, s.log.Count - 6); i--) { bool cur = i == s.log.Count - 1 && !s.done; Label(v, (cur ? "◇  " : "◆  ") + s.log[i], cur ? 22 : 19, cur ? WHITE : new Color(0.52f, 0.52f, 0.52f)); }
        if (!s.done) Label(v, Game.activeQuest == jrSel ? "Pusulada bu görev gösteriliyor." : "", 17, GREY);
    }
    void JrStats()
    {
        var v = Node(menuLayer, "V"); Place(v, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 520)); var bg = v.gameObject.AddComponent<Image>(); bg.color = new Color(0, 0, 0, 0.75f); VList(v, 5, 36); Title(v, Game.pname.ToUpper(TR)); Label(v, $"{Data.RACES[Game.race].name} {Data.CLASSES[Game.cls].name}", 20, GREY).alignment = TextAnchor.MiddleCenter;
        int done = 0, disc = 0, perk = 0; foreach (var q in Game.quests.Values) if (q.done) done++; foreach (var f in Game.flags.Keys) { if (f.StartsWith("disc_")) disc++; if (f.StartsWith("perk_") && f != "perk_points") perk++; }
        foreach (var (a, b) in new[] { ("Seviye", $"{Game.level}"), ("Tamamlanan görev", $"{done}"), ("Keşfedilen yer", $"{disc}"), ("Öldürülen düşman", $"{Game.kills}"), ("Öğrenilen yetenek", $"{perk}"), ("Altın", $"{Game.gold}"), ("Geçen süre", $"{(int)(Save.Played / 3600)} sa {(int)(Save.Played / 60) % 60} dk"), ("Geçen gün", $"{Game.day}") }) { var r = Row(v, 34); Txt(r, a, 21, GREY, null, TextAnchor.MiddleLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1; Txt(r, b, 23, WHITE, null, TextAnchor.MiddleRight).gameObject.AddComponent<LayoutElement>().preferredWidth = 220; }
    }
    void JrSystem()
    {
        var c = Column(0, 420, 0.92f); c.anchorMin = new Vector2(0.5f, 0); c.anchorMax = new Vector2(0.5f, 1); c.offsetMin = new Vector2(-210, 58); c.offsetMax = new Vector2(210, -74); var v = Node(c, "V"); Place(v, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(390, 440)); VList(v, 6); bool can = Save.Can();
        foreach (var (n, a, on) in new (string, Action, bool)[] { ("Devam Et", CloseMenu, true), ("Hızlı Kayıt", () => { Save.Write(Save.QUICK); CloseMenu(); }, can), ("Kaydet", () => OpenSaves(true), can), ("Yükle", () => OpenSaves(false), true), ("Ayarlar", () => OpenSettings(false), true), ("Kontroller", () => OpenSettings(false, "kontrol"), true), ("Ana Menü", () => { if (Save.Can()) Save.Write(Save.AUTO); Time.timeScale = 1; UnityEngine.SceneManagement.SceneManager.LoadScene(0); }, true), ("Oyundan Çık", Application.Quit, true) }) { var b = Btn(v, n, a, 25, 46); b.interactable = on; if (!on) BtnText(b).color = new Color(0.4f, 0.4f, 0.4f); }
        Label(v, can ? "Çıkarken otomatik kaydedilir." : "Şu anda kaydedilemez; son kayıttan devam edersin.", 16, GREY).alignment = TextAnchor.MiddleCenter;
    }

    // ================================================================= eski sekme adları ve klavye
    public void OpenTabs(string tab) { switch (tab) { case "inv": OpenItems(); break; case "char": OpenSkills(); break; case "journal": OpenJournal("quests"); break; default: OpenMap(); break; } }
    void Toggle(string menu, Action open) { if (curMenu == "") open(); else if (curMenu == menu || curMenu == "cross") { bool same = curMenu == menu; CloseMenu(); if (!same) open(); } }

    void UpdateMenus(Keyboard kb)
    {
        if (viewRoot && curMenu == "list") { viewSpin += Time.unscaledDeltaTime * 42; viewRoot.localRotation = Quaternion.Euler(0, viewSpin, 0); }
        if (kb == null || capture != "") return; bool up = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame, dn = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame, lf = kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame, rt = kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame, ok = kb.enterKey.wasPressedThisFrame || Cfg.Down("use");
        switch (curMenu)
        {
            case "cross": if (pupil) pupil.anchoredPosition = Vector2.Lerp(pupil.anchoredPosition, pupilAt, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 9)); if (up) RingMove(Vector2.up); else if (dn) RingMove(Vector2.down); else if (lf) RingMove(Vector2.left); else if (rt) RingMove(Vector2.right); else if (ok && openFrame != Time.frameCount) ring[ringI].a(); break;
            case "skills": BeatHeart(); if (lf) TurnVein(-1); else if (rt) TurnVein(1); else if (up) StepGem(1); else if (dn) StepGem(-1); else if (ok && skP != null && Perks.Learn(skP)) OpenSkills(); break;
            case "journal": { var t = new[] { "quests", "stats", "system" }; int i = Array.IndexOf(t, jrTab); if (lf) OpenJournal(t[(i + 2) % 3]); else if (rt) OpenJournal(t[(i + 1) % 3]); break; }
            case "list":
                if (up) PickRow(lmRow - 1, true); else if (dn) PickRow(lmRow + 1, true); else if (lf) PickCat((lmCat + lmCats.Count - 1) % lmCats.Count); else if (rt) PickCat((lmCat + 1) % lmCats.Count);
                else if (lmKind == "loot" && Cfg.Down("cast")) lootAll?.Invoke(); else if (ok && openFrame != Time.frameCount) Act(false);
                else if (kb.fKey.wasPressedThisFrame && lmKind is "items" or "magic" && kb.fKey.wasPressedThisFrame) { var rows = lmCats[lmCat].rows; if (rows.Count > 0) { string f = "fav_" + rows[lmRow].id; if (Game.Flag(f)) Game.flags.Remove(f); else Game.SetFlag(f); Sfx.Play("ui"); Relist(); } } break;
        }
    }

    // ================================================================= konuşma: altta söz, sağda cevaplar
    int dlgSel; readonly List<Text> dlgTx = new(); readonly List<Image> dlgMk = new();
    void BuildDialog()
    {
        var p = Node(root, "Dialog"); Fill(p); dlgPanel = p.gameObject; var g = Img(p, new Color(0, 0, 0, 0.94f), "Shade"); g.sprite = Grad(true); g.raycastTarget = false; Anchor(g.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 340));
        var sd = Img(p, new Color(0.012f, 0.003f, 0.025f, 0.93f), "Side"); sd.sprite = Grad(false); sd.raycastTarget = false; dlgSide = sd.rectTransform; Place(dlgSide, new Vector2(0.56f, 0), new Vector2(-220, 130), new Vector2(920, 10), Vector2.zero); dlgText = Txt(p, "", 25, WHITE, null, TextAnchor.LowerCenter); dlgText.supportRichText = true; Place(dlgText.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(980, 96)); dlgName = Txt(p, "", 27, EMBER, Gfx.fontTitle, TextAnchor.LowerLeft); Place(dlgName.rectTransform, new Vector2(0.56f, 0), new Vector2(0, 0), new Vector2(480, 40), Vector2.zero);
        var ln = Img(p, new Color(LINE.r, LINE.g, LINE.b, 0.6f), "NameLine"); Place(ln.rectTransform, new Vector2(0.56f, 0), Vector2.zero, new Vector2(470, 1.5f), Vector2.zero); dlgLine = ln.rectTransform; dlgOpts = Node(p, "Options"); Place(dlgOpts, new Vector2(0.56f, 0), new Vector2(0, 150), new Vector2(500, 10), Vector2.zero); VList(dlgOpts, 3, 0, true); dlgPanel.SetActive(false);
    }
    RectTransform dlgLine, dlgSide;
    public void ShowDialog(string nm, string text, List<string> opts, Action<int> cb)
    {
        dlgPanel.SetActive(true); subPanel.SetActive(false); text = Cfg.Keys(text); dlgCb = cb; dlgN = opts.Count; dlgSel = 0; dlgTx.Clear(); dlgMk.Clear(); foreach (Transform c in dlgOpts) Destroy(c.gameObject);
        dlgText.text = nm != "" ? (opts.Count == 0 ? $"<color=#b5b5b2>{nm}:</color>  {text}" : text) : $"<i>{text}</i>"; bool many = opts.Count > 0; dlgName.gameObject.SetActive(many); dlgLine.gameObject.SetActive(many); dlgName.text = nm;
        if (!many) { var r = Node(dlgOpts, "Next"); r.gameObject.AddComponent<LayoutElement>().minHeight = 1; }
        for (int i = 0; i < opts.Count; i++)
        {
            int idx = i; var r = Node(dlgOpts, "Opt"); int lines = 1 + opts[i].Length / 52; r.gameObject.AddComponent<LayoutElement>().minHeight = 12 + lines * 25; r.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.004f); var t = Txt(r, opts[i], 22, GREY, null, TextAnchor.MiddleLeft); Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(30, 0), Vector2.zero); dlgTx.Add(t); var m = Sprt(r, Mark(), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(28, 28)); m.color = EMBER; dlgMk.Add(m); Hook(r.gameObject, () => SelOpt(idx), () => Pick(idx), null);
        }
        Canvas.ForceUpdateCanvases(); float hh = 0; foreach (var t in dlgTx) hh += ((RectTransform)t.transform.parent).GetComponent<LayoutElement>().minHeight + 3; dlgName.rectTransform.anchoredPosition = new Vector2(0, 160 + hh); dlgLine.anchoredPosition = new Vector2(0, 154 + hh); dlgSide.gameObject.SetActive(many); dlgSide.sizeDelta = new Vector2(920, hh + 84); if (many) SelOpt(0); Main.I.UpdateCursor();
    }
    void SelOpt(int i) { dlgSel = i; for (int k = 0; k < dlgTx.Count; k++) { dlgTx[k].color = k == i ? Color.white : GREY; dlgMk[k].enabled = k == i; } }
    void DialogKeys(Keyboard kb)
    {
        if (dlgN == 0) { if (kb.spaceKey.wasPressedThisFrame || Cfg.Down("use") || kb.enterKey.wasPressedThisFrame || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Pick(0); return; }
        if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) SelOpt((dlgSel + dlgN - 1) % dlgN); else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) SelOpt((dlgSel + 1) % dlgN); else if (Cfg.Down("use") || kb.enterKey.wasPressedThisFrame) { Pick(dlgSel); return; }
        for (int i = 0; i < Mathf.Min(9, dlgN); i++) if (kb[Key.Digit1 + i].wasPressedThisFrame) { Pick(i); return; }
    }
}
