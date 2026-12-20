using UnityEngine;

// Dört ayaklılar: "Evil Giant Rat" (hazır klipler) ve "Wolf" (kemikler işlemsel oynatılır). İkisi de CC0.
public class BeastRig : MonoBehaviour
{
    RigModel r; bool wolf, bug, boar; float t, scale, was = -1; int hit;
    static readonly Color FUR = new(0.95f, 0.95f, 1f);

    public static GameObject Make(string kind, Color c)
    {
        var g = new GameObject("Creature-" + kind); var m = g.AddComponent<BeastRig>(); m.wolf = kind == "wolf"; m.bug = kind == "crawler"; m.boar = kind == "boar"; m.r = RigModel.Create(m.bug ? "bug" : kind, g.transform); m.t = Random.value * 9;
        m.scale = m.boar ? 0.47f : m.bug ? 1.6f : m.wolf ? 0.31f : 0.34f; m.r.transform.localScale = Vector3.one * m.scale; m.r.transform.localPosition = Vector3.up * (m.boar ? 0.61f : m.bug ? 0.04f : m.wolf ? 0 : 0.01f);
        foreach (var (n, p) in m.r.d.parts)
            if (m.bug) m.r.Add(n, new Color(0.62f, 0.5f, 0.85f)); else if (m.wolf) m.r.Add(p.mesh, Gfx.MatTex(Gfx.Tex("wolf_fur"), FUR)); else if (n == "Eyes") m.r.Add(p.mesh, Gfx.Mat(new Color(1f, 0.55f, 0.15f), 0.7f)); else m.r.Add(n);
        if (m.wolf) foreach (int s in new[] { -1, 1 }) m.Eye(s);
        if (m.boar) m.r.transform.localRotation = Quaternion.Euler(0, 180, 0);   // bu model -z yönüne bakıyor
        m.Pose(0, 0, -1); return g;
    }

    // gerçek gövde ölçüsü (deri sınır kutusu şişirilmiş olduğundan mesh'ten)
    public Bounds Body() { var b = new Bounds(); bool f = true; foreach (var p in r.d.parts.Values) { if (f) { b = p.mesh.bounds; f = false; } else b.Encapsulate(p.mesh.bounds); } return new Bounds((boar ? new Vector3(-b.center.x, b.center.y, -b.center.z) : b.center) * scale + r.transform.localPosition, b.size * scale); }

    void Eye(int s)
    {
        var h = r.Bone("Head"); var e = Gfx.Sphere(h, 0.034f, Vector3.zero, new Color(1f, 0.78f, 0.2f), 0.6f);
        e.transform.position = r.transform.TransformPoint(new Vector3(0.19f * s, 3.04f, 2.0f)); e.transform.rotation = r.transform.rotation * Quaternion.Euler(0, 40 * s, 0);
    }

    public void Pose(float phase, float move, float attack)
    {
        t += Time.deltaTime; var cam = Camera.main; if (cam && (cam.transform.position - transform.position).sqrMagnitude > 900 && !r.Visible) return;
        if (boar) { r.Sample(move > 0.08f ? "walk" : "default", phase * 0.13f); if (attack >= 0) r.Sample("attack", attack, Mathf.Clamp01(Mathf.Sin(attack * Mathf.PI) * 3), false, false); r.Apply(true, Mathf.Min(1, Time.deltaTime * 16)); return; }
        if (bug)
        {
            r.Sample("Idle", t * 0.6f, 1); if (move > 0.1f) r.Sample("Run", phase * 0.3f, Mathf.Clamp01(move * 2.5f)); r.Turn("Head", new Vector3(0, Mathf.Sin(t * 1.3f) * 10 * (1 - move), 0));
            if (attack >= 0) r.Sample(hit % 2 == 0 ? "Attack.000" : "Attack.001", attack, Mathf.Clamp01(Mathf.Sin(attack * Mathf.PI) * 3), false, false); else if (was >= 0) hit++; was = attack;
            r.Apply(); return;
        }
        if (!wolf)
        {
            r.Sample("Walk", t * 0.25f, 1); if (move < 0.15f) r.Sample("Walk", 0.02f, 1);
            else r.Sample(move > 0.75f ? "Run" : "Walk", phase * 0.16f);
            r.Turn("Head", new Vector3(Mathf.Sin(t * 2.3f) * 4, Mathf.Sin(t * 0.8f) * 9, 0));
            if (attack >= 0) r.Sample("Attack.000", attack, Mathf.Clamp01(Mathf.Sin(attack * Mathf.PI) * 2.5f), false, false);
            r.Apply(); return;
        }
        r.Rest(); float run = Mathf.InverseLerp(0.55f, 1f, move), amp = Mathf.Lerp(24, 38, run) * move;
        void Leg(string side, bool front, float ph)
        {
            float s = Mathf.Sin(phase + ph), k = Mathf.Max(0, Mathf.Cos(phase + ph)) * move; string a = front ? "FrontLeg" : "BackLeg";
            r.Turn(a + "1" + side, new Vector3(-s * amp, 0, 0)); r.Turn(a + "2" + side, new Vector3((front ? 1 : -1) * k * 46, 0, 0)); r.Turn(a + "3" + side, new Vector3((front ? 0.5f : 1) * k * 38, 0, 0));
        }
        float lag = Mathf.Lerp(Mathf.PI, 0.5f, run); Leg("_L", true, 0); Leg("_R", true, lag); Leg("_L", false, Mathf.Lerp(Mathf.PI * 1.5f, Mathf.PI, run)); Leg("_R", false, Mathf.Lerp(Mathf.PI * 0.5f, Mathf.PI + 0.5f, run));
        r.Shift("Bone", new Vector3(0, Mathf.Abs(Mathf.Sin(phase)) * 0.18f * move, 0)); r.Turn("Bone", new Vector3(Mathf.Sin(phase) * 5 * run, 0, 0));
        float at = attack >= 0 ? Mathf.Sin(attack * Mathf.PI) : 0;
        r.Turn("Neck1", new Vector3(8 * move - 14 * at, Mathf.Sin(t * 0.7f) * 10 * (1 - move), 0)); r.Turn("Head", new Vector3(Mathf.Sin(t * 1.9f) * 2 - 16 * at, 0, 0)); r.Turn("Jaw1", new Vector3(26 * at + (Mathf.Sin(t * 7) * 2 + 3), 0, 0));
        for (int i = 1; i <= 4; i++) r.Turn("Tail" + i, new Vector3(i == 1 ? -18 * move : 0, Mathf.Sin(t * 2.6f - i * 0.6f) * 7, 0));
        r.transform.localRotation = Quaternion.Euler(-10 * at, 0, 0); r.Apply();
    }

    public Ragdoll Rag(Vector3 vel) { enabled = false; var b = transform.parent ? transform.parent.Find("Blob") : null; if (b) Destroy(b.gameObject); return Ragdoll.Make(r, bug ? "bug" : wolf ? "wolf" : "rat", vel); }

    public void Die(float k)
    {
        if (boar) { float e2 = k * k; r.transform.localRotation = Quaternion.Euler(0, 0, 86 * e2) * Quaternion.Euler(0, 180, 0); r.transform.localPosition = new Vector3(0.4f * e2, Mathf.Lerp(0.61f, 0.3f, e2), 0); return; }
        if (bug) { float q = k * k; r.transform.localRotation = Quaternion.Euler(0, 0, 178 * q); r.transform.localPosition = new Vector3(0, 0.45f * Mathf.Sin(q * Mathf.PI) + 0.45f * q, 0); return; }
        if (!wolf) { r.Sample("Die", k, 1, false, false); r.Apply(); return; }
        float e = k * k; r.transform.localRotation = Quaternion.Euler(0, 0, 88 * e); r.transform.localPosition = new Vector3(0.35f * e, 0.16f * e, 0);
    }
}
