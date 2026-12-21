using System.Collections.Generic;
using UnityEngine;

// Açık dünyanın küçük yerleri: kamplar, çiftlikler, harabeler, inler, anıtlar... Haritaya sabit tohumla serpilir,
// yaklaşınca kurulur, uzaklaşınca durumu saklanıp kaldırılır. Yollarda yolcular, kırlarda hayvanlar dolaşır.
public partial class World
{
    class Site { public string kind; public bool hostile; public int n; public Vector3 shore; }
    static readonly Dictionary<string, string[]> SITE_NAMES = new() {
        { "hunter", new[] { "Avcı Ocağı", "Geyikli Kamp", "Yaycının Çadırı", "Sessiz İz", "Boynuzlu Meşe", "Tuzakçı Durağı", "Uzun Bekleyiş", "Kara Dul Kampı" } },
        { "ambush", new[] { "Devrik Araba", "Soygun Dönemeci", "Kanlı Teker", "Kayıp Kervan", "Kırık Dingil", "Pusu Çukuru", "Yağmalanmış Yük" } },
        { "graves", new[] { "Suskunlar Mezarlığı", "Adsız Taşlar", "Küllü Kabirler", "Dokuzuncu Sıra", "Yosunlu Lahit", "Unutulan Nöbet", "Solgun Toprak" } },
        { "stones", new[] { "Fısıldayan Taşlar", "Eski Çember", "Göz Taşları", "Yedi Dikili", "Rüzgâr Halkası", "Dinleyen Kaya" } },
        { "farm", new[] { "Başaklı Çiftlik", "Dere Çiftliği", "Corvin'in Tarlası", "Rüzgârlı Ağıl", "Altın Harman", "Yorgun Saban", "Kuzu Yamacı", "Eski Değirmen" } },
        { "woodcut", new[] { "Baltacı Açıklığı", "Kütük Yığını", "Talaşlı Düzlük", "Reçine Durağı", "Sağır Orman", "Çatal Gövde" } },
        { "ruin", new[] { "Çökük Kemer", "Kırık Nöbet Yeri", "Paslı Sur", "Kapısız Hisar", "Yarım Kule", "Rüzgârlı Duvar", "Taştan Gölge", "Düşmüş Sancak" } },
        { "den", new[] { "Kurt İni", "Dişli Kovuk", "Uluyan Kaya", "Kemik Yatağı", "Kara Post İni", "Aç Mağara" } },
        { "nest", new[] { "Mor Yara", "Küçük Gedik", "Çatlak Toprak", "Kıskaçlı Kuyu", "Kanayan Kaya" } },
        { "fisher", new[] { "Balıkçı İskelesi", "Durgun Kıyı", "Eski Kayık", "Sazlık Durağı", "Gümüş Pul", "Islak Halat" } },
        { "peddler", new[] { "Gezgin Tezgâhı", "Yol Pazarı", "Çerçi Durağı", "Kervan Molası" } },
        { "empty", new[] { "Sönmüş Ocak", "Terk Edilmiş Ev", "Boş Beşik", "Kilitsiz Kapı", "Sahipsiz Çatı", "Örümcekli Hane" } },
        { "memorial", new[] { "Diz Çöken Şövalye", "Son Nöbetçi", "Adsız Kahraman", "Sadakat Taşı", "Yas Meydanı" } },
        { "hold", new[] { "Çakal Palankası", "Kesik El", "Kızıl Sancak", "Haraççı Yuvası", "Kör Bıçak" } },
        { "ring", new[] { "Mantar Halkası", "Ay Çayırı", "Peri Sofrası", "Parlak Çimen", "Uyuyan Çayır" } } };
    readonly Dictionary<string, Site> sites = new();
    public static bool Wild(Poi p) => p.id[0] == '~';
    public bool Hostile(Poi p) => sites.TryGetValue(p.id, out var s) && s.hostile;
    public string SiteKind(string id) => sites.TryGetValue(id, out var s) ? s.kind : "";

    // ------------------------------------------------------------------ yerleşim: ızgara, hücre başına en çok bir yer
    Dictionary<Vector2Int, List<Flat>> flatGrid, yardGrid;
    static readonly List<Flat> NOFLAT = new();
    static List<Flat> Near(Dictionary<Vector2Int, List<Flat>> g, float x, float z) => g.TryGetValue(new Vector2Int(Mathf.FloorToInt(x / 64), Mathf.FloorToInt(z / 64)), out var l) ? l : NOFLAT;
    static Dictionary<Vector2Int, List<Flat>> Grid(List<Flat> src)
    {
        var g = new Dictionary<Vector2Int, List<Flat>>();
        foreach (var f in src)
            for (int j = Mathf.FloorToInt((f.c.y - f.r) / 64); j <= Mathf.FloorToInt((f.c.y + f.r) / 64); j++)
                for (int i = Mathf.FloorToInt((f.c.x - f.r) / 64); i <= Mathf.FloorToInt((f.c.x + f.r) / 64); i++)
                {
                    var k = new Vector2Int(i, j); if (!g.TryGetValue(k, out var l)) g[k] = l = new(); l.Add(f);
                }
        return g;
    }

    static readonly (string k, int w, bool hostile, float r)[] KINDS = { ("hunter", 11, false, 17), ("ambush", 10, true, 16), ("graves", 10, true, 18), ("stones", 8, false, 18), ("farm", 11, false, 34), ("woodcut", 8, false, 18), ("ruin", 12, true, 20),
        ("den", 8, true, 17), ("nest", 7, true, 17), ("peddler", 6, false, 16), ("empty", 8, true, 18), ("memorial", 5, false, 14), ("hold", 6, true, 20), ("ring", 5, false, 13),
        ("hamlet", 9, false, 38), ("shrine", 9, false, 12), ("battle", 9, true, 20), ("watch", 7, false, 14), ("well", 7, false, 12), ("gallows", 5, true, 14), ("witch", 5, false, 16), ("pilgrims", 7, false, 14), ("altar", 6, true, 17) };

    void PlanWilds()
    {
        var rng = new System.Random(2027); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var count = new Dictionary<string, int>(); var fixedP = new List<Vector3>(); foreach (var p in pois.Values) fixedP.Add(p.pos);
        var put = new List<Vector3>(); int id = 0; var cells = new List<Vector2>();
        for (float z = -1040; z < 940; z += 106) for (float x = -840; x < 1140; x += 106) cells.Add(new Vector2(x, z));
        for (int i = cells.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (cells[i], cells[j]) = (cells[j], cells[i]); }
        int N0(string k) => count.TryGetValue(k, out int v) ? v : 0;
        // önce yol kenarları: pusular ve gezgin tezgâhları
        for (int ri = 1; ri < roads.Count; ri++)
        {
            float run = R(90, 170); bool amb = rng.Next(3) > 0; for (int i = 0; i + 1 < roads[ri].Count; i++)
            {
                var a = roads[ri][i]; var bq = roads[ri][i + 1]; run -= (bq - a).magnitude; if (run > 0) continue; var dv2 = (bq - a).normalized; float sd = rng.Next(2) == 0 ? 13.5f : -13.5f; float x = a.x - dv2.y * sd, z = a.y + dv2.x * sd, h = RawHeight(x, z); if (Mathf.Abs(x - 150) > 980 || Mathf.Abs(z + 50) > 980) break;
                bool bad = h < WATER_Y - 1.5f; float near = 1e9f; foreach (var f in fixedP) near = Mathf.Min(near, Vector2.Distance(new Vector2(f.x, f.z), new Vector2(x, z))); foreach (var f in put) if (Vector2.Distance(new Vector2(f.x, f.z), new Vector2(x, z)) < Sep(f, x, z)) bad = true; string kind = amb ? "ambush" : "peddler"; if (bad || near < (amb ? 165 : 130) || RoadDist(x, z, segs) < 8 || N0(kind) >= SITE_NAMES[kind].Length) { run = 40; continue; }
                run = R(150, 230); int n = N0(kind); count[kind] = n + 1; amb = rng.Next(3) > 0; var pos = new Vector3(x, 0, z); put.Add(pos); string pid = "~w" + id++; P(pid, pos, SiteName(kind, n), "wild_" + kind); sites[pid] = new Site { kind = kind, hostile = kind == "ambush", n = n };
                flats.Add(new Flat { c = new Vector2(x, z), r = 17, h = Mathf.Max(Fbm(x * 0.0022f, z * 0.0022f, 4) * 34f, WATER_Y + 1.6f) }); yards.Add(new Flat { c = new Vector2(x, z), r = 9 });
            }
        }
        foreach (var c in cells) for (int tr = 0; tr < 12; tr++)
            {
                float x = c.x + R(6, 100), z = c.y + R(6, 100), h = RawHeight(x, z); if (h > 46) continue; bool bad = false; float dv = 1e9f;
                foreach (var f in fixedP) { float d = Vector2.Distance(new Vector2(f.x, f.z), new Vector2(x, z)); dv = Mathf.Min(dv, d); if (d < 128) bad = true; }
                foreach (var f in put) if (Vector2.Distance(new Vector2(f.x, f.z), new Vector2(x, z)) < Sep(f, x, z)) bad = true;
                if (bad) continue;
                float rd = RoadDist(x, z, segs), lo = h, hi = h;
                for (int k = 0; k < 8; k++) { var o = Quaternion.Euler(0, k * 45, 0) * Vector3.forward * 15; float q = RawHeight(x + o.x, z + o.z); lo = Mathf.Min(lo, q); hi = Mathf.Max(hi, q); }
                string kind = null; bool host = false; float rr = 0; Vector3 shore = default;
                if (lo < WATER_Y - 0.4f && h > WATER_Y + 0.9f && hi - lo < 9 && rd > 16)
                {
                    for (int k = 0; k < 24 && kind == null; k++) { var o = Quaternion.Euler(0, k * 15, 0) * Vector3.forward; if (N0("fisher") < 16 && RawHeight(x + o.x * 17, z + o.z * 17) < WATER_Y - 0.7f) { kind = "fisher"; shore = o; } }
                }
                else
                {
                    if (lo < WATER_Y + 1.6f || hi - lo > 5.2f || rd < 9) continue;
                    bool road = rd < 17, forest = Fbm(x * 0.006f, z * 0.006f, 2) > 0.04f; int tot = 0; var l = new List<(int w, int i)>();
                    for (int i = 0; i < KINDS.Length; i++)
                    {
                        var t = KINDS[i]; bool onRoad = t.k is "ambush" or "peddler"; if (onRoad || road && t.k != "memorial") continue;
                        if (rd < t.r - 2) continue; if (t.k is "farm" or "hamlet" && (forest || hi - lo > 4.4f)) continue;
                        if (t.k is "woodcut" or "hunter" or "den" && !forest && rng.Next(3) > 0) continue; if (t.hostile && dv < 190) continue;
                        int w = N0(t.k) >= MaxOf(t.k) ? 0 : Mathf.Max(1, t.w * 6 / (3 + N0(t.k))); if (w > 0) { l.Add((w, i)); tot += w; }
                    }
                    if (l.Count == 0) continue; int pick = rng.Next(tot); foreach (var (w, i) in l) if ((pick -= w) < 0) { kind = KINDS[i].k; host = KINDS[i].hostile; rr = KINDS[i].r; break; }
                }
                if (kind == null) continue; int n = N0(kind); count[kind] = n + 1;
                var pos = new Vector3(x, 0, z); put.Add(pos); string pid = "~w" + id++; P(pid, pos, SiteName(kind, n), "wild_" + kind); sites[pid] = new Site { kind = kind, hostile = host, n = n, shore = shore };
                if (rr > 0) flats.Add(new Flat { c = new Vector2(x, z), r = rr * 1.5f, h = (lo + hi) * 0.25f + h * 0.5f });
                if (kind is "farm" or "hamlet" or "peddler" or "hold" or "hunter" or "ambush" or "woodcut") yards.Add(new Flat { c = new Vector2(x, z), r = kind == "farm" ? 13 : kind == "hamlet" ? 24 : kind == "hold" ? 15 : 9 });
                break;
            }
        if (Main.I.HasArg("auto")) { var sb = new System.Text.StringBuilder(); foreach (var kv in count) sb.Append(kv.Key + "=" + kv.Value + " "); Debug.Log($"[test] yaban yerleri {put.Count}: {sb}"); }
    }

    // haberi alınmamış en yakın yer (yolcular anlatır, haritaya işlenir)
    public Poi Unheard(Vector3 p, float max = 700)
    {
        Poi b = null; float bd = max;
        foreach (var po in pois.Values)
        {
            if (!Wild(po) || Game.flags.ContainsKey("disc_" + po.id) || Game.flags.ContainsKey("know_" + po.id)) continue;
            float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(po.pos.x, po.pos.z)); if (d > 60 && d < bd) { bd = d; b = po; }
        }
        return b;
    }
    public static string Compass8(Vector3 d)
    {
        string[] n = { "kuzeyde", "kuzeydoğuda", "doğuda", "güneydoğuda", "güneyde", "güneybatıda", "batıda", "kuzeybatıda" };
        return n[(Mathf.RoundToInt(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg / 45) + 8) % 8];
    }

    void DropSite(Poi po)
    {
        foreach (var e in po.node.GetComponentsInChildren<Enemy>()) if (e.sid != "") Save.world[e.sid] = e.Capture();
        foreach (var p in po.node.GetComponentsInChildren<Prop>()) if (p.sid != "") Save.world[p.sid] = p.Capture();
        foreach (var n in po.node.GetComponentsInChildren<Npc>()) npcs.Remove(n.npcId);
        Destroy(po.node.gameObject); po.node = null; po.built = false;
        nightLights.RemoveAll(x => !x); fires.RemoveAll(x => !x); nightGlows.RemoveAll(x => !x);
    }

    // ------------------------------------------------------------------ kurulum
    static List<InvEntry> Spoils(System.Random r, int tier)
    {
        var l = new List<InvEntry>(); void A(string id, int n = 1) { var e = l.Find(q => q.id == id); if (e != null) e.n += n; else l.Add(new InvEntry { id = id, n = n }); }
        A(new[] { "potion_heal", "potion_mana", "potion_stam" }[r.Next(3)], 1 + r.Next(2)); if (r.Next(2) == 0) A("arrows"); if (r.Next(3) == 0) A("bread", 2); if (r.Next(3) == 0) A("lockpick", 1 + r.Next(3));
        if (tier > 0 && r.Next(3) == 0) A(new[] { "armor_leather", "mace_iron", "bow_hunter", "dagger_iron", "staff_oak", "sword_iron" }[r.Next(6)]);
        if (tier > 1) { A("potion_heal"); A(r.Next(2) == 0 ? "gem_ruby" : "abyss_shard"); if (r.Next(2) == 0) A(new[] { "sword_steel", "axe_war", "armor_chain", "bow_long", "dagger_glass" }[r.Next(5)]); }
        return l;
    }

    static readonly string[] MEN = { "mini/character-male-a", "mini/character-male-b", "mini/character-male-c", "mini/character-male-d", "mini/character-male-e", "mini/character-male-f" }, WOMEN = { "mini/character-female-a", "mini/character-female-c", "mini/character-female-d", "mini/character-female-f" };

    void BuildWild(Transform root, Poi po)
    {
        var s = sites[po.id]; var rng = new System.Random(StableHash(po.id) * 31 + 7); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var b = root.position; float yaw = R(0, 360); var Q = Quaternion.Euler(0, yaw, 0);
        // yol kenarındaki yerler yola döner
        if (s.kind is "ambush" or "peddler") { var d = NearRoad(b) - b; d.y = 0; if (d.sqrMagnitude > 1) { Q = Quaternion.LookRotation(-d); yaw = Q.eulerAngles.y; } }
        Vector3 At(float x, float z) => Ground(b + Q * new Vector3(x, 0, z)); Vector3 L(float x, float z) => Q * new Vector3(x, 0, z);
        float mult = 1 + Mathf.Min(0.8f, new Vector2(b.x - 230, b.z - 60).magnitude / 2400f);
        Transform Pt(string n, float x, float z, float rot, float h, bool col = true, float up = 0) => Place(n, root, At(x, z) + Vector3.up * up, yaw + rot, h, col);
        void St(string rig, string n, float x, float z, float rot, bool col = true, float up = 0) => Set(rig, n, root, L(x, z), yaw + rot, col, up);
        void Foe(string k, float x, float z, float m = 1, string tag = "") { var e = Enemy.Spawn(k, At(x, z) + Vector3.up * 0.2f, root, mult * m); e.tag2 = tag; }
        void Chest(float x, float z, float rot, int tier, string name) => Prop.Chest(root, At(x, z), yaw + rot, Spoils(rng, tier), 15 + rng.Next(25) * (tier + 1), name).AutoLock(tier);
        Npc Man(string k, string name, string model, float x, float z, float wander, string weapon = "", bool shield = false) => MakeNpc(root, k + po.id, name, model, L(x, z), wander, weapon, shield);
        void Fire(float x, float z, bool lit = true) { var f = new GameObject("Fire").transform; f.SetParent(root); f.position = At(x, z); Campfire(f, lit); }
        void Stones(float r0, float r1, int n, float h0, float h1) { for (int i = 0; i < n; i++) { float a = R(0, 6.28f), r = R(r0, r1); Pt("nature/" + ROCKS[rng.Next(4)], Mathf.Cos(a) * r, Mathf.Sin(a) * r, R(0, 360), R(h0, h1)); } }
        void Ravens(int n, float r0, float r1) { if (Game.IsNight()) return; for (int i = 0; i < n; i++) { float a = R(0, 6.28f), r = R(r0, r1); Raven.Spawn(At(Mathf.Cos(a) * r, Mathf.Sin(a) * r), root, false); } }
        switch (s.kind)
        {
            case "hunter":
                Pt("tent_detailedOpen", -4.5f, 3.5f, 130, 2.5f); Fire(0, 0); St("props", "wooden_log", 0.4f, -2.3f, 92); St("tavern", "sack_2", -3.4f, 0.6f, 0, false); Pt("target", 7.5f, 6.5f, 225, 1.7f); St("tavern", "basket", 2.6f, 2.2f, 30); Pt("tree_stump", 5.6f, -3.2f, 40, 0.8f);
                St("tavern", "firewood", -1.6f, -1.4f, 30, false, 0.05f); Prop.Pickup(root, At(-2.6f, 2.0f), "arrows"); if (s.n % 2 == 0) Prop.Pickup(root, At(1.8f, -1.2f), "meat", 2); Prop.Pickup(root, At(-3.1f, 1.6f), "pelt");
                Man("hunter", s.n % 2 == 0 ? "Avcı Yorick" : "Avcı Sunna", s.n % 2 == 0 ? MEN[4] : WOMEN[2], 1.8f, 1.2f, 2.5f, "bow"); break;
            case "ambush":
                var cr = Pt("carriage", 0, 2.5f, 70, 1.9f); cr.Rotate(0, 0, 17, Space.Self); cr.position += Vector3.down * 0.12f;
                foreach (var (x, z) in new[] { (3.4f, 0.2f), (4.3f, 1.3f), (-3.2f, 0.3f), (2.2f, -1.6f) }) Pt("survival/box-large", x, z, R(0, 90), R(0.7f, 0.95f));
                Pt("survival/barrel", -4.4f, 1.4f, 0, 0.95f); Pt("survival/barrel", 5.2f, -0.8f, 0, 0.95f); St("tavern", "sack_2", 1.2f, -0.9f, 0, false); Pt("graveyard/debris", -2.2f, -1.6f, R(0, 360), 0.35f, false);
                for (int i = 0; i < 2 + s.n % 2; i++) Foe("bandit", R(-4, 4), R(-4, -1)); Chest(-1.6f, 5.4f, 160, 1, "Kervan Sandığı"); Ravens(3, 5, 8); break;
            case "graves":
                for (int r = 0; r < 3; r++) for (int i = 0; i < 4; i++) if (rng.Next(6) > 0) Pt("graveyard/" + new[] { "gravestone-round", "gravestone-cross", "gravestone-tall", "gravestone-broken" }[rng.Next(4)], -5.4f + i * 3.6f + R(-0.3f, 0.3f), -3.5f + r * 3.2f, 180 + R(-9, 9), R(0.85f, 1.2f));
                Pt(s.n % 2 == 0 ? "crypt-small" : "tomb", 0, 10.6f, 180, s.n % 2 == 0 ? 4.2f : 1.5f); Pt("statue_guard", -8.6f, -7, 20, 4.4f); foreach (float x in new[] { -9.5f, 9.5f }) Pt("graveyard/stone-wall-damaged", x, 2, 90, 1.5f);
                Pt("graveyard/candle-multiple", 1.8f, 6.8f, 0, 0.35f, false); Gfx.PointLight(root, Q * new Vector3(1.8f, 0.7f, 6.6f), new Color(0.6f, 0.75f, 1f), 1.6f, 8);
                for (int i = 0; i < 3 + s.n % 2; i++) Foe(i == 0 ? "zombie" : "skeleton", R(-6, 6), R(-3, 6)); Chest(3.4f, 7.4f, 190, 1, "Mezar Sandığı"); Ravens(4, 6, 12); break;
            case "stones":
                for (int i = 0; i < 7; i++) { float a = i * 0.8976f; Pt("pillar-obelisk", Mathf.Cos(a) * 8, Mathf.Sin(a) * 8, -a * Mathf.Rad2Deg + R(-12, 12), R(2.6f, 4.3f)); }
                Pt("speaking-stones", 0, 0, 0, 1.9f); var cy = Ext.Make("crystal", root, new Vector3(0, 2.3f, 0), 0, 0.6f, new Color(0.7f, 1.1f, 1.7f), 0.9f); cy.AddComponent<Floaty>(); Gfx.PointLight(root, Vector3.up * 2.6f, new Color(0.5f, 0.8f, 1f), 1.9f, 10);
                Prop.Make(root, At(0, -1.4f), new Vector3(2.6f, 2.4f, 2), "use", "[E] Taşı dinle", () => StoneGift(po)).once = true; Ravens(2, 4, 7); break;
            case "farm":
                House(root, At(0, 10.6f), yaw + 180, new[] { 5, 4, 6, 5 }[s.n % 4], rng); var mill = At(-16, 7);
                if (s.n % 2 == 0)
                {
                    Place("windmill", root, mill - Vector3.up * 0.15f, yaw + 160, 11); var mq = Quaternion.Euler(0, yaw + 160, 0); var sail = Ext.Make("windsail", root, Vector3.zero, 0);
                    sail.transform.SetPositionAndRotation(mill + mq * new Vector3(0, 10.07f, 2.33f), mq); sail.AddComponent<Spin>().v = -16;
                }
                else Pt("hay", -13, 6, 20, 0.8f);
                Field(root, At(13, -4), Q, rng); Field(root, At(13, 8), Q, rng);
                St("props", "trough_wood", -6, -6.5f, 0); St("props", "hay_bundle", -4, -5.4f, 40, true, 0.3f); St("props", "cart", 5.6f, 3, 30); Pt("wheelbarrow", 4.8f, -2, 60, 0.9f); St("props", "hitching_post", -3.4f, 3.4f, 90);
                for (int i = 0; i < 5; i++) foreach (int sd in new[] { -1, 1 }) Pt("town/fence", -13.5f + i * 2.35f, -8 + sd * 4.6f, 0, 1.25f);
                for (int i = 0; i < 3; i++) Animal.Spawn("sheep", At(R(-12, -5), R(-10.5f, -5.5f)), root, 4); Animal.Spawn("cow", At(-8, 1), root, 5); if (s.n % 2 == 0) Animal.Spawn("horse", At(-5.6f, 5.2f), root, 1.5f); for (int i = 0; i < 5; i++) Animal.Spawn("chicken", At(R(-3, 4), R(-1, 4)), root, 5);
                Man("farmer", new[] { "Çiftçi Aldo", "Çiftçi Brenna", "Çiftçi Corvin", "Çiftçi Hedda" }[s.n % 4], s.n % 2 == 0 ? MEN[rng.Next(6)] : WOMEN[rng.Next(4)], 2, 1, 6); Man("farmer2", s.n % 2 == 0 ? "Irgat Nessa" : "Irgat Tobin", s.n % 2 == 0 ? WOMEN[rng.Next(4)] : MEN[rng.Next(6)], 9, -6, 5);
                Prop.Pickup(root, At(3.2f, 0.6f), "apple", 3); break;
            case "woodcut":
                for (int i = 0; i < 7; i++) { float a = R(0, 6.28f), r = R(6, 12); Pt("tree_stump", Mathf.Cos(a) * r, Mathf.Sin(a) * r, R(0, 360), R(0.6f, 1.1f)); }
                Pt("log_stackLarge", -4, 4, 20, 1.5f); Pt("log_stackLarge", -6.6f, 1.5f, 75, 1.3f); St("props", "sawbuck", 2.4f, 1.6f, 70); St("props", "wooden_log", 4.4f, 0.2f, 20); St("props", "wooden_log_2", 1.2f, 3.4f, 0); Pt("survival/tent", 5, 6, 220, 2.2f); Fire(0, -3); St("props", "wooden_log_2", -1.7f, 0.3f, 10);
                Man("woodman", s.n % 2 == 0 ? "Baltacı Grim" : "Baltacı Oda", s.n % 2 == 0 ? MEN[4] : WOMEN[3], -0.6f, 0.4f, 3, "axe").SetJob("chop", At(-0.8f, 0.4f), At(-1.8f, 0.3f)); break;
            case "ruin":
                Pt("ruin-arch", 0, 5, 0, 5.4f);
                for (int i = 0; i < 7; i++) { float a = i * 0.9f + 0.4f; if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270)) < 30) continue; Pt(rng.Next(3) == 0 ? "graveyard/stone-wall" : "graveyard/stone-wall-damaged", Mathf.Cos(a) * 10, Mathf.Sin(a) * 10, -a * Mathf.Rad2Deg + 90, R(1.6f, 3)); }
                foreach (float x in new[] { -4.5f, 4.5f }) Pt(rng.Next(2) == 0 ? "graveyard/pillar-square" : "graveyard/pillar-large", x, 0.5f, R(0, 360), R(2.4f, 4.4f)); Pt("statue_knight", -6, 6.4f, 150, 3.4f);
                Stones(5, 12, 5, 0.5f, 1.3f); for (int i = 0; i < 3; i++) Foe("skeleton", R(-5, 5), R(-2, 4)); Foe("draugr", 0, 7.8f, 0.85f); Chest(1.8f, 9, 180, 2, "Nöbetçi Sandığı"); Ravens(3, 7, 12); break;
            case "den":
                Pt("nature/cliff_cave_rock", 0, 9, 180, 5.6f); Stones(7, 13, 7, 0.8f, 2.2f); Pt("graveyard/bones", 1.5f, 1.2f, 40, 0.5f, false); Pt("graveyard/debris", -2.2f, 2.4f, 200, 0.35f, false);
                for (int i = 0; i < 3 + s.n % 2; i++) Foe("wolf", R(-4, 4), R(-1, 4), i == 0 ? 1.35f : 1); Prop.Pickup(root, At(-0.8f, 3.6f), "bone", 3); Chest(0.6f, 4.6f, 180, 1, "Kurbanın Çantası"); break;
            case "nest":
                for (int i = 0; i < 9; i++) { float a = R(0, 6.28f), r = i < 2 ? 0.8f : R(3, 9); var g = Ext.Make("crystal_pink", root, Vector3.zero, R(0, 360), R(0.8f, i < 2 ? 2.8f : 1.7f), new Color(1.5f, 1f, 1.9f), 1.2f); g.transform.position = At(Mathf.Cos(a) * r, Mathf.Sin(a) * r) - Vector3.up * 0.1f; }
                for (int i = 0; i < 5; i++) { float a = i * 1.25f; var g = Ext.Make(i % 2 == 0 ? "tentacle1" : "tentacle2", root, Vector3.zero, a * 57, R(1.4f, 2.6f)); g.transform.position = At(Mathf.Cos(a) * 2.6f, Mathf.Sin(a) * 2.6f) - Vector3.up * 0.2f; g.transform.Rotate(R(-14, 14), 0, R(-14, 14)); }
                Stones(7, 13, 5, 0.8f, 2); Gfx.PointLight(root, Vector3.up * 1.6f, new Color(0.62f, 0.25f, 1f), 3.4f, 15, false, 1.6f); HaloFx.Make(root, Vector3.up * 1.2f, new Color(0.5f, 0.2f, 1f), 5, 0.14f);
                for (int i = 0; i < 3 + s.n % 2; i++) Foe("crawler", R(-5, 5), R(-5, 5)); Prop.Pickup(root, At(1.4f, -1.2f), "abyss_shard", 1 + s.n % 2); Prop.Pickup(root, At(-1.5f, 1.4f), "abyss_shard"); break;
            case "fisher":
                var sh = s.shore; var sq = Quaternion.LookRotation(sh); float dk = 4; for (; dk < 18; dk += 0.5f) if (Height(b.x + sh.x * dk, b.z + sh.z * dk) < WATER_Y - 0.15f) break;
                for (int i = -1; i < 5; i++) { var p = b + sh * (dk + i * 2.2f); p.y = WATER_Y + 0.55f - 2.95f; Place("jetty", root, p, sq.eulerAngles.y + 90, 4.4f); }
                var bp = b + sh * (dk + 7) + sq * Vector3.right * 3.2f; bp.y = WATER_Y - 0.22f; var bt = Ext.Make("boat", root, Vector3.zero, 0, 0.95f); bt.transform.SetPositionAndRotation(bp, Quaternion.Euler(0, sq.eulerAngles.y + 8, 0)); Ext.Solid(bt);
                Q = sq; yaw = sq.eulerAngles.y; Pt("survival/tent", -5, -4, 60, 2.3f); Fire(0, -3); St("tavern", "barrel", 2.6f, -1, 0); St("tavern", "basket", 1.8f, 0, 0); St("props", "crate", 3.4f, -2, 20);
                Man("fisher", s.n % 2 == 0 ? "Balıkçı Osk" : "Balıkçı Ylva", s.n % 2 == 0 ? MEN[2] : WOMEN[0], 1, -1, 2); Ravens(3, 5, 9); break;
            case "peddler":
                Pt(s.n % 2 == 0 ? "town/stall-red" : "town/stall-green", 0, 1.5f, 180, 2.7f); Pt("carriage", -6.5f, 0.5f, 100, 1.9f); Fire(5, -1.5f); Animal.Spawn("horse", At(-4, -4), root, 2.5f); St("props", "crate", 2.6f, 2, 15); St("props", "chest_wood", 3.2f, 3, 200); St("tavern", "barrel", -2.6f, 2.4f, 0); St("props", "bench_wood", 5.2f, 0.4f, 0);
                Man("peddler", new[] { "Çerçi Halim", "Çerçi Vanya", "Çerçi Dorn", "Çerçi Isa" }[s.n % 4], s.n % 2 == 1 ? WOMEN[3] : MEN[2], 0.3f, -0.6f, 0); Man("patrol", "Kervan Korucusu", "mini/character-soldier", 3.6f, -2.6f, 3, "sword", true); break;
            case "empty":
                House(root, At(0, 7.4f), yaw + 180, s.n % 2 == 0 ? 5 : 4, rng); foreach (var l in root.GetComponentsInChildren<Light>()) Destroy(l.gameObject); foreach (var p in root.GetComponentsInChildren<ParticleSystem>()) Destroy(p.gameObject); foreach (var g in nightGlows) if (g && g.transform.IsChildOf(root)) Destroy(g);
                Pt("graveyard/gravestone-cross", 6.5f, 1, 200, 0.9f); Pt("graveyard/gravestone-broken", 7.8f, 0.4f, 170, 0.7f); Pt("graveyard/debris", -3, -1, 30, 0.3f, false); Fire(-1, -3, false); St("props", "cart", -7, 1, 200);
                for (int i = 0; i < 4; i++) Foe(i == 0 && s.n % 2 == 1 ? "zombie" : "rat", R(-4, 5), R(-4, 1)); Chest(4, 1.4f, 190, 1, "Tozlu Sandık"); Ravens(2, 5, 8); break;
            case "memorial":
                Pt("statue_sitting", 0, 0, 0, 3.6f); for (int i = 0; i < 4; i++) { float a = i * 1.571f + 0.785f; Pt("graveyard/candle-multiple", Mathf.Cos(a) * 2.4f, Mathf.Sin(a) * 2.4f, 0, 0.35f, false); }
                Gfx.PointLight(root, Q * new Vector3(0, 1.2f, 2), new Color(1, 0.7f, 0.4f), 1.7f, 9); foreach (float x in new[] { -5f, 5f }) Pt("graveyard/pillar-large", x, 2, 0, 3.4f);
                Prop.Make(root, At(0, 1.8f), new Vector3(2.4f, 2, 1.6f), "use", "[E] Saygı göster", () => Honor()).once = true; Ravens(5, 3, 7); break;
            case "hold":
                for (int i = 0; i < 40; i++) { float a = i * 0.157f; if (Mathf.Sin(a) < -0.94f) continue; Pt("survival/fence-fortified", Mathf.Cos(a) * 13, Mathf.Sin(a) * 13, -a * Mathf.Rad2Deg + 90, 2.6f, true, -0.15f); }
                Pt("tent_detailedOpen", -6, 5, 130, 2.5f); Pt("survival/tent", 6, 5, 230, 2.3f); Pt("survival/tent", -7.5f, -2, 80, 2.2f); Pt("woodtower", 7.6f, -3.5f, 0, 5.2f); Fire(0, 0); foreach (float x in new[] { -3.4f, 3.4f }) Pt("banner-red", x, -13.6f, 180, 4, false);
                St("props", "bench_wood", 2.4f, 0.6f, 80); St("tavern", "barrel", 3.6f, 7.5f, 0); St("props", "crate", 2.4f, 8, 10); Pt("cage", 8, 1.4f, 20, 1.9f); for (int i = 0; i < 4; i++) Foe("bandit", R(-5, 5), R(-4, 6)); Foe("bandit", 0, 7, 1.9f, "hold_boss"); Chest(0, 8.8f, 180, 2, "Reisin Sandığı"); break;
            case "hamlet":
                {
                    int hn = 3 + s.n % 2; for (int i = 0; i < hn; i++) { float a = (i + 0.5f) * 6.283f / hn + 0.6f; House(root, At(Mathf.Cos(a) * 17, Mathf.Sin(a) * 17), yaw + Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg, new[] { 5, 4, 6, 5, 4 }[(s.n + i) % 5], rng); }
                    if (s.n % 2 == 0) Place("town/fountain-round", root, At(0, 0) - Vector3.up * 0.1f, 0, 2.6f); else { Fire(0, 0); St("props", "bench_wood", 2.2f, 0.4f, 80); St("props", "bench_wood", -2.2f, -0.2f, 95); }
                    Field(root, At(26, 2), Q, rng); Field(root, At(-26, -3), Q, rng); Pt(s.n % 2 == 0 ? "town/stall-green" : "town/stall-red", 6.5f, -4.5f, 220, 2.6f); St("props", "hitching_post", -6, 5.5f, 20); St("props", "trough_wood", -7.6f, 4.4f, 20); St("tavern", "barrel", 7.6f, 4.2f, 0); St("props", "crate", 8.3f, 3.2f, 20); St("props", "hay_bundle", -9, -7, 30, true, 0.3f); Pt("lantern", 3.6f, 4.6f, 0, 2.8f); nightLights.Add(Gfx.PointLight(root, Q * new Vector3(3.6f, 2.3f, 4.6f), new Color(1, 0.62f, 0.3f), 2, 11));
                    Animal.Spawn("horse", At(-5, 7), root, 2); for (int i = 0; i < 4; i++) Animal.Spawn("chicken", At(R(-5, 5), R(-6, 6)), root, 6); Animal.Spawn("cow", At(-19, -12), root, 5); for (int i = 0; i < 2; i++) Animal.Spawn("sheep", At(17 + i * 2, -13), root, 5);
                    string[] fn = { "Köylü Anka", "Köylü Dovik", "Yaşlı Berna", "Köylü Toman", "Dokumacı Lis", "Nalbant Orm" }; for (int i = 0; i < 4; i++) { int w = (s.n * 3 + i) % 6; Man(i == 0 ? "farmer" : "farmer" + (i + 1), fn[w], w % 2 == 0 ? WOMEN[w % 4] : MEN[w], R(-6, 6), R(-6, 6), 6); } Man("patrol", "Köy Korucusu", "mini/character-soldier", 9, -8, 5, "sword", true);
                    Man("peddler", "Bakkal Remi", MEN[1], 6.2f, -5.8f, 0); Prop.Pickup(root, At(7.4f, 1.2f), "bread", 2); break;
                }
            case "shrine":
                Pt(s.n % 3 == 0 ? "statue_sitting" : s.n % 3 == 1 ? "statue_knight" : "pillar-obelisk", 0, 1.6f, 180, s.n % 3 == 2 ? 3.4f : 3); Pt("altar-stone", 0, -0.6f, 0, 0.9f); foreach (float x in new[] { -1.5f, 1.5f }) Pt("graveyard/candle-multiple", x, -0.4f, 0, 0.35f, false); Gfx.PointLight(root, Q * new Vector3(0, 1.3f, -0.8f), new Color(1, 0.7f, 0.4f), 1.8f, 9); foreach (float x in new[] { -3.6f, 3.6f }) Pt("stone-wall-damaged", x, 2.6f, 0, 1.2f);
                Prop.Make(root, At(0, -0.9f), new Vector3(2.4f, 2, 1.8f), "use", "[E] Dua et", () => Blessing()).once = true; if (rng.Next(2) == 0) Prop.Pickup(root, At(1.1f, -1.8f), "potion_heal"); Ravens(2, 4, 7); break;
            case "battle":
                for (int i = 0; i < 9; i++) { float x = R(-11, 11), z = R(-11, 11); Pt(i % 3 == 0 ? "graveyard/debris" : i % 3 == 1 ? "graveyard/bones" : "graveyard/skulls", x, z, R(0, 360), R(0.3f, 0.5f), false); }
                for (int i = 0; i < 8; i++) { var sw = Gfx.PackWeapon(new[] { "sword", "axe", "mace", "shield" }[rng.Next(4)], false); sw.transform.SetParent(root, true); sw.transform.position = At(R(-10, 10), R(-10, 10)) + Vector3.up * R(0.15f, 0.42f); sw.transform.rotation = Quaternion.Euler(R(150, 205), R(0, 360), R(-18, 18)); sw.transform.localScale = Vector3.one * 0.43f; }
                Spikes(root, At(-5, 3), yaw + 20); Spikes(root, At(5.5f, -2), yaw - 150); Spikes(root, At(1, 7), yaw + 5); foreach (float x in new[] { -7f, 6.5f }) Pt("banner-red", x, 6, R(0, 360), 3.6f, false); Pt("carriage", 8, 5, 40, 1.8f); for (int i = 0; i < 2 + s.n % 3; i++) Foe(rng.Next(3) == 0 ? "zombie" : "skeleton", R(-6, 6), R(-5, 5)); Chest(8.6f, 1.5f, 60, 1, "Sancaktarın Sandığı"); Ravens(6, 4, 11); break;
            case "watch":
                Pt("woodtower", 0, 3, 0, 5.6f); Fire(0, -2.5f); Pt("survival/tent", -5.5f, 1, 70, 2.3f); St("props", "bench_wood", 2, -2.2f, 90); St("tavern", "barrel", 3, 1.5f, 0); St("props", "crate", 3.8f, 2.4f, 15); foreach (float x in new[] { -4f, 4f }) Spikes(root, At(x, -7), yaw + 180); Pt("flag", 1.6f, 4.6f, 0, 2.6f, false);
                Man("patrol", "Gözcü", "mini/character-soldier", 1, -0.6f, 3, "sword", true); Man("patrol2", "Gözcü", "mini/character-soldier", -2, -3, 3, "sword", true); Prop.Pickup(root, At(3.2f, 0.4f), "arrows"); break;
            case "well":
                Pt("town/fountain-square", 0, 0, 0, 1.9f); St("tavern", "bucket_wood", 1.8f, 0.6f, 0, false); St("props", "bench_wood", -2.8f, -0.8f, 75); Pt("signpost", 3.4f, 2.6f, 30, 2.4f); St("tavern", "basket", -2.4f, 1.4f, 0); Pt("tree_stump", 3, -2.4f, 0, 0.7f); Prop.Make(root, At(0, -1.6f), new Vector3(2.6f, 1.8f, 1.6f), "use", "[E] Su iç", () => { Game.sp = Game.spMax; Game.hp = Mathf.Min(Game.hpMax, Game.hp + 25); Sfx.Play("drink"); Game.Msg("Soğuk su içini tazeledi."); Game.Changed_(); }).once = false;
                if (s.n % 2 == 0) Man("trav", "Yolcu Henrik", MEN[2], -2.4f, 0.4f, 0); Animal.Spawn("rabbit", At(6, 6), root, 8); break;
            case "gallows":
                foreach (float x in new[] { -3.2f, 0.4f, 3.8f }) { Pt("post", x, 2, 0, 4.2f); var cg = Pt("cage", x, 1.1f, R(0, 90), 1.9f, false); cg.position += Vector3.up * 1.5f; } Pt("graveyard/skulls", -1.5f, 0.4f, 0, 0.35f, false); Pt("graveyard/bones", 2.2f, 0.2f, 60, 0.4f, false); Pt("sign_post", -5.4f, -1, 20, 1.9f); for (int i = 0; i < 2 + s.n % 2; i++) Foe("zombie", R(-4, 4), R(-3, 1)); Chest(5.2f, 3.4f, 200, 1, "Cellâdın Kutusu"); Ravens(6, 3, 8); break;
            case "witch":
                Pt("tent_detailedOpen", 0, 4.6f, 180, 2.9f); St("craft", "cooking_cauldron", 0, 0, 0); Gfx.PointLight(root, Vector3.up * 1.1f, new Color(0.5f, 1, 0.45f), 2.6f, 10); HaloFx.Make(root, Vector3.up * 0.9f, new Color(0.35f, 1, 0.4f), 3, 0.1f); St("craft", "alchemy_table", 3.8f, 2.4f, 200); for (int i = 0; i < 9; i++) { float a = i * 0.698f; Pt(i % 2 == 0 ? "mushroom_redGroup" : "mushroom_tanGroup", Mathf.Cos(a) * 6.4f, Mathf.Sin(a) * 6.4f, R(0, 360), R(0.3f, 0.55f), false); } foreach (float x in new[] { -3.6f, 3.4f }) Pt("graveyard/skulls", x, -2.4f, 0, 0.4f, false); Pt("crystal", -4.4f, 2.4f, 0, 1.3f, false);
                Man("peddler", s.n % 2 == 0 ? "Kül Cadısı Morvena" : "Otacı Sibel", WOMEN[s.n % 4], 1.6f, -1.4f, 0); Prop.Pickup(root, At(-2, 1.2f), "potion_mana", 2); Ravens(3, 4, 8); Prop.Station(root, At(3.8f, 2.4f), new Vector3(1.8f, 1.4f, 1.4f), "[E] Simya masası", () => UI.I.OpenAlchemy()); break;
            case "pilgrims":
                Fire(0, 0); for (int i = 0; i < 3; i++) Pt(i == 0 ? "tent" : "survival/tent", Mathf.Cos(i * 1.5f + 0.6f) * 6, Mathf.Sin(i * 1.5f + 0.6f) * 6, 270 - (i * 1.5f + 0.6f) * 57.3f, 2.3f); St("props", "cart", -6, -2.6f, 40); St("props", "wooden_log", 0.4f, -2.3f, 92); St("props", "wooden_log_2", 2.4f, 0.4f, 10); St("tavern", "sack_2", -1.8f, 1.6f, 0, false); St("tavern", "basket", -2.4f, 0.6f, 0); Animal.Spawn("horse", At(-7, 1), root, 2);
                string[] pn = { "Hacı Solveig", "Hacı Ruvik", "Hacı Temel", "Hacı Enna" }; for (int i = 0; i < 3; i++) Man("trav" + (i + 1), pn[(s.n + i) % 4], i % 2 == 0 ? WOMEN[(s.n + i) % 4] : MEN[(s.n + i) % 6], Mathf.Cos(i * 2.1f) * 2, Mathf.Sin(i * 2.1f) * 2, 1.5f); Prop.Pickup(root, At(1.2f, 1.9f), "apple", 2); break;
            case "altar":
                Pt("altar-blood", 0, 3, 180, 1.3f); for (int i = 0; i < 6; i++) { float a = i * 1.047f; Pt(i % 2 == 0 ? "pillar-obelisk" : "pillar-large", Mathf.Cos(a) * 7.4f, Mathf.Sin(a) * 7.4f, R(0, 360), R(2.4f, 3.8f)); } foreach (float x in new[] { -2.4f, 2.4f }) { var ts = Ext.Make("torch_stand", root, Vector3.zero, 0, 1.72f); ts.transform.position = At(x, 2); FlameFx.Make(root, root.InverseTransformPoint(At(x, 2) + Vector3.up * 1.65f), 0.7f); Gfx.PointLight(root, root.InverseTransformPoint(At(x, 2) + Vector3.up * 2), new Color(0.9f, 0.3f, 0.3f), 2.4f, 10); }
                for (int i = 0; i < 3 + s.n % 2; i++) Foe(i == 0 ? "draugr" : rng.Next(2) == 0 ? "bandit" : "crawler", R(-4, 4), R(-3, 4), i == 0 ? 0.9f : 1); Chest(0, 6, 180, 2, "Kurban Sandığı"); if (s.n % 2 == 0) Prop.Pickup(root, At(0.6f, 1.4f), s.n % 4 == 0 ? "tome_frost" : "tome_spark"); Ravens(4, 5, 10); break;
            case "ring":
                for (int i = 0; i < 16; i++) { float a = i * 0.3927f; Pt(i % 2 == 0 ? "mushroom_redGroup" : "mushroom_tanGroup", Mathf.Cos(a) * 4 + R(-0.2f, 0.2f), Mathf.Sin(a) * 4 + R(-0.2f, 0.2f), R(0, 360), R(0.28f, 0.6f), false); }
                for (int i = 0; i < 3; i++) Animal.Spawn("rabbit", At(R(-3, 3), R(-3, 3)), root, 8); Gfx.PointLight(root, Vector3.up * 1.2f, new Color(0.55f, 1f, 0.75f), 1.5f, 9); HaloFx.Make(root, Vector3.up * 0.8f, new Color(0.4f, 1f, 0.6f), 5, 0.07f);
                Pt("tree_stump", 0, 0, 0, 0.8f); Prop.Pickup(root, At(0.1f, -1.3f), "potion_mana", 2); break;
        }
    }

    // ucu öne eğik kazık sırası: savrulan düşman saplanır
    public static Transform Spikes(Transform root, Vector3 at, float yaw)
    {
        var g = new GameObject("Spikes").transform; g.SetParent(root, true); g.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); for (int i = 0; i < 2; i++) { var m = Gfx.ModelPivoted("survival/fence-fortified", g, 1.5f, new Vector3(0.5f, 0, 0.5f)); m.localPosition = new Vector3(i * 1.0f - 0.5f, -0.25f, 0.15f * i); m.localRotation = Quaternion.Euler(-48, 0, 0); }
        Hazard.Add(g.gameObject, 0.95f, false); return g;
    }

    Vector3 NearRoad(Vector3 p)
    {
        var q = new Vector2(p.x, p.z); float bd = 1e9f; var b = q;
        foreach (var s in segs) { var ab = s.b - s.a; var c = s.a + ab * Mathf.Clamp01(Vector2.Dot(q - s.a, ab) / ab.sqrMagnitude); float d = (c - q).sqrMagnitude; if (d < bd) { bd = d; b = c; } }
        return new Vector3(b.x, 0, b.y);
    }

    // toprak sıraları ve ekin
    void Field(Transform root, Vector3 c, Quaternion q, System.Random rng)
    {
        var mb = new MB(); bool wheat = rng.Next(2) == 0; var ds = Ext.Size("crops_dirtRow").size; string crop = wheat ? "crops_wheatStageB" : "crops_leafsStageB";
        for (int r = 0; r < 6; r++) for (int i = 0; i < 6; i++)
            {
                var p = Ground(c + q * new Vector3(-4 + i * 1.6f, 0, -3.6f + r * 1.45f)); mb.Part("ext", "crops_dirtRow", p - Vector3.up * 0.06f, q, new Vector3(1.6f / ds.x, 3.4f, 1.7f), new Color(0.3f, 0.26f, 0.26f));
                for (int k = 0; k < 2; k++) if (rng.Next(9) > 0) mb.Part(crop, p + q * new Vector3(-0.4f + k * 0.8f, 0.05f, 0), rng.Next(360), (wheat ? 0.95f : 0.6f) * (0.8f + (float)rng.NextDouble() * 0.4f), wheat ? new Color(0.95f, 0.72f, 0.34f) : Color.white);
            }
        Gfx.MeshObj(root, mb, "Field").transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    }

    void StoneGift(Poi po)
    {
        int i0 = (StableHash(po.id) & 0xffff) % Data.SKILLS.Length; var sk = Data.SKILLS[i0]; for (int i = 0; i < 5; i++) Game.UseSkill(sk, 6);
        Sfx.Play("whisper"); Sfx.Play("heal"); Game.Msg($"Taş eski bir hatıra fısıldadı: {SkillTr[i0]} gelişti."); Game.Changed_();
    }
    static readonly string[] SkillTr = { "yakın dövüş", "okçuluk", "yıkım", "şifa", "savunma", "gizlilik", "çeviklik", "hitabet" };
    void Blessing() { Game.hp = Game.hpMax; Game.mp = Game.mpMax; Game.sp = Game.spMax; Sfx.Play("heal"); Sfx.Play("bell", 1.2f, 0.4f); if (PlayerController.I) Fx.Heal(PlayerController.I.transform); Game.Msg("Mumların alevi eğildi. Yaraların kapandı."); Game.Changed_(); }
    void Honor() { Game.hp = Game.hpMax; Game.sp = Game.spMax; foreach (var m in Data.SKILLS) Game.UseSkill(m, 1.5f); Sfx.Play("heal"); Game.Msg("Başını eğdin. İçine sessiz bir güç doldu."); Game.Changed_(); }

    // ------------------------------------------------------------------ dolaşan hayat
    float lifeT = 3; int travN;
    void UpdateLife(Vector3 pp)
    {
        if ((lifeT -= Time.deltaTime) > 0 || !Main.I || !freeRoam) return; lifeT = 1.1f; var cam = Camera.main ? Camera.main.transform.forward : Vector3.forward; cam.y = 0;
        // yaban hayvanları: görüşün dışında ya da uzakta belirir
        int wild = 0; foreach (var a in Animal.All) if (a.Wild && !a.Dead) wild++;
        for (int i = 0; i < 8 && wild < 17; i++)
        {
            var d = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward; var p = pp + d * (Vector3.Angle(cam, d) > 70 ? Random.Range(48f, 100f) : Random.Range(105f, 140f)); float h = Height(p.x, p.z);
            if (h < WATER_Y + 1.2f || h > 48 || !IsReady(p) || RoadDist(p.x, p.z, segs) < 7 || Crowded(p)) continue;
            if (Fbm(p.x * 0.006f, p.z * 0.006f, 2) > 0.02f || Random.value < 0.4f) { int n = Random.Range(2, 5); for (int k = 0; k < n; k++) Animal.Spawn(k == 0 && Random.value < 0.75f ? "stag" : "doe", Ground(p + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f))), transform); }
            else { int n = Random.Range(1, 4); for (int k = 0; k < n; k++) Animal.Spawn("rabbit", Ground(p + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f))), transform); }
            break;
        }
        int boars = 0; foreach (var e in Enemy.All.ToArray()) if (e.kind == "boar") { boars++; if ((e.transform.position - pp).sqrMagnitude > 200 * 200) Destroy(e.gameObject); }
        if (boars < 2 && Random.value < 0.05f)
        {
            var d = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward; var p = pp + d * Random.Range(80f, 120f);
            if (IsReady(p) && Vector3.Angle(cam, d) > 50 && Fbm(p.x * 0.006f, p.z * 0.006f, 2) > 0 && Height(p.x, p.z) > WATER_Y + 1.5f && !Crowded(p)) Enemy.Spawn("boar", Ground(p) + Vector3.up * 0.3f, transform, 1 + Game.level * 0.05f);
        }
        // baştan geçen kuzgunlar
        int fly = 0; foreach (var r in Raven.All) if (r.transform.parent == transform) fly++;
        if (fly < 4 && !Game.IsNight()) { var p = Ground(pp + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(60f, 110f)); int n = Random.Range(2, 5); for (int k = 0; k < n; k++) Raven.Spawn(p + new Vector3(k * 3, 18, k * 2), transform, true); }
        // yolcular ve devriyeler
        int tr = 0; foreach (var n in Npc.All) if (n.GetComponent<RoadWalker>()) tr++; bool night = Game.IsNight(); if (tr >= (night ? 3 : 8) || Random.value < 0.3f) return;
        var rd = roads[Random.Range(1, roads.Count)]; var c = new List<int>();
        for (int i = 1; i < rd.Count - 1; i++) { float d = Vector2.Distance(rd[i], new Vector2(pp.x, pp.z)); if (d > 85 && d < 150 && IsReady(new Vector3(rd[i].x, 0, rd[i].y))) c.Add(i); }
        if (c.Count == 0) return; int ix = c[Random.Range(0, c.Count)]; float DistAt(int i) => Vector2.Distance(rd[Mathf.Clamp(i, 0, rd.Count - 1)], new Vector2(pp.x, pp.z)); int st = DistAt(ix + 2) < DistAt(ix - 2) ? 1 : -1; float q = Random.value; bool guard = q < 0.3f || night; int num = q < 0.5f || night ? 2 : 1;
        string[] tn = { "Yolcu Enna", "Yolcu Marek", "Hacı Solveig", "Yolcu Petra", "Ulak Jory", "Yolcu Hamund" }, tm = { WOMEN[0], MEN[1], WOMEN[2], WOMEN[1], MEN[3], MEN[5] };
        for (int k = 0; k < num; k++)
        {
            string id = (guard ? "patrol" : "trav") + "~r" + travN++; int w = Random.Range(0, 6); var at = Ground(new Vector3(rd[ix].x + k * 1.1f, 0, rd[ix].y + k * 0.9f)) + Vector3.up * 0.1f;
            var n = guard ? Npc.Spawn(transform, id, "Yol Devriyesi", "mini/character-soldier", at, 0) : Npc.Spawn(transform, id, tn[w], tm[w], at, 0); if (guard) { n.weapon = "sword"; n.shield = true; }
            npcs[id] = n; var rw = n.gameObject.AddComponent<RoadWalker>(); rw.road = rd; rw.i = ix; rw.step = st; rw.side = 0.7f + k * 1.1f; rw.speed = guard ? 1.55f : 1.7f;
        }
    }
    bool Crowded(Vector3 p) { foreach (var po in pois.Values) { float r = Wild(po) ? 34 : 75; if ((new Vector2(po.pos.x - p.x, po.pos.z - p.z)).sqrMagnitude < r * r) return true; } return false; }

    // yolcu, çiftçi, avcı... sözleri; bazen bir yeri haritaya işletir
    static readonly Dictionary<string, string[]> TALK = new() {
        { "hunter", new[] { "Rüzgâr senden ona esiyorsa geyik seni çoktan duymuştur. Eğil, öyle yaklaş.", "Kurtlar sürüyle gezer. Birini gördüysen, ikisi arkandadır.", "Mor taşların bittiği yerde av olmaz. Hayvanlar bilir." } },
        { "farmer", new[] { "Toprak bu yıl suskun. Başak veriyor ama tadı kül gibi.", "Koyunlar geceleri hep aynı yöne bakıyor. Orada ne duyuyorlarsa, ben duymak istemem.", "Haydutlar hasadı bekler, biz yağmuru. İkisi de söz dinlemez." } },
        { "woodman", new[] { "Bu ormanda kesilmeyecek ağaçlar var. Vurunca içinden ses gelenler.", "Odunu balta değil, sabır keser.", "Dokuz vuruşta devrilmeyen ağacı bırak. Babam öyle derdi." } },
        { "fisher", new[] { "Suyun dibinde ışık görürsen oltayı çek, eve git.", "Balık bugün tembel. Ben de öyle.", "Kayık eski ama benden iyi yüzüyor." } },
        { "patrol", new[] { "Yolda kal, yolcu. Ağaçların arası bizim değil.", "Uzaktan mor ışık görürsen yaklaşma.", "Üç gündür bir kervan bekliyoruz. Gelmedi." } },
        { "trav", new[] { "Halden'e gidiyorum. Orada hâlâ çorba sıcakmış.", "Ayaklarım su topladı ama durmaya korkuyorum.", "Gece yürüme, yabancı. Yol karanlıkta aynı yol değil." } } };
    public string WildTalk(Npc n)
    {
        int cut = n.npcId.IndexOf('~'); if (cut < 0) return null; string k = n.npcId.Substring(0, cut).TrimEnd('2'); if (!TALK.TryGetValue(k, out var l)) return null;
        if (Random.value < 0.45f)
        {
            var po = Unheard(n.transform.position);
            if (po != null)
            {
                Game.SetFlag("know_" + po.id); Game.Msg("Haritana işlendi: " + po.name); string w = Compass8(po.pos - n.transform.position);
                return Hostile(po) ? $"Şu tarafta, {w}, {po.name} derler. Yolun düşerse elin kılıcında olsun." : $"Yolun düşerse {w} {po.name} var. Görmeye değer.";
            }
        }
        return l[Random.Range(0, l.Length)];
    }
}
