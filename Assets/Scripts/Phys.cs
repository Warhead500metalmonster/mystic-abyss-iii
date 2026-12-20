using System.Collections.Generic;
using UnityEngine;

// Fizik: ragdoll cesetler, itilen / taşınan / fırlatılan eşyalar, yere düşen silahlar.
public static class Phys
{
    public const int PLAYER = 8, RAG = 9, FOE = 10;
    public static void Setup()
    {
        Physics.IgnoreLayerCollision(PLAYER, RAG, true); Physics.IgnoreLayerCollision(FOE, RAG, true); // ceset yolu tıkamaz
        Physics.defaultMaxDepenetrationVelocity = 3; Physics.defaultSolverIterations = 8;
    }

    public static Vector3 Kick(Vector3 dir, bool power, float dmg) { dir.y = 0; return dir.normalized * ((power ? 5.5f : 2.6f) + Mathf.Min(3, dmg * 0.05f)) + Vector3.up * (power ? 2.6f : 1.2f); }

    // vuruşun çevresindeki serbest cisimleri savurur
    public static bool Shove(Vector3 at, float radius, Vector3 impulse)
    {
        bool any = Swing.Hit(at, radius, impulse); var seen = new HashSet<Rigidbody>();
        foreach (var c in Physics.OverlapSphere(at, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            var rb = c.attachedRigidbody; if (!rb || rb.isKinematic || !seen.Add(rb)) continue;
            rb.AddForceAtPosition(impulse * Mathf.Min(rb.mass, 14), Vector3.Lerp(rb.worldCenterOfMass, c.ClosestPoint(at), 0.35f), ForceMode.Impulse); any = true; if (rb.TryGetComponent<PhysProp>(out var pp)) pp.Damage(impulse.magnitude, impulse * 0.5f);
        }
        return any;
    }
    // dayanağı giden cisimler uyanıp düşer
    public static void Wake(Vector3 at, float radius) { foreach (var c in Physics.OverlapSphere(at, radius, ~0, QueryTriggerInteraction.Ignore)) { var rb = c.attachedRigidbody; if (rb && !rb.isKinematic) rb.WakeUp(); } }
    public static void Blast(Vector3 at, float radius, float speed)
    {
        foreach (var c in Physics.OverlapSphere(at, radius, ~0, QueryTriggerInteraction.Ignore)) { var rb = c.attachedRigidbody; if (!rb) continue; if (rb.TryGetComponent<PhysProp>(out var pp)) { rb.isKinematic = false; pp.Damage(9, (rb.position - at).normalized * 4); } if (!rb.isKinematic) rb.AddExplosionForce(speed, at, radius, 0.5f, ForceMode.VelocityChange); }
        foreach (var s in Swing.all.ToArray()) if ((s.transform.position - at).sqrMagnitude < radius * radius * 2) Swing.Hit(at, radius, (s.transform.position - at).normalized * speed);
    }

    // ölünce elden düşen silah ve kalkan
    public static void Drop(Transform t, Transform parent, Vector3 vel)
    {
        if (!t) return;
        t.SetParent(parent, true); t.gameObject.layer = RAG;
        foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mc.convex = true; mf.gameObject.layer = RAG; }
        var rb = t.gameObject.AddComponent<Rigidbody>(); rb.mass = 2; rb.linearVelocity = vel * 0.8f + Random.insideUnitSphere * 1.5f + Vector3.up; rb.angularVelocity = Random.insideUnitSphere * 8; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; Buoy.Add(rb, 0.25f, 0.15f);
    }
}

// CharacterController'lar fizik cisimlerini kendiliğinden itmez
public class CCPush : MonoBehaviour
{
    public float force = 1;
    void OnControllerColliderHit(ControllerColliderHit h)
    {
        var rb = h.rigidbody; if (!rb || rb.isKinematic || h.moveDirection.y < -0.5f) return;
        var d = h.moveDirection; d.y = 0; var want = d.normalized * Mathf.Min(h.controller.velocity.magnitude, 6) * force; float k = Mathf.Clamp01(30f / (rb.mass + 10));
        var dv = want * k - Vector3.Project(rb.linearVelocity, d); if (Vector3.Dot(dv, d) > 0) rb.AddForceAtPosition(dv * rb.mass * 0.6f, h.point, ForceMode.Impulse);
    }
}

public class Ragdoll : MonoBehaviour
{
    public struct D { public string bone, end, par; public float r, lo, hi, sw, mass; public D(string b, string e, float r, string p, float lo, float hi, float sw, float m) { bone = b; end = e; this.r = r; par = p; this.lo = lo; this.hi = hi; this.sw = sw; mass = m; } }
    readonly List<Rigidbody> rbs = new(); float t; public Transform main;

    static List<D> Human()
    {
        var l = new List<D> { new("pelvis", "torso", 0.26f, null, 0, 0, 0, 14), new("torso", "head", 0.3f, "pelvis", -30, 45, 25, 22), new("head", null, 0.24f, "torso", -40, 40, 30, 6) };
        foreach (var s in new[] { "_L", "_R" })
        {
            l.Add(new("arm_upper" + s, "arm_lower" + s, 0.11f, "torso", -85, 85, 75, 3)); l.Add(new("arm_lower" + s, "palm" + s, 0.09f, "arm_upper" + s, -8, 115, 12, 2.5f));
            l.Add(new("leg_upper" + s, "leg_lower" + s, 0.15f, "pelvis", -30, 85, 35, 8)); l.Add(new("leg_lower" + s, "foot" + s, 0.12f, "leg_upper" + s, -110, 8, 8, 5));
        }
        return l;
    }
    static List<D> Monk()
    {
        var l = new List<D> { new("Hips", "Spine1", 0.26f, null, 0, 0, 0, 14), new("Spine1", "Head", 0.3f, "Hips", -30, 45, 25, 22), new("Head", null, 0.22f, "Spine1", -40, 40, 30, 6) };
        foreach (var s in new[] { "_L", "_R" }) { l.Add(new("Arm" + s, "ForeArm" + s, 0.11f, "Spine1", -85, 85, 75, 3)); l.Add(new("ForeArm" + s, "Hand" + s, 0.09f, "Arm" + s, -8, 115, 12, 2.5f)); l.Add(new("UpLeg" + s, "Leg" + s, 0.15f, "Hips", -30, 85, 35, 8)); l.Add(new("Leg" + s, "Foot" + s, 0.12f, "UpLeg" + s, -110, 8, 8, 5)); }
        return l;
    }
    static List<D> Wolf()
    {
        var l = new List<D> { new("Bone", "Neck1", 0.5f, null, 0, 0, 0, 26), new("Neck1", "Head", 0.34f, "Bone", -40, 40, 35, 6), new("Head", null, 0.28f, "Neck1", -35, 35, 30, 4), new("Tail1", "Tail3", 0.14f, "Bone", -50, 50, 45, 1.5f) };
        foreach (var s in new[] { "_L", "_R" }) foreach (var f in new[] { "Front", "Back" }) { l.Add(new(f + "Leg1" + s, f + "Leg2" + s, 0.17f, "Bone", -60, 60, 22, 3)); l.Add(new(f + "Leg2" + s, f + "Toe" + s, 0.11f, f + "Leg1" + s, -55, 55, 8, 2)); }
        return l;
    }
    static List<D> Bug()
    {
        var l = new List<D> { new("Body", "Head", 0.14f, null, 0, 0, 0, 8), new("Tail.000", "Tail.001", 0.05f, "Body", -50, 50, 40, 1), new("Tail.001", "Tail.003", 0.045f, "Tail.000", -50, 50, 40, 0.8f) };
        foreach (var s in new[] { "_L", "_R" }) foreach (var f in new[] { "LegF", "LegB" }) { l.Add(new(f + s + ".000", f + s + ".001", 0.03f, "Body", -60, 60, 40, 0.8f)); l.Add(new(f + s + ".001", f + s + ".002", 0.025f, f + s + ".000", -60, 60, 20, 0.5f)); }
        return l;
    }
    static List<D> Rat()
    {
        var l = new List<D> { new("Hip", "Backbone.001", 0.36f, null, 0, 0, 0, 5), new("Backbone.002", "Head", 0.24f, "Hip", -35, 35, 30, 2), new("Tail", "Tail.002", 0.08f, "Hip", -45, 45, 45, 0.6f) };
        foreach (var s in new[] { "_L", "_R" }) foreach (var f in new[] { "Front", "Back" }) { l.Add(new(f + "Leg" + s, f + "Leg" + s + ".001", 0.1f, "Hip", -55, 55, 30, 0.6f)); l.Add(new(f + "Leg" + s + ".001", f + "Leg" + s + ".002", 0.07f, f + "Leg" + s, -55, 55, 12, 0.4f)); }
        return l;
    }

    public static Ragdoll Make(RigModel r, string kind, Vector3 vel)
    {
        var g = r.gameObject.AddComponent<Ragdoll>(); var map = new Dictionary<string, Rigidbody>(); Physics.SyncTransforms();
        foreach (var d in kind switch { "wolf" => Wolf(), "rat" => Rat(), "bug" => Bug(), _ => r.Bone("Hips") ? Monk() : Human() })
        {
            var b = r.Bone(d.bone); if (!b || d.par != null && !map.ContainsKey(d.par)) continue; b.gameObject.layer = Phys.RAG;
            Vector3 e = d.end != null && r.Bone(d.end) ? b.InverseTransformPoint(r.Bone(d.end).position) : b.InverseTransformDirection(kind is "wolf" or "rat" or "bug" ? r.transform.forward : b.parent ? (b.position - b.parent.position).normalized : Vector3.up) * 0.42f;
            int ax = Mathf.Abs(e.x) > Mathf.Abs(e.y) ? Mathf.Abs(e.x) > Mathf.Abs(e.z) ? 0 : 2 : Mathf.Abs(e.y) > Mathf.Abs(e.z) ? 1 : 2;
            var c = b.gameObject.AddComponent<CapsuleCollider>(); c.direction = ax; c.radius = d.r; c.center = e * 0.5f; c.height = e.magnitude + d.r * 0.9f;
            var rb = b.gameObject.AddComponent<Rigidbody>(); rb.mass = d.mass; rb.angularDamping = 0.9f; rb.linearDamping = 0.08f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            map[d.bone] = rb; g.rbs.Add(rb); Buoy.Add(rb, d.mass > 12 ? 1.25f : 1.02f, d.r * r.transform.lossyScale.y + 0.05f); if (d.par == null) { g.main = b; continue; }
            var j = b.gameObject.AddComponent<CharacterJoint>(); j.connectedBody = map[d.par]; j.axis = b.InverseTransformDirection(r.transform.right); j.swingAxis = b.InverseTransformDirection(r.transform.forward);
            j.lowTwistLimit = new SoftJointLimit { limit = d.lo }; j.highTwistLimit = new SoftJointLimit { limit = d.hi }; j.swing1Limit = new SoftJointLimit { limit = d.sw }; j.swing2Limit = new SoftJointLimit { limit = d.sw * 0.7f }; j.enableProjection = true; j.enablePreprocessing = false;
        }
        if (!g.main) { g.main = r.transform; g.enabled = false; return g; }
        float baseY = g.main.position.y;
        foreach (var rb in g.rbs) { float up = Mathf.Clamp(rb.worldCenterOfMass.y - baseY, -0.8f, 0.8f); rb.linearVelocity = vel * (0.75f + up * 0.55f); rb.angularVelocity = Vector3.Cross(Vector3.up, vel) * 0.45f + Random.insideUnitSphere * 1.5f; }
        return g;
    }

    void Update()
    {
        t += Time.deltaTime; if (t < 6) return;
        var p = PlayerController.I; bool far = !p || (p.transform.position - main.position).sqrMagnitude > 1600; bool sleep = true; foreach (var rb in rbs) if (rb && !rb.IsSleeping()) sleep = false;
        if (!sleep && t < 25) return;
        if (far || t > 60) { foreach (var rb in rbs) if (rb) { if (rb.TryGetComponent<CharacterJoint>(out var j)) Destroy(j); Destroy(rb); } enabled = false; } // uzakta: yalnız çarpışma kalır
    }
}

// Fıçı, sandık, tabure, bardak...: itilir, vurulunca savrulur, [E] ile taşınır, sol tıkla fırlatılır
public class PhysProp : MonoBehaviour, IInteractable
{
    static readonly Dictionary<string, (string name, float mass)> INFO = new() {
        { "barrel", ("Fıçı", 26) }, { "crate", ("Kasa", 18) }, { "chair_wood_2", ("Tabure", 5) }, { "basket", ("Küfe", 4) }, { "basket_2", ("Sepet", 3) }, { "bucket_wood", ("Kova", 4) }, { "sack_2", ("Çuval", 9) },
        { "tankard_wood", ("Kupa", 0.5f) }, { "plate_wood", ("Tabak", 0.5f) }, { "candle_plate", ("Mum", 0.5f) }, { "hay_bundle", ("Saman balyası", 14) }, { "firewood", ("Odun", 2) }, { "wooden_log_2", ("Kütük", 20) }, { "box-large", ("Kasa", 18) }, { "urn-round", ("Küp", 5) }, { "grimoire_1", ("Büyü kitabı", 1) }, { "table_wood", ("Masa", 45) }, { "table_wood_round", ("Masa", 34) }, { "bench_wood", ("Sıra", 24) } };
    // dayanıklılık (0: kırılmaz) ve yüzme payı
    static readonly Dictionary<string, float> HP = new() { { "barrel", 13 }, { "crate", 10 }, { "box-large", 10 }, { "chair_wood_2", 8 }, { "basket", 6 }, { "basket_2", 6 }, { "bucket_wood", 8 }, { "urn-round", 2 }, { "table_wood", 24 }, { "table_wood_round", 20 }, { "bench_wood", 15 } };
    static float Lift(string k) => k switch { "sack_2" => 0.75f, "urn-round" => 0.85f, "candle_plate" => 0.8f, "grimoire_1" => 1.15f, "barrel" => 2.4f, "bucket_wood" => 1.5f, _ => 1.75f };
    float hp; bool clay, broken;
    public static bool Is(string n) => INFO.ContainsKey(n);
    public Rigidbody rb; public string label; public float thrown; float sndT; int slot; static int slots;
    readonly List<Collider> cols = new();

    public static PhysProp Make(GameObject g, string kind)
    {
        var p = g.AddComponent<PhysProp>(); var (n, m) = INFO[kind]; p.label = n; p.hp = HP.TryGetValue(kind, out var hh) ? hh : 0; p.clay = kind == "urn-round"; p.slot = slots++ % 20;
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) { var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; c.convex = true; p.cols.Add(c); }
        p.rb = g.AddComponent<Rigidbody>(); p.rb.mass = m; p.rb.isKinematic = true; p.rb.angularDamping = 0.6f; p.rb.interpolation = RigidbodyInterpolation.Interpolate; p.rb.sleepThreshold = 0.02f; Buoy.Add(p.rb, Lift(kind), 0.2f, true); return p;
    }

    void Update()
    {
        if (thrown > 0) thrown -= Time.deltaTime; if (sndT > 0) sndT -= Time.deltaTime;
        if (Time.frameCount % 20 != slot || !PlayerController.I) return;
        bool near = (PlayerController.I.transform.position - transform.position).sqrMagnitude < 1600; // yalnız yakındakiler hesaplanır
        if (near == rb.isKinematic) rb.isKinematic = !near;
        if (transform.position.y < -80) Destroy(gameObject);
    }

    public void Damage(float d, Vector3 vel)
    {
        if (hp <= 0 || broken) return; hp -= d; if (hp > 0) return; broken = true; var b = Gfx.RenderBounds(gameObject); var pl = PlayerController.I; if (pl && pl.held == this) pl.Release(0);
        Shard.Burst(b.center, b.size, vel + rb.linearVelocity * 0.4f, clay ? 12 : rb.mass > 30 ? 14 : 9, clay); Sfx.PlayAt(clay ? "smash_clay" : "smash_wood", b.center, Random.Range(0.85f, 1.1f));
        // arada sırada içinden bir şey çıkar
        if (rb.mass < 30 && Random.value < 0.25f) { int g = Random.Range(1, 5); Game.gold += g; Game.Msg($"+{g} altın"); Sfx.Play("coins"); Game.Changed_(); }
        Phys.Wake(b.center, 1.6f); Destroy(gameObject);
    }

    public string Prompt() => rb.mass > 26 || PlayerController.I && PlayerController.I.held ? "" : "[E] Tut: " + label;
    public void Interact(PlayerController p) { if (rb.mass > 26) return; rb.isKinematic = false; p.Grab(this); }
    public void Ghost(CharacterController cc, bool on) { foreach (var c in cols) if (c && cc) Physics.IgnoreCollision(c, cc, on); }

    void OnCollisionEnter(Collision c)
    {
        float v = c.relativeVelocity.magnitude; if (v < 1.6f) return;
        if (sndT <= 0 && Time.timeSinceLevelLoad > 4) { sndT = 0.18f; Sfx.PlayAt(rb.mass < 1 ? "wood_s" : "wood", transform.position, Random.Range(0.85f, 1.15f) * (rb.mass > 15 ? 0.8f : 1.05f)); }
        if (thrown > 0 && v > 4) { var e = c.collider.GetComponentInParent<Enemy>(); if (e && !e.dead) { thrown = 0; e.Hurt(Mathf.Min(30, v * Mathf.Sqrt(rb.mass) * 0.45f), transform.position - rb.linearVelocity, rb.mass > 12); Sfx.PlayAt("hit", transform.position, 0.9f); } }
        if (v > 6.5f && Time.timeSinceLevelLoad > 4) Damage((v - 4) * (clay ? 2 : 1.5f), Vector3.zero);
    }
}

// vuruşta saçılan küçük parçalar (kan / kemik / kıvılcım)
public class HitFx : MonoBehaviour
{
    readonly List<(Transform t, Vector3 v)> bits = new(); float life;
    public static void Spawn(Vector3 p, Color c, Vector3 dir, int n = 7, bool spark = false)
    {
        Fx.Hit(p, c, dir, n, spark); n = spark ? Mathf.Min(4, n / 3) : n / 3; var f = new GameObject("HitFx").AddComponent<HitFx>(); f.transform.position = p;
        for (int i = 0; i < n; i++) { float s = Random.Range(0.025f, 0.055f) * (spark ? 0.5f : n > 12 ? 1.15f : 1); var b = Gfx.Chip(f.transform, s, c).transform; f.bits.Add((b, dir.normalized * Random.Range(0.8f, 2.6f) + Random.insideUnitSphere * 1.6f + Vector3.up * 1.4f)); }
        // çarpma anının kısa parlaması
        if (Cfg.halo > 0) { var l = Gfx.PointLight(f.transform, Vector3.zero, spark ? new Color(1, 0.7f, 0.35f) : new Color(1, 0.5f, 0.4f), spark ? 2.2f : 1.3f, 3.5f, false, 0); Destroy(l.gameObject, 0.07f); }
    }
    void Update()
    {
        life += Time.deltaTime; for (int i = 0; i < bits.Count; i++) { var (t, v) = bits[i]; v.y -= 11 * Time.deltaTime; t.position += v * Time.deltaTime; bits[i] = (t, v); }
        if (life > 0.8f) Destroy(gameObject);
    }
}
