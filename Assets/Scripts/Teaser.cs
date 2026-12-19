using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

// --auto=teaser: 60 saniyelik tanıtım çekimi. Susan Kalp, zindan, yerler, dağların üstünden uçuş, sonda logo ve yıl. Kesmeler müziğin akorlarında. Kareler --out klasörüne yazılır (30 fps).
// --preview: yalnızca birkaç kare çeker.
public static class Teaser
{
    // 2.39 geniş perde bantları
    static void Bars(Transform root) { foreach (int k in new[] { 0, 1 }) { var b = new GameObject("Bar").AddComponent<Image>(); b.color = Color.black; b.transform.SetParent(root, false); var r = b.rectTransform; const float H = 0.128f; r.anchorMin = new Vector2(0, k == 0 ? 0 : 1 - H); r.anchorMax = new Vector2(1, k == 0 ? H : 1); r.offsetMin = r.offsetMax = Vector2.zero; } }

    // Mystic Abyss II'nin bittiği yer: Kalp giderek seyrelen atışlarla susar. Atış anları müzikle aynıdır (teaser_music.py).
    static readonly float[] BEATS = { 1.4f, 2.7f, 4.3f, 6.4f, 9.2f }; const float CUT = 12.5f, S1 = 13, S2 = 18.5f, S3 = 23.6f, S4 = 28.7f, S5 = 33.4f, FLY = 37.4f;
    static float Beat(float t) { float b = 0; foreach (var s in BEATS) foreach (var (o, g) in new[] { (0f, 1f), (0.27f, 0.7f) }) { float d = t - s - o; if (d >= 0) b = Mathf.Max(b, g * Mathf.Min(1, d / 0.05f) * Mathf.Exp(-Mathf.Max(0, d - 0.05f) * (s > 9 ? 1.5f : 3.6f))); } return b; }

    static void Stage(out Camera cam)
    {
        var p = PlayerController.I; Main.I.story.enabled = false; UI.I.ShowHud(false); UI.I.SetBlack(0); p.invuln = true; p.frozen = true; p.vm.gameObject.SetActive(false); if (p.model) p.model.gameObject.SetActive(false); p.cc.enabled = false; p.enabled = false; foreach (var e in Enemy.All.ToArray()) e.gameObject.SetActive(false); cam = p.cam; cam.transform.SetParent(null, true);
    }
    static IEnumerator Grab(string path) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(path, tx.EncodeToJPG(96)); Object.Destroy(tx); }
    static Image BlackCard() { var cv = new GameObject("TeaserUI").AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 50; var i = new GameObject("B").AddComponent<Image>(); i.transform.SetParent(cv.transform, false); i.rectTransform.anchorMin = Vector2.zero; i.rectTransform.anchorMax = Vector2.one; i.rectTransform.offsetMin = i.rectTransform.offsetMax = Vector2.zero; return i; }

    public static IEnumerator Heart()
    {
        var m = Main.I; var d = m.dungeon; string o = m.Arg("out"); bool pre = m.HasArg("preview"); Directory.CreateDirectory(o); Stage(out var cam); cam.fieldOfView = 40; var black = BlackCard(); Bars(black.transform.parent); var c = d.heartPos + new Vector3(0, 2.15f, 0.6f);
        Time.captureFramerate = 30; int total = (int)(CUT * 30), step = pre ? 42 : 1; for (int i = 0; i < 20; i++) yield return null;
        for (int f = 0; f < total; f += step)
        {
            float t = f / 30f, k = t / CUT; d.teaserBeat = Beat(t); var pos = c + Quaternion.Euler(Mathf.Lerp(3, -3.5f, k), Mathf.Lerp(-18, 6, k), 0) * new Vector3(0, 0, -Mathf.Lerp(11.5f, 8.2f, k)); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(c - pos));
            black.color = new Color(0, 0, 0, t < 1.2f ? 1 - t / 1.2f : Mathf.SmoothStep(0, 1, (t - 9.9f) / 1.5f)); yield return null; yield return Grab($"{o}/f{f / step:00000}.jpg");
        }
        // meşaleli, ıslak dehliz; uçta bekleyen ölüler
        Vector3 C(int r, int cc) => new((cc + 0.5f) * 4, 0, -(r + 0.5f) * 4); foreach (var (r, cc, z) in new[] { (7, 11, 0.75f), (7, 12, -0.85f), (7, 13, 0.2f) }) { var e = Enemy.Spawn("skeleton", C(r, cc) + new Vector3(0, 0.1f, z), d.transform, 1); e.calm = true; e.transform.rotation = Quaternion.Euler(0, -90, 0); }
        PlayerController.I.transform.position = C(7, 5); d.teaserBeat = -1; cam.fieldOfView = 46; for (int i = 0; i < 45; i++) yield return null; int n0 = total / step, f0 = total; if (!pre) f0 = total;
        for (int f = f0, q = n0; f < (int)(S2 * 30); f += step, q++)
        {
            float t = f / 30f, k = Mathf.Clamp01((t - S1) / (S2 - S1)); PlayerController.I.transform.position = C(7, 6); var pos = Vector3.Lerp(C(7, 5) + new Vector3(1.2f, 0.7f, 0.05f), C(7, 8) + new Vector3(1, 1.1f, 0), Mathf.SmoothStep(0, 1, k * 0.9f + 0.05f)); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(C(7, 14) + new Vector3(0, 1.45f, 0) - pos));
            black.color = new Color(0, 0, 0, Mathf.Max(1 - Mathf.SmoothStep(0, 1, (t - S1) / 0.9f), Mathf.SmoothStep(0, 1, (t - S2 + 0.35f) / 0.33f))); yield return null; yield return Grab($"{o}/f{q:00000}.jpg");
        }
        Debug.Log("[test] teaser kalp bitti"); Application.Quit();
    }

    // 12.5-60 sn: bembeyaz sisten çıkış, sisin dağılması, Halden Geçidi ve sarp dağlar; logo manzaranın üstünde belirir
    public static IEnumerator Run(string dir)
    {
        var m = Main.I; var p = PlayerController.I; var w = m.world; string o = m.Arg("out"); bool pre = m.HasArg("preview"); Directory.CreateDirectory(o); Stage(out var cam); cam.fieldOfView = 43; cam.farClipPlane = 4200; cam.nearClipPlane = 0.3f;
        Vector3 A = new(255, 0, 95), B = new(425, 0, -10);
        var cv = new GameObject("TeaserUI").AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 50; var cs = cv.gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); var cards = UI.TeaserCards(cv.transform); Bars(cv.transform);
        float ya = w.RawHeight(A.x, A.z), top = -99; for (int i = 0; i <= 40; i++) { var q = Vector3.Lerp(A, B, i / 40f); for (int k = -2; k <= 2; k++) top = Mathf.Max(top, w.RawHeight(q.x, q.z + k * 14)); }
        Time.captureFramerate = 30; int n0 = (int)(S2 * 30), step = pre ? 60 : 1, qn = 0; cards.dim.color = Color.clear; cards.logo.alpha = cards.year.alpha = 0;
        // yerler: (başlangıç, bitiş, saat, merkez, kamera baş, kamera son, bakış)
        foreach (var (t0, t1, hour, o0, c0, c1, look, fov) in new[] {
            (S2, S3, 6.7f, World.ABYSS, new Vector3(-9, 1.1f, 27), new Vector3(-4.5f, 2.1f, 20), new Vector3(0.5f, 3.2f, -6), 44f),
            (S3, S4, 19.35f, World.DUNMERE, new Vector3(5.5f, 1.5f, -16.5f), new Vector3(2.5f, 2.4f, -12.5f), new Vector3(-1.5f, 4.2f, 14), 50f),
            (S4, S5, 16.9f, World.VARNHOLD, new Vector3(-88, 1.2f, -9), new Vector3(-75, 2.4f, -4), new Vector3(-50, 6.4f, 0), 42f),
            (S5, FLY, 18.7f, World.TOWER, new Vector3(6.6f, 1.1f, 4.6f), new Vector3(9.2f, 1.5f, 2.6f), new Vector3(13.5f, 1.55f, 2), 46f) })
        {
            cards.black.color = Color.black; cam.fieldOfView = fov; Vector3 P(Vector3 l) { var g0 = w.Ground(o0 + new Vector3(l.x, 0, l.z)); g0.y += l.y; return g0; }
            p.transform.position = P(c0); Game.SetTime(hour); for (int i = 0; i < 90 || w.Busy && i < 900; i++) { cam.transform.SetPositionAndRotation(P(c0), Quaternion.LookRotation(P(look) - P(c0))); yield return null; }
            for (int f = Mathf.CeilToInt(t0 * 30); f < Mathf.CeilToInt(t1 * 30); f += step)
            {
                float t = f / 30f, k = (t - t0) / (t1 - t0); var pos = Vector3.Lerp(P(c0), P(c1), k * 0.85f + 0.15f * Mathf.SmoothStep(0, 1, k)); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(P(look) - pos) * Quaternion.Euler(Mathf.Sin(t * 0.9f) * 0.12f, Mathf.Sin(t * 0.63f) * 0.15f, 0)); p.transform.position = P(c0); Game.SetTime(hour + (t - t0) / 60);
                cards.black.color = new Color(0, 0, 0, Mathf.Max(1 - Mathf.SmoothStep(0, 1, (t - t0) / 0.4f), Mathf.SmoothStep(0, 1, (t - t1 + 0.36f) / 0.33f))); yield return null; yield return Grab($"{o}/f{qn++:00000}.jpg");
            }
        }
        cards.black.color = Color.black; w.BuildVista(A); cam.fieldOfView = 43; p.transform.position = w.Ground(A); n0 = Mathf.CeilToInt(FLY * 30); World.vistaWhite = 1; World.vistaFog = 0.03f; for (int i = 0; i < 60 || w.Busy && i < 900; i++) { cam.transform.position = new Vector3(A.x, top + 26, A.z); yield return null; }
        for (int f = n0; f < 1800; f += step)
        {
            float t = f / 30f, u = (t - FLY) / (60 - FLY), e = 1 - (1 - u) * (1 - u) * 0.6f - 0.4f * (1 - u); var g = Vector3.Lerp(A, B, e); g.y = top + Mathf.Lerp(26, 62, Mathf.SmoothStep(0, 1, u * 1.15f));
            cam.transform.SetPositionAndRotation(g, Quaternion.Euler(Mathf.Lerp(6.5f, 1.4f, Mathf.SmoothStep(0, 1, u * 1.3f)) + Mathf.Sin(t * 0.5f) * 0.15f, Mathf.Lerp(112, 103, Mathf.SmoothStep(0, 1, u)), Mathf.Sin(t * 0.31f) * 0.3f)); p.transform.position = new Vector3(g.x, w.Height(g.x, g.z), g.z);
            float clear = Mathf.SmoothStep(0, 1, (t - FLY + 0.3f) / 6f); World.vistaWhite = 1 - Mathf.SmoothStep(0, 1, (t - FLY - 0.4f) / 5.5f); World.vistaFog = 0.00042f + 0.03f * Mathf.Pow(1 - clear, 7) + 0.0035f * (1 - clear);
            Game.SetTime(float.Parse(m.Arg("ttime"), System.Globalization.CultureInfo.InvariantCulture) + (t - FLY) / 60);
            cards.black.color = new Color(0, 0, 0, t < 45 ? 1 - Mathf.SmoothStep(0, 1, (t - FLY) / 0.7f) : Mathf.SmoothStep(0, 1, (t - 58.3f) / 1.4f)); cards.dim.color = new Color(0.02f, 0.02f, 0.05f, 0.22f * Mathf.SmoothStep(0, 1, (t - 45.5f) / 3));
            cards.logo.alpha = Mathf.SmoothStep(0, 1, (t - 46) / 2.6f); cards.year.alpha = Mathf.SmoothStep(0, 1, (t - 53.2f) / 1.2f);
            float q0 = Mathf.Max(t < 57 ? 0 : Mathf.Exp(-(t - 57) * 2.4f), t < 57.27f ? 0 : 0.8f * Mathf.Exp(-(t - 57.27f) * 2.4f)); cards.eye.color = Color.Lerp(new Color(0.4f, 0.14f, 0.72f), new Color(1, 0.08f, 0.2f), q0); cards.eye.transform.localScale = Vector3.one * (1 + q0 * 0.12f);
            int wait = 0; do { yield return null; wait++; } while ((w.Busy || pre && wait < 30) && wait < 400);
            yield return Grab($"{o}/f{qn++:00000}.jpg");
        }
        Debug.Log("[test] teaser bitti"); Application.Quit();
    }
}
