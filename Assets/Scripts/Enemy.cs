using System.Collections.Generic;
using UnityEngine;

// Düşman yapay zekâsı: dolaşma, fark etme, kovalama, saldırı, ölüm ve ganimet.
public class Enemy : MonoBehaviour, IHittable, IInteractable, ILootable
{
    public static readonly List<Enemy> All = new();
    public string kind;
    public EnemyDef d;
    public float hp, hpMax, levelMult = 1, leash = 45;
    public bool dead, aggro, alwaysAggro, calm;
    public Vector3 home;
    public string tag2 = "", sid = "";
    CharacterController cc;
    CharModel cm;
    GameObject proc;
    string procKind = "";
    float phase, atkT = -1, atkCd, wanderT, stun, flash, senseT, steer;
    Vector3 wanderTo, vel;
    readonly List<InvEntry> loot = new();
    int lootGold;
    public bool Dead => dead;
    public string LootName => d.name;
    public List<InvEntry> Loot => loot;
    public int LootGold { get => lootGold; set => lootGold = value; }
    public bool IsGear => false;

    public static Enemy Spawn(string kind, Vector3 pos, Transform parent, float mult = 1f)
    {
        var g = new GameObject("Enemy-" + kind);
        g.transform.SetParent(parent, true);
        g.transform.position = pos;
        var e = g.AddComponent<Enemy>();
        e.sid = Save.NextId();
        e.Setup(kind, mult);
        return e;
    }

    void Setup(string k, float mult)
    {
        kind = k; d = Data.ENEMIES[k]; levelMult = mult;
        hpMax = d.hp * mult; hp = hpMax;
        home = transform.position; wanderTo = home;
        cc = gameObject.AddComponent<CharacterController>();
        bool quad = d.model.StartsWith("proc:");
        float sc = d.scale;
        if (quad)
        {
            procKind = d.model.Substring(5);
            var col = procKind == "rat" ? new Color32(0x4a, 0x3a, 0x46, 255) : procKind == "wolf" ? new Color32(0x5e, 0x5a, 0x55, 255) : new Color32(0x5a, 0x2c, 0x6a, 255);
            proc = Gfx.Creature(procKind, col);
            proc.transform.SetParent(transform, false);
            Gfx.Blob(transform, procKind is "wolf" or "boar" ? 0.6f : 0.4f);
            cc.height = procKind is "wolf" or "boar" ? 1.0f : 0.6f; cc.radius = procKind is "wolf" or "boar" ? 0.45f : 0.3f;
        }
        else
        {
            cm = CharModel.Spawn(d.model, transform, 1.75f * sc);
            cm.SetWeapon(k == "bandit" ? (Random.value < 0.5f ? "axe" : "sword") : k == "zombie" ? "" : "sword", k == "draugr");
            if (k == "guard") cm.SetShield(true);
            cc.height = 1.8f * sc; cc.radius = 0.35f * sc;
        }
        gameObject.layer = Phys.FOE; gameObject.AddComponent<CCPush>().force = 0.7f;
        cc.center = new Vector3(0, cc.height * 0.5f, 0);
        cc.stepOffset = 0.4f;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public bool IsUnaware() => !aggro && !dead;

    void Update()
    {
        float dt = Time.deltaTime;
        var pl = PlayerController.I;
        if (dead || pl == null) return; if (freeze > 0) { freeze -= dt; return; }
        Vector3 toP = pl.transform.position - transform.position;
        float dist = toP.magnitude;
        if (dist > 120 && !aggro) return;
        atkCd = Mathf.Max(0, atkCd - dt);
        stun = Mathf.Max(0, stun - dt);
        senseT -= dt;
        if (calm) aggro = false; else if (!aggro && senseT <= 0) { senseT = 0.25f; Sense(pl, dist); }
        if (pl.dead) aggro = false;
        Vector3 move = Vector3.zero;
        float spd = d.speed;
        if (stun > 0) { }
        else if (aggro)
        {
            if ((transform.position - home).magnitude > leash && !alwaysAggro) aggro = false;
            else if (atkT >= 0)
            {
                float step = dt / (d.rate * 0.55f);
                float before = atkT;
                atkT += step;
                if (before < 0.55f && atkT >= 0.55f) DoHit(pl);
                if (atkT >= 1) { atkT = -1; atkCd = d.rate * 0.6f; }
                Face(toP, dt * 6);
            }
            else if (dist < d.reach && atkCd <= 0)
            {
                atkT = 0;
                if (cm) cm.PlayOnce(cm.Has("attack-melee-right") ? "attack-melee-right" : "attack-kick-right", 1.2f / d.rate);
                if (Random.value < 0.5f) Sfx.PlayAt(cm ? "swing" : Voice, transform.position, Random.Range(0.85f, 1.2f));
            }
            else if (dist > d.reach * 0.8f) { move = toP; move.y = 0; move.Normalize(); }
        }
        else
        {
            wanderT -= dt;
            if (wanderT <= 0) { wanderT = Random.Range(3f, 7f); wanderTo = home + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f)); }
            Vector3 tw = wanderTo - transform.position; tw.y = 0;
            if (tw.magnitude > 0.8f) { move = tw.normalized; spd *= 0.35f; }
        }
        if (move != Vector3.zero)
        {
            if ((cc.collisionFlags & CollisionFlags.Sides) != 0) { if (steer == 0) steer = Random.value < 0.5f ? 1 : -1; }
            else steer = Mathf.MoveTowards(steer, 0, dt * 0.7f);
            move = Quaternion.Euler(0, steer * 63, 0) * move;
            Face(move, dt * 8);
        }
        vel.x = Mathf.Lerp(vel.x, move.x * spd, Mathf.Min(1, dt * 8));
        vel.z = Mathf.Lerp(vel.z, move.z * spd, Mathf.Min(1, dt * 8));
        vel.y = cc.isGrounded ? -1f : vel.y - 20 * dt;
        // derin suya girmez
        if (transform.position.y < World.WATER_Y + 2 && Main.I.world && Main.I.levelName == "world") { var nx = transform.position + new Vector3(vel.x, 0, vel.z).normalized * 0.9f; if (Main.I.world.Height(nx.x, nx.z) < World.WATER_Y - 0.7f) { vel.x = 0; vel.z = 0; } }
        cc.Move(vel * dt);
        float hv = new Vector2(vel.x, vel.z).magnitude;
        phase += dt * hv * 2.2f;
        if (cm && atkT < 0) cm.Play(hv > 3.5f ? "sprint" : hv > 0.4f ? "walk" : "idle");
        if (proc) Gfx.AnimateCreature(proc, procKind, phase, Mathf.Min(1, hv / 3), atkT);
        if (flash > 0) flash -= dt;
    }

    void Face(Vector3 dir, float k)
    {
        if (new Vector2(dir.x, dir.z).magnitude < 0.01f) return;
        float ty = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(transform.eulerAngles.y, ty, Mathf.Min(1, k)), 0);
    }

    void Sense(PlayerController pl, float dist)
    {
        if (alwaysAggro && dist < 60) { Alert(); return; }
        float rng = pl.Noise();
        Vector3 to = (pl.transform.position - transform.position).normalized;
        if (Vector3.Dot(transform.forward, to) > 0.2f) rng *= 1.6f;
        if (dist < rng && Los(pl)) Alert();
    }

    bool Los(PlayerController pl)
    {
        Vector3 a = transform.position + Vector3.up * 1.2f, b = pl.transform.position + Vector3.up * 1.2f;
        foreach (var h in Physics.RaycastAll(a, (b - a).normalized, (b - a).magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(transform) || h.collider.CompareTag("Player")) continue;
            if (h.collider.GetComponentInParent<Enemy>() || h.collider.GetComponentInParent<Npc>()) continue;
            return false;
        }
        return true;
    }

    string Voice => kind switch { "wolf" => "wolf", "rat" => "rat", "crawler" => "crawler", "skeleton" => "bones", "draugr" => "shade", "zombie" => "zombie", _ => "grunt" };

    void Alert()
    {
        if (aggro) return;
        aggro = true;
        Sfx.PlayAt(Voice, transform.position, Random.Range(0.85f, 1.12f));
        foreach (var e in All)
            if (e != this && !e.dead && !e.aggro && Vector3.Distance(e.transform.position, transform.position) < 10) e.aggro = true;
    }

    void DoHit(PlayerController pl)
    {
        if ((pl.transform.position - transform.position).magnitude < d.reach + 0.6f)
            pl.TakeDamage(d.dmg * levelMult * Random.Range(0.85f, 1.15f), transform.position);
    }

    float freeze; public void Freeze(float s) { freeze = s; if (cm) cm.hold = s; }
    public string ShownName => d.name; public void Stagger(float s) { if (dead) return; stun = Mathf.Max(stun, s); atkT = -1; }
    public void Hurt(float dmg, Vector3 from, bool power)
    {
        if (dead) return;
        dmg *= Cfg.dmgOut; hp -= dmg; flash = 0.15f; if (Random.value < 0.5f) Sfx.PlayAt(Voice, transform.position, Random.Range(1.05f, 1.25f));
        Alert();
        Vector3 kb = transform.position - from; kb.y = 0;
        vel += kb.normalized * (power ? 12 : 6.5f); kick = Phys.Kick(kb, power, dmg); if (cm) cm.Flinch(kb, power ? 1 : 0.75f);
        HitFx.Spawn(transform.position + Vector3.up * cc.height * 0.65f, kind == "skeleton" ? new Color(0.85f, 0.8f, 0.68f) : kind == "crawler" ? new Color(0.6f, 0.15f, 0.7f) : new Color(0.45f, 0.04f, 0.03f), kb, power ? 24 : 14);
        if (power) { stun = 0.75f; atkT = -1; } else stun = Mathf.Max(stun, 0.2f);
        DmgNumber.Show(transform.position + Vector3.up * (cc.height + 0.2f), dmg);
        if (hp <= 0) Die();
    }

    void Die()
    {
        dead = true; aggro = false;
        Game.kills++;
        Sfx.PlayAt(Voice, transform.position, 0.72f);
        foreach (var (id, ch) in d.loot) if (Random.value < ch) loot.Add(new InvEntry { id = id, n = 1 });
        lootGold = Random.Range(d.goldMin, d.goldMax + 1);
        if (kind == "skeleton" && Random.value < 0.4f && Game.cls == "archer") loot.Add(new InvEntry { id = "arrows", n = 1 });
        Corpse(true);
        Main.I?.story?.OnEnemyKilled(this);
    }

    public ObjSave Capture() => new() { id = sid, dead = dead, hp = hp, pos = dead ? CorpsePos : transform.position, yaw = transform.eulerAngles.y, gold = lootGold, loot = new List<InvEntry>(loot) };
    public void Restore(ObjSave o)
    {
        cc.enabled = false; transform.SetPositionAndRotation(o.pos, Quaternion.Euler(0, o.yaw, 0)); cc.enabled = true;
        hp = o.hp;
        if (!o.dead) return;
        dead = true; lootGold = o.gold; loot.Clear(); loot.AddRange(o.loot);
        restAt = o.pos; Corpse(false);
    }

    Vector3 kick; Ragdoll rag; Vector3? restAt; Rigidbody procRb;
    public Vector3 CorpsePos => restAt ?? (rag ? rag.main.position : procRb ? procRb.position : transform.position);

    // physical: yeni ölüm fizikle savrulur; kayıttan gelen ceset hazır pozda yatar
    void Corpse(bool physical)
    {
        cc.enabled = false; Destroy(cc);
        if (physical)
        {
            if (cm) { rag = cm.Rag(kick); }
            else if (procKind != "boar" && proc.TryGetComponent<BeastRig>(out var br)) rag = br.Rag(kick);
            else { proc.layer = Phys.RAG; var b = proc.AddComponent<BoxCollider>(); b.center = new Vector3(0, 0.36f, -0.1f); b.size = new Vector3(0.6f, 0.5f, 1.3f); procRb = proc.AddComponent<Rigidbody>(); procRb.mass = 25; Buoy.Add(procRb, 1.2f, 0.35f); procRb.linearDamping = 0.5f; procRb.angularDamping = 1.5f; procRb.linearVelocity = kick * 0.7f; procRb.angularVelocity = Vector3.Cross(Vector3.up, kick) * 0.9f + transform.forward * 3; }
            return;
        }
        // tetikleyici kutu
        var bc = gameObject.AddComponent<BoxCollider>();
        bc.isTrigger = true; bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(1.2f, 0.8f, 1.6f);
        if (cm) cm.PlayOnce(cm.Has("die") ? "die" : "fall", 1f, true);
        if (proc) StartCoroutine(Topple());
    }

    System.Collections.IEnumerator Topple()
    {
        float t = 0; var br = proc.GetComponent<BeastRig>();
        if (br) { while (t < 1) { t += Time.deltaTime * 1.4f; br.Die(Mathf.Min(1, t)); yield return null; } yield break; }
        while (t < 1) { t += Time.deltaTime * 2; proc.transform.localRotation = Quaternion.Euler(0, 0, 90 * t); proc.transform.localPosition = new Vector3(0, 0.2f * t, 0); yield return null; }
    }

    public string Prompt()
    {
        if (!dead) return "";
        if (loot.Count == 0 && lootGold == 0) return $"{d.name} (boş)";
        return $"[E] Ara: {d.name}";
    }

    public void Interact(PlayerController p) { if (dead) UI.I.OpenLoot(this); }
}

public class DmgNumber : MonoBehaviour
{
    float t; TextMesh tm; Vector3 start;
    public static void Show(Vector3 pos, float dmg)
    {
        if (!Cfg.dmgNumbers) return;
        var tm = Gfx.Label(null, Mathf.RoundToInt(dmg).ToString(), pos + new Vector3(Random.Range(-0.3f, 0.3f), 0, 0), new Color(1, 0.85f, 0.5f), 0.04f);
        var d = tm.gameObject.AddComponent<DmgNumber>();
        d.tm = tm; d.start = tm.transform.position;
    }
    void Update()
    {
        t += Time.deltaTime / 0.8f;
        transform.position = start + Vector3.up * 0.9f * t;
        var c = tm.color; c.a = 1 - t; tm.color = c;
        if (t >= 1) Destroy(gameObject);
    }
}
