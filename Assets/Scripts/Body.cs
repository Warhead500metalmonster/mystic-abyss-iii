using System;
using System.Collections.Generic;
using UnityEngine;

// İnsan, iskelet ve yaratık gövdeleri (Loft + Skin). Kemik adları eski kutu modelle aynı: animasyon ve silahlar değişmedi.
public static partial class Gfx
{
    public enum Wear { Tunic, Vest, Dress, Robe, Surcoat, Leather, Mail, Rags, Plate }

    public class Look
    {
        public Color skin = new(0.85f, 0.65f, 0.5f), hair = new(0.29f, 0.18f, 0.1f), cloth = new(0.42f, 0.29f, 0.17f), cloth2 = new(0.75f, 0.7f, 0.58f), pants = new(0.27f, 0.22f, 0.17f), boot = new(0.25f, 0.17f, 0.11f), trim = new(0.6f, 0.48f, 0.25f), metal = new(0.6f, 0.62f, 0.66f);
        public int hstyle, beard, sex, hat, seed; // hstyle: 0 kısa 1 uzun 2 topuz/kuyruk 3 kel; hat: 0 yok 1 hasır 2 yazma
        public Wear wear;
        public bool elf, helmet, hood, shortSleeve, old, gloves, undead, skull;
        public float belly;
        public Color? tabard, apron, eyes;
        public string Key => $"{skin}{hair}{cloth}{cloth2}{pants}{boot}{trim}{metal}{hstyle}{beard}{sex}{hat}{seed}{wear}{elf}{helmet}{hood}{shortSleeve}{old}{gloves}{undead}{skull}{belly}{tabard}{apron}{eyes}";
    }

    public static readonly Color[] SKIN = { new(0.93f, 0.77f, 0.64f), new(0.84f, 0.64f, 0.49f), new(0.69f, 0.48f, 0.33f), new(0.5f, 0.33f, 0.22f), new(0.33f, 0.21f, 0.15f), new(0.79f, 0.84f, 0.75f) };
    public static readonly Color[] HAIR = { new(0.13f, 0.1f, 0.09f), new(0.29f, 0.18f, 0.1f), new(0.5f, 0.33f, 0.17f), new(0.74f, 0.57f, 0.29f), new(0.6f, 0.24f, 0.12f), new(0.8f, 0.78f, 0.74f), new(0.24f, 0.25f, 0.35f) };

    static Color K(Color c, float k) { var r = c * k; r.a = 1; return r; }
    static Transform Node(Transform p, string name, Vector3 pos) { var t = new GameObject(name).transform; t.SetParent(p, false); t.localPosition = pos; return t; }

    // ---------------------------------------------------------------- baş biçimi (baş kemiğine göre, çene 0.05, tepe 0.335)
    static readonly float[] HY = { 0.05f, 0.066f, 0.1f, 0.14f, 0.185f, 0.212f, 0.26f, 0.3f, 0.325f, 0.336f };
    static readonly float[] HX = { 0.034f, 0.052f, 0.073f, 0.084f, 0.089f, 0.091f, 0.09f, 0.074f, 0.045f, 0f };
    static readonly float[] HF = { 0.07f, 0.094f, 0.1f, 0.102f, 0.097f, 0.106f, 0.1f, 0.076f, 0.043f, 0f };
    static readonly float[] HB = { 0.02f, 0.045f, 0.075f, 0.098f, 0.108f, 0.112f, 0.112f, 0.094f, 0.06f, 0f };
    static Vector3 HeadP(float a, float y, float k, float floor, float jaw)
    {
        float yy = Mathf.Clamp(Mathf.Max(y, floor), HY[0], HY[^1]); int i = 0; while (i < HY.Length - 2 && yy > HY[i + 1]) i++;
        float t = Mathf.InverseLerp(HY[i], HY[i + 1], yy), s = Mathf.Sin(a * Mathf.Deg2Rad), c = Mathf.Cos(a * Mathf.Deg2Rad);
        float x = Mathf.Lerp(HX[i], HX[i + 1], t) * Mathf.Lerp(jaw, 1, Mathf.InverseLerp(0.1f, 0.19f, yy));
        s = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.9f);
        var p = new Vector3(x * s, y, (c >= 0 ? Mathf.Lerp(HF[i], HF[i + 1], t) : Mathf.Lerp(HB[i], HB[i + 1], t)) * c);
        var o = new Vector3(0, Mathf.Max(0.19f, floor), -0.005f);
        return new Vector3(o.x + (p.x - o.x) * k, y > o.y ? o.y + (y - o.y) * k : y, o.z + (p.z - o.z) * k);
    }
    // birinci şahıs el ve ön kol: yumruk orijinde (kabza +Y boyunca), kol -Z'ye uzanır
    public static GameObject Arm(Transform parent, Look o, bool left)
    {
        var L = new Loft(); var LS = new Loft(); var w = Loft.W(0); Rect rArm = Skin.Uv(Skin.ARM), rH = Skin.Uv(o.gloves ? Skin.LEATHER : Skin.FLESH), rLea = Skin.Uv(Skin.LEATHER); int s = left ? -1 : 1;
        var back = Quaternion.Euler(-90, 0, 0); // halka ekseni +Y -> -Z
        bool robe = o.wear == Wear.Robe;
        LS.Tube(new[] { Loft.R(0.03f, 0.023f, 0.029f, 0.029f, w), Loft.R(0.07f, 0.025f, 0.026f, 0.026f, w), Loft.R(0.12f, 0.028f, 0.028f, 0.028f, w) }, 8, rH, new Vector3(0.012f * s, 0, 0), back);
        float c = robe ? 0.055f : 0.036f;
        LS.Tube(new[] { Loft.R(0.1f, 0.025f, 0.025f, 0.025f, w, 0, 0), Loft.R(0.094f, c, c, c, w, 0, 0.02f), Loft.R(0.2f, c + 0.006f, c + 0.006f, c + 0.006f, w, 0, 0.2f), Loft.R(0.34f, c + 0.018f, c + 0.016f, c + 0.016f, w, 0, 0.4f), Loft.R(0.6f, c + 0.02f, c + 0.02f, c + 0.02f, w, 0, 0.8f), Loft.R(1.3f, c + 0.03f, c + 0.03f, c + 0.03f, w, 0, 1) }, 10, rArm, new Vector3(0.012f * s, 0, 0), back);
        if (!robe) LS.Tube(new[] { Loft.R(0.098f, c - 0.004f, c - 0.004f, c - 0.004f, w), Loft.R(0.1f, c + 0.005f, c + 0.005f, c + 0.005f, w), Loft.R(0.19f, c + 0.011f, c + 0.011f, c + 0.011f, w), Loft.R(0.194f, c, c, c, w) }, 10, rLea, new Vector3(0.012f * s, 0, 0), back); // bileklik
        var q = Quaternion.Euler(13, 0, 0); Vector3 P(float x, float y, float z) => q * new Vector3(x * s, y, z);
        L.Ell(P(0.022f, 0, -0.008f), new Vector3(0.019f, 0.045f, 0.036f), rH, w, q, 8, 4);
        for (int i = 0; i < 4; i++)
        {
            float y = -0.033f + i * 0.0215f, l = i == 0 ? 0.88f : 1;
            L.Path(new[] { P(0.03f, y, 0.012f), P(0.02f, y, 0.034f * l), P(-0.006f, y, 0.037f * l), P(-0.026f * l, y, 0.018f), P(-0.02f, y, -0.006f) }, f => 0.0115f - f * 0.002f, 6, rH, f => w, q * Vector3.up);
        }
        L.Path(new[] { P(0.022f, 0.03f, -0.026f), P(0.002f, 0.044f, -0.026f), P(-0.018f, 0.05f, -0.004f), P(-0.022f, 0.052f, 0.014f) }, f => 0.0125f, 6, rH, f => w);
        var g = new GameObject("ArmMesh"); g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = L.Build(false); g.AddComponent<MeshRenderer>().sharedMaterial = MatTex(PaintHuman(o), Color.white);
        // kol ayrı parça: silah dönerken omza doğru uzanmaya devam eder
        var sl = new GameObject("Sleeve"); sl.transform.SetParent(parent, false); sl.AddComponent<MeshFilter>().sharedMesh = LS.Build(false); sl.AddComponent<MeshRenderer>().sharedMaterial = g.GetComponent<MeshRenderer>().sharedMaterial;
        return g;
    }

    // ---------------------------------------------------------------- kemik adam: insan iskeletinin eklemlerine oturur, aynı animasyonları kullanır
    static Mesh boneMan; static readonly Look BoneLook = new() { skin = new Color(0.83f, 0.79f, 0.68f), skull = true, cloth = new Color(0.27f, 0.2f, 0.2f), wear = Wear.Rags };
    public static Material BoneMat() => MatTex(PaintHuman(BoneLook), Color.white);
    public static Mesh BoneMan(RigData d)
    {
        if (boneMan) return boneMan;
        var L = new Loft(); Rect rB = Skin.Uv(Skin.FLESH), rHead = Skin.Uv(Skin.HEAD), rSk = Skin.Uv(Skin.SKIRT), rLea = Skin.Uv(Skin.LEATHER); const float K = 2.26f;
        int I(string n) => d.idx[n]; Vector3 J(string n) => d.rest[I(n)].GetColumn(3);
        void Stick(Vector3 a, Vector3 b, float r, int bone)
        {
            var p = new List<Vector3>(); foreach (float f in new[] { 0f, 0.06f, 0.15f, 0.5f, 0.85f, 0.94f, 1f }) p.Add(Vector3.Lerp(a, b, f));
            float[] k = { 1.2f, 1.9f, 1f, 0.85f, 1f, 1.9f, 1.2f }; L.Path(p, f => r * K * k[Mathf.RoundToInt(f * 6)], 6, rB, f => Loft.W(bone));
        }
        int tor = I("torso"), pel = I("pelvis"), hed = I("head"); var wt = Loft.W(tor); var wp = Loft.W(pel);
        foreach (var e in new[] { "_L", "_R" })
        {
            int s = J("arm_upper" + e).x > 0 ? 1 : -1; Vector3 hip = J("leg_upper" + e), kn = J("leg_lower" + e), an = J("foot" + e), sh = J("arm_upper" + e), el = J("arm_lower" + e), pa = J("palm" + e);
            Stick(hip, kn + Vector3.up * 0.05f, 0.021f, I("leg_upper" + e)); Stick(kn - Vector3.up * 0.05f, an, 0.018f, I("leg_lower" + e)); var off = new Vector3(0.05f * s, -0.04f, -0.03f); Stick(kn + off, an + off * 0.8f, 0.009f, I("leg_lower" + e));
            L.Ell(kn + new Vector3(0, 0, 0.06f), new Vector3(0.055f, 0.06f, 0.035f), rB, Loft.W(I("leg_lower" + e)));
            L.Ell(an + new Vector3(0, -0.08f, -0.07f), new Vector3(0.055f, 0.08f, 0.075f), rB, Loft.W(I("foot" + e)));
            for (int t = -1; t <= 1; t++) L.Path(new[] { an, an + new Vector3(t * 0.035f, -0.07f, 0.16f), an + new Vector3(t * 0.06f, -0.14f, 0.4f) }, f => 0.028f, 5, rB, f => Loft.W(I("foot" + e)));
            Stick(sh, el, 0.016f, I("arm_upper" + e)); var n = Vector3.Cross(pa - el, Vector3.forward).normalized * 0.025f; Stick(el + n, pa + n, 0.011f, I("arm_lower" + e)); Stick(el - n, pa - n, 0.01f, I("arm_lower" + e));
            L.Ell(Vector3.Lerp(pa, J("middle_upper" + e), 0.3f), new Vector3(0.05f, 0.05f, 0.06f), rB, Loft.W(I("palm" + e)));
            foreach (var fi in new[] { "thumb", "index", "middle", "ring", "pinky" })
            {
                Vector3 f0 = J(fi + "_upper" + e), f1 = J(fi + "_lower" + e), f2 = f1 + (f1 - f0) * 1.1f;
                if (fi != "thumb") Stick(pa, f0, 0.0065f, I("palm" + e)); Stick(f0, f1, 0.0062f, I(fi + "_upper" + e)); Stick(f1, f2, 0.0055f, I(fi + "_lower" + e));
            }
            Stick(new Vector3(0.05f * s, sh.y + 0.02f, 0.16f), sh, 0.011f, I("shoulder" + e));
            L.Ell(new Vector3(0.22f * s, sh.y - 0.22f, -0.22f), new Vector3(0.11f, 0.17f, 0.03f), rB, Loft.W(I("shoulder" + e)), Quaternion.Euler(0, 0, 14 * s));
            L.Ell(new Vector3(0.18f * s, hip.y + 0.05f, 0), new Vector3(0.15f, 0.14f, 0.13f), rB, wp, Quaternion.Euler(20, 0, 25 * s));
        }
        float y0 = J("pelvis").y, y1 = J("head").y;
        for (int i = 0; i < 13; i++) { float f = i / 12f; L.Ell(new Vector3(0, Mathf.Lerp(y0, y1 + 0.02f, f), -0.1f + Mathf.Sin(f * 5f) * 0.05f), new Vector3(0.055f, 0.05f, 0.06f), rB, f < 0.25f ? wp : f > 0.93f ? Loft.W(hed) : wt, null, 6, 3); }
        for (int i = 0; i < 6; i++)
        {
            float y = y0 + 0.62f + i * 0.125f, rx = new[] { 0.25f, 0.3f, 0.33f, 0.33f, 0.29f, 0.22f }[i], end = i == 0 ? 120 : 165;
            foreach (int s in new[] { -1, 1 })
            {
                var p = new List<Vector3>(); for (int k = 0; k <= 6; k++) { float a = Mathf.Lerp(4, end, k / 6f) * Mathf.Deg2Rad; p.Add(new Vector3(Mathf.Sin(a) * rx * s, y - Mathf.Sin(a * 0.5f) * 0.11f, -0.05f - Mathf.Cos(a) * (a < 1.57f ? 0.13f : 0.23f))); }
                L.Path(p, f => 0.026f, 5, rB, f => wt);
            }
        }
        L.Ell(new Vector3(0, y0 + 0.9f, 0.17f), new Vector3(0.045f, 0.25f, 0.02f), rB, wt);
        const float HK = 2f; var h0 = new Vector3(0, 3.55f, 0.02f); var wh = Loft.W(hed);
        Vector3 S(float a, float y, float k) { var p = HeadP(a, y, k, 0, 0.78f); p.x *= 0.97f; return h0 + p * HK; }
        L.Shell(S, a => 0.05f, a => 0.336f, 1f, 16, 11, rHead, wh);
        foreach (int s in new[] { -1, 1 }) L.Ell(h0 + new Vector3(0.07f * s, 0.15f, 0.055f) * HK, new Vector3(0.036f, 0.026f, 0.07f), rB, wh, Quaternion.Euler(0, -25 * s, 0));
        L.Tube(new[] { Loft.R(y0 - 0.04f, 0.27f, 0.2f, 0.2f, wp, 0, 0), Loft.R(y0 - 0.02f, 0.33f, 0.25f, 0.25f, wp, 0, 0.3f), Loft.R(y0 + 0.06f, 0.32f, 0.24f, 0.24f, wp, 0, 0.7f), Loft.R(y0 + 0.07f, 0.26f, 0.19f, 0.19f, wp, 0, 1) }, 10, rLea);
        int lr = I("leg_upper" + (J("leg_upper_R").x > 0 ? "_R" : "_L")), ll = I("leg_upper" + (J("leg_upper_R").x > 0 ? "_L" : "_R"));
        L.Tube(new[] { Loft.R(y0 - 0.66f, 0.34f, 0.28f, 0.28f, wp, 0, 0), Loft.R(y0 - 0.68f, 0.4f, 0.33f, 0.33f, wp, 0, 0), Loft.R(y0 - 0.34f, 0.37f, 0.3f, 0.3f, wp, 0, 0.5f), Loft.R(y0, 0.32f, 0.24f, 0.24f, wp, 0, 1) }, 10, rSk, default, null, false, false, true, p => p.y > y0 - 0.1f || Mathf.Abs(p.x) < 0.05f ? wp : Loft.W(pel, p.x > 0 ? lr : ll, Mathf.Clamp01((y0 - p.y) * 1.1f)));
        boneMan = L.Build(true); boneMan.name = "boneman"; var bind = new Matrix4x4[d.bone.Length]; for (int i = 0; i < bind.Length; i++) bind[i] = d.rest[i].inverse; boneMan.bindposes = bind; return boneMan;
    }

    static readonly Dictionary<RigData, Mesh> ears = new();
    public static Mesh ElfEars(RigData d)
    {
        if (ears.TryGetValue(d, out var m) && m) return m;
        var L = new Loft(); var w = Loft.W(d.idx["head"]); foreach (int s in new[] { -1, 1 }) L.Path(new[] { new Vector3(0.185f * s, 3.87f, 0.0f), new Vector3(0.215f * s, 3.94f, -0.03f), new Vector3(0.27f * s, 4.06f, -0.09f) }, f => 0.045f * (1 - f * 0.9f), 5, new Rect(0, 0, 1, 1), f => w);
        m = L.Build(true); m.name = "ears"; var bind = new Matrix4x4[d.bone.Length]; for (int i = 0; i < bind.Length; i++) bind[i] = d.rest[i].inverse; m.bindposes = bind; return ears[d] = m;
    }

    // ---------------------------------------------------------------- indirilen silahlar: kabza orijinde, kendi ölçüsünde (karakter iskeletiyle aynı birim)
    static string PackName(string k) => k switch { "sword" => "one_handed_sword_1", "dagger" => "dagger_1", "mace" => "one_handed_mace_1", "axe" => "one_handed_axe_1", "staff" => "staff_1", "bow" => "bow_1", "shield" => "shield_1", _ => null };
    public static GameObject PackWeapon(string kind, bool glow) => RigData.Static("weapons", PackName(kind), glow ? new Color(0.75f, 0.5f, 1.3f) : Color.white, glow ? 0.6f : 0);
    static Quaternion PackGrip(string kind) => Quaternion.Euler(-90, 0, 0);

    // ---------------------------------------------------------------- doku boyama
    static readonly Dictionary<string, Texture2D> skinCache = new();
    static Texture2D PaintHuman(Look o)
    {
        if (skinCache.TryGetValue(o.Key, out var tx) && tx) return tx;
        var p = new Skin(o.seed * 7 + 11); Color steel = o.metal, lea = o.wear == Wear.Leather ? o.cloth : o.boot; var mailC = K(steel, 0.85f);
        bool armored = o.wear is Wear.Surcoat or Wear.Mail or Wear.Plate, fem = o.sex == 1;
        float AX(RectInt r, int x) => Loft.InvU((x + 0.5f) / r.width);
        // ---- yüz (Shell açıyı düz eşler: 64 px = 360 derece)
        p.Fill(Skin.HEAD, (x, y) =>
        {
            float a = -180 + 360f * (x + 0.5f) / 64; float yy = 0.05f + (y + 0.5f) / 64 * 0.286f; var c = p.Flesh(o.skin, x, y); float aa = Mathf.Abs(a);
            return FacePixel(o, p, c, a, aa, yy, x, y);
        });
        // ---- gövde
        p.Fill(Skin.TORSO, (x, y) =>
        {
            float a = AX(Skin.TORSO, x), aa = Mathf.Abs(a), yy = -0.1f + (y + 0.5f) / 64 * 0.71f; var c = p.Cloth(o.cloth, x, y); float ao = Mathf.Lerp(0.8f, 1, Mathf.InverseLerp(0.1f, 0.3f, yy)) * (aa > 75 && aa < 105 && yy < 0.48f ? 0.82f : 1);
            switch (o.wear)
            {
                case Wear.Tunic:
                    if (yy > 0.47f && aa < (yy - 0.47f) * 260) c = p.Flesh(o.skin, x, y); else if (yy > 0.455f && aa < (yy - 0.455f) * 260 + 6) c = K(o.trim, 0.9f);
                    if (yy > 0.36f && yy < 0.47f && aa < 1.6f) c = K(o.cloth, 0.5f); if (yy > 0.36f && yy < 0.47f && aa < 7 && y % 4 == 0) c = K(o.cloth2, 0.95f);
                    break;
                case Wear.Vest:
                    float op = 14 + Mathf.Max(0, yy - 0.3f) * 60;
                    if (aa < op) { c = p.Cloth(o.cloth2, x, y, 0.7f); if (yy > 0.49f && aa < (yy - 0.49f) * 300) c = p.Flesh(o.skin, x, y); if (aa < 10 && yy < 0.42f && (y + (int)aa / 3) % 5 == 0) c = K(lea, 0.7f); }
                    else { c = p.Leather(o.cloth, x, y); if (aa < op + 5) c = K(o.cloth, 0.6f); else if (aa < op + 9 && y % 3 == 0) c = K(o.cloth, 1.35f); if (aa > 60 && aa < 64) c = K(o.cloth, 0.6f); }
                    break;
                case Wear.Dress:
                    if (yy > 0.43f) { c = p.Cloth(o.cloth2, x, y, 0.7f); if (yy > 0.5f && aa < 75) c = p.Flesh(o.skin, x, y); else if (yy > 0.485f && aa < 80) c = K(o.cloth2, 0.72f); }
                    else if (yy > 0.4f && yy < 0.42f) c = K(o.trim, 1);
                    else if (aa < 12) { c = p.Cloth(o.cloth2, x, y, 0.4f); if ((y + (int)(aa / 3)) % 4 == 0) c = K(o.cloth, 0.55f); }
                    else if (aa < 16 || aa > 48 && aa < 52) c = K(o.cloth, 0.62f);
                    break;
                case Wear.Robe:
                    if (aa < 7) c = p.Cloth(o.trim, x, y, 0.5f); else if (aa < 10) c = K(o.cloth, 0.55f);
                    break;
                case Wear.Surcoat:
                    if (aa > 62 && aa < 118 || yy > 0.53f) c = p.Mail(mailC, x, y);
                    else
                    {
                        c = p.Cloth(o.tabard ?? o.cloth, x, y, 0.8f); float ex = a / 24, ey = (yy - 0.32f) / 0.085f;
                        if (Mathf.Abs(ex) + Mathf.Abs(ey) < 1.15f) c = Mathf.Abs(ex) + Mathf.Abs(ey) > 0.85f || Mathf.Abs(ex) < 0.16f || Mathf.Abs(ey) < 0.14f ? K(o.trim, 1.15f) : c; // arma
                        if (aa > 56 && aa <= 62) c = K(o.trim, 0.85f);
                    }
                    break;
                case Wear.Leather:
                    c = p.Leather(o.cloth, x, y); if (aa > 33 && aa < 37 || yy > 0.3f && yy < 0.312f || aa < 1.6f) c = K(o.cloth, 0.5f); else if ((aa > 38 && aa < 42 || yy > 0.315f && yy < 0.327f) && (x + y) % 3 == 0) c = K(o.trim, 1.1f);
                    if (Mathf.Abs(a - (yy - 0.28f) * 190) < 8) { c = p.Leather(K(o.cloth, 0.55f), x, y); }
                    if (yy > 0.54f) c = p.Cloth(o.cloth2, x, y);
                    break;
                case Wear.Mail: c = p.Mail(steel, x, y); if (Mathf.Abs(a - (yy - 0.28f) * 190) < 9) c = p.Leather(o.boot, x, y); break;
                case Wear.Plate:
                    c = p.Metal(steel, x, y); c = K(c, 1.12f - aa / 90 * 0.4f); if (aa < 2 || yy > 0.2f && yy < 0.213f || yy > 0.3f && yy < 0.312f && aa < 60) c = K(steel, 0.4f); else if (aa < 5) c = K(steel, 1.3f);
                    break;
                case Wear.Rags: if (p.N(x * 0.2f, y * 0.2f + 50) > 0.68f) c = K(p.Flesh(o.skin, x, y), 0.8f); else if (p.N(x * 0.15f + 80, y * 0.15f) > 0.62f) c = K(c, 0.65f); if (yy > 0.48f && aa < 55) c = p.Flesh(o.skin, x, y); break;
            }
            if (o.apron.HasValue) { if (aa < 46 && yy < 0.42f) c = aa > 42 || yy > 0.405f ? K(o.apron.Value, 0.6f) : p.Leather(o.apron.Value, x, y); else if (aa > 24 && aa < 33) c = K(o.apron.Value, 0.8f); }
            return K(c, ao);
        });
        // ---- kol: altta bilek, üstte omuz
        p.Fill(Skin.ARM, (x, y) =>
        {
            float f = (y + 0.5f) / 48; Color c;
            if (armored) c = o.wear == Wear.Plate && f < 0.42f ? p.Metal(steel, x, y) : p.Mail(mailC, x, y);
            else if (o.wear is Wear.Vest or Wear.Dress or Wear.Leather) c = p.Cloth(o.cloth2, x, y);
            else c = p.Cloth(o.cloth, x, y);
            if (o.shortSleeve && f < 0.47f) c = f > 0.44f ? K(o.cloth2, 0.6f) : p.Flesh(o.skin, x, y);
            else if (!armored && f < 0.09f) c = K(o.wear is Wear.Robe or Wear.Tunic ? o.trim : o.cloth2, 0.85f);
            else if (!armored && f > 0.4f && f < 0.5f && p.N(x * 0.3f, y) > 0.5f) c = K(c, 0.8f);
            return c;
        });
        p.Fill(Skin.LEG, (x, y) => { float f = (y + 0.5f) / 48; var c = o.undead || o.wear != Wear.Plate ? p.Cloth(o.pants, x, y) : p.Metal(K(steel, 0.9f), x, y); if (o.undead && p.N(x * 0.25f, y * 0.2f + 20) > 0.66f) c = p.Flesh(o.skin, x, y); return K(c, f > 0.4f && f < 0.46f ? 0.82f : 1); });
        p.Fill(Skin.SKIRT, (x, y) =>
        {
            float a = AX(Skin.SKIRT, x), aa = Mathf.Abs(a), f = (y + 0.5f) / 48; Color c;
            if (o.wear == Wear.Surcoat) c = aa < 58 || aa > 125 ? p.Cloth(o.tabard ?? o.cloth, x, y) : p.Mail(mailC, x, y);
            else if (o.wear is Wear.Mail) c = p.Mail(steel, x, y);
            else if (o.wear is Wear.Plate) c = p.Leather(K(o.cloth, 1), x, y);
            else if (o.wear is Wear.Leather or Wear.Vest) { c = p.Leather(o.cloth, x, y); if (x % 10 == 0) c = K(o.cloth, 0.5f); }
            else c = p.Cloth(o.cloth, x, y, 1.25f);
            if (o.wear == Wear.Rags || o.undead || o.skull) { if (f < 0.35f * p.N(x * 0.5f, 3) + 0.05f) c = K(c, 0.35f); }
            else if (f < 0.07f && o.wear is Wear.Tunic or Wear.Robe or Wear.Dress && f < 0.07f) c = K(o.trim, 0.9f); else if (f < 0.1f) c = K(c, 0.7f);
            if (o.wear == Wear.Robe && aa < 6) c = p.Cloth(o.trim, x, y, 0.5f);
            if (o.apron.HasValue && aa < 52 && f > 0.16f) c = aa > 48 || f < 0.19f ? K(o.apron.Value, 0.6f) : p.Leather(o.apron.Value, x, y);
            return K(c, Mathf.Lerp(0.78f, 1, Mathf.Clamp01(f * 1.6f)));
        });
        // ---- küçük kareler
        p.Fill(Skin.HAIR, (x, y) => K(o.hair, 0.62f + 0.55f * Mathf.Floor(p.N(x * 0.75f, y * 0.12f) * 5) / 4 + (Skin.H(x, y / 3, 5) - 0.5f) * 0.12f - (y < 3 ? 0.15f : 0)));
        p.Fill(Skin.METAL, (x, y) => { var c = p.Metal(steel, x, y); return y < 3 || x % 16 == 0 ? K(c, 0.62f) : y == 4 && x % 4 == 1 ? K(steel, 1.3f) : c; });
        p.Fill(Skin.LEATHER, (x, y) => { var c = p.Leather(lea, x, y); return y < 3 || y > 28 ? K(c, 0.65f) : y == 27 && x % 3 == 0 ? K(lea, 1.5f) : c; });
        p.Fill(Skin.CLOTH, (x, y) => K(p.Cloth(o.hood ? K(o.cloth, 0.8f) : o.hat == 2 ? o.trim : o.cloth2, x, y), y < 3 ? 0.7f : 1));
        p.Fill(Skin.FLESH, (x, y) => { var c = p.Flesh(o.skin, x, y); if (o.skull && p.N(x * 0.5f, y * 0.5f) > 0.7f) c = K(c, 0.78f); return c; });
        p.Fill(Skin.MAIL, (x, y) => p.Mail(mailC, x, y));
        p.Fill(Skin.TRIM, (x, y) => o.hat == 1 ? K(new Color(0.76f, 0.63f, 0.36f), (x + y) % 4 < 2 ? 0.82f : 1.03f) : p.Cloth(armored ? K(steel, 0.8f) : o.trim, x, y, 0.7f));
        p.Fill(Skin.DARK, (x, y) => new Color(0.06f, 0.05f, 0.05f));
        return skinCache[o.Key] = p.Done("skin_" + skinCache.Count + "_" + o.seed);
    }

    static Color FacePixel(Look o, Skin p, Color c, float a, float aa, float y, int x, int py)
    {
        float s = Mathf.Sin(a * Mathf.Deg2Rad) * 0.09f, ax = Mathf.Abs(s); if (aa > 90) ax = 1; // metre cinsinden yüz düzlemi
        var hair = p.Cloth(o.hair, x, py, 1);
        if (o.skull)
        {
            float ex = (ax - 0.036f) / 0.021f, ey = (y - 0.184f) / 0.021f; c = K(c, 1.02f - aa / 600);
            if (ex * ex + ey * ey < 1) return new Color(0.05f, 0.03f, 0.05f); if (ex * ex + ey * ey < 1.7f) return K(c, 0.72f);
            if (ax < 0.011f - Mathf.Abs(y - 0.137f) * 0.35f && y > 0.122f && y < 0.152f) return new Color(0.07f, 0.05f, 0.06f);
            if (y > 0.076f && y < 0.104f && ax < 0.05f) return Mathf.Abs(y - 0.09f) < 0.003f || x % 2 == 0 ? new Color(0.16f, 0.12f, 0.1f) : K(c, 1.06f);
            if (p.N(x * 0.5f, py * 0.5f) > 0.74f) c = K(c, 0.78f);
            return c;
        }
        // kafa derisi: saçın altı
        if (o.hstyle != 3 && (aa > 88 && y > 0.13f || y > 0.272f)) return hair;
        if (o.hstyle == 3 && !o.undead && aa > 78 && y > 0.12f && y < 0.215f) return hair;
        if (y < 0.066f) c = K(c, 0.78f); else if (aa > 55) c = K(c, 0.9f);
        // çukurlar, yanak, burun gölgesi
        { float ex = (ax - 0.035f) / 0.027f, ey = (y - 0.19f) / 0.018f; if (ex * ex + ey * ey < 1) c = K(c, o.undead ? 0.5f : o.old ? 0.76f : 0.86f); }
        { float ex = (ax - 0.048f) / 0.02f, ey = (y - 0.138f) / 0.018f; if (ex * ex + ey * ey < 1) c = o.undead ? K(c, 0.72f) : new Color(Mathf.Min(1, c.r * 1.03f), c.g * 0.91f, c.b * 0.89f, 1); }
        if (ax > 0.012f && ax < 0.021f && y > 0.13f && y < 0.185f) c = K(c, 0.86f);
        if (ax < 0.017f && y > 0.125f && y < 0.134f) c = K(c, 0.66f);
        if (o.old && (Mathf.Abs(y - 0.237f) < 0.0025f || Mathf.Abs(y - 0.252f) < 0.0025f) && ax < 0.045f) c = K(c, 0.78f);
        if (o.old && Mathf.Abs(ax - 0.03f - (0.13f - y) * 0.4f) < 0.003f && y > 0.09f && y < 0.13f) c = K(c, 0.75f);
        // göz: 4 piksel geniş
        if (ax > 0.02f && ax < 0.052f && y > 0.1755f && y < 0.1935f)
        {
            if (o.eyes.HasValue) c = new Color(0.05f, 0.04f, 0.05f);
            else if (y > 0.1885f) c = K(o.hair, 0.35f);
            else { int seed = Mathf.Abs(o.seed) % 4; var iris = new[] { new Color(0.22f, 0.13f, 0.07f), new Color(0.2f, 0.34f, 0.5f), new Color(0.22f, 0.36f, 0.2f), new Color(0.12f, 0.09f, 0.08f) }[seed]; c = ax > 0.029f && ax < 0.042f ? iris : new Color(0.88f, 0.86f, 0.82f); }
        }
        // kaş
        float by = 0.204f + (o.sex == 1 ? 0.003f : 0) - Mathf.Abs(ax - 0.036f) * 0.22f;
        if (ax > 0.015f && ax < 0.058f && y > by && y < by + (o.sex == 1 ? 0.0045f : 0.0085f) && !o.undead) c = K(o.hair, 0.72f);
        // ağız
        if (ax < 0.026f && y > 0.0955f && y < 0.1f) c = K(c, o.undead ? 0.3f : 0.48f);
        else if (ax < 0.02f && y > 0.0865f && y <= 0.0955f) c = o.sex == 1 ? new Color(0.68f, 0.32f, 0.29f) : new Color(c.r * 0.9f, c.g * 0.74f, c.b * 0.72f, 1);
        else if (ax < 0.018f && y >= 0.1f && y < 0.105f) c = o.sex == 1 ? new Color(0.62f, 0.3f, 0.28f) : K(c, 0.82f);
        // bıyık, sakal, kirli sakal
        if (o.sex == 0 && !o.undead)
        {
            bool mous = ax < 0.034f && y > 0.103f && y < 0.122f - ax * 0.2f, chin = y < 0.084f || ax > 0.036f && y < 0.085f + (ax - 0.036f) * 1.6f;
            if (o.beard > 0 && (mous || chin) && aa < 88) c = K(hair, 0.95f);
            else if (o.beard == 0 && o.seed % 2 == 0 && (mous || chin || y < 0.12f && ax > 0.03f) && aa < 80) c = Color.Lerp(c, o.hair, (x + py) % 2 == 0 ? 0.28f : 0.14f);
        }
        if (o.hood && y < 0.142f && aa < 100) c = p.Cloth(K(o.cloth2, 0.9f), x, py); // haydut: yüz bezi
        if (o.undead && p.N(x * 0.4f, py * 0.4f + 9) > 0.72f) c = new Color(c.r * 0.75f, c.g * 0.5f, c.b * 0.45f, 1);
        return c;
    }

    // ---------------------------------------------------------------- yaratıklar
    static GameObject Part(Transform p, Loft l, Material m)
    {
        var g = new GameObject("Fur"); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = l.Build(false);
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
    }

    static Texture2D PaintFur(string kind, Color c)
    {
        string key = "fur_" + kind; if (skinCache.TryGetValue(key, out var t) && t) return t;
        var p = new Skin(kind.Length * 13);
        // dokunun ön yarısı gövdenin karnına denk gelir (boru ekseni yatırılınca f = alt)
        Color Fur(int x, int y, float w, float k) { float a = Mathf.Abs((x + 0.5f) / w - 0.5f) * 2; float n = Mathf.Floor(p.N(x * 0.7f, y * 0.22f) * 5) / 4; return K(c, k * (0.68f + n * 0.42f) * (a < 0.35f ? 1.35f : a > 0.8f ? 0.78f : 1)); }
        bool slime = kind == "crawler";
        Color Sl(int x, int y) { float n = p.N(x * 0.22f, y * 0.22f); var k = K(c, 0.6f + Mathf.Floor(n * 6) / 5 * 0.75f); return y % 8 == 0 ? K(k, 0.6f) : Skin.H(x, y, 4) > 0.965f ? new Color(0.85f, 0.45f, 0.95f) : k; }
        p.Fill(new RectInt(0, 0, Skin.WD, Skin.HT), (x, y) => slime ? Sl(x, y) : Fur(x % 64, y, 64, 1));
        p.Fill(Skin.HAIR, (x, y) => slime ? K(c, 0.4f) : Fur(x, y, 32, 0.75f)); p.Fill(Skin.DARK, (x, y) => new Color(0.07f, 0.06f, 0.07f)); p.Fill(Skin.FLESH, (x, y) => p.Flesh(new Color(0.62f, 0.42f, 0.42f), x, y)); p.Fill(Skin.TRIM, (x, y) => new Color(0.86f, 0.83f, 0.72f));
        return skinCache[key] = p.Done(key);
    }

    public static GameObject Creature(string kind, Color c)
    {
        if (kind != "crawler") return BeastRig.Make(kind, c);
        var root = new GameObject("Creature-" + kind); var body = Node(root.transform, "Body", Vector3.zero); var mat = MatTex(PaintFur(kind, c), Color.white); var w = Loft.W(0);
        Rect rB = Skin.Uv(Skin.TORSO), rH = Skin.Uv(Skin.HEAD), rL = Skin.Uv(Skin.HAIR), rD = Skin.Uv(Skin.DARK), rP = Skin.Uv(Skin.FLESH), rT = Skin.Uv(Skin.TRIM);
        var fwd = Quaternion.Euler(90, 0, 0); // halka ekseni +Z; f = alt, b = üst
        Loft.Rg Z(float z, float x, float dn, float up, float cy = 0) => new() { y = z, x = x, f = dn, b = up, cz = -cy, v = -1, w = w };
        {
            var L = new Loft(); var rs = new List<Loft.Rg>(); for (int i = 0; i <= 14; i++) { float f = i / 14f, r = Mathf.Sin(Mathf.Lerp(0.25f, 2.75f, f)) * 0.3f * (i % 2 == 0 ? 1 : 0.88f); rs.Add(Z(-0.85f + f * 1.4f, r * 1.15f, r * 0.75f, r * 0.9f, f * 0.08f)); }
            L.Tube(rs, 10, rB, new Vector3(0, 0.34f, 0), fwd, true, true);
            for (int i = 0; i < 6; i++) { float z = -0.6f + i * 0.18f, h = 0.34f + 0.25f * Mathf.Sin(0.4f + i * 0.42f); L.Path(new[] { new Vector3(0, h - 0.05f, z), new Vector3(0, h + 0.08f, z - 0.05f), new Vector3(0, h + 0.17f, z - 0.13f) }, f => 0.036f * (1 - f * 0.9f), 5, rT, f => w); }
            foreach (int s in new[] { -1, 1 }) L.Path(new[] { new Vector3(0.09f * s, 0.32f, 0.5f), new Vector3(0.17f * s, 0.27f, 0.63f), new Vector3(0.05f * s, 0.23f, 0.74f) }, f => 0.032f * (1 - f * 0.8f), 5, rT, f => w);
            Part(body, L, mat);
            Sphere(body, 0.075f, new Vector3(0, 0.46f, 0.5f), new Color(0.8f, 0.25f, 0.9f), 0.6f); foreach (int s in new[] { -1, 1 }) Sphere(body, 0.04f, new Vector3(0.12f * s, 0.43f, 0.47f), new Color(0.8f, 0.25f, 0.9f), 0.6f);
            for (int i = 0; i < 6; i++)
            {
                int s = i % 2 == 1 ? 1 : -1; var leg = Node(body, "Leg" + i, new Vector3(0.24f * s, 0.36f, 0.3f - (i / 2) * 0.32f)); var G = new Loft();
                G.Path(new[] { Vector3.zero, new Vector3(0.2f * s, 0.13f, 0.01f), new Vector3(0.36f * s, 0.02f, 0.02f), new Vector3(0.46f * s, -0.34f, 0.03f) }, f => 0.05f * (1 - f * 0.8f), 5, rL, f => w); Part(leg, G, mat);
            }
        }
        return root;
    }
}
