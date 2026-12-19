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
            Gfx.Box(g.transform, new Vector3(0.02f, 0.02f, 0.7f), Vector3.zero, new Color(0.54f, 0.42f, 0.23f));
            Gfx.Box(g.transform, new Vector3(0.04f, 0.04f, 0.08f), new Vector3(0, 0, 0.36f), new Color(0.74f, 0.75f, 0.78f));
            Gfx.Box(g.transform, new Vector3(0.06f, 0.005f, 0.12f), new Vector3(0, 0, -0.3f), new Color(0.9f, 0.88f, 0.82f));
        }
        else
        {
            Gfx.Sphere(g.transform, 0.16f, Vector3.zero, col, 6f);
            Gfx.Sphere(g.transform, 0.28f, Vector3.zero, new Color(col.r, col.g, col.b, 0.35f), 2f);
            Gfx.PointLight(g.transform, Vector3.zero, col, 2.5f, 7f);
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
        var hits = Physics.RaycastAll(from, vel.normalized, (to - from).magnitude, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
        {
            if (fromPlayer && h.collider.CompareTag("Player")) continue;
            OnHit(h);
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
        Phys.Blast(p, 3.2f, 6.5f); Burst(p);
        Destroy(gameObject);
    }

    void Burst(Vector3 p)
    {
        var b = new GameObject("Burst");
        b.transform.position = p;
        var s = Gfx.Sphere(b.transform, 0.6f, Vector3.zero, new Color(col.r, col.g, col.b, 0.5f), 3f);
        var l = Gfx.PointLight(b.transform, Vector3.zero, col, 5, 9);
        b.AddComponent<BurstFx>().Init(s.transform, l);
    }
}

public class BurstFx : MonoBehaviour
{
    Transform s; Light l; float t;
    public void Init(Transform s, Light l) { this.s = s; this.l = l; }
    void Update()
    {
        t += Time.deltaTime / 0.35f;
        if (s) s.localScale = Vector3.one * 1.2f * Mathf.Lerp(1, 2.2f, t);
        if (l) l.intensity = Mathf.Lerp(5, 0, t);
        if (t >= 1) Destroy(gameObject);
    }
}
