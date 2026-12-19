using System.Collections.Generic;
using UnityEngine;

// Parçacık efektleri: büyüler, çarpma, toz. Dokular Kenney Particle Pack (CC0).
public static class Fx
{
    static readonly Dictionary<string, Material> mats = new();
    public static Material Add(string t) { if (mats.TryGetValue(t, out var m) && m) return m; return mats[t] = HaloFx.Add(Resources.Load<Texture2D>("Tex/Fx/" + t)); }
    static Material Smoke(string t) { string k = "s_" + t; if (mats.TryGetValue(k, out var m) && m) return m; m = new Material(Resources.Load<Material>("Mats/Smoke")); m.mainTexture = Resources.Load<Texture2D>("Tex/Fx/" + t); return mats[k] = m; }

    public static ParticleSystem PS(Transform parent, Vector3 pos, Material mat, Color c0, Color c1, float life, float speed, float s0, float s1, float rate, int burst, float radius, float grav = 0, float angle = -1, bool local = false, float stretch = 0, float spin = 180, float dur = 1, bool loop = true)
    {
        var g = new GameObject("Fx"); g.transform.SetParent(parent, false); if (parent) g.transform.localPosition = pos; else g.transform.position = pos; var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.duration = dur; m.loop = loop; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed); m.startSize = new ParticleSystem.MinMaxCurve(s0 * 0.7f, s0 * 1.2f); m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.gravityModifier = grav; m.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World; m.maxParticles = 160; m.scalingMode = ParticleSystemScalingMode.Shape;
        var e = ps.emission; e.rateOverTime = rate; if (burst > 0) e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)burst) });
        var sh = ps.shape; sh.shapeType = angle >= 0 ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere; sh.radius = Mathf.Max(0.001f, radius); if (angle >= 0) sh.angle = angle;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, s1 / Mathf.Max(0.001f, s0)));
        var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); bool add = c1.a >= 1; gr.SetKeys(new[] { new GradientColorKey(c0, 0), new GradientColorKey(Color.Lerp(c0, c1, 0.7f), 0.5f), new GradientColorKey(add ? Color.black : c1, 1) }, new[] { new GradientAlphaKey(c0.a, 0), new GradientAlphaKey(add ? 1 : 0, 1) }); col.color = gr;
        if (spin != 0) { var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-spin * Mathf.Deg2Rad, spin * Mathf.Deg2Rad); }
        var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (stretch > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = stretch; r.lengthScale = 1; }
        ps.Play(); return ps;
    }
    static Color C(float r, float g, float b) => new(r, g, b, 1);
    static GameObject Root(Vector3 p, float life) { var g = new GameObject("FxRoot"); g.transform.position = p; Object.Destroy(g, life); return g; }

    public static void Dust(Vector3 p, float k)
    {
        var g = Root(p, 1.6f); PS(g.transform, Vector3.up * 0.1f, Smoke("dirt_02"), new Color(0.42f, 0.36f, 0.3f, 0.5f), new Color(0.4f, 0.35f, 0.3f, 0), 0.9f, 1.8f * k, 0.5f * k, 1.3f * k, 0, 9, 0.35f * k, -0.02f, -1, false, 0, 60, 0.5f, false);
    }

    // elde toplanan güç
    public static void Charge(Transform hand, string id, Color c, float t)
    {
        var g = new GameObject("Charge"); g.transform.position = hand.position; var f = g.AddComponent<Follow>(); f.to = hand; Object.Destroy(g, t + 0.35f); var p = g.transform; string tx = id == "firebolt" ? "flame_03" : id == "frost" ? "star_08" : id == "spark" ? "spark_05" : id == "heal" ? "magic_05" : "star_06";
        PS(p, Vector3.zero, Add(tx), c * 0.9f, c * 0.4f + Color.black, 0.26f, 0.5f, 0.1f, 0.3f, 60, 0, 0.06f, -0.1f, -1, true, 0, 260, t, false); PS(p, Vector3.zero, Add("light_01"), c * 0.6f, c * 0.2f + Color.black, 0.2f, 0, 0.5f, 0.25f, 16, 1, 0.01f, 0, -1, true, 0, 0, t, false);
        // çevreden ele akan kıvılcımlar
        var q = PS(p, Vector3.zero, Add("star_06"), c, c * 0.3f + Color.black, 0.28f, -2.4f, 0.05f, 0.02f, 45, 0, 0.6f, 0, -1, true, 0, 0, t, false); var sh = q.shape; sh.radiusThickness = 0.1f; Gfx.PointLight(p, Vector3.zero, c, 2.4f, 6, false, 0);
    }

    // uçan merminin gövdesi ve kuyruğu
    public static void Bolt(Transform p, string id, Color c)
    {
        if (id == "firebolt" || id == "smite" && false)
        {
            PS(p, Vector3.zero, Add("flame_01"), C(1, 0.62f, 0.2f), C(0.7f, 0.12f, 0.02f), 0.34f, 0.6f, 0.34f, 0.12f, 70, 4, 0.07f, -0.12f); PS(p, Vector3.zero, Add("flame_05"), C(1, 0.85f, 0.5f), C(0.9f, 0.25f, 0.04f), 0.14f, 0.1f, 0.42f, 0.3f, 40, 2, 0.02f, 0, -1, true);
            PS(p, Vector3.zero, Add("star_06"), C(1, 0.6f, 0.2f), C(0.8f, 0.15f, 0), 0.7f, 1.6f, 0.055f, 0.02f, 34, 0, 0.1f, 0.35f); PS(p, Vector3.zero, Smoke("smoke_04"), new Color(0.12f, 0.1f, 0.1f, 0.35f), new Color(0.1f, 0.09f, 0.09f, 0), 0.8f, 0.4f, 0.25f, 0.8f, 18, 0, 0.08f, -0.05f);
        }
        else if (id == "frost")
        {
            var m = Ext.Make("crystal", p, Vector3.zero, 0, 0.55f, new Color(0.75f, 1.15f, 1.7f), 1.1f); m.transform.localRotation = Quaternion.Euler(90, 0, 0); m.transform.localPosition = Vector3.back * 0.25f;
            PS(p, Vector3.zero, Add("star_08"), C(0.6f, 0.85f, 1), C(0.1f, 0.3f, 0.7f), 0.5f, 0.7f, 0.1f, 0.03f, 60, 0, 0.1f, 0.12f); PS(p, Vector3.zero, Smoke("smoke_07"), new Color(0.75f, 0.88f, 1, 0.28f), new Color(0.6f, 0.8f, 1, 0), 0.7f, 0.3f, 0.2f, 0.7f, 26, 0, 0.06f);
        }
        else
        {
            PS(p, Vector3.zero, Add("star_06"), c, c * 0.5f + Color.black, 0.16f, 0.05f, 0.6f, 0.4f, 34, 2, 0.01f, 0, -1, true); PS(p, Vector3.zero, Add("twirl_02"), c * 0.6f, c * 0.2f + Color.black, 0.2f, 0, 0.5f, 0.7f, 18, 1, 0.01f, 0, -1, true, 0, 500); PS(p, Vector3.zero, Add("star_08"), c, c * 0.3f + Color.black, 0.6f, 0.8f, 0.12f, 0.02f, 60, 0, 0.1f, -0.05f);
        }
        Gfx.PointLight(p, Vector3.zero, c, 3.4f, 9, false, 0); HaloFx.Make(p, Vector3.zero, c, 1.5f, 0.55f);
    }

    public static void Burst(Vector3 p, string id, Color c, Vector3 normal)
    {
        var g = Root(p, 2.4f); var t = g.transform; var l = Gfx.PointLight(t, normal * 0.3f, c, 7, 12, false, 0); l.gameObject.AddComponent<FadeLight>(); PS(t, Vector3.zero, Add("light_01"), c, c * 0.4f + Color.black, 0.16f, 0, 2.6f, 3.2f, 0, 1, 0.01f, 0, -1, true, 0, 0, 1, false); PS(t, Vector3.zero, Add("circle_02"), c * 0.6f, c * 0.2f + Color.black, 0.3f, 0, 0.5f, 3.6f, 0, 1, 0.01f, 0, -1, true, 0, 0, 1, false);
        if (id == "frost")
        {
            PS(t, Vector3.zero, Add("star_08"), C(0.7f, 0.9f, 1), C(0.15f, 0.35f, 0.8f), 0.7f, 5, 0.18f, 0.05f, 0, 34, 0.12f, 0.9f, -1, false, 0, 300, 1, false); PS(t, Vector3.zero, Smoke("smoke_07"), new Color(0.8f, 0.9f, 1, 0.5f), new Color(0.7f, 0.85f, 1, 0), 1.1f, 1.6f, 0.6f, 1.9f, 0, 12, 0.25f, -0.02f, -1, false, 0, 60, 1, false);
            for (int i = 0; i < 6; i++) { var sh = Ext.Make("crystal", null, p + Random.insideUnitSphere * 0.2f, Random.value * 360, Random.Range(0.12f, 0.3f), new Color(0.75f, 1.15f, 1.7f), 0.7f); var rb = sh.AddComponent<Rigidbody>(); sh.layer = Phys.RAG; sh.AddComponent<BoxCollider>(); rb.mass = 0.3f; rb.linearVelocity = (normal + Random.insideUnitSphere) * 3.2f; rb.angularVelocity = Random.insideUnitSphere * 14; Object.Destroy(sh, 2.2f); }
        }
        else if (id == "firebolt")
        {
            PS(t, Vector3.zero, Add("flame_03"), C(1, 0.7f, 0.3f), C(0.7f, 0.12f, 0.02f), 0.45f, 4.6f, 0.85f, 1.3f, 0, 18, 0.2f, -0.15f, -1, false, 0, 160, 1, false); PS(t, Vector3.zero, Add("star_06"), C(1, 0.65f, 0.25f), C(0.8f, 0.12f, 0), 1.1f, 8, 0.09f, 0.03f, 0, 36, 0.15f, 1.1f, -1, false, 0.03f, 0, 1, false); PS(t, Vector3.zero, Smoke("smoke_04"), new Color(0.13f, 0.11f, 0.1f, 0.65f), new Color(0.1f, 0.09f, 0.09f, 0), 1.7f, 1.5f, 0.8f, 2.6f, 0, 10, 0.3f, -0.05f, -1, false, 0, 50, 1, false);
            if (normal.y > 0.3f) Scorch(p, normal);
        }
        else { PS(t, Vector3.zero, Add("magic_03"), c, c * 0.3f + Color.black, 0.5f, 0.6f, 1.3f, 2.6f, 0, 3, 0.05f, 0, -1, false, 0, 220, 1, false); PS(t, Vector3.zero, Add("star_06"), c, c * 0.3f + Color.black, 0.9f, 6, 0.14f, 0.03f, 0, 34, 0.1f, 0.2f, -1, false, 0.02f, 0, 1, false); }
    }
    static void Scorch(Vector3 p, Vector3 n)
    {
        var g = new GameObject("Scorch"); g.transform.position = p + n * 0.03f; g.transform.rotation = Quaternion.LookRotation(-n) * Quaternion.Euler(0, 0, Random.value * 360); g.transform.localScale = Vector3.one * 1.9f; g.AddComponent<MeshFilter>().sharedMesh = HaloFx.Quad(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Add("scorch_01"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.AddComponent<Ember>();
    }

    public static void Heal(Transform who)
    {
        var g = new GameObject("HealFx"); g.transform.SetParent(who, false); Object.Destroy(g, 2.2f); var t = g.transform; var c = C(0.55f, 1, 0.5f); var gold = C(1, 0.85f, 0.45f);
        PS(t, Vector3.up * 0.1f, Add("star_08"), gold, C(0.2f, 0.5f, 0.1f), 1.1f, 1.8f, 0.14f, 0.04f, 60, 14, 0.55f, -0.35f, 4, true, 0, 120, 0.9f, false).transform.localRotation = Quaternion.Euler(-90, 0, 0); var ring = PS(t, Vector3.up * 0.06f, Add("magic_05"), c * 0.8f, C(0.1f, 0.35f, 0.08f), 1, 0, 1.2f, 2.4f, 0, 1, 0.01f, 0, -1, true, 0, 60, 0.9f, false); ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        PS(t, Vector3.up * 0.9f, Add("light_03"), c * 0.35f, C(0.05f, 0.15f, 0.04f), 0.7f, 0.1f, 1.3f, 2.1f, 0, 3, 0.1f, 0, -1, true, 0, 20, 0.9f, false); Gfx.PointLight(t, Vector3.up * 1.1f, c, 4, 8, false, 0).gameObject.AddComponent<FadeLight>().life = 1.1f;
    }

    // şimşek: hedeften hedefe sıçrayan kırık çizgi
    public static void Lightning(PlayerController p, Vector3 from, Vector3 dir, float dmg)
    {
        var used = new HashSet<object>(); var at = from; var end = from + dir * 15; Enemy cur = p.lockOn && (p.lockOn.Center - from).magnitude < 16 ? p.lockOn : null;
        if (!cur) { float bs = 1e9f; foreach (var e in Enemy.All) { if (e.dead) continue; var d = e.Center - from; float a = Vector3.Angle(dir, d); if (d.magnitude < 15 && a < 14 && d.magnitude + a < bs && !Physics.Linecast(from, e.Center, 1, QueryTriggerInteraction.Ignore)) { bs = d.magnitude + a; cur = e; } } }
        if (!cur) { if (Physics.Raycast(from, dir, out var h, 15, 1, QueryTriggerInteraction.Ignore)) end = h.point; Arc(at, end); Burst(end, "spark", C(0.6f, 0.75f, 1), -dir); Phys.Blast(end, 2, 3); return; }
        for (int i = 0; i < 4 && cur; i++)
        {
            Arc(at, cur.Center); at = cur.Center; used.Add(cur); Burst(at, "spark", C(0.6f, 0.75f, 1), -dir); bool was = cur.IsUnaware(); cur.Hurt(dmg, p.transform.position, false); if (!cur.dead) { cur.PoiseHit(26); cur.Stagger(0.5f); } if (i == 0) { p.RecordSpellHit(); UI.I.HitFoe(cur); }
            dmg *= 0.65f; Enemy nx = null; float bd = 6.5f; foreach (var e in Enemy.All) if (!e.dead && !used.Contains(e)) { float d = (e.Center - at).magnitude; if (d < bd) { bd = d; nx = e; } } cur = nx;
        }
    }
    static void Arc(Vector3 a, Vector3 b)
    {
        for (int k = 0; k < 3; k++)
        {
            var g = new GameObject("Arc"); var l = g.AddComponent<LineRenderer>(); int n = Mathf.Clamp((int)((b - a).magnitude * 2.2f), 4, 26); l.positionCount = n + 1; var d = (b - a).normalized; var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var v = Vector3.Cross(u, d); float w = k == 0 ? 0.05f : 0.22f;
            for (int i = 0; i <= n; i++) { float f = i / (float)n, q = Mathf.Sin(f * Mathf.PI) > 0.01f ? w : 0; l.SetPosition(i, Vector3.Lerp(a, b, f) + u * Random.Range(-q, q) + v * Random.Range(-q, q)); }
            l.sharedMaterial = Add("light_01"); l.widthMultiplier = k == 0 ? 0.16f : 0.07f; l.startColor = l.endColor = k == 0 ? C(0.75f, 0.85f, 1) : C(0.35f, 0.45f, 1); l.textureMode = LineTextureMode.Stretch; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.AddComponent<Zap>();
        }
    }
}

public class Follow : MonoBehaviour { public Transform to; void LateUpdate() { if (to) transform.position = to.position; } }
public class FadeLight : MonoBehaviour { public float life = 0.4f; Light l; float i0, t; void Start() { l = GetComponent<Light>(); i0 = l.intensity; } void Update() { t += Time.deltaTime / life; l.intensity = i0 * Mathf.Max(0, 1 - t); } }
public class Zap : MonoBehaviour { float t; LineRenderer l; float w; void Start() { l = GetComponent<LineRenderer>(); w = l.widthMultiplier; } void Update() { t += Time.deltaTime / 0.2f; l.widthMultiplier = w * Mathf.Max(0, 1 - t) * Random.Range(0.6f, 1.2f); if (t >= 1) Destroy(gameObject); } }
// yerde sönen kor izi
public class Ember : MonoBehaviour { float t; MeshRenderer r; MaterialPropertyBlock pb; void Start() { r = GetComponent<MeshRenderer>(); pb = new MaterialPropertyBlock(); } void Update() { t += Time.deltaTime / 3.5f; float k = Mathf.Pow(Mathf.Max(0, 1 - t), 2); pb.SetVector("_BaseColor", new Vector4(0.9f * k, 0.28f * k, 0.05f * k, 1)); r.SetPropertyBlock(pb); if (t >= 1) Destroy(gameObject); } }
