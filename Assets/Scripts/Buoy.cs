using System.Collections.Generic;
using UnityEngine;

// Su fiziği: her serbest cismin suya batan kısmı kadar kaldırma kuvveti, sürtünme ve dalga. Ahşap yüzer, demir batar, ceset su yüzünde sürüklenir.
public class Buoy : MonoBehaviour
{
    class B { public Rigidbody rb; public float lift; public Vector3 ext; public bool flat, wet; public float rip, dep = 9, dt; }
    static readonly List<B> all = new(); static Buoy I;

    // lift: suyun kaldırması / ağırlık (1'den büyükse yüzer). flat: dört köşeden kaldırılır, yalpalar
    public static void Add(Rigidbody rb, float lift, float radius, bool flat = false)
    {
        if (!I) { I = new GameObject("Buoy").AddComponent<Buoy>(); DontDestroyOnLoad(I.gameObject); }
        var e = Vector3.one * radius; if (flat) { var b = new Bounds(rb.transform.position, Vector3.zero); foreach (var r in rb.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); e = b.extents; }
        all.Add(new B { rb = rb, lift = lift, ext = e, flat = flat });
    }
    // MA.hlsl'deki Gerstner dalgalarının aynısı: tahta, tekne ve ceset görünen dalgayla birlikte yükselir
    static readonly Vector4[] GW = { new(0.8f, 0.6f, 9, 0.105f), new(-0.35f, 0.937f, 5.3f, 0.062f), new(0.97f, -0.243f, 3.1f, 0.034f), new(0.3f, -0.954f, 1.9f, 0.018f), new(-0.78f, -0.626f, 13.5f, 0.07f) };
    public static float Wave(float x, float z, float depth = 9)
    {
        float k = Cfg.Get("waves") * Mathf.Clamp01(depth * 0.55f), px = x, pz = z, y = 0;   // yatay kayma geri alınır: x,z'nin üstüne gelen su parçacığı aranır
        for (int it = 0; it < 2; it++) { float dx = 0, dz = 0; y = 0; foreach (var g in GW) { float w = 6.2831853f / g.z, a = g.w * k, f = w * (g.x * px + g.y * pz) - Mathf.Sqrt(9.81f * w) * Time.time, c = Mathf.Cos(f) * a * 1.25f; dx += g.x * c; dz += g.y * c; y += Mathf.Sin(f) * a; } px = x - dx; pz = z - dz; }
        return World.WATER_Y + y;
    }

    void FixedUpdate()
    {
        if (!Main.I || !Main.I.world || Main.I.levelName != "world") { if (all.Count > 0 && Time.frameCount % 200 == 0) all.RemoveAll(b => !b.rb); return; }
        float g = -Physics.gravity.y;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var b = all[i]; var rb = b.rb; if (!rb) { all.RemoveAt(i); continue; } if (rb.isKinematic) continue; var c = rb.worldCenterOfMass; float hy = Mathf.Max(b.ext.y, 0.05f);
            if (c.y - b.ext.magnitude > World.WATER_Y + 0.4f) { b.wet = false; continue; } if (b.dt < Time.time) { b.dt = Time.time + 0.5f; b.dep = World.WATER_Y - Main.I.world.Height(c.x, c.z); }
            float sum = 0;
            if (b.flat)
                for (int k = 0; k < 4; k++)
                {
                    // dört köşe ayrı ayrı: cisim dalgada yalpalar, devrilirse kendiliğinden dengelenir
                    var p = c + rb.rotation * new Vector3((k & 1) == 0 ? -b.ext.x : b.ext.x, 0, (k & 2) == 0 ? -b.ext.z : b.ext.z) * 0.62f; float s = Mathf.Clamp01((Wave(p.x, p.z, b.dep) - (p.y - hy)) / (2 * hy)); if (s <= 0) continue; sum += s / 4;
                    var v = rb.GetPointVelocity(p); rb.AddForceAtPosition((Vector3.up * g * b.lift - v * 2.1f - v.normalized * v.sqrMagnitude * 0.12f) * (rb.mass * s / 4), p);
                }
            else { sum = Mathf.Clamp01((Wave(c.x, c.z, b.dep) - (c.y - hy)) / (2 * hy)); if (sum > 0) { var v = rb.linearVelocity; rb.AddForce((Vector3.up * g * b.lift - v * 2.4f - v.normalized * v.sqrMagnitude * 0.15f) * (rb.mass * sum)); rb.AddTorque(-rb.angularVelocity * (sum * 1.6f), ForceMode.Acceleration); } }
            if (sum > 0.05f && !b.wet) { b.wet = true; float vy = Mathf.Abs(rb.linearVelocity.y); if (vy > 1.2f && b.rip < Time.time) { b.rip = Time.time + 0.6f; WaterFx.Splash(c, Mathf.Clamp01(vy / 9 * Mathf.Clamp(rb.mass / 8, 0.35f, 1.3f)), true); } }
            else if (sum <= 0) b.wet = false;
            else if (sum < 0.98f && b.rip < Time.time && rb.linearVelocity.sqrMagnitude > 0.5f) { b.rip = Time.time + 0.9f; WaterFx.Ripple(c, 0.18f); }
        }
    }
}

// Asılı şeyler (tabela, kafes): vurunca savrulur, rüzgârda hafifçe sallanır
public class Swing : MonoBehaviour
{
    public static readonly List<Swing> all = new(); Vector2 a, v; public float len = 1, wind = 1; public Vector2 mask = Vector2.one; Quaternion r0; float seed;
    void OnEnable() { all.Add(this); r0 = transform.localRotation; seed = Random.value * 20; }
    void OnDisable() => all.Remove(this);
    public static bool Hit(Vector3 at, float radius, Vector3 imp)
    {
        bool any = false; foreach (var s in all) { var c = s.transform.position - s.transform.up * s.len; if ((c - at).sqrMagnitude > (radius + 0.75f) * (radius + 0.75f)) continue; var l = s.transform.parent ? s.transform.parent.InverseTransformDirection(imp) : imp; l = Quaternion.Inverse(s.r0) * l; s.v += new Vector2(-l.z, l.x) * 55 / Mathf.Max(0.5f, s.len); any = true; }
        if (any) Sfx.PlayAt("creak", at, Random.Range(0.9f, 1.2f)); return any;
    }
    void Update()
    {
        var cam = Camera.main; if (!cam || (cam.transform.position - transform.position).sqrMagnitude > 2500) return; float dt = Mathf.Min(Time.deltaTime, 0.03f), k = 9.8f / len * 1.4f; var w = new Vector2(Mathf.Sin(Time.time * 1.1f + seed), Mathf.Cos(Time.time * 0.8f + seed)) * 14 * wind;
        v += (-a * k - v * 0.7f + w) * dt; a += v * dt; a = Vector2.ClampMagnitude(Vector2.Scale(a, mask), 75); transform.localRotation = r0 * Quaternion.Euler(a.x, 0, a.y);
    }
}

// Kırılan eşyanın parçaları: kısa süre kalan küçük cisimler (yolu tıkamaz, suda yüzer)
public class Shard : MonoBehaviour
{
    static readonly Queue<Shard> live = new(); float t;
    public static void Burst(Vector3 p, Vector3 size, Vector3 vel, int n, bool clay)
    {
        for (int i = 0; i < n; i++)
        {
            var s = clay ? new Vector3(Random.Range(0.05f, 0.14f), 0.025f, Random.Range(0.05f, 0.14f)) : new Vector3(Random.Range(0.06f, 0.12f), 0.03f, Random.Range(0.25f, 0.6f) * Mathf.Clamp(size.y, 0.5f, 1.1f));
            var g = Ext.Make(clay ? "chip" : "splint" + Random.Range(0, 5), null, p + Vector3.Scale(Random.insideUnitSphere * 0.5f, size), 0, 0, clay ? new Color(1.15f, 0.72f, 0.5f) : null); g.transform.localScale = s; g.transform.rotation = Random.rotation; g.name = "Shard"; g.layer = Phys.RAG; g.AddComponent<BoxCollider>(); var rb = g.AddComponent<Rigidbody>(); rb.mass = clay ? 0.3f : 0.7f;
            rb.linearVelocity = vel * 0.6f + (g.transform.position - p).normalized * Random.Range(1f, 3.2f) + Vector3.up * Random.Range(0.8f, 2.4f); rb.angularVelocity = Random.insideUnitSphere * 12; Buoy.Add(rb, clay ? 0.5f : 1.9f, 0.06f); live.Enqueue(g.AddComponent<Shard>());
        }
        while (live.Count > 70) { var o = live.Dequeue(); if (o) Destroy(o.gameObject); }
    }
    void Update() { t += Time.deltaTime; if (t > 22) { transform.localScale *= 1 - Time.deltaTime * 2; if (t > 24) Destroy(gameObject); } }
}

public partial class World
{
    // göl kıyıları: sürüklenmiş fıçılar, kasalar, kütükler (oyuncu yaklaşınca kurulur)
    System.Threading.Tasks.Task<List<Vector3>> driftTask; readonly HashSet<int> driftDone = new(); float driftT;
    List<Vector3> FindShores()
    {
        var l = new List<Vector3>(); var rng = new System.Random(WORLD_DRIFT); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        for (int i = 0; i < 14000 && l.Count < 26; i++)
        {
            float x = R(-900, 900), z = R(-900, 900), h = Height(x, z); if (h > WATER_Y - 0.5f || h < WATER_Y - 1.6f) continue; bool land = false; for (int k = 0; k < 4; k++) land |= Height(x + (k == 0 ? 9 : k == 1 ? -9 : 0), z + (k == 2 ? 9 : k == 3 ? -9 : 0)) > WATER_Y + 0.4f; if (!land) continue;
            bool near = false; foreach (var q in l) near |= (q.x - x) * (q.x - x) + (q.z - z) * (q.z - z) < 70 * 70; if (!near) l.Add(new Vector3(x, WATER_Y, z));
        }
        return l;
    }
    const int WORLD_DRIFT = 4271;
    void UpdateDrift(Vector3 pp)
    {
        if ((driftT -= Time.deltaTime) > 0) return; driftT = 1; driftTask ??= System.Threading.Tasks.Task.Run(FindShores); if (!driftTask.IsCompleted) return; if (driftTask.IsFaulted) { if (driftDone.Add(-1)) Debug.LogException(driftTask.Exception); return; }
        for (int i = 0; i < driftTask.Result.Count; i++)
        {
            var at = driftTask.Result[i]; if (driftDone.Contains(i) || new Vector2(at.x - pp.x, at.z - pp.z).sqrMagnitude > 85 * 85 || !IsReady(at)) continue; driftDone.Add(i); var rng = new System.Random(i * 77 + 3); string[] k = { "x/pk:tavern:barrel", "x/pk:props:crate", "x/pk:props:wooden_log_2", "x/pk:tavern:barrel", "x/pk:tavern:bucket_wood" };
            for (int j = 0; j < 4; j++) { var id = k[(i + j * 2) % 5]; var q = at + new Vector3((float)rng.NextDouble() * 7 - 3.5f, 0.1f, (float)rng.NextDouble() * 7 - 3.5f); q.y = Mathf.Max(WATER_Y, Height(q.x, q.z)) + 0.1f; var part = id.Split(':'); float h = RigData.Load(part[1]).parts[part[2]].mesh.bounds.size.y * 0.443f; Place(id, transform, q, (float)rng.NextDouble() * 360, h); }
            return;
        }
    }
    public List<Vector3> Shores => driftTask != null && driftTask.IsCompleted ? driftTask.Result : null;
}
