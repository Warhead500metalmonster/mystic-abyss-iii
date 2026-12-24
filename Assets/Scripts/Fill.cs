using System.Collections.Generic;
using UnityEngine;

// Boşlukları dolduran küçük ayrıntılar: yalnız mezarlar, devrik kütükler, kırık duvarlar, yol fenerleri, sönmüş ocaklar...
// 46 metrelik gözlere sabit tohumla serpilir; yakında kurulur, uzakta kaldırılır.
public partial class World
{
    static readonly string[] EPI = { "Kargalı", "Taşlı", "Küllü", "Dikenli", "Sisli", "Kızıl", "Gölgeli", "Ayazlı", "Paslı", "Kemikli", "Dumanlı", "Eğri", "Yitik", "Solgun", "Kara", "Boz", "Issız", "Çorak", "Puslu", "Kör", "Gümüş", "Derin", "Kuru", "Yarım", "Suskun", "Bakır", "Soğuk", "Uzak" };
    static string Noun(string k) => k switch { "hunter" => "Avcı Kampı", "ambush" => "Pusu", "graves" => "Mezarlık", "stones" => "Dikilitaş", "farm" => "Çiftlik", "woodcut" => "Kesim Yeri", "ruin" => "Harabe", "den" => "İn", "nest" => "Gedik", "fisher" => "İskele", "peddler" => "Tezgâh", "empty" => "Ev", "memorial" => "Anıt", "hold" => "Palanka", "ring" => "Çayır", "hamlet" => "Köycük", "shrine" => "Tapınak", "battle" => "Savaş Alanı", "watch" => "Gözcü Yeri", "well" => "Pınar", "gallows" => "Darağacı", "witch" => "Cadı Ocağı", "pilgrims" => "Hacı Konağı", "altar" => "Kan Sunağı", _ => "Yer" };
    static readonly Dictionary<string, string[]> MORE = new() {
        { "hamlet", new[] { "Üçocak", "Dikenlidere", "Karaçam", "Solgunbayır", "Yelkırı", "Taşköprü", "Aksöğüt", "Kurtboğazı" } }, { "shrine", new[] { "Mumlu Taş", "Yol Azizi", "Sönmeyen Kandil", "Yalvaran El", "Eşik Taşı", "Küllü Sunak" } }, { "battle", new[] { "Kırık Sancak", "Kargaların Sofrası", "Son Hücum", "Demir Tarla", "Unutulan Bozgun" } },
        { "watch", new[] { "Kuzey Gözü", "Duman Kulesi", "Uykusuz Nöbet", "Sınır Feneri" } }, { "well", new[] { "Soğuk Pınar", "Yolcu Çeşmesi", "Dilek Kuyusu", "Yosunlu Pınar" } }, { "gallows", new[] { "Asılmışlar Dönemeci", "Üç Kafes", "Hüküm Tepesi", "Cellât Durağı" } }, { "witch", new[] { "Yeşil Kazan", "Fısıltılı Çadır", "Morvena'nın Ocağı", "Baykuş Yuvası" } },
        { "pilgrims", new[] { "Hacı Ateşi", "Yorgun Ayaklar", "Üç Çadır", "Dua Konağı" } }, { "altar", new[] { "Kızıl Sunak", "Kesik Boyunlar", "Uyanmayan Taş", "Kanlı Çember" } } };
    public Transform TrailerProp(string n, Vector3 at, float yaw, float h) => Place(n, transform, at, yaw, h);
    static string SiteName(string k, int n) { var l = SITE_NAMES.TryGetValue(k, out var a) ? a : MORE.TryGetValue(k, out var b) ? b : new string[0]; if (n < l.Length) return l[n]; int i = (n - l.Length) * 5 + StableHash(k) & 0xffff; return EPI[i % EPI.Length] + " " + Noun(k); }
    static int MaxOf(string k) => k switch { "hamlet" => 9, "farm" => 12, "witch" => 6, "altar" => 8, "gallows" => 7, "memorial" => 8, "ring" => 8, "nest" => 11, "hold" => 8, "watch" => 9, _ => 14 };
    static float Sep(Vector3 f, float x, float z) => 78;

    class Bit { public Vector3 at; public int kind, seed; public Transform node; }
    Dictionary<Vector2Int, Bit> bits; readonly List<Vector2Int> liveBits = new(); float bitT; const float BC2 = 46;
    Bit BitAt(Vector2Int k)
    {
        bits ??= new(); if (bits.TryGetValue(k, out var b)) return b; var r = new System.Random(k.x * 73856093 ^ k.y * 19349663 ^ 77); b = null; float x = (k.x + 0.12f + (float)r.NextDouble() * 0.76f) * BC2, z = (k.y + 0.12f + (float)r.NextDouble() * 0.76f) * BC2, h = RawHeight(x, z);
        if (r.Next(100) < 74 && h > WATER_Y + 1.4f && h < 50 && Mathf.Abs(x - 150) < 1000 && Mathf.Abs(z + 50) < 1000)
        {
            float rd = RoadDist(x, z, segs), slope = Mathf.Max(Mathf.Abs(RawHeight(x + 3, z) - h), Mathf.Abs(RawHeight(x, z + 3) - h)); bool ok = slope < 1.5f && rd > 4.5f; foreach (var f in Near(flatGrid, x, z)) if (Vector2.Distance(f.c, new Vector2(x, z)) < f.r + 4) ok = false;
            bool forest = Fbm(x * 0.006f, z * 0.006f, 2) > 0.02f; if (ok) b = new Bit { at = new Vector3(x, 0, z), seed = r.Next(), kind = rd < 11 ? 100 + r.Next(6) : forest ? r.Next(9) : 9 + r.Next(13) };
        }
        return bits[k] = b;
    }
    void UpdateBits(Vector3 p)
    {
        if (!freeRoam || (bitT -= Time.deltaTime) > 0) return; bitT = 0.07f; int cx = Mathf.FloorToInt(p.x / BC2), cz = Mathf.FloorToInt(p.z / BC2); const int R = 2;
        for (int i = liveBits.Count - 1; i >= 0; i--) { var k = liveBits[i]; if (Mathf.Abs(k.x - cx) <= R + 1 && Mathf.Abs(k.y - cz) <= R + 1) continue; var b = bits[k]; if (b.node) { foreach (var q in b.node.GetComponentsInChildren<Prop>()) if (q.sid != "") Save.world[q.sid] = q.Capture(); Destroy(b.node.gameObject); b.node = null; } liveBits.RemoveAt(i); }
        for (int ring = 0; ring <= R; ring++) for (int dz = -ring; dz <= ring; dz++) for (int dx = -ring; dx <= ring; dx++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != ring) continue; var k = new Vector2Int(cx + dx, cz + dz); var b = BitAt(k); if (b == null || b.node || liveBits.Contains(k) || !IsReady(b.at)) continue; BuildBit(b, k); liveBits.Add(k); return;
                }
    }
    void BuildBit(Bit b, Vector2Int key)
    {
        var root = new GameObject("Ayrıntı").transform; root.SetParent(transform); root.position = Ground(b.at); b.node = root; Save.Begin($"dt{key.x}_{key.y}"); var r = new System.Random(b.seed); float R(float a, float c) => a + (float)r.NextDouble() * (c - a); float yaw = R(0, 360); var Q = Quaternion.Euler(0, yaw, 0);
        Vector3 At(float x, float z) => Ground(root.position + Q * new Vector3(x, 0, z)); Transform Pt(string n, float x, float z, float rot, float h, bool col = true, float up = 0) => Place(n, root, At(x, z) + Vector3.up * up, yaw + rot, h, col); void St(string rig, string n, float x, float z, float rot, float up = 0) => Set(rig, n, root, Q * new Vector3(x, 0, z), yaw + rot, true, up); void Get(string id, float x, float z, int n = 1) => Prop.Pickup(root, At(x, z), id, n);
        string Rock() => "nature/" + ROCKS[r.Next(4)]; bool gift = r.Next(5) < 2;
        switch (b.kind)
        {
            // orman
            case 0: St("props", "wooden_log", 0, 0, 0); for (int i = 0; i < 4; i++) Pt(i % 2 == 0 ? "mushroom_redGroup" : "mushroom_tanGroup", R(-1.8f, 1.8f), R(-1, 1), R(0, 360), R(0.22f, 0.45f), false); break;
            case 1: Pt("stump_old", 0, 0, 0, 0.9f); Pt("mushroom_tanGroup", 0.8f, 0.3f, 0, 0.4f, false); if (gift) Get("stick", 1, -0.8f, 2); break;
            case 2: Pt("tree_stump", 0, 0, 0, 0.8f); St("props", "wooden_log_2", 1.6f, 0.4f, 70); St("tavern", "firewood", 1.1f, -0.8f, 20, 0.05f); break;
            case 3: Pt("graveyard/gravestone-cross", 0, 0, 0, 1); Pt("graveyard/candle-multiple", 0.5f, -0.5f, 0, 0.3f, false); Gfx.PointLight(root, Vector3.up * 0.6f, new Color(1, 0.7f, 0.4f), 0.9f, 5); break;
            case 4: Pt("speaking-stones", 0, 0, 0, 1.4f); if (gift) Get("potion_mana", 1.2f, 0.4f); break;
            case 5: for (int i = 0; i < 4; i++) Pt(Rock(), R(-2.4f, 2.4f), R(-2.4f, 2.4f), R(0, 360), R(0.6f, 2)); if (gift) Get("bone", 0.3f, -2.6f, 2); break;
            case 6: Pt("statue_head", 0, 0, R(-20, 20), 1.7f, true, -0.3f); Pt("rubble", 1.4f, 0.6f, 0, 0.35f, false); break;
            case 7: Ext.Make("crystal_pink", root, Vector3.down * 0.1f, yaw, R(0.7f, 1.2f), new Color(1.5f, 1, 1.9f), 1); Gfx.PointLight(root, Vector3.up, new Color(0.62f, 0.25f, 1), 1.8f, 7, false, 1); if (gift) Get("abyss_shard", 0.9f, 0.4f); break;
            case 8: Pt("graveyard/bones", 0, 0, 0, 0.5f, false); Pt("graveyard/skulls", 0.7f, 0.4f, 40, 0.3f, false); if (gift) Get("arrows", -0.8f, 0.5f); break;
            // açık kır
            case 9: Pt("stone-wall-damaged", 0, 0, 0, 1.5f); Pt("stone-wall-damaged", 2.6f, 0.2f, 8, 1.1f); Pt(Rock(), -1.9f, 0.6f, 0, 0.8f); break;
            case 10: Pt("pillar-obelisk", 0, 0, 0, R(2.2f, 3.6f)); Pt("rubble", 1, 0.8f, 0, 0.35f, false); break;
            case 11: for (int i = 0; i < 4; i++) Pt("town/fence", -3.4f + i * 2.3f, R(-0.15f, 0.15f), R(-4, 4), 1.2f); break;
            case 12: St("props", "hay_bundle", 0, 0, 0, 0.3f); St("props", "hay_bundle", 1.6f, 0.8f, 60, 0.3f); Pt("wheelbarrow", -1.6f, 0.4f, 40, 0.9f); break;
            case 13: { var f = new GameObject("Fire").transform; f.SetParent(root); f.position = At(0, 0); Campfire(f, false); St("props", "wooden_log_2", 1.7f, 0.2f, 80); if (gift) Get(r.Next(2) == 0 ? "bread" : "potion_stam", -1, 0.6f); break; }
            case 14: Pt("graveyard/gravestone-round", -0.8f, 0, 4, 0.9f); Pt("graveyard/gravestone-broken", 0.8f, 0.1f, -6, 0.8f); break;
            case 15: Pt("pillar-large", 0, 0, 0, R(2.4f, 3.8f)); var fp = Pt("pillar-square", 2.4f, 0.6f, 0, 2.6f); fp.rotation = Quaternion.Euler(86, yaw, 0); fp.position += Vector3.up * 0.35f; break;
            case 16: St("props", "cart", 0, 0, 0); St("tavern", "sack_2", 1.6f, 0.6f, 0); St("tavern", "barrel", -1.8f, 0.3f, 0); if (gift) Get("apple", 1.2f, -0.9f, 2); break;
            case 17: Pt("statue_guard", 0, 0, 0, 3.6f, true, -0.6f); break;
            case 18: for (int i = 0; i < 5; i++) Pt(Rock(), Mathf.Cos(i * 1.257f) * 2.6f, Mathf.Sin(i * 1.257f) * 2.6f, R(0, 360), R(0.5f, 1.1f)); Pt("graveyard/debris", 0, 0, 0, 0.35f, false); break;
            case 19: Pt("target", 0, 0, 0, 1.6f); if (gift) Get("arrows", 0.6f, -1.2f); break;
            case 20: Spikes(root, At(0, 0), yaw); Pt("graveyard/skulls", 0.8f, -1.2f, 0, 0.35f, false); break;
            case 21: Pt(Rock(), 0, 0, 0, R(1.6f, 3)); Pt(Rock(), 1.7f, 0.5f, 40, 0.9f); if (!Game.IsNight()) Raven.Spawn(At(-1.6f, 0.5f), root, false); break;
            // yol kenarı
            case 100: case 101: Pt("town/lantern", 0, 0, 0, 2.8f); nightLights.Add(Gfx.PointLight(root, Vector3.up * 2.1f, new Color(1, 0.62f, 0.3f), 1.8f, 11)); break;
            case 102: Pt("signpost", 0, 0, 0, 2.3f); Pt(Rock(), 0.9f, 0.4f, 0, 0.5f); break;
            case 103: St("props", "bench_wood", 0, 0, 0); St("tavern", "basket", 1.4f, 0.2f, 0); break;
            case 104: Pt("pillar-square", 0, 0, 0, 1.5f); Pt("graveyard/candle-multiple", 0.6f, 0, 0, 0.3f, false); break;
            default: St("props", "crate", 0, 0, 10); St("tavern", "barrel", 1.1f, 0.3f, 0); if (gift) Get("bread", -0.9f, 0.4f); break;
        }
        // toplanacaklar: en sona eklenir, eski kayıt kimlikleri kaymaz
        int hk = r.Next(100); float H() => R(-2.6f, 2.6f);
        if (b.kind < 9) { if (hk < 55) Get(hk % 3 == 0 ? "mush_pale" : "mush_red", H(), H()); if (hk % 4 == 1) Get("herb_leaf", H(), H()); if (hk % 7 == 3) Get("feather", H(), H()); }
        else if (b.kind < 100) { if (hk < 50) Get(hk % 2 == 0 ? "herb_leaf" : "herb_clover", H(), H()); if (hk % 5 == 2) Get("berry_dark", H(), H(), 2); }
        if (b.kind is 5 or 18 or 21) { Get("ore_iron", R(-1.6f, 1.6f), R(-1.6f, 1.6f), 1 + hk % 2); if (hk % 3 == 0) Get("salt_blue", H(), H()); }
        Save.End(root); statics.Clear(); houseList.Clear();
    }
}
