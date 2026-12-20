using System;
using System.Collections.Generic;
using UnityEngine;

// Geliştirici menüsü [F10]: şimdilik açık. Kapatmak için ON = false yapmak yeter.
public class Dev : MonoBehaviour
{
    public const bool ON = true;
    public static bool god, mana, stam, fly, ghost, freeze, oneHit, freeBuy, openMap; public static float speed = 1, jump = 1, dmgK = 1; public static float dmg => oneHit ? 9999 : dmgK;
    static Dev I; int tab; Vector2 sc; string find = ""; float tscale = 1; int cnt = 1; GUIStyle box, btn, on, lab, head, fld; static Texture2D T(Color c) { var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; t.SetPixel(0, 0, c); t.Apply(); return t; }
    public static void Ensure() { if (ON && !I) { var g = new GameObject("Dev"); DontDestroyOnLoad(g); I = g.AddComponent<Dev>(); } }
    static readonly string[] TABS = { "Oyuncu", "Seviye", "Eşya", "Işınlan", "Dünya", "Çağır", "Görev" };
    static PlayerController P => PlayerController.I; static World W => Main.I.world;

    void Update()
    {
        PadNav(); var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null || !Main.I || Main.I.state != "play" || Main.I.loading) return;
        if (kb.f10Key.wasPressedThisFrame) { if (UI.I.curMenu == "dev") UI.I.CloseMenu(); else if (UI.I.curMenu == "" && !UI.I.DialogOpen && P && !P.dead) UI.I.OpenDev(); }
        if (tscale != 1 && UI.I.curMenu == "" && Time.timeScale > 0 && Mathf.Abs(Time.timeScale - 1) < 0.001f) Time.timeScale = tscale;
    }

    void Style()
    {
        if (box != null) return; var f = Gfx.fontUI; GUIStyle S(Color bg, Color fg, int size) { var s = new GUIStyle { font = f, fontSize = size, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(8, 8, 4, 4), margin = new RectOffset(3, 3, 3, 3), wordWrap = true }; s.normal.background = T(bg); s.normal.textColor = fg; return s; }
        box = S(new Color(0.07f, 0.05f, 0.08f, 0.96f), Color.white, 18); btn = S(new Color(0.2f, 0.15f, 0.2f, 1), new Color(0.9f, 0.86f, 0.8f), 18); btn.hover.background = T(new Color(0.36f, 0.24f, 0.36f)); btn.hover.textColor = Color.white; btn.active.background = T(new Color(0.6f, 0.35f, 0.15f)); on = new GUIStyle(btn); on.normal.background = on.hover.background = T(new Color(0.52f, 0.28f, 0.1f)); on.normal.textColor = Color.white; lab = S(Color.clear, new Color(0.8f, 0.76f, 0.72f), 17); lab.alignment = TextAnchor.MiddleLeft; head = S(Color.clear, new Color(1, 0.7f, 0.35f), 21); head.alignment = TextAnchor.MiddleLeft; fld = S(new Color(0.02f, 0.02f, 0.03f), Color.white, 18); fld.alignment = TextAnchor.MiddleLeft;
    }
    // gamepad: yön tuşları en yakın düğmeye geçer, A basar, LB / RB sekme, B kapatır
    int gi, gsel; bool gclick; readonly List<Rect> gr = new(); GUIStyle foc; Rect view;
    void PadNav()
    {
        if (!Pad.On || !UI.I || UI.I.curMenu != "dev") return; if (Pad.Hit(Pad.B.B)) { UI.I.CloseMenu(); return; } if (Pad.Hit(Pad.B.LB) || Pad.Hit(Pad.B.RB)) { tab = (tab + (Pad.Hit(Pad.B.RB) ? 1 : 6)) % 7; sc = default; gsel = 8; return; }
        if (Pad.Hit(Pad.B.A)) gclick = true; sc.y = Mathf.Max(0, sc.y - Pad.Look.y * 900 * Time.unscaledDeltaTime); var d = Pad.Nav; if (d == Vector2Int.zero || gsel >= gr.Count) { gsel = Mathf.Clamp(gsel, 0, Mathf.Max(0, gr.Count - 1)); return; }
        var a = gr[gsel]; int b = -1; float bs = 1e9f; for (int i = 0; i < gr.Count; i++) { if (i == gsel) continue; var v = gr[i].center - a.center; float al = v.x * d.x - v.y * d.y, off = d.x != 0 ? Mathf.Abs(v.y) : Mathf.Abs(v.x) * 0.4f; if (al < 3 || d.x != 0 && off > 12) continue; if (al + off * 2 < bs) { bs = al + off * 2; b = i; } }
        if (b < 0) return; gsel = b; Sfx.Play("ui", 1.2f, 0.35f); float k = Screen.height / 720f; if (b > 7) { float y = gr[b].center.y / k; if (y > 640) sc.y += y - 600; else if (y < 130) sc.y = Mathf.Max(0, sc.y - (170 - y)); }
    }
    bool B(string t, float w = 0, GUIStyle s = null)
    {
        int me = gi++; bool f = Pad.On && me == gsel; if (f) { foc ??= new GUIStyle(btn) { normal = { background = T(new Color(0.85f, 0.5f, 0.15f)), textColor = Color.black } }; s = foc; } bool r = B0(t, w, s); if (Event.current.type == EventType.Repaint) { var q = GUILayoutUtility.GetLastRect(); var p = GUIUtility.GUIToScreenPoint(q.position); while (gr.Count <= me) gr.Add(default); gr[me] = new Rect(p, q.size * Screen.height / 720f); }
        if (f && gclick && Event.current.type == EventType.Layout) { gclick = false; Sfx.Play("ui"); r = true; } return r;
    }
    bool B0(string t, float w, GUIStyle s) { bool r = w > 0 ? GUILayout.Button(t, s ?? btn, GUILayout.Width(w), GUILayout.Height(30)) : GUILayout.Button(t, s ?? btn, GUILayout.Height(30)); if (r) Sfx.Play("ui"); return r; }
    void Tog(string t, ref bool v, float w = 196) { if (B((v ? "■ " : "□ ") + t, w, v ? on : btn)) v = !v; }
    void Sl(string t, ref float v, float a, float b, string f = "0.0") { GUILayout.BeginHorizontal(); GUILayout.Label($"{t}: {v.ToString(f)}", lab, GUILayout.Width(250)); v = GUILayout.HorizontalSlider(v, a, b, GUILayout.Width(230)); if (B("−", 44)) v = Mathf.Max(a, v - (b - a) * 0.05f); if (B("+", 44)) v = Mathf.Min(b, v + (b - a) * 0.05f); if (B("Sıfırla", 90)) v = 1; GUILayout.EndHorizontal(); }
    void Grid<T0>(IEnumerable<T0> l, int cols, float w, Func<T0, string> name, Action<T0> act) { int i = 0; GUILayout.BeginHorizontal(); foreach (var x in l) { if (i > 0 && i % cols == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); } i++; if (B(name(x), w)) act(x); } GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }

    void OnGUI()
    {
        if (!Main.I || UI.I == null || UI.I.curMenu != "dev" || !P) return; Style(); gi = 0; float k = Screen.height / 720f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float sw = Screen.width / k; GUILayout.BeginArea(new Rect(sw / 2 - 430, 30, 860, 660), box);
        GUILayout.BeginHorizontal(); GUILayout.Label("GELİŞTİRİCİ MENÜSÜ", head, GUILayout.Width(250)); GUILayout.FlexibleSpace(); GUILayout.Label($"{P.transform.position.x:0} / {P.transform.position.y:0} / {P.transform.position.z:0}   {Main.I.story.stage}", lab); if (B("Kapat [F10]", 120)) UI.I.CloseMenu(); GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal(); for (int i = 0; i < TABS.Length; i++) if (B(TABS[i], 114, i == tab ? on : btn)) { tab = i; sc = default; } GUILayout.EndHorizontal(); sc = GUILayout.BeginScrollView(sc); try { Draw(); } catch (ExitGUIException) { throw; } catch (Exception e) { GUILayout.Label(e.Message, lab); } GUILayout.EndScrollView(); GUILayout.EndArea(); if (Event.current.type == EventType.Repaint && gr.Count > gi) gr.RemoveRange(gi, gr.Count - gi);
    }

    void Draw()
    {
        switch (tab)
        {
            case 0:
                GUILayout.BeginHorizontal(); Tog("Ölümsüzlük", ref god); Tog("Sınırsız mana", ref mana); Tog("Sınırsız dayanıklılık", ref stam); Tog("Tek vuruş", ref oneHit); GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal(); bool f0 = fly; Tog("Uç / duvardan geç", ref fly); if (f0 != fly && !fly && W) P.Teleport(W.Ground(P.transform.position) + Vector3.up * 0.4f); Tog("Görünmezlik", ref ghost); Tog("Düşmanları dondur", ref freeze); Tog("Her yer haritada", ref openMap); GUILayout.EndHorizontal();
                GUILayout.Label("Uçarken: WASD, Boşluk yukarı, Ctrl aşağı, Shift çok hızlı.", lab); Sl("Hız", ref speed, 0.5f, 6); Sl("Zıplama", ref jump, 0.5f, 5); Sl("Verilen hasar", ref dmgK, 0.1f, 20); Sl("Oyun hızı", ref tscale, 0.1f, 4);
                GUILayout.BeginHorizontal(); if (B("Canı doldur", 196)) { Game.hp = Game.hpMax; Game.mp = Game.mpMax; Game.sp = Game.spMax; } if (B("Canı 1 yap", 196)) Game.hp = 1; if (B("Öl", 196)) { UI.I.CloseMenu(); god = false; P.invuln = false; P.TakeDamage(99999, null, true); } if (B("Hepsini sıfırla", 196)) { god = mana = stam = fly = ghost = freeze = oneHit = openMap = false; speed = jump = dmgK = tscale = 1; } GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal(); if (B("Arayüzü gizle / göster", 196)) Cfg.Set("hud", Cfg.On("hud") ? 0 : 1); if (B("FPS göster", 196)) Cfg.Set("fpsc", Cfg.On("fpsc") ? 0 : 1); if (B("Hızlı kaydet", 196)) { UI.I.CloseMenu(); Save.Write(Save.QUICK); } GUILayout.EndHorizontal(); break;
            case 1:
                GUILayout.Label($"Seviye {Game.level}   ·   Yetenek puanı {Perks.Points}   ·   Bekleyen seviye {Game.pendingLevels}", head);
                GUILayout.BeginHorizontal(); if (B("+1 seviye", 150)) Game.pendingLevels++; if (B("+10 seviye", 150)) Game.pendingLevels += 10; if (B("+5 yetenek puanı", 170)) Perks.Points += 5; if (B("Bütün yetenekler", 170)) { foreach (var p in Perks.ALL) Game.SetFlag("perk_" + p.id); Game.Recalc(); } if (B("Bütün büyüler", 150)) { foreach (var s in Data.SPELLS.Keys) if (!Game.spells.Contains(s)) Game.spells.Add(s); Game.Changed_(); } GUILayout.EndHorizontal(); GUILayout.Label("Beceriler", head);
                foreach (var s in Data.SKILLS) { GUILayout.BeginHorizontal(); GUILayout.Label($"{Data.SKILL_NAMES[s]}: {Game.Skill(s)}", lab, GUILayout.Width(240)); float v = GUILayout.HorizontalSlider(Game.skills[s], 5, 100, GUILayout.Width(380)); if (Mathf.Abs(v - Game.skills[s]) > 0.5f) Game.skills[s] = v; if (B("100", 70)) Game.skills[s] = 100; GUILayout.EndHorizontal(); }
                GUILayout.Label("Özellikler", head); foreach (var a in Data.ATTRS) { GUILayout.BeginHorizontal(); GUILayout.Label($"{Data.ATTR_NAMES[a]}: {Game.attrs[a]}", lab, GUILayout.Width(240)); if (B("-10", 70)) { Game.attrs[a] = Mathf.Max(5, Game.attrs[a] - 10); Game.Recalc(); } if (B("+10", 70)) { Game.attrs[a] += 10; Game.Recalc(); } if (B("100", 70)) { Game.attrs[a] = 100; Game.Recalc(); } GUILayout.EndHorizontal(); } break;
            case 2:
                GUILayout.BeginHorizontal(); GUILayout.Label($"Altın {Game.gold}   Ok {Game.arrows}", head, GUILayout.Width(220)); if (B("+100 altın", 120)) Game.gold += 100; if (B("+10000 altın", 130)) Game.gold += 10000; if (B("+100 ok", 110)) Game.arrows += 100; if (B("Her şeyden ver", 150)) { foreach (var x in Data.ITEMS.Values) if (x.type != "ammo" && x.type != "note") Game.AddItem(x.id, 1, true); } GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal(); GUILayout.Label("Ara:", lab, GUILayout.Width(50)); find = GUILayout.TextField(find, fld, GUILayout.Width(260), GUILayout.Height(30)); GUILayout.Label("Adet:", lab, GUILayout.Width(60)); foreach (int n in new[] { 1, 5, 20 }) if (B(n.ToString(), 60, cnt == n ? on : btn)) cnt = n; GUILayout.EndHorizontal();
                var l = new List<ItemDef>(); foreach (var x in Data.ITEMS.Values) if (find == "" || x.name.ToLower(UI.TR).Contains(find.ToLower(UI.TR))) l.Add(x); Grid(l, 4, 198, x => x.name, x => Game.AddItem(x.id, cnt, true)); break;
            case 3:
                if (!W) { GUILayout.Label("Yalnız açık dünyada.", lab); break; } GUILayout.Label("Ana yerler", head); var big = new List<World.Poi>(); var sm = new List<World.Poi>(); foreach (var p in W.pois.Values) (World.Wild(p) ? sm : big).Add(p); Grid(big, 4, 198, p => p.name, Go); sm.Sort((a, b) => string.Compare(a.name, b.name, UI.TR, System.Globalization.CompareOptions.None)); GUILayout.Label($"Yaban yerleri ({sm.Count})", head); Grid(sm, 4, 198, p => p.name, Go); break;
            case 4:
                GUILayout.Label($"{Game.ClockText()}", head); GUILayout.BeginHorizontal(); foreach (var (n, h) in new[] { ("Şafak", 6f), ("Sabah", 9f), ("Öğle", 12.5f), ("Gün batımı", 18.2f), ("Gece", 22f), ("Gece yarısı", 0.2f) }) if (B(n, 124)) { Game.SetTime(h); } GUILayout.EndHorizontal(); { float hr = Game.timeMin / 60; GUILayout.BeginHorizontal(); GUILayout.Label($"Saat {hr:0.0}", lab, GUILayout.Width(120)); float v = GUILayout.HorizontalSlider(hr, 0, 23.9f, GUILayout.Width(480)); if (Mathf.Abs(v - hr) > 0.05f) Game.timeMin = v * 60; GUILayout.EndHorizontal(); }
                { float ds = Cfg.dayspd; Sl("Gün hızı", ref ds, 0, 30); if (ds != Cfg.dayspd) Cfg.dayspd = ds; } { float fv = Cfg.Get("fov"); GUILayout.BeginHorizontal(); GUILayout.Label($"Görüş açısı {fv:0}", lab, GUILayout.Width(250)); float v = GUILayout.HorizontalSlider(fv, 50, 110, GUILayout.Width(330)); if (Mathf.Abs(v - fv) > 0.5f) Cfg.Set("fov", Mathf.Round(v)); GUILayout.EndHorizontal(); }
                GUILayout.BeginHorizontal(); if (B("Bütün yerleri keşfet", 198) && W) foreach (var p in W.pois.Values) Game.SetFlag("disc_" + p.id); if (B("Çevredeki düşmanları öldür", 220)) foreach (var e in Enemy.All.ToArray()) if (!e.dead && (e.transform.position - P.transform.position).magnitude < 60) e.Hurt(99999, P.transform.position, true); GUILayout.EndHorizontal(); break;
            case 5:
                GUILayout.BeginHorizontal(); GUILayout.Label("Adet:", lab, GUILayout.Width(60)); foreach (int n in new[] { 1, 5, 20 }) if (B(n.ToString(), 60, cnt == n ? on : btn)) cnt = n; GUILayout.EndHorizontal(); GUILayout.Label("Düşmanlar", head); Grid(Data.ENEMIES.Values, 4, 198, e => e.name, e => Put(q => Enemy.Spawn(e.id, q, Par()))); GUILayout.Label("Hayvanlar", head); Grid(new[] { "stag", "doe", "rabbit", "cow", "sheep", "horse", "chicken" }, 4, 198, x => x switch { "stag" => "Geyik", "doe" => "Ceylan", "rabbit" => "Tavşan", "cow" => "İnek", "sheep" => "Koyun", "horse" => "At", _ => "Tavuk" }, x => { if (W) Put(q => Animal.Spawn(x, q, Par(), 12)); });
                GUILayout.Label("Eşyalar", head); Grid(new[] { ("Fıçı", "x/pk:tavern:barrel"), ("Kasa", "x/pk:props:crate"), ("Küp", "graveyard/urn-round"), ("Masa", "x/pk:tavern:table_wood") }, 4, 198, x => x.Item1, x => { if (W) Put(q => W.Place2(x.Item2, q)); }); break;
            case 6:
                GUILayout.Label("Bölüm atla", head); GUILayout.Label("Geçerli ilerlemenin yerine geçer, önce kaydetmen iyi olur.", lab); Grid(new[] { ("Uçurumda uyanış", "dungeon"), ("Uçurum, donanımlı", "dungeon2"), ("Kültepe'ye varış", "village"), ("Kamp gecesi", "camp"), ("Serbest dünya", "world"), ("Bölüm I: Halden Geçidi", "varnhold"), ("Gözcü Kulesi", "tower") }, 3, 264, x => x.Item1, x => { UI.I.CloseMenu(); Main.I.DevStage(x.Item2); });
                GUILayout.Label("Etkin görev", head); GUILayout.Label(Game.Objective() == "" ? "Yok" : Game.Objective(), lab); GUILayout.BeginHorizontal(); var tg = Game.QuestTarget(); if (tg.HasValue && W && B("Görev hedefine ışınlan", 230)) { UI.I.CloseMenu(); Jump(tg.Value + new Vector3(0, 0, -6)); } GUILayout.EndHorizontal(); GUILayout.Label("Görevler", head); Grid(new List<string>(Game.quests.Keys), 3, 264, q => Game.quests[q].title, q => Game.activeQuest = q); break;
        }
    }
    Transform Par() => W ? W.transform : Main.I.dungeon.transform;
    void Put(Action<Vector3> a) { for (int i = 0; i < cnt; i++) { var q = P.transform.position + Quaternion.Euler(0, P.yaw + UnityEngine.Random.Range(-35f, 35f), 0) * Vector3.forward * UnityEngine.Random.Range(5f, 8f + cnt * 0.4f); a(W ? W.Ground(q) + Vector3.up * 0.3f : P.transform.position + P.transform.forward * 2.5f + Vector3.up * 0.2f); } }
    public static void TestTab(int t) => I.tab = t; public static void TestGo(World.Poi p) => I.Go(p); public static void TestPut(string k) => I.Put(q => Enemy.Spawn(k, q, I.Par()));
    void Go(World.Poi p) { UI.I.CloseMenu(); Jump(p.pos + new Vector3(0, 0, World.Wild(p) ? -20 : -58)); }
    void Jump(Vector3 at) { W.freeRoam = true; W.Prebuild(at, 1); P.Teleport(W.Ground(at) + Vector3.up * 0.5f, 0); }
}
