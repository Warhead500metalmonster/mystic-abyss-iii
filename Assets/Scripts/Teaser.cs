using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

// --auto=teaser: 60 saniyelik tanıtım çekimi. Tek plan uçuş, sonda logo ve yıl. Kareler --out klasörüne yazılır (30 fps).
// --preview: yalnızca birkaç kare çeker.
public static class Teaser
{
    // 2.39 geniş perde bantları
    static void Bars(Transform root) { foreach (int k in new[] { 0, 1 }) { var b = new GameObject("Bar").AddComponent<Image>(); b.color = Color.black; b.transform.SetParent(root, false); var r = b.rectTransform; const float H = 0.128f; r.anchorMin = new Vector2(0, k == 0 ? 0 : 1 - H); r.anchorMax = new Vector2(1, k == 0 ? H : 1); r.offsetMin = r.offsetMax = Vector2.zero; } }

    // Mystic Abyss II'nin bittiği yer: Kalp giderek seyrelen atışlarla susar. Atış anları müzikle aynıdır (teaser_music.py).
    static readonly float[] BEATS = { 1.4f, 2.7f, 4.3f, 6.4f, 9.2f }; const float CUT = 12.5f;
    static float Beat(float t) { float b = 0; foreach (var s in BEATS) foreach (var (o, g) in new[] { (0f, 1f), (0.27f, 0.7f) }) { float d = t - s - o; if (d >= 0) b = Mathf.Max(b, g * Mathf.Min(1, d / 0.05f) * Mathf.Exp(-Mathf.Max(0, d - 0.05f) * (s > 9 ? 1.5f : 3.6f))); } return b; }

    static void Stage(out Camera cam)
    {
        var p = PlayerController.I; Main.I.story.enabled = false; UI.I.ShowHud(false); UI.I.SetBlack(0); p.invuln = true; p.frozen = true; p.vm.gameObject.SetActive(false); if (p.model) p.model.gameObject.SetActive(false); p.cc.enabled = false; p.enabled = false; foreach (var e in Enemy.All.ToArray()) e.gameObject.SetActive(false); cam = p.cam; cam.transform.SetParent(null, true);
    }
    static IEnumerator Grab(string path) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(path, tx.EncodeToJPG(96)); Object.Destroy(tx); }
    static Image BlackCard() { var cv = new GameObject("TeaserUI").AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 50; var i = new GameObject("B").AddComponent<Image>(); i.transform.SetParent(cv.transform, false); i.rectTransform.anchorMin = Vector2.zero; i.rectTransform.anchorMax = Vector2.one; i.rectTransform.offsetMin = i.rectTransform.offsetMax = Vector2.zero; return i; }

    public static IEnumerator Heart()
    {
        var m = Main.I; var d = m.dungeon; string o = m.Arg("out"); bool pre = m.HasArg("preview"); Directory.CreateDirectory(o); Stage(out var cam); cam.fieldOfView = 40; var black = BlackCard(); Bars(black.transform.parent); var c = d.heartPos + new Vector3(0.2f, 1.1f, 0);
        Time.captureFramerate = 30; int total = (int)(CUT * 30), step = pre ? 42 : 1; for (int i = 0; i < 20; i++) yield return null;
        for (int f = 0; f < total; f += step)
        {
            float t = f / 30f, k = t / CUT; d.teaserBeat = Beat(t); var pos = c + Quaternion.Euler(Mathf.Lerp(11, 5, k), Mathf.Lerp(-16, 4, k), 0) * new Vector3(0, 0, -Mathf.Lerp(8.5f, 4.6f, k)); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(c - pos));
            black.color = new Color(0, 0, 0, t < 1.2f ? 1 - t / 1.2f : Mathf.SmoothStep(0, 1, (t - 9.9f) / 1.5f)); yield return null; yield return Grab($"{o}/f{f / step:00000}.jpg");
        }
        Debug.Log("[test] teaser kalp bitti"); Application.Quit();
    }

    // 12.5-60 sn: bembeyaz sisten çıkış, sisin dağılması, Halden Geçidi ve sarp dağlar; logo manzaranın üstünde belirir
    public static IEnumerator Run(string dir)
    {
        var m = Main.I; var p = PlayerController.I; var w = m.world; string o = m.Arg("out"); bool pre = m.HasArg("preview"); Directory.CreateDirectory(o); Stage(out var cam); cam.fieldOfView = 43; cam.farClipPlane = 4200; cam.nearClipPlane = 0.3f;
        Vector3 A = new(255, 0, 95), B = new(425, 0, -10); w.BuildVista(A);
        var cv = new GameObject("TeaserUI").AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 50; var cs = cv.gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); var cards = UI.TeaserCards(cv.transform); Bars(cv.transform);
        float ya = w.RawHeight(A.x, A.z), top = -99; for (int i = 0; i <= 40; i++) { var q = Vector3.Lerp(A, B, i / 40f); for (int k = -2; k <= 2; k++) top = Mathf.Max(top, w.RawHeight(q.x, q.z + k * 14)); }
        Time.captureFramerate = 30; int n0 = (int)(CUT * 30), step = pre ? 150 : 1;
        for (int f = n0; f < 1800; f += step)
        {
            float t = f / 30f, u = (t - CUT) / (60 - CUT), e = 1 - (1 - u) * (1 - u) * 0.6f - 0.4f * (1 - u); var g = Vector3.Lerp(A, B, e); g.y = top + Mathf.Lerp(26, 62, Mathf.SmoothStep(0, 1, u * 1.15f));
            cam.transform.SetPositionAndRotation(g, Quaternion.Euler(Mathf.Lerp(6.5f, 1.4f, Mathf.SmoothStep(0, 1, u * 1.3f)) + Mathf.Sin(t * 0.5f) * 0.15f, Mathf.Lerp(112, 103, Mathf.SmoothStep(0, 1, u)), Mathf.Sin(t * 0.31f) * 0.3f)); p.transform.position = new Vector3(g.x, w.Height(g.x, g.z), g.z);
            float clear = Mathf.SmoothStep(0, 1, (t - 12.2f) / 13.5f); World.vistaWhite = 1 - Mathf.SmoothStep(0, 1, (t - 15) / 11); World.vistaFog = 0.00042f + 0.03f * Mathf.Pow(1 - clear, 7) + 0.0035f * (1 - clear);
            Game.SetTime(float.Parse(m.Arg("ttime"), System.Globalization.CultureInfo.InvariantCulture) + (t - CUT) / 60);
            cards.black.color = new Color(0, 0, 0, t < 16 ? 1 - Mathf.SmoothStep(0, 1, (t - CUT) / 1.4f) : Mathf.SmoothStep(0, 1, (t - 58.3f) / 1.4f)); cards.dim.color = new Color(0.02f, 0.02f, 0.05f, 0.22f * Mathf.SmoothStep(0, 1, (t - 45.5f) / 3));
            cards.logo.alpha = Mathf.SmoothStep(0, 1, (t - 46) / 2.6f); cards.year.alpha = Mathf.SmoothStep(0, 1, (t - 53.2f) / 1.2f);
            float q0 = Mathf.Max(t < 57 ? 0 : Mathf.Exp(-(t - 57) * 2.4f), t < 57.27f ? 0 : 0.8f * Mathf.Exp(-(t - 57.27f) * 2.4f)); cards.eye.color = Color.Lerp(new Color(0.4f, 0.14f, 0.72f), new Color(1, 0.08f, 0.2f), q0); cards.eye.transform.localScale = Vector3.one * (1 + q0 * 0.12f);
            int wait = 0; do { yield return null; wait++; } while ((w.Busy || pre && wait < 30) && wait < 400);
            yield return Grab($"{o}/f{(f - n0) / step:00000}.jpg");
        }
        Debug.Log("[test] teaser bitti"); Application.Quit();
    }
}
