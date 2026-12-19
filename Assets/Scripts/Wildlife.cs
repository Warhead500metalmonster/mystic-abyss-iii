using System.Collections.Generic;
using UnityEngine;

// Yaban ve çiftlik hayvanları: otlar, dolaşır, ürker, kaçar, avlanır. Modeller ve klipler indirilmiş CC0 (cdmir, Quaternius, tehbucket).
public class Animal : MonoBehaviour, IHittable, IInteractable, ILootable
{
    class Kind { public string name, idle, look, eat, walk, run, die; public float h, hp, walkV, runV, fear, walkT, runT; public (string id, int n)[] loot; public bool wild; public Color tint = Color.white; }
    static readonly Dictionary<string, Kind> KINDS = new() {
        { "stag", new Kind { name = "Geyik", h = 2.25f, hp = 34, idle = "Stand", look = "LookAround.000", eat = "Eat.001", walk = "Run", run = "Run", die = "Die", walkV = 1.5f, runV = 9.5f, walkT = 0.75f, runT = 1.9f, fear = 24, wild = true, loot = new[] { ("pelt", 1), ("meat", 2) } } },
        { "doe", new Kind { name = "Ceylan", h = 1.5f, hp = 24, idle = "Stand", look = "LookAround.000", eat = "Eat.001", walk = "Run", run = "Run", die = "Die", walkV = 1.5f, runV = 9.5f, walkT = 0.75f, runT = 1.9f, fear = 24, wild = true, loot = new[] { ("pelt", 1), ("meat", 1) } } },
        { "rabbit", new Kind { name = "Tavşan", h = 0.42f, hp = 4, idle = "Basic", look = "Guarding", eat = "Basic", walk = "Jump", run = "Running", die = "Dying", walkV = 1.2f, runV = 7.5f, walkT = 1.1f, runT = 2.2f, fear = 13, wild = true, loot = new[] { ("meat", 1) } } },
        { "cow", new Kind { name = "İnek", h = 1.6f, hp = 60, idle = "Idle", look = "Idle", eat = "Idle", walk = "WalkSlow", run = "Run", die = "Death", walkV = 0.7f, runV = 5, walkT = 0.6f, runT = 0.9f, tint = new Color(0.8f, 0.72f, 0.66f), loot = new[] { ("pelt", 1), ("meat", 3) } } },
        { "sheep", new Kind { name = "Koyun", h = 1.05f, hp = 24, idle = "Idle", look = "Idle", eat = "Idle", walk = "WalkSlow", run = "Run", die = "Death", walkV = 0.6f, runV = 4.5f, walkT = 0.6f, runT = 1.3f, fear = 3, tint = new Color(0.85f, 0.82f, 0.74f), loot = new[] { ("meat", 2) } } },
        { "horse", new Kind { name = "At", h = 2.05f, hp = 70, idle = "Idle", look = "Idle", eat = "Idle", walk = "WalkSlow", run = "Run", die = "Death", walkV = 0.9f, runV = 9, walkT = 0.6f, runT = 1.4f, tint = new Color(0.75f, 0.68f, 0.62f), loot = new[] { ("pelt", 1) } } },
        { "chicken", new Kind { name = "Tavuk", h = 0.46f, hp = 3, idle = "Idle1", look = "Idle1", eat = "Eating", walk = "Walk", run = "Walk", die = "Dying", walkV = 0.35f, runV = 2.6f, walkT = 0.7f, runT = 3.2f, fear = 2.2f, loot = new[] { ("meat", 1) } } },
    };
    public static readonly List<Animal> All = new();
    Kind k; RigModel r; string state = "idle"; float t, stateT, hp, flee, checkT, yaw, spd, roam, deadT; Vector3 home, dir; bool dead; readonly List<InvEntry> loot = new(); BoxCollider box;
    public string kind; public bool tame; public void Turn(float y) { yaw = y; transform.rotation = Quaternion.Euler(0, y, 0); } public bool Wild => k.wild && roam <= 0; public bool Dead => dead; public bool IsUnaware() => flee <= 0 && !dead;
    public string LootName => k.name; public List<InvEntry> Loot => loot; public int LootGold { get => 0; set { } } public bool IsGear => false;
    public static bool Has(string n) => KINDS.ContainsKey(n);

    // yakın dövüş hedefleri: düşmanlar ve hayvanlar
    public static IEnumerable<IHittable> Targets() { foreach (var e in Enemy.All) yield return e; foreach (var a in All) yield return a; }

    // roam > 0: evinin çevresinde kalan çiftlik hayvanı
    public static Animal Spawn(string kind, Vector3 pos, Transform parent, float roam = 0)
    {
        var g = new GameObject("Animal-" + kind); g.transform.SetParent(parent, true); g.transform.position = pos; var a = g.AddComponent<Animal>(); a.kind = kind; a.k = KINDS[kind]; a.roam = roam; a.home = pos; a.hp = a.k.hp; a.yaw = Random.value * 360; a.t = Random.value * 20;
        a.r = RigModel.Create(kind, g.transform); var b = new Bounds(); bool f = true; foreach (var (n, p) in a.r.d.parts) { if (p.mesh) { if (f) { b = p.mesh.bounds; f = false; } else b.Encapsulate(p.mesh.bounds); } a.r.Add(n, a.k.tint); }
        float s = a.k.h / b.size.y * Random.Range(0.93f, 1.06f); a.r.transform.localScale = Vector3.one * s; a.r.transform.localPosition = Vector3.down * b.min.y * s;
        Gfx.Blob(g.transform, Mathf.Max(0.18f, b.size.z * s * 0.34f)); g.layer = Phys.FOE; var rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; a.box = g.AddComponent<BoxCollider>(); var sz = new Vector3(Mathf.Max(0.25f, Mathf.Min(b.size.x, b.size.z * 0.4f) * s), a.k.h * 0.85f, b.size.z * s * 0.9f); a.box.size = sz; a.box.center = Vector3.up * a.k.h * 0.45f;
        g.transform.rotation = Quaternion.Euler(0, a.yaw, 0); a.Pose(); return a;
    }
    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update()
    {
        var pl = PlayerController.I; if (!pl || !Main.I.world) return; float dt = Time.deltaTime, d = Vector3.Distance(pl.transform.position, transform.position);
        if (k.wild && roam <= 0 && d > 190 || dead && (deadT += dt) > 240 && d > 40) { Destroy(gameObject); return; }
        if (d > 150) return; t += dt; if (dead) { Pose(); return; }
        stateT -= dt; checkT -= dt; if (checkT <= 0)
        {
            checkT = 0.25f; if (tame) { state = "idle"; stateT = 2; spd = 0; } float fear = k.fear * (pl.crouch ? 0.38f : 1); if (tame) { } else if (d < fear && !pl.dead) Scare(pl.transform.position, Random.Range(3.5f, 6));
            else if (k.wild) foreach (var e in Enemy.All) if (!e.dead && (e.transform.position - transform.position).sqrMagnitude < 144) { Scare(e.transform.position, 4); break; }
            // önü kapalıysa ya da suya gidiyorsa döner
            if (spd > 0.1f)
            {
                var w = Main.I.world; var nx = transform.position + dir * Mathf.Max(1.6f, spd * 0.5f); bool bad = w.Height(nx.x, nx.z) < World.WATER_Y + 0.35f || Mathf.Abs(w.Height(nx.x, nx.z) - transform.position.y) > 2.4f;
                if (!bad && Physics.SphereCast(transform.position + Vector3.up * Mathf.Max(0.35f, k.h * 0.5f), Mathf.Min(0.35f, k.h * 0.3f), dir, out var h, Mathf.Max(1.2f, spd * 0.35f), 1, QueryTriggerInteraction.Ignore) && h.normal.y < 0.6f) bad = true;
                if (bad) dir = Quaternion.Euler(0, (GetHashCode() & 1) == 0 ? 55 : -55, 0) * dir;
            }
        }
        if (flee > 0) { flee -= dt; if (flee <= 0) { state = "look"; stateT = 3; } }
        else if (stateT <= 0)
        {
            float q = Random.value; state = q < 0.4f ? "eat" : q < 0.58f ? "look" : q < 0.7f ? "idle" : "walk"; stateT = Random.Range(4f, 9f); var toH = home - transform.position; toH.y = 0; float lim = roam > 0 ? roam : 26;
            dir = toH.magnitude > lim ? toH.normalized : Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward; if (state == "walk") stateT = Random.Range(2.5f, 6f);
        }
        float want = flee > 0 ? k.runV : state == "walk" ? k.walkV : 0; spd = Mathf.MoveTowards(spd, want, dt * (flee > 0 ? 16 : 3));
        if (spd > 0.02f) { yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, Mathf.Min(1, dt * (flee > 0 ? 6 : 2.2f))); var p = transform.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * spd * dt; p.y = Main.I.world.Height(p.x, p.z) - 0.02f; transform.position = p; }
        var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var a = transform.position; float dy = d < 60 ? Main.I.world.Height(a.x + f.x * 0.5f, a.z + f.z * 0.5f) - Main.I.world.Height(a.x - f.x * 0.5f, a.z - f.z * 0.5f) : 0;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(-Mathf.Atan(dy) * Mathf.Rad2Deg * 0.8f, yaw, 0), Mathf.Min(1, dt * 8)); Pose();
    }

    // ölüm: sağa ya da sola devrilen hazır kliplerden biri
    string DieClip() { if (r.d.clips.ContainsKey(k.die)) return k.die; string b = k.die + ".001"; return (GetHashCode() & 1) == 0 && r.d.clips.ContainsKey(b) ? b : k.die + ".000"; }
    string last = ""; float blend = 1;
    void Pose()
    {
        if (!r.Visible && t > 1 && !dead) return; string c = dead ? DieClip() : spd > k.walkV * 1.6f ? k.run : spd > 0.15f ? k.walk : state == "eat" ? k.eat : state == "look" ? k.look : k.idle; if (!r.d.clips.TryGetValue(c, out var cl)) return;
        if (c != last) { last = c; blend = 0; } blend = Mathf.Min(1, blend + Time.deltaTime * 4);
        float rate = dead ? 1 : c == k.run && spd > k.walkV * 1.6f ? k.runT * spd / k.runV : c == k.walk && spd > 0.15f ? k.walkT : 1; phase += Time.deltaTime * rate / Mathf.Max(0.05f, cl.len); if (dead) phase = Mathf.Clamp01(t / cl.len);
        r.Sample(c, phase, 1, false, !dead); r.Apply(true, blend >= 1 ? 1 : Mathf.Min(1, Time.deltaTime * 14));
    }
    float phase;

    public void Scare(Vector3 from, float s)
    {
        if (dead) return; if (flee <= 0) { dir = transform.position - from; dir.y = 0; dir = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * dir.normalized; if (k.wild) foreach (var o in All) if (o != this && o.kind != "rabbit" && o.k.wild && o.flee <= 0 && (o.transform.position - transform.position).sqrMagnitude < 400) { o.flee = s; o.dir = Quaternion.Euler(0, Random.Range(-20f, 20f), 0) * dir; } }
        flee = Mathf.Max(flee, s); state = "walk";
    }

    public void Hurt(float dmg, Vector3 from, bool power)
    {
        if (dead) return; hp -= dmg * Cfg.dmgOut; var kb = transform.position - from; kb.y = 0; HitFx.Spawn(transform.position + Vector3.up * k.h * 0.6f, new Color(0.45f, 0.04f, 0.03f), kb, 10); DmgNumber.Show(transform.position + Vector3.up * (k.h + 0.2f), dmg); Scare(from, 8);
        if (hp > 0) return; dead = true; spd = 0; t = 0; phase = 0; foreach (var (id, n) in k.loot) loot.Add(new InvEntry { id = id, n = n }); box.isTrigger = true; box.size = new Vector3(Mathf.Max(0.8f, box.size.x * 1.6f), 0.8f, Mathf.Max(0.8f, box.size.z)); box.center = Vector3.up * 0.4f; var bl = transform.Find("Blob"); if (bl) Destroy(bl.gameObject);
    }
    public void Volume(out Vector3 a, out Vector3 b, out float r) { var s = box.size; r = Mathf.Max(0.12f, Mathf.Min(s.x, s.y) * 0.5f); float h = Mathf.Max(0, s.z * 0.5f - r); a = transform.TransformPoint(box.center + Vector3.forward * h); b = transform.TransformPoint(box.center - Vector3.forward * h); }
    public string Prompt() => !dead ? "" : loot.Count == 0 ? $"{k.name} (boş)" : $"[E] Ara: {k.name}";
    public void Interact(PlayerController p) { if (dead) UI.I.OpenLoot(this); }
}

// Kuzgun: yerde bekler, yaklaşınca havalanıp daire çizer. circle: baştan uçan sürü.
public class Raven : MonoBehaviour
{
    public static readonly List<Raven> All = new(); RigModel r; float t, fly; Vector3 c, vel; bool air; public bool still; float rad, h0, sp;
    public static Raven Spawn(Vector3 pos, Transform parent, bool flying)
    {
        var g = new GameObject("Raven"); g.transform.SetParent(parent, true); g.transform.position = pos; var a = g.AddComponent<Raven>(); a.r = RigModel.Create("raven", g.transform); float lo = 9; foreach (var (n, p) in a.r.d.parts) { a.r.Add(n, new Color(0.8f, 0.8f, 0.9f)); lo = Mathf.Min(lo, p.mesh.bounds.min.y); }
        a.r.transform.localScale = Vector3.one * 0.29f; a.r.transform.localPosition = Vector3.down * lo * 0.29f; a.t = Random.value * 9; a.c = pos; a.rad = Random.Range(14f, 30f); a.h0 = Random.Range(13f, 24f); a.sp = Random.Range(0.28f, 0.42f) * (Random.value < 0.5f ? -1 : 1); a.air = flying; a.fly = flying ? 9 : 0; g.transform.rotation = Quaternion.Euler(0, Random.value * 360, 0); return a;
    }
    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);
    void Update()
    {
        var pl = PlayerController.I; if (!pl || !Main.I.world) return; float dt = Time.deltaTime, d = Vector3.Distance(pl.transform.position, transform.position); if (d > 260) { if (air && transform.parent == Main.I.world.transform) Destroy(gameObject); return; } t += dt;
        if (!air && !still && d < (pl.crouch ? 5 : 12)) { air = true; Sfx.PlayAt("cloth", transform.position, 1.4f); foreach (var o in All) if (!o.air && (o.transform.position - transform.position).sqrMagnitude < 200) o.air = true; }
        if (air)
        {
            fly += dt; float a = t * sp; var want = c + new Vector3(Mathf.Cos(a) * rad, h0 + Mathf.Sin(t * 0.5f) * 1.5f, Mathf.Sin(a) * rad); var to = want - transform.position; var v = Vector3.ClampMagnitude(to * 0.9f, 8); vel = Vector3.Lerp(vel, v, dt * 1.8f); transform.position += vel * dt; float g = Main.I.world.Height(transform.position.x, transform.position.z) + 0.4f; if (transform.position.y < g) transform.position = new Vector3(transform.position.x, g, transform.position.z);
            if (vel.sqrMagnitude > 0.3f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(vel) * Quaternion.Euler(0, 0, -sp * 55), dt * 4); if (!r.Visible) return; bool glide = fly > 6 && Mathf.Repeat(t * 0.21f, 1) < 0.45f; r.Sample("fly", glide ? 0.25f : t / (fly < 3 ? 0.5f : 0.85f)); r.Apply(true, glide ? Mathf.Min(1, dt * 6) : Mathf.Min(1, dt * 18));
        }
        else { if (!r.Visible && t > 1) return; r.Sample("stand", 0); float q = Mathf.Repeat(t * 0.35f, 1); if (q < 0.25f) r.Turn("head", new Vector3(0, Mathf.Sin(t * 9) * 25, 0)); r.Apply(); }
    }
}

// Yolcu: yol boyunca düğümden düğüme yürür
public class RoadWalker : MonoBehaviour
{
    public List<Vector2> road; public int i, step = 1; public float side, speed = 1.5f; Npc n; float stuck; Vector3 lp;
    void Start() { n = GetComponent<Npc>(); lp = transform.position; }
    void Update()
    {
        var pl = PlayerController.I; if (!pl || !n || !n.cm) return; if (Vector3.Distance(pl.transform.position, transform.position) > 175) { Main.I.world.npcs.Remove(n.npcId); Destroy(gameObject); return; }
        if (n.faceNode || n.afraid) { n.target = null; return; }
        stuck += Time.deltaTime; if (stuck > 3) { stuck = 0; if ((transform.position - lp).sqrMagnitude < 0.5f) i += step; lp = transform.position; }
        if (n.target.HasValue) return; i += step; if (i < 0 || i >= road.Count) { step = -step; i += step * 2; i = Mathf.Clamp(i, 0, road.Count - 1); }
        var a = road[i]; var b = road[Mathf.Clamp(i + step, 0, road.Count - 1)]; var dv = (b - a).normalized; n.WalkTo(new Vector3(a.x + dv.y * side, 0, a.y - dv.x * side), speed);
    }
}

public class Spin : MonoBehaviour { public Vector3 axis = Vector3.forward; public float v = 20; void Update() => transform.Rotate(axis, v * Time.deltaTime, Space.Self); }
