using System.Collections.Generic;
using UnityEngine;

// Konuşulabilen köylü / kasabalı. Hikâye betiği tarafından yürütülebilir ve konuşturulabilir.
public class Npc : MonoBehaviour, IInteractable
{
    public static readonly List<Npc> All = new();
    public string npcName = "Köylü", npcId = "";
    public string modelPath = "mini/character-male-a";
    public float wander = 4, speed = 1.6f;
    public Vector3 home;
    public Vector3? target;
    public Transform faceNode;
    public bool talkable = true, afraid;
    public CharModel cm;
    public float height = 1.75f;
    public string weapon = "";
    public bool shield;
    CharacterController cc;
    TextMesh bubble;
    float bubbleT, wanderT, gesture, vy;
    // meslek: demirci örste döver, oduncu kütük yarar; oyuncu yanaşınca işi bırakıp ona bakar
    public string job = ""; public Vector3 jobAt, jobFace; float workT, hitT, strikeT = -1; bool toJob;
    bool Work(float dt, PlayerController pl)
    {
        if (job == "" || faceNode || afraid || target.HasValue && !toJob || Game.IsNight()) { workT = 0; return false; } var d = jobAt - transform.position; d.y = 0;
        if (workT <= 0) return false; if (d.magnitude > 0.45f) { if (!toJob) { toJob = true; target = jobAt; speed = 1.3f; } return false; }
        toJob = false; target = null; workT -= dt; if (pl && Vector3.Distance(pl.transform.position, transform.position) < 2.6f) { Face(pl.transform.position - transform.position, dt * 4); return true; }
        Face(jobFace - transform.position, dt * 5); if ((hitT -= dt) <= 0) { hitT = job == "smith" ? 1.25f : 1.9f; cm.SetSwing(2); cm.PlayOnce("attack-melee-right", job == "smith" ? 0.85f : 0.7f); strikeT = job == "smith" ? 0.36f : 0.44f; }
        if (strikeT > 0 && (strikeT -= dt) <= 0)
        {
            var at = jobFace + Vector3.up * (job == "smith" ? 0.85f : 0.4f); if (pl && Vector3.Distance(pl.transform.position, at) < 30) { Sfx.PlayAt(job == "smith" ? "anvil" : "wood", at, Random.Range(0.92f, 1.08f)); HitFx.Spawn(at, job == "smith" ? new Color(1, 0.62f, 0.2f) : new Color(0.62f, 0.46f, 0.28f), Vector3.up * 1.5f, job == "smith" ? 9 : 5, job == "smith"); }
        }
        return true;
    }
    public float Gesture { set => gesture = value; }

    public static Npc Spawn(Transform parent, string id, string name, string model, Vector3 worldPos, float wander = 4)
    {
        var g = new GameObject("NPC-" + id);
        g.transform.SetParent(parent, true);
        g.transform.position = worldPos;
        var n = g.AddComponent<Npc>();
        n.npcId = id; n.npcName = name; n.modelPath = model; n.wander = wander;
        return n;
    }

    void Start()
    {
        cc = gameObject.AddComponent<CharacterController>();
        gameObject.AddComponent<CCPush>().force = 0.5f; cc.height = height; cc.radius = 0.32f; cc.center = new Vector3(0, height * 0.5f, 0);
        cm = CharModel.Spawn(modelPath, transform, height);
        if (weapon != "") cm.SetWeapon(weapon);
        if (shield) cm.SetShield(true);
        bubble = Gfx.Label(transform, "", new Vector3(0, height + 0.45f, 0), new Color(1, 0.96f, 0.85f), 0.025f, 48);
        bubble.gameObject.SetActive(false);
        home = transform.position;
        wanderT = Random.value * 4;
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Say(string t, float dur = 3.5f)
    {
        if (bubble == null) return;
        bubble.text = Wrap(t, 38);
        bubble.gameObject.SetActive(true);
        bubbleT = dur; gesture = 1;
        UI.I?.Subtitle(npcName, t, dur);
    }

    public Npc SetJob(string j, Vector3 at, Vector3 face) { job = j; jobAt = at; jobFace = face; return this; }
    public void HideBubble() { if (bubble) bubble.gameObject.SetActive(false); }

    static string Wrap(string s, int w)
    {
        var words = s.Split(' '); var sb = new System.Text.StringBuilder(); int line = 0;
        foreach (var x in words) { if (line + x.Length > w) { sb.Append('\n'); line = 0; } sb.Append(x).Append(' '); line += x.Length + 1; }
        return sb.ToString().TrimEnd();
    }

    public void WalkTo(Vector3 p, float spd = 1.6f) { target = p; speed = spd; }

    public void Place(Vector3 p)
    {
        if (cc) cc.enabled = false;
        transform.position = p;
        if (cc) cc.enabled = true;
        target = null;
    }

    void Update()
    {
        if (cc == null) return;
        float dt = Time.deltaTime;
        var pl = PlayerController.I;
        if (pl && Vector3.Distance(pl.transform.position, transform.position) > 140) return;
        if (bubbleT > 0) { bubbleT -= dt; if (bubbleT <= 0) bubble.gameObject.SetActive(false); }
        gesture = Mathf.Max(0, gesture - dt * 0.6f);
        Vector3 mv = Vector3.zero; bool busy = cm && Work(dt, pl);
        if (afraid && pl && Vector3.Distance(pl.transform.position, transform.position) < 14)
        {
            mv = transform.position - pl.transform.position; mv.y = 0; mv.Normalize();
            speed = 4.5f;
            if (Random.value < 0.004f) Say(new[] { "Uzak dur!", "Günahkâr! Yaklaşma!", "Muhafızlar!", "Tanrılar bizi korusun..." }[Random.Range(0, 4)], 2);
        }
        else if (target.HasValue)
        {
            Vector3 to = target.Value - transform.position; to.y = 0;
            if (to.magnitude > 0.4f) mv = to.normalized; else target = null;
        }
        else if (busy) { }
        else if (wander > 0 && faceNode == null)
        {
            wanderT -= dt;
            if (wanderT <= 0)
            {
                wanderT = Random.Range(4f, 10f); if (job != "" && !Game.IsNight() && Random.value < 0.7f) { workT = Random.Range(14f, 30f); wanderT = 1; toJob = false; return; }
                if (Random.value < 0.6f) { target = home + new Vector3(Random.Range(-wander, wander), 0, Random.Range(-wander, wander)); speed = 1.3f; }
            }
        }
        if (mv != Vector3.zero)
        {
            Face(mv, dt * 6);
            if ((cc.collisionFlags & CollisionFlags.Sides) != 0 && target.HasValue && Random.value < 0.02f) target = null;
        }
        else if (faceNode) Face(faceNode.position - transform.position, dt * 5);
        vy = cc.isGrounded ? -1 : vy - 20 * dt;
        cc.Move(new Vector3(mv.x * speed, vy, mv.z * speed) * dt);
        float hv = mv.magnitude * speed;
        if (cm)
        {
            if (hv > 3.5f) cm.Play("sprint");
            else if (hv > 0.2f) cm.Play("walk");
            else if (gesture > 0.5f && cm.Has("interact-right")) cm.Play("interact-right", 0.3f);
            else cm.Play("idle", 0.3f);
        }
    }

    void Face(Vector3 dir, float k)
    {
        if (new Vector2(dir.x, dir.z).magnitude < 0.01f) return;
        transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(transform.eulerAngles.y, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, Mathf.Min(1, k)), 0);
    }

    public string Prompt() => talkable && !afraid ? $"[E] Konuş: {npcName}" : "";
    public void Interact(PlayerController p) { if (talkable && !afraid) Main.I.story.OnTalk(this); }
}
