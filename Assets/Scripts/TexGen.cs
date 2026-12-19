using UnityEngine;

// Koddan çizilen pikselli (32-64 px, noktasal süzgeç) dokular ve alfa kesmeli sprite'lar. Sınırlı palet, Daggerfall havası.
public static class TexGen
{
    static System.Random rng;
    static float Rn() => (float)rng.NextDouble();

    static Texture2D New(string name, int w, int h, bool clamp = false)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "gen_" + name, filterMode = FilterMode.Point, wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, anisoLevel = 0 };
        return t;
    }

    static Color C(int hex) => new(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1);
    static Color Pick(Color[] pal, float v) => pal[Mathf.Clamp((int)(v * pal.Length), 0, pal.Length - 1)];

    // döşenebilir değer gürültüsü
    static float VNoise(float x, float y, int period, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        float H(int a, int b) { a = ((a % period) + period) % period; b = ((b % period) + period) % period; uint h = (uint)(a * 374761393 + b * 668265263 + seed * 982451653); h = (h ^ (h >> 13)) * 1274126177; return (h & 0xffff) / 65535f; }
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        return Mathf.Lerp(Mathf.Lerp(H(x0, y0), H(x0 + 1, y0), fx), Mathf.Lerp(H(x0, y0 + 1), H(x0 + 1, y0 + 1), fx), fy);
    }

    static float Noise(int x, int y, int size, int cells, int seed) => VNoise(x * cells / (float)size, y * cells / (float)size, cells, seed);

    // gürültülü palet dokusu
    static Texture2D Speckle(string name, int size, Color[] pal, int cells, float grain, int seed)
    {
        var t = New(name, size, size);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float v = Noise(x, y, size, cells, seed) * 0.65f + Noise(x, y, size, cells * 2, seed + 1) * 0.35f;
                v += (Rn() - 0.5f) * grain;
                t.SetPixel(x, y, Pick(pal, Mathf.Clamp01(v)));
            }
        t.Apply(true);
        return t;
    }

    public static Texture2D Make(string name)
    {
        rng = new System.Random(name.GetHashCode());
        switch (name)
        {
            case "grass": return Speckle(name, 32, new[] { C(0x2f4a1e), C(0x3b5a24), C(0x47692b), C(0x557a33), C(0x63873b) }, 4, 0.45f, 1);
            case "grass_dark": return Speckle(name, 32, new[] { C(0x22361a), C(0x2c4420), C(0x365126), C(0x3f5b2a), C(0x4d4a2a) }, 4, 0.5f, 2);
            case "dirt": return Speckle(name, 32, new[] { C(0x4a3826), C(0x5a442d), C(0x6a5136), C(0x7a5f40), C(0x86704f) }, 4, 0.5f, 3);
            case "sand": return Speckle(name, 32, new[] { C(0x8f7d58), C(0x9e8b63), C(0xae9a6e), C(0xbba97c) }, 4, 0.4f, 4);
            case "rock": return Speckle(name, 32, new[] { C(0x3c3a39), C(0x4b4846), C(0x5a5653), C(0x6a6560), C(0x7a7470) }, 3, 0.35f, 5);
            case "snow": return Speckle(name, 32, new[] { C(0xb9c0c8), C(0xc8ced6), C(0xd8dde3), C(0xe6eaee) }, 3, 0.3f, 6);
            case "water": return Speckle(name, 32, new[] { C(0x1d3a4a), C(0x234556), C(0x2a5163), C(0x346070) }, 3, 0.25f, 7);
            case "flesh": return Speckle(name, 32, new[] { C(0x4a1230), C(0x5e1a3c), C(0x74224a), C(0x8a2e58) }, 4, 0.5f, 8);
            case "leaves": return Speckle(name, 32, new[] { C(0x1f3a17), C(0x2a4a1c), C(0x365c22), C(0x44702a) }, 6, 0.6f, 9);
            case "cloth": return Speckle(name, 16, new[] { C(0xd4d4d4), C(0xe4e4e4), C(0xf0f0f0), C(0xffffff) }, 4, 0.6f, 10);
            case "wolf_fur": return WolfFur();
            case "blob": return BlobTex();
            case "tuft": return Tuft();
            case "disc": { var t = New("disc", 24, 24, true); for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++) { float d = new Vector2(x - 11.5f, y - 11.5f).magnitude; float n = Noise(x, y, 24, 4, 5); t.SetPixel(x, y, new Color(n > 0.62f ? 0.88f : 1, n > 0.62f ? 0.88f : 1, n > 0.62f ? 0.9f : 1, d < 11.5f ? 1 : 0)); } t.Apply(true); return t; }
            case "clouds": return Clouds();
            case "flame": return Flame();
            case "metal": return Speckle(name, 16, new[] { C(0x8a8c90), C(0x9a9ca0), C(0xb0b2b6) }, 2, 0.3f, 11);
            case "planks": return Planks(name, false);
            case "wood": return Planks(name, true);
            case "plaster": return Plaster();
            case "thatch": return Thatch();
            case "roof_tiles": return RoofTiles();
            case "stone_wall": return Bricks(name, C(0x6b6763), C(0x3a3836), 4, 8, false);
            case "dungeon_wall": return Bricks(name, C(0x4a4250), C(0x1e1a22), 4, 6, true);
            case "dungeon_floor": return Flagstones(name, C(0x3e3a44), C(0x1c1a20));
            case "cobble": return Flagstones(name, C(0x6a655e), C(0x34302c));
            case "tree_pine": return Pine();
            case "tree_oak": return Oak();
            case "tree_dead": return Dead();
            case "bush": return Bush();
            case "cloud": return Cloud();
        }
        return Speckle(name, 16, new[] { C(0x808080), C(0x909090) }, 2, 0.3f, 0);
    }

    static Texture2D Planks(string name, bool vertical)
    {
        int s = 32; var t = New(name, s, s);
        Color[] pal = { C(0x3b2716), C(0x4a321c), C(0x5a3e24), C(0x6a4a2c) };
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int a = vertical ? x : y, b = vertical ? y : x;
                int board = a / 8;
                bool gap = a % 8 == 0;
                int seam = (board * 13) % s;
                float v = 0.45f + Mathf.Sin((b + board * 7) * 0.9f) * 0.1f + (Rn() - 0.5f) * 0.35f + ((board * 37) % 5) * 0.05f;
                var c = Pick(pal, Mathf.Clamp01(v));
                if (gap || b == seam) c = C(0x24170c);
                t.SetPixel(x, y, c);
            }
        t.Apply(true); return t;
    }

    static Texture2D Plaster()
    {
        int s = 32; var t = New("plaster", s, s);
        Color[] pal = { C(0x9c8c70), C(0xab9b7d), C(0xb8a888), C(0xc4b593) };
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float v = Noise(x, y, s, 4, 21) * 0.7f + (Rn() - 0.5f) * 0.4f + 0.15f;
                if (y < 4) v -= 0.35f; // alt kirli
                t.SetPixel(x, y, Pick(pal, Mathf.Clamp01(v)));
            }
        t.Apply(true); return t;
    }

    static Texture2D Thatch()
    {
        int s = 32; var t = New("thatch", s, s);
        Color[] pal = { C(0x5a4422), C(0x6e5529), C(0x826631), C(0x96783b) };
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float v = 0.5f + Mathf.Sin(x * 2.1f + (y / 6) * 1.7f) * 0.25f + (Rn() - 0.5f) * 0.4f;
                if (y % 8 == 0) v -= 0.45f;
                t.SetPixel(x, y, Pick(pal, Mathf.Clamp01(v)));
            }
        t.Apply(true); return t;
    }

    static Texture2D RoofTiles()
    {
        int s = 32; var t = New("roof_tiles", s, s);
        Color[] pal = { C(0x5a2018), C(0x6e2a1e), C(0x803424), C(0x924030) };
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                int row = y / 6; int xo = (x + (row % 2) * 4) % 8;
                float v = 0.55f + (Rn() - 0.5f) * 0.35f - (y % 6) * 0.05f;
                var c = Pick(pal, Mathf.Clamp01(v));
                if (y % 6 == 0 || xo == 0) c = C(0x2e100c);
                t.SetPixel(x, y, c);
            }
        t.Apply(true); return t;
    }

    static Texture2D Bricks(string name, Color baseC, Color mortar, int rows, int cols, bool mossy)
    {
        int s = 32; var t = New(name, s, s);
        int bh = s / rows, bw = s / (cols / 2);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                int r = y / bh; int xx = x + (r % 2) * bw / 2;
                bool m = y % bh == 0 || xx % bw == 0;
                int id = r * 31 + xx / bw * 7;
                float k = 0.8f + ((id * 2654435761u) % 100) / 100f * 0.35f + (Rn() - 0.5f) * 0.15f;
                var c = m ? mortar : baseC * k;
                if (mossy && !m && Noise(x, y, s, 4, 33) > 0.68f) c = Color.Lerp(c, C(0x2a3a22), 0.6f);
                c.a = 1; t.SetPixel(x, y, c);
            }
        t.Apply(true); return t;
    }

    static Texture2D Flagstones(string name, Color baseC, Color gap)
    {
        int s = 32; var t = New(name, s, s);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                int bx = x / 16, by = y / 16; int ox = (by % 2) * 8;
                bool m = y % 16 == 0 || (x + ox) % 16 == 0 || (y % 16 == 8 && ((x + ox) / 8) % 2 == 0);
                float k = 0.78f + (((bx * 7 + by * 13 + (x + ox) / 8) * 2654435761u) % 100) / 100f * 0.35f + (Rn() - 0.5f) * 0.18f;
                var c = m ? gap : baseC * k; c.a = 1;
                t.SetPixel(x, y, c);
            }
        t.Apply(true); return t;
    }

    // ---------------------------------------------------------------- sprite'lar (şeffaf zemin)
    static Texture2D Sprite(string name, int w, int h) { var t = New(name, w, h, true); var clear = new Color[w * h]; t.SetPixels(clear); return t; }

    static void Trunk(Texture2D t, int cx, int w, int top, Color a, Color b)
    {
        for (int y = 0; y < top; y++) for (int x = cx - w / 2; x < cx + (w + 1) / 2; x++) t.SetPixel(x, y, (x + y / 3) % 3 == 0 ? b : a);
    }

    static Texture2D Pine()
    {
        int W = 32, H = 64; var t = Sprite("tree_pine", W, H);
        Trunk(t, W / 2, 4, 14, C(0x3a2614), C(0x2a1a0c));
        Color[] pal = { C(0x0f2414), C(0x16301b), C(0x1e3d22), C(0x284d2a), C(0x335c32) };
        int tiers = 4;
        for (int k = 0; k < tiers; k++)
        {
            int baseY = 8 + k * 12, height = 22 - k * 2, halfW = 15 - k * 3;
            for (int y = 0; y < height; y++)
            {
                float f = 1 - y / (float)height;
                int hw = Mathf.RoundToInt(halfW * f);
                for (int x = -hw; x <= hw; x++)
                {
                    int px = W / 2 + x, py = baseY + y;
                    if (py >= H || px < 0 || px >= W) continue;
                    if (Mathf.Abs(x) == hw && Rn() < 0.4f) continue;
                    float light = 0.45f + (x < 0 ? 0.25f : -0.15f) + (Rn() - 0.5f) * 0.5f - (y < 2 ? 0.3f : 0);
                    t.SetPixel(px, py, Pick(pal, Mathf.Clamp01(light)));
                }
            }
        }
        t.Apply(true); return t;
    }

    static void Blob(Texture2D t, float cx, float cy, float rx, float ry, Color[] pal, float lightBias)
    {
        for (int y = (int)(cy - ry); y <= (int)(cy + ry); y++)
            for (int x = (int)(cx - rx); x <= (int)(cx + rx); x++)
            {
                if (x < 0 || y < 0 || x >= t.width || y >= t.height) continue;
                float dx = (x - cx) / rx, dy = (y - cy) / ry, d = dx * dx + dy * dy;
                if (d > 1 || (d > 0.75f && Rn() < 0.5f)) continue;
                float light = 0.5f + lightBias - dx * 0.25f + dy * 0.25f + (Rn() - 0.5f) * 0.5f;
                t.SetPixel(x, y, Pick(pal, Mathf.Clamp01(light)));
            }
    }

    static Texture2D Oak()
    {
        int W = 48, H = 64; var t = Sprite("tree_oak", W, H);
        Trunk(t, W / 2, 6, 30, C(0x3e2a18), C(0x2c1c0e));
        for (int i = 0; i < 6; i++) t.SetPixel(W / 2 - 4 - i, 22 + i, C(0x3e2a18));
        Color[] pal = { C(0x1a3314), C(0x23421a), C(0x2e5420), C(0x3a6428), C(0x4a7430) };
        Blob(t, W / 2, 44, 21, 17, pal, -0.1f);
        Blob(t, W / 2 - 9, 38, 11, 9, pal, 0);
        Blob(t, W / 2 + 10, 40, 11, 10, pal, -0.15f);
        Blob(t, W / 2 - 2, 52, 13, 10, pal, 0.1f);
        t.Apply(true); return t;
    }

    static Texture2D Dead()
    {
        int W = 32, H = 64; var t = Sprite("tree_dead", W, H);
        Color a = C(0x3a3028), b = C(0x2a221c);
        Trunk(t, W / 2, 3, 50, a, b);
        void Branch(int x, int y, int dx, int len) { for (int i = 0; i < len; i++) { int px = x + dx * i, py = y + i / 2; if (px >= 0 && px < W && py < H) { t.SetPixel(px, py, a); t.SetPixel(px, py + 1, b); } } }
        Branch(W / 2, 26, 1, 12); Branch(W / 2, 34, -1, 11); Branch(W / 2, 42, 1, 9); Branch(W / 2, 46, -1, 8);
        t.Apply(true); return t;
    }

    static Texture2D Bush()
    {
        int W = 32, H = 24; var t = Sprite("bush", W, H);
        Color[] pal = { C(0x1c3416), C(0x26441c), C(0x325622), C(0x3e662a) };
        Blob(t, 10, 9, 9, 8, pal, 0); Blob(t, 21, 10, 10, 9, pal, -0.1f); Blob(t, 15, 14, 9, 8, pal, 0.1f);
        t.Apply(true); return t;
    }

// yandan izdüşüm: u boy (kuyruk -> burun, iki kez döner), v yükseklik
    static Texture2D WolfFur()
    {
        var t = New("wolf_fur", 128, 64);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 128; x++)
            {
                float v = y / 64f, n = Noise(x, y, 128, 26, 3) * 0.6f + Noise(x * 3, y, 128, 30, 8) * 0.4f; var c = Color.Lerp(C(0x3a3733), C(0x77706a), Mathf.Floor(n * 5) / 4);
                if (v < 0.42f) c = Color.Lerp(c, C(0xa59c8d), 0.45f); if (v < 0.08f) c = C(0x2c2926); if (v > 0.6f && n > 0.35f) c = Color.Lerp(c, C(0x24221f), 0.45f);
                t.SetPixel(x, y, c);
            }
        t.Apply(true); return t;
    }

        static Texture2D BlobTex()
    {
        int s = 16; var t = New("blob", s, s, true);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) { float d = new Vector2(x - 7.5f, y - 7.5f).magnitude / 8f; t.SetPixel(x, y, new Color(1, 1, 1, d < 0.6f ? 1 : d < 0.95f ? 0.5f : 0)); }
        t.Apply(true); return t;
    }

    static Texture2D Tuft()
    {
        int W = 32, H = 32; var t = Sprite("tuft", W, H);
        Color[] pal = { C(0x33491c), C(0x46622a), C(0x5d7c35), C(0x7d9a48) };
        for (int b = 0; b < 26; b++)
        {
            float x = 6 + Rn() * 20, lean = (x - 16) * 0.05f + (Rn() - 0.5f) * 0.5f; int h = 10 + (int)(Rn() * 19); int ci = (int)(Rn() * 3);
            for (int y = 0; y < h; y++) { int px = (int)(x + lean * y * y / 18f); if (px >= 0 && px < W) t.SetPixel(px, y, pal[Mathf.Min(3, ci + (y > h * 0.6f ? 1 : 0))]); }
        }
        t.Apply(true); return t;
    }

    static Texture2D Flame()
    {
        int W = 16, H = 32; var t = Sprite("flame", W, H);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float f = y / (float)H, hw = 6.5f * Mathf.Pow(1 - f, 0.75f) * (f < 0.15f ? 0.6f + f * 2.7f : 1), dx = Mathf.Abs(x - 7.5f - Mathf.Sin(y * 0.5f) * f * 2.5f);
                if (dx > hw) continue;
                float k = dx / Mathf.Max(0.5f, hw) * 0.6f + f * 0.6f;
                t.SetPixel(x, y, k < 0.3f ? C(0xfff2b0) : k < 0.55f ? C(0xffc04a) : k < 0.8f ? C(0xf5822a) : C(0xc23f16));
            }
        t.Apply(true); return t;
    }

    // döşenebilir bulut örtüsü, üç tonlu pikselli
    static Texture2D Clouds()
    {
        int s = 256; var t = New("clouds", s, s);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float n = Noise(x, y, s, 5, 71) * 0.5f + Noise(x, y, s, 11, 72) * 0.27f + Noise(x, y, s, 23, 73) * 0.15f + Noise(x, y, s, 47, 74) * 0.08f;
                float a = n > 0.64f ? 0.95f : n > 0.59f ? 0.8f : n > 0.55f ? 0.5f : n > 0.52f ? 0.22f : 0;
                float l = n > 0.7f ? 0.86f : n > 0.63f ? 0.94f : 1f;
                t.SetPixel(x, y, new Color(l, l, l, a));
            }
        t.Apply(true); return t;
    }

    static Texture2D Cloud()
    {
        int W = 64, H = 32; var t = Sprite("cloud", W, H);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = (x - W / 2f) / (W / 2f), dy = (y - H / 2f) / (H / 2f);
                float d = dx * dx + dy * dy * 1.4f;
                float n = Noise(x, y, W, 4, 77) * 0.6f;
                if (d < 0.55f + n * 0.5f) t.SetPixel(x, y, new Color(1, 1, 1, 1) * (0.85f + (y / (float)H) * 0.15f));
            }
        t.Apply(true); return t;
    }
}
