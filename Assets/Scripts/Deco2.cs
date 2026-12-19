using System.Collections.Generic;
using UnityEngine;

// Elde örülen taş, ahşap ve kumaş yapılar: surlar, kuleler, çadırlar, sütunlar, kayalar (hepsi tek mesh)
public static class Deco2
{
    static Material M(string t) => Gfx.DM(t, Color.white);
    static Color W(float k) => new(k, k, k);

    public static bool Make(string n, MB mb, System.Random rng)
    {
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Material stone = M("wall_stone"), old = M("wall_stone_depth"), trim = M("wall_brick_stone_center"), wood = M("planks"), beam = M("wood"), rock = M("wall_rock"), iron = Gfx.Mat(Color.white, 0, true);
        var dark = new Color(0.035f, 0.03f, 0.03f); var fe = new Color(0.2f, 0.19f, 0.2f);
        switch (n)
        {
            case "plant_bushSmall": Trees.Ensure(); for (int i = 0; i < 3; i++) mb.Tree(Trees.all[Trees.DOCK], Vector3.zero, i * 2.1f, 1 - i * 0.12f, W(1), true); return true;
            case "plant_bushLarge": Trees.Ensure(); mb.Tree(Trees.all[Trees.BUSH], Vector3.zero, 0, 1, W(1), true); return true;
            case "rock_largeA":
                mb.texel = 1.1f; mb.Boulder(Vector3.zero, new Vector3(1.1f, 0.8f, 0.95f), W(1), rock, rng, 14, 9);
                mb.Boulder(new Vector3(0.85f, -0.25f, 0.4f), new Vector3(0.5f, 0.38f, 0.45f), W(0.95f), rock, rng, 10, 6); return true;
            case "rock_largeB":
                mb.texel = 1.1f; mb.Boulder(Vector3.zero, new Vector3(1.25f, 0.62f, 0.9f), W(1), rock, rng, 14, 8);
                mb.Boulder(new Vector3(-0.7f, 0.25f, 0.2f), new Vector3(0.6f, 0.5f, 0.6f), W(0.96f), rock, rng, 11, 7);
                mb.Boulder(new Vector3(0.9f, -0.3f, -0.5f), new Vector3(0.4f, 0.28f, 0.4f), W(0.9f), rock, rng, 9, 5); return true;
            case "rock_tallB": case "rock_tallC":
                mb.texel = 1.1f; mb.Boulder(new Vector3(0, 0.6f, 0), new Vector3(0.72f, 1.3f, 0.62f), W(1), rock, rng, 13, 10);
                mb.Boulder(new Vector3(0.6f, -0.1f, 0.25f), new Vector3(0.5f, 0.62f, 0.45f), W(0.95f), rock, rng, 10, 7);
                mb.Boulder(new Vector3(-0.5f, -0.35f, 0.35f), new Vector3(0.38f, 0.3f, 0.36f), W(0.9f), rock, rng, 9, 5); return true;
            case "stone-wall": case "stone-wall-damaged":
                {
                    // sıra sıra örülmüş, üstü dökülmüş duvar; dibinde düşmüş taşlar
                    mb.texel = 0.55f; bool dm = n.EndsWith("damaged"); int C = 9, K = 6; float bh = 0.73f / K; float cut = R(0.2f, 0.8f), dep = dm ? R(0.45f, 0.75f) : 0.2f;
                    for (int k = 0; k < K; k++) for (int i = 0; i <= C; i++)
                        {
                            float x = (i - (k % 2) * 0.5f) / C, top = 1 - dep * Mathf.Clamp01(1.15f - Mathf.Abs(x - cut) * 2.4f) - R(0, 0.1f);
                            if ((k + 0.5f) / K > top && !(k == K - 1 && i == 0)) continue;
                            mb.Box(new Vector3(x - 0.5f + R(-0.004f, 0.004f), (k + 0.5f) * bh, R(-0.012f, 0.012f)), new Vector3(1f / C * 0.985f, bh * 0.98f, 0.2f * R(0.92f, 1.06f)), W(R(0.72f, 1f)), rng.Next(3) == 0 ? old : stone, Quaternion.Euler(R(-1, 1), R(-2, 2), R(-1, 1)));
                        }
                    for (int i = 0; i < (dm ? 11 : 4); i++) mb.Box(new Vector3(R(-0.55f, 0.55f), 0.035f, R(0.13f, 0.42f) * (rng.Next(2) * 2 - 1)), new Vector3(0.1f, 0.075f, 0.09f) * R(0.6f, 1.2f), W(R(0.65f, 0.95f)), stone, Quaternion.Euler(R(-25, 25), R(0, 360), R(-25, 25)));
                    return true;
                }
            case "tower-hexagon-base":
                {
                    mb.texel = 0.5f; mb.Cyl(Vector3.zero, 0.72f, 0.6f, 0.2f, W(0.85f), old, 14); mb.Cyl(new Vector3(0, 0.2f, 0), 0.585f, 0.55f, 1.05f, W(1), stone, 14); mb.Cyl(new Vector3(0, 1.22f, 0), 0.551f, 0.59f, 0.04f, W(0.7f), trim, 14); mb.Cyl(new Vector3(0, 1.26f, 0), 0.59f, 0.555f, 0.05f, W(0.9f), trim, 14);
                    // kemerli kapı ve basamak
                    var f = new Vector3(0, 0, 0.6f); mb.Box(f + new Vector3(0, 0.24f, 0), new Vector3(0.22f, 0.48f, 0.08f), W(0.75f), wood); mb.Box(f + new Vector3(0, 0.24f, 0.045f), new Vector3(0.012f, 0.46f, 0.012f), dark, iron);
                    foreach (float y in new[] { 0.12f, 0.36f }) mb.Box(f + new Vector3(0, y, 0.045f), new Vector3(0.21f, 0.03f, 0.012f), fe, iron);
                    foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 4; k++) mb.Box(f + new Vector3(s * 0.15f, 0.06f + k * 0.12f, 0.02f), new Vector3(k % 2 == 0 ? 0.1f : 0.075f, 0.115f, 0.13f), W(R(0.8f, 0.95f)), trim);
                    for (int k = 0; k < 5; k++) { float a = Mathf.PI * (k + 0.5f) / 5; mb.Box(f + new Vector3(Mathf.Cos(a) * 0.15f, 0.49f + Mathf.Sin(a) * 0.11f, 0.02f), new Vector3(0.085f, 0.075f, 0.13f), W(R(0.8f, 0.95f)), trim, Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90)); }
                    mb.Box(f + new Vector3(0, 0.02f, 0.15f), new Vector3(0.42f, 0.04f, 0.2f), W(0.85f), old); return true;
                }
            case "tower-hexagon-mid":
                mb.texel = 0.5f; mb.Cyl(Vector3.zero, 0.55f, 0.55f, 0.42f, W(1), stone, 14); mb.Cyl(new Vector3(0, 0.395f, 0), 0.549f, 0.578f, 0.03f, W(0.7f), trim, 14); mb.Cyl(new Vector3(0, 0.425f, 0), 0.578f, 0.555f, 0.035f, W(0.9f), trim, 14);
                for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90 + 25, 0); mb.Box(q * new Vector3(0, 0.21f, 0.535f), new Vector3(0.14f, 0.28f, 0.05f), W(0.88f), trim, q); mb.Box(q * new Vector3(0, 0.21f, 0.555f), new Vector3(0.045f, 0.2f, 0.02f), dark, iron, q); }
                return true;
            case "tower-hexagon-top":
                // konsollar, çıkma taç ve yer yer yıkık dişler
                mb.texel = 0.5f;
                for (int i = 0; i < 14; i++) { var q = Quaternion.Euler(0, (i + 0.5f) * 360f / 14, 0); mb.Box(q * new Vector3(0, 0.05f, 0.58f), new Vector3(0.07f, 0.1f, 0.12f), W(0.85f), trim, q); mb.Box(q * new Vector3(0, 0.1f, 0.62f), new Vector3(0.08f, 0.06f, 0.14f), W(0.9f), trim, q); }
                mb.Cyl(Vector3.zero, 0.55f, 0.55f, 0.13f, W(0.8f), stone, 14); mb.Cyl(new Vector3(0, 0.1f, 0), 0.56f, 0.7f, 0.03f, W(0.5f), old, 14); mb.Cyl(new Vector3(0, 0.13f, 0), 0.7f, 0.7f, 0.06f, W(0.95f), old, 14);
                for (int i = 0; i < 14; i++) { float h = i % 2 == 0 ? (i % 8 == 4 ? 0.1f : 0.23f) : 0.1f; var q = Quaternion.Euler(0, (i + 0.5f) * 360f / 14, 0); mb.Box(q * new Vector3(0, 0.19f + h / 2, 0.635f), new Vector3(0.3f, h, 0.1f), W(R(0.85f, 1f)), stone, q); }
                return true;
            case "tower-square":
                {
                    // kapı kulesi: taş gövde, ahşap gözcü katı, kırma çatı
                    mb.texel = 0.34f; mb.Box(new Vector3(0, 0.05f, 0), new Vector3(0.66f, 0.1f, 0.66f), W(0.85f), old); mb.Box(new Vector3(0, 0.42f, 0), new Vector3(0.56f, 0.7f, 0.56f), W(1), stone);
                    foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                        {
                            for (int k = 0; k < 8; k++) mb.Box(new Vector3(x * 0.265f, 0.12f + k * 0.088f, z * 0.265f), new Vector3(k % 2 == 0 ? 0.12f : 0.08f, 0.084f, k % 2 == 0 ? 0.08f : 0.12f), W(0.9f), trim);
                            mb.Box(new Vector3(x * 0.34f, 1.0f, z * 0.34f), new Vector3(0.05f, 0.44f, 0.05f), W(0.9f), beam);
                        }
                    mb.Box(new Vector3(0, 0.79f, 0), new Vector3(0.78f, 0.04f, 0.78f), W(0.85f), wood);
                    for (int i = 0; i < 4; i++)
                    {
                        var q = Quaternion.Euler(0, i * 90, 0); mb.Box(q * new Vector3(0, 0.895f, 0.345f), new Vector3(0.7f, 0.17f, 0.03f), W(0.95f), wood, q); mb.Box(q * new Vector3(0, 0.99f, 0.35f), new Vector3(0.74f, 0.03f, 0.05f), W(0.85f), beam, q); mb.Box(q * new Vector3(0, 1.2f, 0.34f), new Vector3(0.74f, 0.045f, 0.045f), W(0.85f), beam, q);
                        foreach (int s in new[] { -1, 1 }) mb.Box(q * new Vector3(s * 0.2f, 0.71f, 0.33f), new Vector3(0.035f, 0.2f, 0.035f), W(0.85f), beam, q * Quaternion.Euler(35, 0, 0));
                        mb.Box(q * new Vector3(0, 0.5f, 0.283f), new Vector3(0.035f, 0.15f, 0.01f), dark, iron, q);
                    }
                    var tile = M("roof_tiles");
                    for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90, 0); Vector3 a = q * new Vector3(0.46f, 1.19f, 0.46f), b = q * new Vector3(-0.46f, 1.19f, 0.46f), c = new(0, 1.62f, 0); mb.Tri(b, a, c, W(1), tile); mb.Tri(a, b, c - Vector3.up * 0.03f, W(0.5f), beam); }
                    mb.Box(new Vector3(0, 0.2f, 0.286f), new Vector3(0.15f, 0.3f, 0.012f), W(0.7f), wood); return true;
                }
            case "tent": case "tent_detailedOpen":
                {
                    // sarkan kumaş, açık ağız, çatal direkler, gergi ipleri ve kazıklar
                    mb.texel = 1.3f; var cl = M("cloth"); bool op = n != "tent"; var tc = op ? new Color(0.62f, 0.47f, 0.33f) : new Color(0.66f, 0.62f, 0.5f); const float H = 2.0f, L = 1.55f, B = 1.35f; const int U = 6, V = 5;
                    Vector3 P(int s, float u, float v) { float sag = Mathf.Sin(v * Mathf.PI) * 0.15f, dip = Mathf.Sin(u * Mathf.PI) * 0.1f * (1 - v); return new Vector3(s * Mathf.Lerp(0.02f, B, v) - s * sag * 0.6f, (H - dip) * (1 - v) - sag * 0.35f + 0.03f, Mathf.Lerp(-L, L, u) * (1 + v * 0.06f)); }
                    void Two(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color k) { mb.Quad(a, b, c, d, k, cl); mb.Quad(d, c, b, a, k * 0.6f, cl); }
                    foreach (int s in new[] { -1, 1 }) for (int i = 0; i < U; i++) for (int j = 0; j < V; j++)
                            {
                                Vector3 a = P(s, i / (float)U, j / (float)V), b = P(s, (i + 1f) / U, j / (float)V), c = P(s, (i + 1f) / U, (j + 1f) / V), d = P(s, i / (float)U, (j + 1f) / V); var k = tc * (j == V - 1 ? 0.75f : R(0.94f, 1.04f));
                                if (s > 0) Two(d, c, b, a, k); else Two(a, b, c, d, k);
                            }
                    Vector3 bk = new(0, H - 0.05f, -L + 0.06f), bl = new(-B + 0.06f, 0, -L), br = new(B - 0.06f, 0, -L); mb.Tri(br, bl, bk, tc * 0.6f, cl); mb.Tri(bl, br, bk, tc * 0.85f, cl);
                    foreach (int s in new[] { -1, 1 }) { Vector3 t = new(s * 0.05f, H - 0.12f, L), g = new(s * B * 0.98f, 0.02f, L), m = new(s * (op ? 1.05f : 0.42f), 0.02f, L + (op ? 0.42f : 0.12f)); mb.Tri(t, g, m, tc * 0.9f, cl); mb.Tri(g, t, m, tc * 0.7f, cl); }
                    foreach (int z in new[] { -1, 1 }) foreach (int s in new[] { -1, 1 })
                        {
                            mb.Tube(new Vector3(s * 0.95f, 0, z * (L + 0.04f)), new Vector3(-s * 0.16f, H + 0.25f, z * (L + 0.04f)), 0.045f, 0.035f, W(0.9f), beam, 6);
                            Vector3 pg = new(s * (B + 0.55f), 0.06f, z * (L - 0.25f)), at = P(s, z < 0 ? 0.08f : 0.92f, 0.55f); mb.Tube(at, pg, 0.012f, 0.012f, new Color(0.5f, 0.42f, 0.3f), iron, 4); mb.Tube(pg + Vector3.down * 0.1f, pg + new Vector3(s * 0.05f, 0.12f, 0), 0.03f, 0.022f, W(0.8f), beam, 5);
                        }
                    mb.Tube(new Vector3(0, H + 0.03f, -L - 0.2f), new Vector3(0, H + 0.03f, L + 0.2f), 0.045f, 0.04f, W(0.9f), beam, 6);
                    mb.Box(new Vector3(0.45f, 0.06f, -0.2f), new Vector3(0.65f, 0.1f, 1.8f), new Color(0.5f, 0.34f, 0.28f), cl); mb.Box(new Vector3(0.45f, 0.14f, -0.95f), new Vector3(0.55f, 0.13f, 0.3f), new Color(0.65f, 0.58f, 0.45f), cl); return true;
                }
            case "pillar-large": case "pillar-square": case "column-large":
                {
                    mb.texel = 0.8f; bool sq = n == "pillar-square"; mb.Box(new Vector3(0, 0.09f, 0), new Vector3(0.86f, 0.18f, 0.86f), W(0.85f), old); mb.Box(new Vector3(0, 0.24f, 0), new Vector3(0.7f, 0.12f, 0.7f), W(0.92f), trim);
                    if (sq) for (int k = 0; k < 6; k++) mb.Box(new Vector3(R(-0.012f, 0.012f), 0.3f + (k + 0.5f) * 0.44f, R(-0.012f, 0.012f)), new Vector3(0.5f, 0.43f, 0.5f), W(R(0.82f, 1f)), k % 2 == 0 ? stone : old, Quaternion.Euler(0, R(-2, 2), 0));
                    else
                    {
                        mb.Cyl(new Vector3(0, 0.3f, 0), 0.33f, 0.3f, 0.1f, W(0.95f), trim, 14);
                        for (int k = 0; k < 5; k++) mb.Cyl(new Vector3(0, 0.4f + k * 0.5f, 0), 0.285f - k * 0.008f, 0.277f - k * 0.008f, 0.495f, W(R(0.88f, 1f)), stone, 14);
                        mb.Cyl(new Vector3(0, 2.86f, 0), 0.25f, 0.36f, 0.14f, W(0.95f), trim, 14);
                    }
                    mb.Box(new Vector3(0, 3.06f, 0), new Vector3(0.74f, 0.14f, 0.74f), W(0.95f), trim); mb.Box(new Vector3(0, 3.17f, 0), new Vector3(0.84f, 0.09f, 0.84f), W(0.88f), old); return true;
                }
            case "pillar-obelisk":
                {
                    // eğik, çatlak dikili taş
                    mb.texel = 0.9f; var q = Quaternion.Euler(4, 0, -5); var dc = new Color(0.5f, 0.46f, 0.55f); mb.Boulder(Vector3.zero, new Vector3(0.75f, 0.22f, 0.7f), W(0.8f), rock, rng, 10, 5);
                    Vector3 a = Vector3.zero; float r0 = 0.42f; for (int k = 0; k < 5; k++) { var b = a + q * new Vector3(R(-0.03f, 0.03f), 0.62f, R(-0.03f, 0.03f)); float r1 = r0 * R(0.86f, 0.95f); mb.Tube(a, b, r0, r1, dc * R(0.88f, 1.05f), rock, 6); a = b; r0 = r1; }
                    mb.Tube(a, a + q * new Vector3(0.06f, 0.34f, 0), r0, 0.03f, dc, rock, 6); return true;
                }
            case "altar-stone":
                mb.texel = 0.7f; mb.Box(new Vector3(0, 0.08f, 0), new Vector3(1.6f, 0.16f, 1.1f), W(0.85f), old); mb.Box(new Vector3(0, 0.22f, 0), new Vector3(1.3f, 0.12f, 0.85f), W(0.95f), trim); mb.Box(new Vector3(0, 0.5f, 0), new Vector3(1.0f, 0.45f, 0.6f), W(1), stone);
                foreach (int s in new[] { -1, 1 }) mb.Box(new Vector3(s * 0.5f, 0.5f, 0), new Vector3(0.14f, 0.46f, 0.68f), W(0.9f), trim);
                mb.Box(new Vector3(0, 0.78f, 0), new Vector3(1.28f, 0.12f, 0.82f), W(0.95f), trim); return true;
            case "lantern":
                {
                    mb.texel = 0.8f; mb.Box(new Vector3(0, 0.06f, 0), new Vector3(0.26f, 0.12f, 0.26f), W(0.85f), stone); mb.Box(new Vector3(0, 0.82f, 0), new Vector3(0.1f, 1.6f, 0.1f), W(0.85f), beam); mb.Box(new Vector3(0, 1.56f, 0.18f), new Vector3(0.07f, 0.07f, 0.5f), W(0.85f), beam); mb.Tube(new Vector3(0, 1.25f, 0.04f), new Vector3(0, 1.53f, 0.32f), 0.03f, 0.03f, W(0.8f), beam, 4);
                    var c = new Vector3(0, 1.24f, 0.36f); mb.Box(c + Vector3.up * 0.23f, new Vector3(0.015f, 0.12f, 0.015f), fe, iron); mb.Cyl(c + Vector3.up * 0.12f, 0.12f, 0.02f, 0.07f, fe, iron, 6); mb.Cyl(c - Vector3.up * 0.13f, 0.1f, 0.1f, 0.03f, fe, iron, 6);
                    for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; mb.Box(c + new Vector3(Mathf.Cos(a) * 0.09f, 0, Mathf.Sin(a) * 0.09f), new Vector3(0.014f, 0.24f, 0.014f), fe, iron); }
                    return true;
                }
            case "crypt-small":
                {
                    mb.texel = 1; mb.Box(new Vector3(0, 0.1f, 0), new Vector3(2f, 0.2f, 2.4f), W(0.85f), old); mb.Box(new Vector3(0, 0.85f, 0), new Vector3(1.6f, 1.3f, 2f), W(0.95f), stone);
                    foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) mb.Box(new Vector3(x * 0.8f, 0.85f, z * 1f), new Vector3(0.22f, 1.35f, 0.22f), W(0.9f), trim);
                    mb.Box(new Vector3(0, 1.55f, 0), new Vector3(1.9f, 0.14f, 2.3f), W(0.9f), trim); foreach (int s in new[] { -1, 1 }) mb.Box(new Vector3(s * 0.46f, 1.85f, 0), new Vector3(1.1f, 0.12f, 2.3f), W(0.85f), old, Quaternion.Euler(0, 0, -s * 30));
                    foreach (int z in new[] { -1, 1 }) { Vector3 a = new(-0.85f, 1.62f, z * 1.05f), b = new(0.85f, 1.62f, z * 1.05f), c = new(0, 2.1f, z * 1.05f); if (z > 0) mb.Tri(a, b, c, W(0.9f), stone); else mb.Tri(b, a, c, W(0.9f), stone); }
                    mb.Box(new Vector3(0, 0.75f, 1.01f), new Vector3(0.7f, 1.1f, 0.04f), dark, iron); foreach (int s in new[] { -1, 1 }) mb.Box(new Vector3(s * 0.42f, 0.75f, 1.03f), new Vector3(0.14f, 1.12f, 0.12f), W(0.95f), trim);
                    mb.Box(new Vector3(0, 1.36f, 1.03f), new Vector3(1f, 0.16f, 0.14f), W(0.95f), trim); for (int i = 0; i < 5; i++) mb.Box(new Vector3(-0.28f + i * 0.14f, 0.75f, 1.05f), new Vector3(0.03f, 1.1f, 0.03f), fe, iron); return true;
                }
            case "fence-fortified":
                // sivri uçlu kazık duvar: yuvarlak gövdeler, arkada kuşak
                mb.texel = 0.5f;
                for (int i = 0; i < 5; i++) { float x = -0.2f + i * 0.1f, h = 0.47f + R(0, 0.06f); var a = new Vector3(x, 0, R(-0.008f, 0.008f)); var b = a + new Vector3(R(-0.008f, 0.008f), h, R(-0.006f, 0.006f)); var k = W(R(0.75f, 1.02f)); mb.Tube(a, b, 0.053f, 0.049f, k, beam, 7); mb.Tube(b, b + Vector3.up * 0.075f, 0.049f, 0.002f, k * 1.12f, beam, 7); }
                foreach (float y in new[] { 0.14f, 0.36f }) mb.Tube(new Vector3(-0.26f, y, -0.06f), new Vector3(0.26f, y + 0.005f, -0.06f), 0.022f, 0.022f, W(0.75f), beam, 5);
                return true;
            case "fence":
                mb.texel = 0.5f; for (int i = 0; i < 3; i++) mb.Tube(new Vector3(0, 0, -0.46f + i * 0.46f), new Vector3(R(-0.02f, 0.02f), 0.4f + R(0, 0.04f), -0.46f + i * 0.46f), 0.035f, 0.028f, W(R(0.8f, 1f)), beam, 6);
                foreach (float y in new[] { 0.15f, 0.3f }) mb.Tube(new Vector3(0.03f, y + R(-0.02f, 0.02f), -0.52f), new Vector3(0.03f, y + R(-0.02f, 0.02f), 0.52f), 0.022f, 0.018f, W(R(0.8f, 1f)), beam, 5);
                return true;
        }
        return false;
    }
}
