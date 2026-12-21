using System.Collections.Generic;
using UnityEngine;

// Uçurumun son katı: Uçurumun Kalbi'nin cesedinin yanından yüzeye çıkış.
public partial class Dungeon : MonoBehaviour
{
    public System.Action OnExit;
    const float CELL = 4f, WALL_H = 5f;
    static readonly string[] MAP = {
        "#########SS#########",
        "#########SS#########",
        "#########SS#########",
        "#######x....x#######",
        "#######......#######",
        "#######..ss..#######",
        "#########..#########",
        "####.......t.c...###",
        "####.###.#######.###",
        "####.##..s..k##..###",
        "####.##.......#.####",
        "####.##p.x....#.####",
        "#r...#####.####.####",
        "#.rr.#####......c###",
        "#..n.#####.#########",
        "##.#######.#########",
        "##.......t..########",
        "########.###########",
        "#####x.......x######",
        "#####.........######",
        "#####....H....######",
        "#####.........######",
        "#####x...P...x######",
        "#####.....g...######",
        "####################",
    };
    // otomatik test: P hücresinden merdivene en kısa yol
    public List<Vector3> PathOut()
    {
        int R0 = MAP.Length, C0 = MAP[0].Length; var prev = new Dictionary<(int, int), (int, int)>(); var q = new Queue<(int, int)>(); (int, int) s = (0, 0), e = (0, 9);
        for (int r = 0; r < R0; r++) for (int c = 0; c < C0; c++) if (MAP[r][c] == 'P') s = (r, c);
        q.Enqueue(s); prev[s] = s;
        while (q.Count > 0) { var (r, c) = q.Dequeue(); foreach (var (a, b) in new[] { (r - 1, c), (r + 1, c), (r, c - 1), (r, c + 1) }) if (Open(a, b) && MAP[a][b] != 'H' && !prev.ContainsKey((a, b))) { prev[(a, b)] = (r, c); q.Enqueue((a, b)); } }
        var l = new List<Vector3>(); if (!prev.ContainsKey(e)) return l;
        for (var k = e; k != s; k = prev[k]) l.Add(CellPos(k.Item1, k.Item2)); l.Reverse(); return l;
    }
    public Vector3 spawn, heartPos;
    readonly List<(Light l, float e, float off)> lights = new();
    Transform heartCore; Light heartLight; public float teaserBeat = -1;
    System.Random rng = new(1337);
    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    // harita: satır -> +z yerine -z (kuzey); Godot sürümüyle aynı düzen
    Vector3 CellPos(int r, int c) => new((c + 0.5f) * CELL, 0, -(r + 0.5f) * CELL);
    bool Open(int r, int c) => r >= 0 && r < MAP.Length && c >= 0 && c < MAP[0].Length && MAP[r][c] != '#';
    float StairH(int r) => r < 3 ? (3 - r) * 1.7f : 0;

    public static Dungeon Create()
    {
        var g = new GameObject("Dungeon");
        var d = g.AddComponent<Dungeon>();
        Save.Begin("dungeon");
        d.Build();
        Save.End(d.transform);
        return d;
    }

    void Build()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.11f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.04f, 0.02f, 0.06f);
        RenderSettings.fogDensity = 0.03f;
        if (Camera.main) { Camera.main.clearFlags = CameraClearFlags.SolidColor; Camera.main.backgroundColor = new Color(0.01f, 0.005f, 0.015f); }

        Shader.SetGlobalColor("_MA_Ambient", new Color(0.24f, 0.22f, 0.28f));
        var wallM = Gfx.DM("wall_brick_stone_center", new Color(0.92f, 0.86f, 0.86f)); var wallM2 = Gfx.DM("wall_stone_depth", new Color(0.92f, 0.86f, 0.86f)); var bannerM = Gfx.MatTex(Gfx.Tex("P/banner_red"), Color.white, 0, true, 0.5f);
        var floorM = Gfx.DM("floor_stone_pattern", new Color(0.82f, 0.76f, 0.74f));
        var ceilM = Gfx.DM("wall_rock", new Color(0.62f, 0.57f, 0.6f));
        var beamM = Gfx.DM("wood", Color.white);
        ArchInit(); int rows = MAP.Length, cols = MAP[0].Length;
        var t = transform;
        // zemin çarpışması
        var floor = new GameObject("FloorCollider"); floor.transform.SetParent(t, false);
        var fbc = floor.AddComponent<BoxCollider>();
        fbc.size = new Vector3(cols * CELL, 1, rows * CELL);
        fbc.center = new Vector3(cols * CELL * 0.5f, -0.5f, -rows * CELL * 0.5f);
        // nesne başına en çok 8 ışık düşer: geometri 3x3 hücrelik bloklara bölünür
        var colB = new Dictionary<int, MB>(); var wallB = new Dictionary<int, MB>(); var surfB = new Dictionary<int, MB>();
        MB Blk(Dictionary<int, MB> dct, int rr, int cc) { int key = rr / 3 * 100 + cc / 3; if (!dct.TryGetValue(key, out var m)) { m = new MB { texel = 2 }; dct[key] = m; } return m; }
        Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
        int[][] dd = { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
        float H2 = CELL / 2;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                char ch = MAP[r][c];
                if (ch == '#') continue;
                var p = CellPos(r, c);
                var walls = Blk(wallB, r, c); var surf = Blk(surfB, r, c);
                float baseY = ch == 'S' ? 0 : 0;
                float top = (r <= 3 ? WALL_H + 8 : WALL_H);
                float tint = 0.85f + (float)rng.NextDouble() * 0.2f;
                // duvarlar: komşu hücre kayaysa içe bakan yüz
                for (int k = 0; k < 4; k++)
                {
                    if (Open(r + dd[k][0], c + dd[k][1]) || r == 0 && k == 0) continue;
                    var dir = dirs[k];
                    var right = Vector3.Cross(Vector3.up, dir) * H2;
                    var b0 = p + dir * H2 + Vector3.up * (baseY - 0.3f);
                    Blk(colB, r, c).Quad(b0 - right, b0 + right, b0 + right + Vector3.up * (top + 0.6f), b0 - right + Vector3.up * (top + 0.6f), Color.white, wallM);   // yalnız çarpışma
for (float uy = WALL_H; uy < top; uy += WALL_H) WallTop(walls, p + Vector3.up * (uy - 0.45f), dir, tint);
                    WallTrim(walls, p, dir, ch == 'S', tint);
                    if (rng.NextDouble() < 0.1) { float fh = 3.1f / Ext.Size("flag").size.y; walls.Part("ext", "flag", p + dir * (H2 - 0.14f) + Vector3.up * 4.4f, Quaternion.LookRotation(-dir), Vector3.one * fh, Color.white * tint); }
                }
                if (ch != 'S')
                {
                    Tiles(surf, p, rng, rng.NextDouble() < 0.12 ? "lab_floor2" : "lab_floor", Color.white * (1.45f * tint), false);
                    var cy = Vector3.up * WALL_H;
                    Tiles(surf, p + cy, rng, "lab_top", new Color(0.62f, 0.56f, 0.6f), true);
                    bool ew = !Open(r, c - 1) && !Open(r, c + 1), ns = !Open(r - 1, c) && !Open(r + 1, c); if ((ew || ns) && (r + c) % 2 == 0) Arch(surf, p, ew ? Vector3.right : Vector3.forward); else if (!ew && !ns && ar.NextDouble() < 0.16) { var cp = p + new Vector3(A(-1.2f, 1.2f), WALL_H, A(-1.2f, 1.2f)); float cl = A(0.5f, 1.2f); bool cage = ar.NextDouble() < 0.45; var cm = new MB(); Chain(cm, Vector3.zero, cl, cage); var co = Gfx.MeshObj(t, cm, "Chain"); co.transform.position = cp; var sg = co.AddComponent<Swing>(); sg.len = cl + (cage ? 1 : 0); sg.wind = 0.35f; }
                    if ((r + c) % 3 == 0 && !ew && !ns) surf.Part("ext", "lab_beam", p + new Vector3(0, WALL_H - 0.42f, 0), Quaternion.identity, Vector3.one, new Color(1.3f, 1.15f, 1.05f));
                }
                else Stairs(r, c, p, surf, floorM, ceilM);
                // süsler
                if (ch == '.' && rng.NextDouble() < 0.25)
                {
                    var deco = new[] { "graveyard/debris", "graveyard/bones", "graveyard/candle-multiple", "graveyard/urn-round", "graveyard/coffin-old", "graveyard/skulls" }[rng.Next(6)];
                    var g = Gfx.ModelPivoted(deco, t, deco.Contains("coffin") ? 0.45f : deco.Contains("candle") ? 0.35f : 0.5f, new Vector3(0.5f, 0, 0.5f));
                    g.position = p + new Vector3(R(-1.4f, 1.4f), 0, R(-1.4f, 1.4f));
                    g.rotation = Quaternion.Euler(0, R(0, 360), 0); if (deco.Contains("urn")) PhysProp.Make(g.gameObject, "urn-round");
                    if (deco.Contains("candle")) { var l = Gfx.PointLight(g, new Vector3(0, 0.6f, 0), new Color(1, 0.7f, 0.4f), 0.8f, 4); lights.Add((l, 0.8f, R(0, 10))); }
                }
                switch (ch)
                {
                    case 'P': spawn = p; break;
                    case 'H': heartPos = p; break;
                    case 't': Torch(r, c, p); break;
                    case '.': if (r > 3 && r < 17 && (r + c) % 2 == 1 && (r * 3 + c * 5) % 4 == 0 && System.Array.Exists(dd, q => !Open(r + q[0], c + q[1]))) Torch(r, c, p); break;
                    case 'x': Crystal(p); break;
                }
            }
        foreach (var m in wallB.Values) Gfx.MeshObj(t, m, "Walls"); foreach (var m in colB.Values) { var cg = Gfx.MeshObj(t, m, "WallCol", true); Destroy(cg.GetComponent<MeshRenderer>()); }
        foreach (var m in surfB.Values) Gfx.MeshObj(t, m, "Surfaces");
        foreach (var (pr, pc) in new[] { (19, 6), (19, 12), (22, 6), (22, 12) })
        {
            var col = Gfx.ModelPivoted("graveyard/dw_column", t, WALL_H, new Vector3(0.5f, 0, 0.5f)); col.position = CellPos(pr, pc);
            var cb = col.gameObject.AddComponent<BoxCollider>(); cb.size = new Vector3(1, WALL_H, 1); cb.center = Vector3.up * WALL_H / 2;
        }
        foreach (var (tr, tc) in new[] { (18, 7), (18, 12), (23, 7), (23, 12) }) if (Open(tr, tc)) Torch(tr, tc, CellPos(tr, tc));
        // tavan yarıklarından inen soluk mor hüzmeler
        foreach (var (sr, sc, dx) in new[] { (19, 7, 1.6f), (21, 11, -1.8f), (12, 10, 1.4f), (9, 5, -1.2f), (16, 4, 1.5f) }) if (Open(sr, sc)) { var sp = CellPos(sr, sc); HaloFx.Shaft(transform, sp + Vector3.up * (WALL_H - 0.05f), sp + new Vector3(dx, 0.05f, 1.2f), 0.6f, 1.5f, sr > 17 ? new Color(0.11f, 0.05f, 0.15f) : new Color(0.1f, 0.085f, 0.12f)); }
        Heart();
        Daylight();
        Populate();
    }

    void Stairs(int r, int c, Vector3 p, MB mb, Material floorM, Material ceilM)
    {
        float h0 = r + 1 < 3 ? StairH(r + 1) : 0, h1 = StairH(r);
        // indirilen basamak: hücre başına 2 x 2 parça, her biri dört basamak; yüksek ucu +Z
        for (int k = 0; k < 2; k++) foreach (int sd in new[] { -1, 1 }) mb.Part("ext", "lab_stair", new Vector3(p.x + sd * CELL * 0.25f, Mathf.Lerp(h0, h1, k * 0.5f) - 0.01f, p.z + (k - 0.5f) * CELL * 0.5f), Quaternion.Euler(0, 180, 0), new Vector3(CELL * 0.25f, (h1 - h0) * 0.5f + 0.01f, CELL * 0.5f), Color.white * 1.5f);
        var ramp = new GameObject("Ramp"); ramp.transform.SetParent(transform, false);
        var bc = ramp.AddComponent<BoxCollider>();
        float len = Mathf.Sqrt(CELL * CELL + (h1 - h0) * (h1 - h0));
        bc.size = new Vector3(CELL, 0.3f, len + 0.1f);
        ramp.transform.position = new Vector3(p.x, (h0 + h1) * 0.5f - 0.15f, p.z);
        ramp.transform.rotation = Quaternion.Euler(-Mathf.Atan2(h1 - h0, CELL) * Mathf.Rad2Deg, 0, 0);
        Tiles(mb, p + Vector3.up * (h1 + WALL_H), rng, "lab_top", new Color(0.62f, 0.56f, 0.6f), true);
    }

    void Torch(int r, int c, Vector3 p)
    {
        Vector3 off = Vector3.zero;
        int[][] dd = { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { 0, 1 } };
        foreach (var d in dd) if (!Open(r + d[0], c + d[1])) { off = new Vector3(d[1], 0, -d[0]) * (CELL * 0.5f - 0.4f); break; }
        var bd = off == Vector3.zero ? Vector3.forward : off.normalized; var basket = Ext.Make("torch_stand", transform, p + off, Quaternion.LookRotation(bd).eulerAngles.y + 90, 1.72f); Gfx.NoShadows(basket);
        var l = Gfx.PointLight(transform, p + off * 0.78f + Vector3.up * 2.05f, new Color(1, 0.56f, 0.26f), 5.2f, 15, true);
        FlameFx.Make(transform, p + off + Vector3.up * 1.65f, 0.75f);
        lights.Add((l, 5f, R(0, 10)));
        Sfx.Loop3D(basket, "fire", 10);
    }

    void Crystal(Vector3 p)
    {
        var n = new GameObject("Crystal").transform; n.SetParent(transform, false);
        n.position = p + new Vector3(R(-1, 1), 0, R(-1, 1));
        for (int i = 0; i < 3; i++) { float a = R(0, 6.28f), rr = i == 0 ? 0 : R(0.5f, 0.9f); Ext.Make("crystal_pink", n, new Vector3(Mathf.Cos(a) * rr, -0.06f, Mathf.Sin(a) * rr), R(0, 360), i == 0 ? R(1.3f, 1.8f) : R(0.6f, 1f), new Color(1.5f, 1f, 1.9f), 0.8f); }
        var l = Gfx.PointLight(n, Vector3.up, new Color(0.62f, 0.25f, 1f), 2.8f, 9.5f, false, 1.5f);
        lights.Add((l, 2.8f, R(0, 10)));
    }

    void Daylight()
    {
        var top = CellPos(0, 9) + new Vector3(CELL * 0.5f, StairH(0), CELL * 0.5f);
        Gfx.PointLight(transform, top + new Vector3(0, 3, -1), new Color(1, 0.9f, 0.7f), 8, 20, false, 0);
        for (int i = 0; i < 3; i++) HaloFx.Shaft(transform, top + new Vector3(-2.4f + i * 2.4f, 6.5f, 0), CellPos(3, 8 + i) + new Vector3(0, 0.1f, 1 - i), 1.1f, 1.9f, new Color(0.3f, 0.235f, 0.14f));
        Outside(top);
        Prop.Make(transform, top + new Vector3(0, 1, 7.5f), new Vector3(16, 6, 2.5f), "trigger", "", () => OnExit?.Invoke());
        Prop.Make(transform, CellPos(3, 10), new Vector3(CELL * 3, 4, 1), "trigger", "", () => Main.I.story.NearExit());
    }

    // merdivenin sonu: duvar yerine güneşli bir kaya sahanlığı, ağaçlar ve uzak dağlar
    void Outside(Vector3 top)
    {
        var o = new GameObject("Outside").transform; o.SetParent(transform, false); o.position = top; var r = new System.Random(5); float Q(float a, float b) => a + (float)r.NextDouble() * (b - a);
        GameObject E(string n, float x, float y, float z, float yaw, float h, Color? c = null, float e = 0.35f) { var g = Ext.Make(n, o, new Vector3(x, y, z), yaw, h, c, e); Gfx.NoShadows(g); return g; }
        var sky = new GameObject("Sky"); sky.transform.SetParent(o, false); sky.transform.localPosition = new Vector3(0, 40, 190); sky.transform.localScale = new Vector3(620, 190, 1); var st = new Texture2D(1, 32, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 32; i++) st.SetPixel(0, i, Color.Lerp(new Color(0.8f, 0.74f, 0.66f), new Color(0.34f, 0.38f, 0.45f), Mathf.SmoothStep(0, 1, (i - 8) / 12f))); st.Apply();
        sky.AddComponent<MeshFilter>().sharedMesh = HaloFx.Quad(); var sm = new Material(Gfx.MatTex(st, Color.white, 0, false, 0, true)); sm.SetFloat("_NoFog", 1); var sr = sky.AddComponent<MeshRenderer>(); sr.sharedMaterial = sm; sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var gm = new Material(Gfx.MatTex(Gfx.Tex("P/grass"), new Color(0.95f, 0.92f, 0.78f), 0, false, 0, true)); gm.SetFloat("_NoFog", 1); var mb = new MB(gm) { texel = 2 }; for (int z = 0; z < 12; z++) for (int x = -8; x < 8; x++) { float H(int a, int b) => b == 0 ? 0 : -0.04f * b * b * 0.35f + Mathf.PerlinNoise(a * 0.7f + 9, b * 0.6f) * 0.5f * Mathf.Clamp01(Mathf.Abs(a) * 0.4f - 0.6f); float s = 3; mb.Quad(new Vector3(x * s, H(x, z), z * s), new Vector3((x + 1) * s, H(x + 1, z), z * s), new Vector3((x + 1) * s, H(x + 1, z + 1), (z + 1) * s), new Vector3(x * s, H(x, z + 1), (z + 1) * s), Color.white, gm); } Gfx.MeshObj(o, mb, "Ledge", true).transform.localPosition = Vector3.zero;
        foreach (int sd in new[] { -1, 1 }) for (int i = 0; i < 9; i++) { var w = Gfx.ModelPivoted("nature/" + World.ROCKS[i % 4], o, Q(1.1f, 2.3f), new Vector3(0.5f, 0, 0.5f)); w.localPosition = new Vector3(sd * (5.6f + i * 0.5f + Q(0, 1.4f)), -0.3f, 1.2f + i * 1.7f); w.localRotation = Quaternion.Euler(0, Q(0, 360), 0); }
        for (int i = 0; i < 6; i++) E("mtn" + i, -170 + i * 68, -14, 120 + Q(0, 30), Q(0, 360), Q(26, 40), new Color(0.55f, 0.62f, 0.75f), 0.5f);
        Trees.Ensure(); var tm = new MB(); int ti = 0; foreach (var (x, z, h) in new[] { (-10f, 14f, 11f), (10.5f, 16f, 12f), (-16f, 21f, 13f), (16f, 24f, 11f), (6f, 33f, 12f), (-5f, 36f, 13f), (-24f, 30f, 14f), (24f, 34f, 13f) }) tm.Tree(Trees.all[ti++ % 3 == 2 ? 3 : 0], new Vector3(x, -2.4f, z), x, h, new Color(1.25f, 1.25f, 1.1f)); Gfx.NoShadows(Gfx.MeshObj(o, tm, "Trees"));
        var sun = new GameObject("DaySun"); sun.transform.SetParent(o, false); for (int i = 0; i < 3; i++) Gfx.PointLight(o, new Vector3(-7 + i * 7, 9, 6 + i), new Color(1, 0.93f, 0.8f), 12, 26, false, 0); HaloFx.Make(o, new Vector3(9, 19, 46), new Color(1, 0.9f, 0.7f), 34, 0.55f);
    }

    void Populate()
    {
        for (int r = 0; r < MAP.Length; r++)
            for (int c = 0; c < MAP[0].Length; c++)
            {
                var p = CellPos(r, c) + new Vector3(R(-0.8f, 0.8f), 0.1f, R(-0.8f, 0.8f));
                switch (MAP[r][c])
                {
                    case 'r': Enemy.Spawn("rat", p, transform, 0.85f); break;
                    case 's': Enemy.Spawn("skeleton", p, transform, 0.85f); break;
                    case 'c': Enemy.Spawn("crawler", p, transform, 0.85f); break;
                    case 'k': Prop.Chest(transform, CellPos(r, c), 180, new List<InvEntry> { new() { id = "potion_heal", n = 2 }, new() { id = "abyss_shard", n = 1 }, new() { id = "potion_stam", n = 1 } }, 34, "Eski Sandık").AutoLock(1); break;
                    case 'p': Prop.Pickup(transform, p, "potion_heal"); break;
                    case 'n': Prop.Pickup(transform, p, "note_dead"); break;
                    case 'g': GearPile(CellPos(r, c)); break;
                }
            }
    }

    void GearPile(Vector3 p)
    {
        var items = new List<InvEntry>();
        foreach (var id in Data.CLASSES[Game.cls].items) items.Add(new InvEntry { id = id, n = 1 });
        var pr = Prop.Make(transform, p + new Vector3(0.5f, 0, -0.6f), new Vector3(1.4f, 0.8f, 1.2f), "chest");
        pr.Loot.AddRange(items);
        typeof(Prop).GetField("lootName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(pr, "Dağılmış Eşyaların");
        pr.gear = true;
        var w = Gfx.ModelPivoted("mini/weapon-sword", pr.transform, 0.85f, new Vector3(0.5f, 0.5f, 0.5f));
        w.localRotation = Quaternion.Euler(90, 0, 40); w.localPosition = new Vector3(0, 0.05f, 0);
        Ext.Make("sack_2", pr.transform, new Vector3(-0.3f, 0, -0.2f), 30, 0.4f, null, 0, "tavern");
        var sh = Gfx.ModelPivoted("mini/shield-round", pr.transform, 0.45f, new Vector3(0.5f, 0.5f, 0.5f));
        sh.localRotation = Quaternion.Euler(80, 0, 0); sh.localPosition = new Vector3(0.35f, 0.05f, 0.25f);
    }

    // bölgenin baskın rengi: Kalp odası kan kırmızısı-mor, dehlizler koyu turuncu, merdiven altı soluk altın
    static readonly (Color amb, Color fog, Color mote)[] ZONE = {
        (new Color(0.25f, 0.2f, 0.19f), new Color(0.012f, 0.0065f, 0.003f), new Color(1f, 0.75f, 0.4f)),     // Unutulmuş Mahzenler
        (new Color(0.23f, 0.135f, 0.125f), new Color(0.01f, 0.003f, 0.0012f), new Color(1f, 0.5f, 0.16f)),      // Kül Ocakları
        (new Color(0.27f, 0.085f, 0.15f), new Color(0.011f, 0.0012f, 0.004f), new Color(1f, 0.22f, 0.3f)) };
    float zone = 2;
    void Update()
    {
        float t = Time.time; Mood.dark = 1; RayLight.wet = 0.85f; RayLight.puddle = 0.5f; RayLight.inside = true; Mood.motes = 0.8f; Mood.mist = 0.5f; Shader.SetGlobalVector("_MA_SunGlow", Vector4.zero);
        if (PlayerController.I)
        {
            float row = -PlayerController.I.transform.position.z / CELL; zone = Mathf.Lerp(zone, row > 17.4f ? 2 : row < 7 ? 0 : 1, Time.deltaTime * 0.9f); int zi = Mathf.Clamp((int)zone, 0, 1); float zf = zone - zi;
            var am = Color.Lerp(ZONE[zi].amb, ZONE[zi + 1].amb, zf); var fg = Color.Lerp(ZONE[zi].fog, ZONE[zi + 1].fog, zf); Mood.mote = Color.Lerp(ZONE[zi].mote, ZONE[zi + 1].mote, zf);
            Shader.SetGlobalColor("_MA_Ambient", am * 1.1f); Shader.SetGlobalColor("_MA_Ground", am * 0.1f); Shader.SetGlobalVector("_MA_Water", Vector4.zero); float up = Mathf.Clamp01((2.6f - row) / 2.6f); am = Color.Lerp(am, new Color(0.42f, 0.42f, 0.42f), up); fg = Color.Lerp(fg, new Color(0.75f, 0.68f, 0.56f), up * 0.8f); Shader.SetGlobalColor("_MA_Ambient", am * 1.1f); RenderSettings.ambientLight = am; RenderSettings.fogColor = fg; Mood.mistCol = am * 0.75f; RenderSettings.fogDensity = Mathf.Lerp(0.045f, 0.012f, up); if (Camera.main) Camera.main.backgroundColor = fg;
        }
        foreach (var (l, e, off) in lights) if (l) l.intensity = e * (0.85f + 0.15f * Mathf.Sin(t * 9 + off) * Mathf.Sin(t * 3.7f + off * 2));
        if (!heartCore) return;
        float beat = teaserBeat >= 0 ? teaserBeat : Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 0.9f)), 12); HeartBeat(beat); heartLight.intensity = teaserBeat >= 0 ? teaserBeat * 4.2f : 1.5f + beat * 2.8f;
    }
}
