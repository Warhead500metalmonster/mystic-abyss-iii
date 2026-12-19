using System.Collections.Generic;
using UnityEngine;

// Uçurumun son katı: Uçurumun Kalbi'nin cesedinin yanından yüzeye çıkış.
public class Dungeon : MonoBehaviour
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
        var wallM = Gfx.DM("wall_brick_stone_center", new Color(0.92f, 0.86f, 0.86f)); var wallM2 = Gfx.DM("wall_stone_depth", new Color(0.92f, 0.86f, 0.86f)); var bannerM = Gfx.DM("wall_brick_stone_center_banner", new Color(0.92f, 0.86f, 0.86f));
        var floorM = Gfx.DM("floor_stone_pattern", new Color(0.82f, 0.76f, 0.74f)); var grateM = Gfx.DM("floor_stone_grate", new Color(0.82f, 0.76f, 0.74f));
        var ceilM = Gfx.DM("wall_rock", new Color(1.5f, 1.4f, 1.45f));
        var beamM = Gfx.DM("wood", Color.white);
        int rows = MAP.Length, cols = MAP[0].Length;
        var t = transform;
        // zemin çarpışması
        var floor = new GameObject("FloorCollider"); floor.transform.SetParent(t, false);
        var fbc = floor.AddComponent<BoxCollider>();
        fbc.size = new Vector3(cols * CELL, 1, rows * CELL);
        fbc.center = new Vector3(cols * CELL * 0.5f, -0.5f, -rows * CELL * 0.5f);
        // nesne başına en çok 8 ışık düşer: geometri 3x3 hücrelik bloklara bölünür
        var wallB = new Dictionary<int, MB>(); var surfB = new Dictionary<int, MB>();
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
                    if (Open(r + dd[k][0], c + dd[k][1])) continue;
                    var dir = dirs[k];
                    var right = Vector3.Cross(Vector3.up, dir) * H2;
                    var b0 = p + dir * H2 + Vector3.up * (baseY - 0.3f);
                    walls.Grid(b0 - right, b0 + right, b0 + right + Vector3.up * (top + 0.6f), b0 - right + Vector3.up * (top + 0.6f), 4, Mathf.CeilToInt(top / 1.2f), new Color(tint, tint, tint), rng.NextDouble() < 0.18 ? wallM2 : wallM);
                    if (rng.NextDouble() < 0.1) { var bc0 = p + dir * (H2 - 0.04f); var br = right / H2 * 0.9f; walls.QuadUV(bc0 - br + Vector3.up * 1.1f, bc0 + br + Vector3.up * 1.1f, bc0 + br + Vector3.up * 4.4f, bc0 - br + Vector3.up * 4.4f, new Color(tint, tint, tint), bannerM, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); }
                }
                if (ch != 'S')
                {
                    surf.Grid(p + new Vector3(-H2, 0, -H2), p + new Vector3(H2, 0, -H2), p + new Vector3(H2, 0, H2), p + new Vector3(-H2, 0, H2), 4, 4, new Color(tint, tint, tint), ch == '.' && rng.NextDouble() < 0.05 ? grateM : floorM);
                    var cy = Vector3.up * WALL_H;
                    surf.Grid(p + cy + new Vector3(-H2, 0, -H2), p + cy + new Vector3(-H2, 0, H2), p + cy + new Vector3(H2, 0, H2), p + cy + new Vector3(H2, 0, -H2), 3, 3, new Color(0.6f, 0.55f, 0.6f), ceilM);
                    if ((r + c) % 3 == 0) surf.Box(p + new Vector3(0, WALL_H - 0.2f, 0), new Vector3(CELL, 0.4f, 0.4f), new Color(0.7f, 0.6f, 0.55f), beamM);
                }
                else Stairs(r, c, p, surf, floorM, ceilM);
                // süsler
                if (ch == '.' && rng.NextDouble() < 0.25)
                {
                    var deco = new[] { "graveyard/debris", "graveyard/gravestone-broken", "graveyard/candle-multiple", "graveyard/urn-round", "graveyard/coffin-old" }[rng.Next(5)];
                    var g = Gfx.ModelPivoted(deco, t, deco.Contains("coffin") ? 0.6f : deco.Contains("candle") ? 0.35f : 0.5f, new Vector3(0.5f, 0, 0.5f));
                    g.position = p + new Vector3(R(-1.4f, 1.4f), 0, R(-1.4f, 1.4f));
                    g.rotation = Quaternion.Euler(0, R(0, 360), 0); if (deco.Contains("urn")) PhysProp.Make(g.gameObject, "urn-round");
                    if (deco.Contains("candle")) { var l = Gfx.PointLight(g, new Vector3(0, 0.6f, 0), new Color(1, 0.7f, 0.4f), 0.8f, 4); lights.Add((l, 0.8f, R(0, 10))); }
                }
                switch (ch)
                {
                    case 'P': spawn = p; break;
                    case 'H': heartPos = p; break;
                    case 't': Torch(r, c, p); break;
                    case 'x': Crystal(p); break;
                }
            }
        foreach (var m in wallB.Values) Gfx.MeshObj(t, m, "Walls", true);
        foreach (var m in surfB.Values) Gfx.MeshObj(t, m, "Surfaces");
        foreach (var (pr, pc) in new[] { (19, 6), (19, 12), (22, 6), (22, 12) })
        {
            var col = Gfx.ModelPivoted("graveyard/column-large", t, WALL_H, new Vector3(0.5f, 0, 0.5f)); col.position = CellPos(pr, pc);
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
        int steps = 8;
        for (int i = 0; i < steps; i++)
        {
            float hh = Mathf.Lerp(h0, h1, (i + 1f) / steps);
            float z = p.z - CELL * 0.5f + (i + 0.5f) * CELL / steps;
            mb.Box(new Vector3(p.x, hh * 0.5f - 0.1f, z), new Vector3(CELL, hh + 0.2f, CELL / steps), Color.white, floorM);
        }
        var ramp = new GameObject("Ramp"); ramp.transform.SetParent(transform, false);
        var bc = ramp.AddComponent<BoxCollider>();
        float len = Mathf.Sqrt(CELL * CELL + (h1 - h0) * (h1 - h0));
        bc.size = new Vector3(CELL, 0.3f, len + 0.1f);
        ramp.transform.position = new Vector3(p.x, (h0 + h1) * 0.5f - 0.15f, p.z);
        ramp.transform.rotation = Quaternion.Euler(-Mathf.Atan2(h1 - h0, CELL) * Mathf.Rad2Deg, 0, 0);
        mb.Box(p + new Vector3(0, h1 + WALL_H + 0.25f, 0), new Vector3(CELL, 0.5f, CELL), new Color(0.6f, 0.55f, 0.6f), ceilM);
    }

    void Torch(int r, int c, Vector3 p)
    {
        Vector3 off = Vector3.zero;
        int[][] dd = { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { 0, 1 } };
        foreach (var d in dd) if (!Open(r + d[0], c + d[1])) { off = new Vector3(d[1], 0, -d[0]) * (CELL * 0.5f - 0.4f); break; }
        Gfx.Box(transform, new Vector3(0.25f, 1.3f, 0.25f), p + off + Vector3.up * 0.65f, new Color(0.25f, 0.22f, 0.26f));
        var basket = Gfx.ModelPivoted("graveyard/fire-basket", transform, 0.3f, new Vector3(0.5f, 0, 0.5f));
        basket.position = p + off + Vector3.up * 1.3f;
        var l = Gfx.PointLight(transform, p + off * 0.8f + Vector3.up * 1.9f, new Color(1, 0.5f, 0.2f), 3.4f, 12, true);
        FlameFx.Make(transform, p + off + Vector3.up * 1.55f, 0.75f);
        lights.Add((l, 3.2f, R(0, 10)));
        Sfx.Loop3D(basket.gameObject, "fire", 10);
    }

    void Crystal(Vector3 p)
    {
        var n = new GameObject("Crystal").transform; n.SetParent(transform, false);
        n.position = p + new Vector3(R(-1, 1), 0, R(-1, 1));
        for (int i = 0; i < 4; i++)
        {
            float h = R(0.6f, 1.8f);
            var m = Gfx.Box(n, new Vector3(0.22f, h, 0.22f), new Vector3(R(-0.4f, 0.4f), h * 0.45f, R(-0.4f, 0.4f)), new Color(0.5f, 0.26f, 0.8f), new Vector3(R(-23, 23), R(0, 180), R(-23, 23)), 0.7f);
            m.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var l = Gfx.PointLight(n, Vector3.up, new Color(0.62f, 0.25f, 1f), 2.8f, 9.5f, false, 1.5f);
        lights.Add((l, 2.8f, R(0, 10)));
    }

    void Heart()
    {
        var h = new GameObject("Heart").transform; h.SetParent(transform, false);
        h.position = heartPos + new Vector3(0, 0, 1f);
        var flesh = new Color(0.5f, 0.13f, 0.3f);
        var hr = new System.Random(30);
        float HR(float a, float b) => a + (float)hr.NextDouble() * (b - a);
        for (int i = 0; i < 18; i++)
        {
            float a = HR(0, Mathf.PI * 2), rr = HR(0, 2.2f);
            var rock = Gfx.ModelPivoted("nature/rock_largeA", h, HR(0.9f, 2.0f), new Vector3(0.5f, 0.5f, 0.5f));
            rock.localPosition = new Vector3(Mathf.Cos(a) * rr, HR(0.3f, 2.4f) * (1 - rr / 3.5f), Mathf.Sin(a) * rr);
            rock.localRotation = Quaternion.Euler(HR(0, 360), HR(0, 360), HR(0, 360));
            foreach (var rd in rock.GetComponentsInChildren<Renderer>()) rd.sharedMaterial = Gfx.DM("flesh", Color.white * HR(1.1f, 1.7f));
        }
        for (int i = 0; i < 9; i++)
        {
            float a2 = Mathf.PI * 2 * i / 9 + HR(-0.2f, 0.2f), len = HR(4, 8);
            for (int k = 0; k < 6; k++)
            {
                float f = k / 6f, ang = a2 + f * 0.6f;
                Gfx.Box(h, new Vector3(0.5f * (1 - f) + 0.12f, 0.3f * (1 - f) + 0.08f, 1.4f),
                    new Vector3(Mathf.Cos(ang) * (2 + f * len), 0.15f * (1 - f) + 0.05f, Mathf.Sin(ang) * (2 + f * len)),
                    Gfx.DM("flesh", new Color(0.95f, 0.8f, 1f)), new Vector3(0, -ang * Mathf.Rad2Deg + 90, 0));
            }
        }
        heartCore = Gfx.Sphere(h, 0.55f, new Vector3(0.3f, 1.2f, -1.35f), new Color(0.6f, 0.18f, 0.6f), 0.8f).transform;
        Sfx.Loop3D(h.gameObject, "heart", 22);
        heartLight = Gfx.PointLight(h, new Vector3(0.3f, 2.2f, -3f), new Color(1f, 0.07f, 0.14f), 2, 15, false, 1.5f);
        var col = new GameObject("HeartCollider"); col.transform.SetParent(h, false);
        var sc = col.AddComponent<SphereCollider>(); sc.radius = 2.4f; sc.center = new Vector3(0, 0.8f, 0);
        var pr = Prop.Make(h, h.position + new Vector3(0, 0, -2.6f), new Vector3(5, 3, 1.5f), "use", "[E] İncele: Uçurumun Kalbi", () => Main.I.story.ExamineHeart());
        pr.once = false;
    }

    void Daylight()
    {
        var top = CellPos(0, 9) + new Vector3(CELL * 0.5f, StairH(0), CELL * 0.5f);
        Gfx.PointLight(transform, top + new Vector3(0, 3, -1), new Color(1, 0.9f, 0.7f), 8, 20, false, 0);
        for (int i = 0; i < 3; i++) HaloFx.Shaft(transform, top + new Vector3(-2.4f + i * 2.4f, 6.5f, 0), CellPos(3, 8 + i) + new Vector3(0, 0.1f, 1 - i), 1.1f, 1.9f, new Color(0.3f, 0.235f, 0.14f));
        var glow = Gfx.Box(transform, new Vector3(CELL * 2, WALL_H + 3, 0.2f), top + new Vector3(0, (WALL_H + 3) * 0.5f, 0.4f), Gfx.MatTex(null, new Color(1, 0.95f, 0.8f), 0, false, 0, true));
        glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Prop.Make(transform, top + new Vector3(0, 0, -1.5f), new Vector3(CELL * 2, 4, 1.5f), "trigger", "", () => OnExit?.Invoke());
        Prop.Make(transform, CellPos(3, 10), new Vector3(CELL * 3, 4, 1), "trigger", "", () => Main.I.story.NearExit());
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
                    case 'k': Prop.Chest(transform, CellPos(r, c), 180, new List<InvEntry> { new() { id = "potion_heal", n = 2 }, new() { id = "abyss_shard", n = 1 }, new() { id = "potion_stam", n = 1 } }, 34, "Eski Sandık"); break;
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
        Gfx.Box(pr.transform, new Vector3(0.6f, 0.12f, 0.45f), new Vector3(-0.3f, 0.06f, -0.2f), new Color(0.42f, 0.29f, 0.17f), new Vector3(0, 30, 0));
        var sh = Gfx.ModelPivoted("mini/shield-round", pr.transform, 0.45f, new Vector3(0.5f, 0.5f, 0.5f));
        sh.localRotation = Quaternion.Euler(80, 0, 0); sh.localPosition = new Vector3(0.35f, 0.05f, 0.25f);
    }

    // bölgenin baskın rengi: Kalp odası kan kırmızısı-mor, dehlizler koyu turuncu, merdiven altı soluk altın
    static readonly (Color amb, Color fog, Color mote)[] ZONE = {
        (new Color(0.26f, 0.16f, 0.112f), new Color(0.012f, 0.0065f, 0.003f), new Color(1f, 0.75f, 0.4f)),     // Unutulmuş Mahzenler
        (new Color(0.235f, 0.088f, 0.048f), new Color(0.01f, 0.003f, 0.0012f), new Color(1f, 0.5f, 0.16f)),      // Kül Ocakları
        (new Color(0.27f, 0.034f, 0.062f), new Color(0.011f, 0.0012f, 0.004f), new Color(1f, 0.22f, 0.3f)) };
    float zone = 2;
    void Update()
    {
        float t = Time.time; Mood.dark = 1; Mood.motes = 0.8f; Mood.mist = 0.5f; Shader.SetGlobalVector("_MA_SunGlow", Vector4.zero);
        if (PlayerController.I)
        {
            float row = -PlayerController.I.transform.position.z / CELL; zone = Mathf.Lerp(zone, row > 17.4f ? 2 : row < 7 ? 0 : 1, Time.deltaTime * 0.9f); int zi = Mathf.Clamp((int)zone, 0, 1); float zf = zone - zi;
            var am = Color.Lerp(ZONE[zi].amb, ZONE[zi + 1].amb, zf); var fg = Color.Lerp(ZONE[zi].fog, ZONE[zi + 1].fog, zf); Mood.mote = Color.Lerp(ZONE[zi].mote, ZONE[zi + 1].mote, zf);
            Shader.SetGlobalColor("_MA_Ambient", am); RenderSettings.ambientLight = am; RenderSettings.fogColor = fg; Mood.mistCol = am * 0.75f; RenderSettings.fogDensity = 0.062f; if (Camera.main) Camera.main.backgroundColor = fg;
        }
        foreach (var (l, e, off) in lights) if (l) l.intensity = e * (0.85f + 0.15f * Mathf.Sin(t * 9 + off) * Mathf.Sin(t * 3.7f + off * 2));
        if (heartCore && teaserBeat >= 0) { heartCore.localScale = Vector3.one * (1.05f + teaserBeat * 0.3f); heartLight.intensity = teaserBeat * 4.2f; heartCore.gameObject.SetActive(false); heartLight.transform.localPosition = new Vector3(0.2f, 1.2f, -1.9f); }
        else if (heartCore)
        {
            float beat = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 0.9f)), 12);
            heartCore.localScale = Vector3.one * 1.1f * (1 + beat * 0.15f);
            heartLight.intensity = 1.1f + beat * 2.4f;
        }
    }
}
