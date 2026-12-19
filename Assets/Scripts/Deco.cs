using UnityEngine;

// Eski Kenney model adlarının MA2 / Daggerfall tarzı karşılıkları: kutulardan, pikselli dokularla, tek mesh.
// Gfx.ModelPivoted(ad, ebeveyn, yükseklik, çapa) eski API'yi korur.
public static partial class Gfx
{
    public static Material DM(string tex, Color tint) => MatTex(Tex(tex), tint, 0, true);

    public static Transform ModelPivoted(string path, Transform parent, float height, Vector3 anchor)
    {
        var g = Deco.Build(path);
        var b = RenderBounds(g);
        float s = height / Mathf.Max(0.01f, b.size.y);
        var pivot = new GameObject(path).transform;
        g.transform.SetParent(pivot, false);
        g.transform.localScale = Vector3.one * s;
        g.transform.localPosition = -(b.min + Vector3.Scale(b.size, anchor)) * s;
        pivot.SetParent(parent, false);
        return pivot;
    }
}

public static class Deco
{
    static Material M(string t, float r = 1, float g = 1, float b = 1) => Gfx.DM(t, new Color(r, g, b));

    static readonly System.Collections.Generic.Dictionary<string, GameObject> cache = new();
    static Transform store;

    // aynı eşya bir kez üretilir, sonra aynı mesh'lerle kopyalanır
    public static GameObject Build(string path)
    {
        if (!store) { cache.Clear(); store = new GameObject("DecoCache").transform; store.gameObject.SetActive(false); }
        if (!cache.TryGetValue(path, out var src) || !src)
        {
            src = BuildNew(path); src.transform.SetParent(store, false); cache[path] = src;
        }
        var g = Object.Instantiate(src); g.name = src.name; g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
        return g;
    }

    static readonly System.Collections.Generic.Dictionary<string, (string rig, string part, float rot)> PACK = new() {
        { "barrel", ("tavern", "barrel", 0) }, { "box-large", ("props", "crate", 0) }, { "chest", ("props", "chest_1", 0) }, { "cart", ("props", "cart", 0) }, { "log", ("props", "wooden_log", 0) },
        { "stall-bench", ("tavern", "table_wood", 0) }, { "fountain-square", ("build", "well", 0) }, { "candle-multiple", ("tavern", "candle_plate", 0) },
    };

    static GameObject BuildNew(string path)
    {
        string n = path.Contains("/") ? path.Substring(path.LastIndexOf('/') + 1) : path;
        switch (n)
        {
            case "weapon-sword": return Gfx.Weapon("sword");
            case "weapon-sword-glow": return Gfx.Weapon("sword", true);
            case "weapon-dagger": return Gfx.Weapon("dagger");
            case "weapon-bow": return Gfx.Weapon("bow");
            case "weapon-spear": return Gfx.Weapon("staff");
            case "tool-hammer": return Gfx.Weapon("mace");
            case "tool-axe": return Gfx.Weapon("axe");
            case "shield-round": return Gfx.Weapon("shield");
        }
        if (PACK.TryGetValue(n, out var pk)) { var w = new GameObject(n); var pg = RigData.Static(pk.rig, pk.part).transform; pg.SetParent(w.transform, false); pg.localRotation = Quaternion.Euler(0, pk.rot, 0); return w; }
        if (n.StartsWith("pk:")) { var q = n.Substring(3).Split(':'); return RigData.Static(q[0], q[1]); }
        var mb = new MB();
        mb.texel = 1.5f;
        var rng = new System.Random(n.GetHashCode());
        var white = Color.white;
        if (n.StartsWith("tower-")) mb.texel = 0.42f; else if (n.StartsWith("stone-wall")) mb.texel = 0.8f;
        var wood = M("planks"); var stone = M("stone_wall"); var rock = M("wall_rock", 1.0f, 0.97f, 0.94f);
        var plain = Gfx.Mat(Color.white, 0, true);
        Color iron = new(0.3f, 0.3f, 0.33f);
        GameObject extra = null; // ışıyan parçalar ayrı malzemeyle
        void Glow(Vector3 p, Vector3 s, Color c, float e = 4)
        {
            extra ??= new GameObject("glow");
            Gfx.Box(extra.transform, s, p, c, default, e);
        }
        if (Deco2.Make(n, mb, rng)) { if (n == "lantern") Glow(new Vector3(0, 1.23f, 0.36f), new Vector3(0.1f, 0.15f, 0.1f), new Color(1, 0.75f, 0.35f), 3); }
        else switch (n)
        {
            case "debris":
                for (int i = 0; i < 5; i++) mb.Rock(new Vector3((float)rng.NextDouble() - 0.5f, 0.1f, (float)rng.NextDouble() - 0.5f), 0.15f + (float)rng.NextDouble() * 0.15f, white * 0.8f, rock, rng);
                break;
            case "gravestone-broken": case "gravestone-round": case "gravestone-cross":
                mb.Box(new Vector3(0, 0.05f, 0), new Vector3(0.8f, 0.1f, 0.5f), white * 0.7f, rock);
                float gh = n == "gravestone-broken" ? 0.55f : 0.9f;
                mb.Box(new Vector3(0, gh / 2 + 0.1f, 0), new Vector3(0.55f, gh, 0.14f), new Color(0.75f, 0.74f, 0.72f), stone, n == "gravestone-broken" ? Quaternion.Euler(0, 0, 8) : null);
                if (n == "gravestone-cross") mb.Box(new Vector3(0, 0.8f, 0), new Vector3(0.9f, 0.16f, 0.15f), new Color(0.75f, 0.74f, 0.72f), stone);
                break;
            case "candle-multiple":
                for (int i = 0; i < 3; i++)
                {
                    float h = 0.18f + i * 0.08f; var p = new Vector3(-0.1f + i * 0.1f, 0, (i % 2) * 0.06f);
                    mb.Box(p + Vector3.up * h / 2, new Vector3(0.05f, h, 0.05f), new Color(0.9f, 0.86f, 0.7f), plain);
                    Glow(p + Vector3.up * (h + 0.03f), new Vector3(0.03f, 0.05f, 0.03f), new Color(1, 0.75f, 0.3f), 5);
                }
                break;
            case "urn-round":
                mb.Cyl(Vector3.zero, 0.15f, 0.22f, 0.25f, new Color(0.55f, 0.4f, 0.3f), plain, 6);
                mb.Cyl(new Vector3(0, 0.25f, 0), 0.22f, 0.1f, 0.15f, new Color(0.5f, 0.36f, 0.27f), plain, 6);
                break;
            case "coffin-old":
                mb.Box(new Vector3(0, 0.25f, 0), new Vector3(0.7f, 0.5f, 1.9f), new Color(0.75f, 0.65f, 0.55f), wood);
                mb.Box(new Vector3(0.1f, 0.53f, 0.2f), new Vector3(0.74f, 0.08f, 1.9f), new Color(0.6f, 0.5f, 0.4f), wood, Quaternion.Euler(0, 12, 0));
                break;
            case "fire-basket":
                mb.Cyl(Vector3.zero, 0.15f, 0.42f, 0.3f, iron, plain, 6);
                Glow(new Vector3(0, 0.26f, 0), new Vector3(0.5f, 0.08f, 0.5f), new Color(0.9f, 0.35f, 0.08f), 1);
                break;
            case "rock_largeA": case "rock_largeB": case "rock_tallB": case "rock_tallC":
                bool tall = n.Contains("tall");
                mb.Rock(Vector3.zero, 1, white, rock, rng);
                if (tall) mb.Rock(new Vector3(0.1f, 0.9f, 0), 0.7f, white * 0.95f, rock, rng);
                mb.Rock(new Vector3(0.6f, -0.1f, 0.3f), 0.5f, white * 0.9f, rock, rng);
                break;
            case "bottle":
                mb.Cyl(Vector3.zero, 0.05f, 0.05f, 0.12f, white, plain, 6);
                mb.Box(new Vector3(0, 0.15f, 0), new Vector3(0.03f, 0.06f, 0.03f), new Color(0.6f, 0.15f, 0.15f), plain);
                break;
            case "log":
                mb.Box(Vector3.zero, new Vector3(0.25f, 0.25f, 0.8f), new Color(0.75f, 0.65f, 0.55f), wood);
                break;
            case "chest":
                mb.Box(new Vector3(0, 0.22f, 0), new Vector3(0.9f, 0.44f, 0.6f), white, wood);
                mb.Box(new Vector3(0, 0.5f, 0), new Vector3(0.92f, 0.14f, 0.62f), white * 0.85f, wood);
                foreach (var x in new[] { -0.3f, 0.3f }) mb.Box(new Vector3(x, 0.3f, 0), new Vector3(0.07f, 0.62f, 0.64f), iron, plain);
                mb.Box(new Vector3(0, 0.4f, 0.31f), new Vector3(0.1f, 0.12f, 0.03f), new Color(0.75f, 0.6f, 0.25f), plain);
                break;
            case "bedroll":
                mb.Box(new Vector3(0, 0.05f, 0), new Vector3(0.75f, 0.1f, 1.9f), new Color(0.45f, 0.3f, 0.22f), M("cloth"));
                mb.Box(new Vector3(0, 0.12f, 0.75f), new Vector3(0.7f, 0.14f, 0.35f), new Color(0.5f, 0.42f, 0.3f), M("cloth"));
                break;
            case "chimney":
                mb.Box(new Vector3(0, 0.9f, 0), new Vector3(0.6f, 1.8f, 0.6f), white * 0.8f, stone);
                break;
            case "campfire_stones":
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; mb.Rock(new Vector3(Mathf.Cos(a) * 0.5f, 0.08f, Mathf.Sin(a) * 0.5f), 0.14f, white * 0.7f, rock, rng); }
                mb.Box(new Vector3(0, 0.01f, 0), new Vector3(0.8f, 0.02f, 0.8f), new Color(0.1f, 0.08f, 0.07f), plain);
                break;
            case "campfire_logs":
                for (int i = 0; i < 4; i++) mb.Box(new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.12f, 0.8f), new Color(0.6f, 0.45f, 0.35f), wood, Quaternion.Euler(-25, i * 90 + 45, 0));
                break;
            case "signpost":
                mb.Box(new Vector3(0, 1.2f, 0), new Vector3(0.15f, 2.4f, 0.15f), white, wood);
                break;
            case "cliff_cave_rock":
                for (int i = 0; i < 9; i++)
                {
                    float a = Mathf.PI * i / 8f;
                    mb.Rock(new Vector3(Mathf.Cos(a) * 3.2f, Mathf.Sin(a) * 3.4f + 0.6f, 0), 1.6f + (float)rng.NextDouble() * 0.6f, white * 0.75f, rock, rng);
                }
                for (int i = 0; i < 5; i++) mb.Rock(new Vector3((float)rng.NextDouble() * 6 - 3, 4.5f + (float)rng.NextDouble(), -1.5f), 2f, white * 0.7f, rock, rng);
                mb.Box(new Vector3(0, 1.6f, -0.6f), new Vector3(4.5f, 3.6f, 0.4f), new Color(0.02f, 0.01f, 0.03f), plain);
                break;
            case "pillar-obelisk":
                mb.Box(new Vector3(0, 0.1f, 0), new Vector3(0.9f, 0.2f, 0.9f), white * 0.7f, stone);
                mb.Cyl(new Vector3(0, 0.2f, 0), 0.4f, 0.18f, 3f, new Color(0.35f, 0.32f, 0.38f), rock, 4);
                break;
            case "banner-red":
                mb.Box(new Vector3(0, 1.6f, 0), new Vector3(0.1f, 3.2f, 0.1f), white, wood);
                mb.Box(new Vector3(0, 3.1f, 0.4f), new Vector3(0.06f, 0.06f, 0.9f), white, wood);
                mb.Box(new Vector3(0, 2.4f, 0.45f), new Vector3(0.03f, 1.4f, 0.8f), new Color(0.6f, 0.12f, 0.1f), M("cloth"));
                mb.Box(new Vector3(0, 2.4f, 0.45f), new Vector3(0.04f, 0.5f, 0.3f), new Color(0.8f, 0.65f, 0.3f), M("cloth"));
                mb.Box(new Vector3(0, 1.72f, 0.45f), new Vector3(0.04f, 0.08f, 0.8f), new Color(0.8f, 0.65f, 0.3f), M("cloth"));
                break;
            case "fountain-round":
                mb.Cyl(Vector3.zero, 2f, 2f, 0.5f, white * 0.85f, stone, 8);
                mb.Cyl(new Vector3(0, 0.38f, 0), 1.8f, 1.8f, 0.05f, white, M("water"), 8);
                mb.Box(new Vector3(0, 0.9f, 0), new Vector3(0.4f, 1.6f, 0.4f), white * 0.85f, stone);
                mb.Cyl(new Vector3(0, 1.6f, 0), 0.6f, 0.6f, 0.15f, white * 0.85f, stone, 8);
                break;
            case "fountain-square":
                mb.Box(new Vector3(0, 0.25f, 0), new Vector3(3.6f, 0.5f, 3.6f), white * 0.85f, stone);
                mb.Box(new Vector3(0, 0.46f, 0), new Vector3(3.2f, 0.05f, 3.2f), white, M("water"));
                mb.Box(new Vector3(0, 1f, 0), new Vector3(0.5f, 1.6f, 0.5f), white * 0.85f, stone);
                break;
            case "stall-red": case "stall-green":
                {
                    var cl = n == "stall-red" ? new Color(0.65f, 0.15f, 0.12f) : new Color(0.2f, 0.45f, 0.2f);
                    foreach (var x in new[] { -1.2f, 1.2f }) foreach (var z in new[] { -0.8f, 0.8f }) mb.Box(new Vector3(x, 1.2f, z), new Vector3(0.12f, 2.4f, 0.12f), white, wood);
                    mb.Box(new Vector3(0, 0.5f, 0.6f), new Vector3(2.5f, 1f, 0.6f), white * 0.9f, wood);
                    for (int i = 0; i < 4; i++) mb.Box(new Vector3(-0.9f + i * 0.6f, 2.45f, 0), new Vector3(0.6f, 0.08f, 2f), i % 2 == 0 ? cl : new Color(0.85f, 0.8f, 0.7f), M("cloth"), Quaternion.Euler(-12, 0, 0));
                    for (int i = 0; i < 5; i++) mb.Box(new Vector3(-0.9f + i * 0.45f, 1.1f, 0.6f), new Vector3(0.25f, 0.2f, 0.25f), new Color(0.6f + (float)rng.NextDouble() * 0.3f, 0.4f, 0.2f), plain);
                    break;
                }
            case "stall-bench":
                mb.Box(new Vector3(0, 0.75f, 0), new Vector3(2f, 0.1f, 0.9f), white, wood);
                foreach (var x in new[] { -0.85f, 0.85f }) foreach (var z in new[] { -0.35f, 0.35f }) mb.Box(new Vector3(x, 0.37f, z), new Vector3(0.1f, 0.74f, 0.1f), white * 0.8f, wood);
                break;
            case "cart":
                mb.Box(new Vector3(0, 0.8f, 0), new Vector3(1.4f, 0.5f, 2.2f), white, wood);
                foreach (var x in new[] { -0.78f, 0.78f })
                {
                    for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(i * 45, 0, 0); mb.Box(new Vector3(x, 0.48f, 0.2f) + q * new Vector3(0, 0.44f, 0), new Vector3(0.1f, 0.09f, 0.38f), white * 0.7f, wood, q); }
                    for (int i = 0; i < 4; i++) mb.Box(new Vector3(x, 0.48f, 0.2f), new Vector3(0.06f, 0.86f, 0.06f), white * 0.8f, wood, Quaternion.Euler(i * 45, 0, 0));
                }
                mb.Box(new Vector3(0, 0.6f, 1.8f), new Vector3(0.08f, 0.08f, 1.6f), white * 0.8f, wood);
                break;
            case "plant_bushSmall": case "plant_bushLarge":
                mb.Cross(Vector3.zero, 1.4f, 1f, Gfx.MatTex(Gfx.Tex("bush"), Color.white, 0, true, 0.5f), (float)rng.NextDouble() * 90, white);
                break;
            case "fence":
                for (int i = 0; i < 3; i++) mb.Box(new Vector3(0, 0.19f, -0.45f + i * 0.45f), new Vector3(0.08f, 0.38f, 0.08f), white, wood);
                foreach (var y in new[] { 0.15f, 0.3f }) mb.Box(new Vector3(0, y, 0), new Vector3(0.04f, 0.05f, 1f), white * 0.9f, wood);
                break;
            case "fence-fortified":
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.2f + i * 0.1f, h = 0.48f + (i % 2) * 0.04f;
                    mb.Box(new Vector3(x, h / 2, 0), new Vector3(0.09f, h, 0.09f), white * (0.85f + (i % 3) * 0.07f), wood);
                    mb.Cyl(new Vector3(x, h, 0), 0.045f, 0, 0.05f, white * 0.8f, wood, 4);
                }
                mb.Box(new Vector3(0, 0.3f, -0.05f), new Vector3(0.5f, 0.04f, 0.02f), white * 0.7f, wood);
                break;
            case "tower-square":
                mb.Box(new Vector3(0, 0.6f, 0), new Vector3(1, 1.2f, 1), white, stone);
                mb.Box(new Vector3(0, 1.17f, 0), new Vector3(1.12f, 0.08f, 1.12f), white * 0.85f, stone);
                mb.Box(new Vector3(0, 0.04f, 0), new Vector3(1.1f, 0.08f, 1.1f), white * 0.8f, stone);
                for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++)
                    {
                        var d = Quaternion.Euler(0, i * 90, 0);
                        mb.Box(d * new Vector3(-0.3f + k * 0.6f, 1.25f, 0.45f), new Vector3(0.18f, 0.1f, 0.12f), white, stone, d);
                    }
                mb.Box(new Vector3(0, 0.15f, 0.505f), new Vector3(0.25f, 0.3f, 0.01f), new Color(0.05f, 0.04f, 0.03f), plain);
                break;
            case "tower-hexagon-base":
                mb.Cyl(Vector3.zero, 0.47f, 0.45f, 1.31f, white, stone, 6);
                mb.Box(new Vector3(0, 0.14f, 0.4f), new Vector3(0.2f, 0.28f, 0.06f), new Color(0.05f, 0.04f, 0.03f), plain);
                break;
            case "tower-hexagon-mid":
                mb.Cyl(Vector3.zero, 0.45f, 0.45f, 0.46f, white * 0.95f, stone, 6);
                for (int i = 0; i < 3; i++) { var d = Quaternion.Euler(0, i * 120 + 30, 0); mb.Box(d * new Vector3(0, 0.25f, 0.4f), new Vector3(0.04f, 0.12f, 0.04f), new Color(0.05f, 0.04f, 0.03f), plain, d); }
                break;
            case "tower-hexagon-top":
                mb.Cyl(Vector3.zero, 0.47f, 0.47f, 0.05f, white * 0.9f, stone, 6);
                for (int i = 0; i < 6; i++) { var d = Quaternion.Euler(0, i * 60, 0); mb.Box(d * new Vector3(0, 0.09f, 0.4f), new Vector3(0.18f, 0.09f, 0.08f), white * 0.9f, stone, d); }
                break;
            case "stone-wall": case "stone-wall-damaged":
                mb.Box(new Vector3(0, 0.36f, 0), new Vector3(1, 0.73f, 0.2f), white * 0.85f, stone);
                if (n.EndsWith("damaged")) mb.Rock(new Vector3(0.3f, 0.05f, 0.2f), 0.15f, white * 0.7f, rock, rng);
                break;
            case "altar-wood":
                mb.Box(new Vector3(0, 0.45f, 0), new Vector3(1.4f, 0.1f, 0.7f), white, wood);
                mb.Box(new Vector3(0, 0.2f, 0), new Vector3(1.2f, 0.4f, 0.5f), white * 0.8f, wood);
                mb.Box(new Vector3(0, 0.48f, 0), new Vector3(1.42f, 0.02f, 0.4f), new Color(0.55f, 0.15f, 0.2f), M("cloth"));
                break;
            case "altar-stone":
                mb.Box(new Vector3(0, 0.15f, 0), new Vector3(1.3f, 0.3f, 0.8f), white * 0.75f, stone);
                mb.Box(new Vector3(0, 0.5f, 0), new Vector3(1.04f, 0.4f, 0.65f), white * 0.9f, stone);
                break;
            case "pillar-large": case "pillar-square": case "column-large":
                mb.Box(new Vector3(0, 0.1f, 0), new Vector3(0.8f, 0.2f, 0.8f), white * 0.8f, stone);
                if (n == "pillar-square") mb.Box(new Vector3(0, 1.6f, 0), new Vector3(0.5f, 2.8f, 0.5f), white * 0.85f, stone);
                else mb.Cyl(new Vector3(0, 0.2f, 0), 0.28f, 0.25f, 2.8f, white * 0.85f, stone, 8);
                mb.Box(new Vector3(0, 3.1f, 0), new Vector3(0.75f, 0.2f, 0.75f), white * 0.8f, stone);
                break;
            case "tent": case "tent_detailedOpen":
                {
                    var tc = n == "tent" ? new Color(0.55f, 0.5f, 0.38f) : new Color(0.45f, 0.3f, 0.22f);
                    float W = 2.2f, H = 1.9f, L = 2.6f, ang = Mathf.Atan2(H, W / 2) * Mathf.Rad2Deg, sl = Mathf.Sqrt(H * H + W * W / 4);
                    foreach (var s in new[] { -1, 1 }) mb.Box(new Vector3(s * W / 4, H / 2, 0), new Vector3(sl, 0.05f, L), tc, M("cloth"), Quaternion.Euler(0, 0, s * -ang));
                    mb.Box(new Vector3(0, H / 2, -L / 2 + 0.05f), new Vector3(W * 0.5f, H * 0.95f, 0.04f), tc * 0.8f, M("cloth"));
                    mb.Box(new Vector3(0, H + 0.05f, 0), new Vector3(0.08f, 0.08f, L + 0.3f), white, wood);
                    break;
                }
            case "box-large":
                mb.Box(new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.9f, 0.9f), white, wood);
                break;
            case "barrel":
                mb.Cyl(Vector3.zero, 0.33f, 0.38f, 0.45f, white, M("wood"), 8);
                mb.Cyl(new Vector3(0, 0.45f, 0), 0.38f, 0.33f, 0.45f, white, M("wood"), 8);
                break;
            case "crypt-small":
                mb.Box(new Vector3(0, 0.7f, 0), new Vector3(1.6f, 1.4f, 2f), white * 0.8f, stone);
                mb.Box(new Vector3(0, 1.5f, 0), new Vector3(1.8f, 0.2f, 2.2f), white * 0.7f, stone);
                mb.Box(new Vector3(0, 0.55f, 1.005f), new Vector3(0.6f, 1.1f, 0.02f), new Color(0.05f, 0.04f, 0.04f), plain);
                break;
            case "lantern":
                mb.Box(new Vector3(0, 0.75f, 0), new Vector3(0.12f, 1.5f, 0.12f), white * 0.6f, wood);
                mb.Box(new Vector3(0, 1.5f, 0.2f), new Vector3(0.06f, 0.06f, 0.45f), iron, plain);
                Glow(new Vector3(0, 1.32f, 0.38f), new Vector3(0.16f, 0.22f, 0.16f), new Color(1, 0.75f, 0.35f), 3);
                break;
            default:
                mb.Box(new Vector3(0, 0.5f, 0), Vector3.one, white, wood);
                break;
        }
        var go = Gfx.MeshObj(null, mb, n);
        if (extra) extra.transform.SetParent(go.transform, false);
        return go;
    }
}

// Pikselli alev sprite'ı: yalnızca Y ekseninde kameraya döner, titrer
public class FlameFx : MonoBehaviour
{
    float h, seed; static Mesh mesh;
    public static Transform Make(Transform parent, Vector3 local, float height)
    {
        if (!mesh)
        {
            mesh = new Mesh { vertices = new[] { new Vector3(-0.25f, 0, 0), new Vector3(0.25f, 0, 0), new Vector3(0.25f, 1, 0), new Vector3(-0.25f, 1, 0) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up } };
            mesh.triangles = new[] { 0, 3, 2, 0, 2, 1 };
        }
        var g = new GameObject("Flame"); g.transform.SetParent(parent, false); g.transform.localPosition = local;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Gfx.MatTex(Gfx.Tex("flame"), Color.white, 0, false, 0.5f, true); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var f = g.AddComponent<FlameFx>(); f.h = height; f.seed = Random.value * 50;
        return g.transform;
    }
    void LateUpdate()
    {
        var c = Camera.main; if (!c) return;
        var d = transform.position - c.transform.position; d.y = 0; if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        float t = Mathf.Floor((Time.time + seed) * 10); float k = Mathf.Repeat(Mathf.Sin(t * 12.9898f) * 43758.5f, 1);
        transform.localScale = new Vector3(h * (0.92f + k * 0.25f) * (t % 2 == 0 ? 1 : -1), h * (0.85f + k * 0.35f), 1);
    }
}
