using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Kilit çarkı, simya masası ve örs. Hepsi klavye, fare ve gamepad ile kullanılır.
public partial class UI
{
    // ================================================================= kilit çarkı
    // İğne çarkın çevresinde döner; kor rengindeki çentiğin üstündeyken bas, pim oturur. Iska maymuncuğu zorlar, ikinci ıskada kırılır.
    static Sprite ringS;
    static Sprite Ring()
    {
        if (ringS) return ringS; const int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "lock_ring", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f); float a = Mathf.Clamp01((d - 0.78f) * 40) * Mathf.Clamp01((0.98f - d) * 40); px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255)); }
        t.SetPixels32(px); t.Apply(); return ringS = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100);
    }
    public class LockGame : MonoBehaviour
    {
        public Prop chest; public int pins, set, strain; public float ang, spd, dir = 1, notch, width, shake, flash; public RectTransform needle, notchR, face; public Image notchI; public Text info; public List<Image> pinI = new();
        public static LockGame Live;
        public void NewNotch() { float a; int k = 0; do { a = UnityEngine.Random.Range(0f, 360f); } while (Mathf.Abs(Mathf.DeltaAngle(a, ang)) < 80 && k++ < 20); notch = a; notchR.localRotation = Quaternion.Euler(0, 0, -(notch - width / 2)); notchI.fillAmount = width / 360f; }
        public bool InNotch => Mathf.Abs(Mathf.DeltaAngle(ang, notch)) <= width / 2;
        void Update()
        {
            float dt = Time.unscaledDeltaTime; ang = Mathf.Repeat(ang + spd * dir * dt, 360); needle.localRotation = Quaternion.Euler(0, 0, -ang); shake = Mathf.Max(0, shake - dt * 3); face.anchoredPosition = UnityEngine.Random.insideUnitCircle * shake * 7; flash = Mathf.Max(0, flash - dt * 3);
            var c = new Color(1f, 0.66f, 0.32f); notchI.color = Color.Lerp(c, Color.white, flash);
            var kb = Keyboard.current; var ms = Mouse.current; if (Time.frameCount == UI.I.openFrame) return;
            if (Pad.Hit(Pad.B.A) || kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || Cfg.Down("use")) || ms != null && ms.leftButton.wasPressedThisFrame) Press();
        }
        public void Press()
        {
            if (InNotch)
            {
                pinI[set].color = new Color(1f, 0.66f, 0.32f); set++; flash = 1; Sfx.Play("block", 1.9f, 0.45f); Pad.Rumble(0.1f, 0.3f, 0.06f); strain = 0;
                if (set >= pins) { chest.used = true; Game.UseSkill("sneak", 0.8f + chest.lockLv * 0.6f); Sfx.Play("chest", 1, 0.8f); Game.Msg("Kilit açıldı."); UI.I.CloseMenu(); chest.Interact(PlayerController.I); return; }
                dir = -dir; spd *= 1.12f; NewNotch(); return;
            }
            strain++; shake = 1; Sfx.Play("parry", 1.6f, 0.35f); Pad.Rumble(0.4f, 0.2f, 0.12f);
            if (strain >= (chest.lockLv >= 4 ? 1 : 2))
            {
                strain = 0; Game.RemoveItem("lockpick"); Sfx.Play("impact", 1.8f, 0.6f); Game.Msg("Maymuncuk kırıldı."); if (set > 0) { set--; pinI[set].color = new Color(0.3f, 0.2f, 0.14f); }
                if (Game.Count("lockpick") <= 0) { UI.I.CloseMenu(); Game.Msg("Maymuncuğun kalmadı."); return; }
            }
            Info();
        }
        public void Info() => info.text = $"Maymuncuk: {Game.Count("lockpick")}" + (strain > 0 ? "      <color=#ff7a5a>zorlanıyor</color>" : "");
    }
    public void OpenLock(Prop chest)
    {
        Open("lock", true); Pause(); var card = PaperBg(Img(menuLayer, Color.white, "Kilit")); Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(520, 560));
        var t = Txt(card.transform, "KİLİT  ·  " + Prop.LOCKS[chest.lockLv].ToUpper(TR), 28, WHITE, Gfx.fontTitle, TextAnchor.MiddleCenter); Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(460, 40));
        var face = Node(card.transform, "Yuz"); Place(face, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(330, 330));
        var ring = Img(face, new Color(0.3f, 0.19f, 0.12f, 0.85f), "Halka"); ring.sprite = Ring(); Fill(ring.rectTransform);
        var nr = Node(face, "Centik"); Fill(nr); var ni = Img(nr, Color.white, "C"); ni.sprite = Ring(); ni.type = Image.Type.Filled; ni.fillMethod = Image.FillMethod.Radial360; ni.fillOrigin = (int)Image.Origin360.Top; ni.fillClockwise = true; Fill(ni.rectTransform);
        var hub = Img(face, new Color(0.3f, 0.19f, 0.12f), "Gobek"); hub.sprite = Ring(); Place(hub.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
        var nd = Node(face, "Igne"); Place(nd, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 150), new Vector2(0.5f, 0)); var nImg = Img(nd, new Color(0.16f, 0.1f, 0.07f), "I"); Fill(nImg.rectTransform);
        var g = card.gameObject.AddComponent<LockGame>(); g.chest = chest; g.face = face; g.needle = nd; g.notchR = nr; g.notchI = ni; g.pins = chest.lockLv + 1; g.spd = 120 + 30 * chest.lockLv;
        float sk = Game.Skill("sneak"); g.width = Mathf.Clamp(46 - 7 * chest.lockLv + sk * 0.22f + (Perks.Has("sneak2") ? 6 : 0), 9, 60);
        var row = Node(card.transform, "Pimler"); Place(row, new Vector2(0.5f, 0), new Vector2(0, 92), new Vector2(40 * g.pins, 26));
        for (int i = 0; i < g.pins; i++) { var p = Img(row, new Color(0.3f, 0.2f, 0.14f), "Pim"); Place(p.rectTransform, new Vector2(0, 0.5f), new Vector2(20 + 40 * i, 0), new Vector2(16, 16)); p.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); g.pinI.Add(p); }
        g.info = Txt(card.transform, "", 19, WHITE, null, TextAnchor.MiddleCenter); Place(g.info.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(460, 30)); g.Info(); g.NewNotch(); LockGame.Live = g;
        BottomBar("<color=#ffb45a>[E]</color> İğne çentikteyken pimi oturt      <color=#ffb45a>[Esc]</color> Vazgeç", null);
    }

    // ================================================================= simya masası
    static readonly List<string> alchSel = new();
    public void OpenAlchemy()
    {
        alchSel.RemoveAll(s => Game.Count(s) <= 0);
        OpenList("alch", () =>
        {
            var c = new Cat { name = "MALZEMELER" }; var inv = Game.inv.FindAll(e => Craft.EFF.ContainsKey(e.id)); inv.Sort((a, b) => string.Compare(Data.ITEMS[a.id].name, Data.ITEMS[b.id].name, TR, System.Globalization.CompareOptions.None));
            var fx = Craft.Common(alchSel); var names = new List<string>(); foreach (var s in alchSel) names.Add(Data.ITEMS[s].name); string known = fx.Count == 0 ? "ortak etki yok" : string.Join(", ", fx.ConvertAll(Craft.FxName));
            string sum = alchSel.Count == 0 ? "İki ya da üç malzeme seç. İkisinde ortak olan etki iksire geçer." : $"Seçilen: {string.Join(", ", names)}\nSonuç: {(alchSel.Count < 2 ? "bir malzeme daha seç" : known)}";
            foreach (var e in inv)
            {
                string id = e.id; bool on = alchSel.Contains(id);
                c.rows.Add(new Item { id = id, name = Data.ITEMS[id].name, n = e.n, on = on, sub = Craft.Effects(id), desc = sum, stats = new[] { ("DERECE", new[] { "", "Zayıf", "Orta", "Güçlü" }[Craft.Tier()]), ("SEÇİLEN", $"{alchSel.Count}/3") },
                    act = () => { if (alchSel.Contains(id)) alchSel.Remove(id); else if (alchSel.Count < 3) alchSel.Add(id); else { Game.Msg("En çok üç malzeme."); return; } Relist(); }, alt = () => BrewNow() });
            }
            if (c.rows.Count == 0) c.rows.Add(new Item { name = "Malzemen yok", desc = "Ormanda mantar, kırda ot ve dut, kayalıklarda tuz bulursun. Kurtlardan diş, kurtçuklardan kabuk düşer." });
            return new List<Cat> { c };
        }, new[] { ("Sol tık", "Seç / bırak"), ("Sağ tık", "Kaynat") });
    }
    void BrewNow()
    {
        if (alchSel.Count < 2) { Game.Msg("En az iki malzeme seç."); Sfx.Play("block", 1.5f, 0.4f); return; }
        var id = Craft.Brew(alchSel); if (id == null) { Game.Msg("Bu malzemelerin ortak bir etkisi yok."); Sfx.Play("block", 1.5f, 0.4f); return; }
        Game.Msg("Kaynattın: " + Data.ITEMS[id].name); alchSel.RemoveAll(s => Game.Count(s) <= 0); Relist();
    }

    // ================================================================= örs ve ocak
    public void OpenSmith()
    {
        OpenList("smith", () =>
        {
            int ing = Game.Count("ingot_iron"); var up = new Cat { name = "BİLE" }; var mk = new Cat { name = "DÖV" }; var sm = new Cat { name = "ERİT" };
            foreach (var e in Game.inv)
            {
                var it = Data.ITEMS[e.id]; if (it.type is not "weapon" and not "armor" || it.id == "rags") continue; string id = e.id; int u = Craft.Up(id), cost = Craft.UpCost(id);
                var r = ItemRow(e, () => { if (Craft.Upgrade(id)) { Game.Msg(Craft.UpName(id) + " hazır."); Relist(); } else { Game.Msg(Craft.Up(id) >= 3 ? "Daha iyisi olmaz." : "Demir külçen yetmiyor."); Sfx.Play("block", 1.4f, 0.4f); } }, null);
                r.on = false; r.sub = u >= 3 ? "en iyisi" : $"{cost} külçe"; r.off = u >= 3 || ing < cost; r.desc = u >= 3 ? "Bu eşya en iyi hâlinde." : it.type == "weapon" ? $"Bilenince hasarı {Craft.UpDmg(id) + 2.5f:0.#} olur (şimdi +{Craft.UpDmg(id):0.#})." : $"Dövülünce zırhı +{Craft.UpArmor(id) + 3:0} olur."; up.rows.Add(r);
            }
            foreach (var f in Craft.FORGE)
            {
                var it = Data.ITEMS[f.id]; var cost = new List<string>(); if (f.ingot > 0) cost.Add($"{f.ingot} külçe"); if (f.pelt > 0) cost.Add($"{f.pelt} post"); if (f.stick > 0) cost.Add($"{f.stick} dal"); bool can = ing >= f.ingot && Game.Count("pelt") >= f.pelt && Game.Count("stick") >= f.stick; var rf = f;
                var r = ItemRow(new InvEntry { id = f.id, n = f.n }, () => { if (Craft.Make(rf)) { Game.Msg("Dövdün: " + it.name + (rf.n > 1 ? $" x{rf.n}" : "")); Relist(); } else { Game.Msg("Malzemen yetmiyor."); Sfx.Play("block", 1.4f, 0.4f); } }, null);
                r.on = false; r.sub = string.Join(", ", cost); r.off = !can; mk.rows.Add(r);
            }
            int ore = Game.Count("ore_iron"); var rs = ItemRow(new InvEntry { id = "ingot_iron", n = 1 }, () => { if (Craft.Smelt()) { Game.Msg("Bir demir külçesi döktün."); Relist(); } else { Game.Msg("İki demir cevheri gerekir."); Sfx.Play("block", 1.4f, 0.4f); } }, () => { int k = 0; while (Craft.Smelt()) k++; if (k > 0) { Game.Msg($"{k} külçe döktün."); Relist(); } });
            rs.on = false; rs.sub = $"2 cevher  (elinde {ore})"; rs.off = ore < 2; rs.desc = "Kayalıklarda demir cevheri bulursun. İki cevher bir külçe eder."; sm.rows.Add(rs);
            var l = new List<Cat>(); if (up.rows.Count > 0) l.Add(up); l.Add(mk); l.Add(sm); return l;
        }, new[] { ("Sol tık", "Yap"), ("Sağ tık", "Hepsini erit") });
    }
}
