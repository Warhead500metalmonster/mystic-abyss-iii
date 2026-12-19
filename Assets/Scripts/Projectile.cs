using UnityEngine;

// Ok ve büyü mermileri: her karede ışın atarak ilerler.
public class Projectile : MonoBehaviour
{
    public string kind = "arrow";
    public float dmg = 10, grav, life = 6, sneakMult = 1;
    public Vector3 vel;
    public Color col;
    public bool fromPlayer = true;
    bool stuck;

    public static Projectile Spawn(string kind, Vector3 pos, Vector3 vel, float dmg, bool fromPlayer, Color col, float grav)
    {
        var g = new GameObject("Proj-" + kind);
        g.transform.position = pos;
        var p = g.AddComponent<Projectile>();
        p.kind = kind; p.vel = vel; p.dmg = dmg; p.fromPlayer = fromPlayer; p.col = col; p.grav = grav;
        if (kind == "arrow")
        {
            Ext.Make("arrow", g.transform, Vector3.zero, 0, 0.07f);
        }
        else
        {
            Fx.Bolt(g.transform, kind, col);
        }
        if (vel.sqrMagnitude > 0.01f) g.transform.rotation = Quaternion.LookRotation(vel);
        return p;
    }

    void Update()
    {
        if (stuck) return;
        float dt = Time.deltaTime;
        life -= dt;
        if (life <= 0) { Destroy(gameObject); return; }
        vel.y -= grav * dt;
        Vector3 from = transform.position, to = from + vel * dt;
        var hits = kind == "arrow" ? Physics.RaycastAll(from, vel.normalized, (to - from).magnitude, ~0, QueryTriggerInteraction.Collide) : Physics.SphereCastAll(from, 0.16f, vel.normalized, (to - from).magnitude, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
        {
            if (h.collider.isTrigger && !h.collider.GetComponent<HitVol>() || fromPlayer && h.collider.CompareTag("Player") || fromPlayer && h.collider is CharacterController || !fromPlayer && h.collider.GetComponentInParent<Enemy>()) continue;
            var q = h; if (q.distance <= 0 && q.point == Vector3.zero) { q.point = from; q.normal = -vel.normalized; } OnHit(q);
            return;
        }
        transform.position = to;
        if (vel.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(vel);
    }

    void OnHit(RaycastHit h)
    {
        Vector3 p = h.point;
        if (fromPlayer)
        {
            var e = h.collider.GetComponentInParent<IHittable>();
            if (e != null && !e.Dead)
            {
                float d = dmg;
                if (e.IsUnaware() && sneakMult > 1) { d *= sneakMult; Game.Msg($"{sneakMult:0} kat hasarlı gizli atış!"); Game.UseSkill("sneak", 1.5f); }
                if (e is Enemy en) { en.hitAt = p; en.PoiseHit(kind == "arrow" ? 16 + dmg * 0.3f : kind == "frost" ? 20 : 34); if (kind == "firebolt") en.Burn(4); if (kind == "frost") en.slowT = 4.5f; UI.I.HitFoe(en); }
                e.Hurt(d, p - vel.normalized * 3, false);
                if (kind != "arrow" && PlayerController.I) PlayerController.I.RecordSpellHit();
                Sfx.PlayAt("hit", p); if (kind == "arrow") { Destroy(gameObject); return; }
            }
        }
        else
        {
            var pl = h.collider.GetComponentInParent<PlayerController>();
            if (pl) pl.TakeDamage(dmg, p - vel.normalized * 3);
        }
        if (kind == "arrow")
        {
            transform.position = p; var hrb = h.rigidbody; if (hrb) { if (!hrb.isKinematic) hrb.AddForceAtPosition(vel * 0.12f, p, ForceMode.Impulse); transform.SetParent(h.collider.transform, true); }
            stuck = true;
            Destroy(gameObject, 8f);
            return;
        }
        Phys.Blast(p, 3.2f, 7.5f); Splash(p, h.collider.GetComponentInParent<Enemy>()); Fx.Burst(p, kind, col, h.normal); Sfx.PlayAt(kind == "frost" ? "ice_hit" : kind == "firebolt" ? "fire_hit" : "holy_hit", p, Random.Range(0.93f, 1.07f)); if (PlayerController.I && (PlayerController.I.transform.position - p).sqrMagnitude < 64) PlayerController.I.Shake(0.22f);
        Destroy(gameObject);
    }

    // patlamanın çevresindekiler: ateş savurur, buz yavaşlatır
    void Splash(Vector3 p, Enemy hit)
    {
        if (!fromPlayer || kind == "smite") return;
        foreach (var e in Enemy.All.ToArray()) { if (e.dead) continue; var d = e.Center - p; float m = d.magnitude; if (m > 2.8f) continue; if (kind == "frost") { e.slowT = Mathf.Max(e.slowT, 2.5f); continue; } if (e != hit) { e.Hurt(dmg * 0.4f, p, false); e.Burn(2.5f); } if (!e.dead && !e.Heavyset) { d.y = 0; e.Knock(d.normalized * (e == hit ? 5 : 6.5f) + Vector3.up * 2.6f); } }
    }
}
