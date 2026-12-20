using UnityEngine;

// Karakterlere canlılık: eğimde basan ayaklar, hızlanırken yaslanan gövde, dururken küçük alışkanlıklar
public partial class CharModel
{
    Vector3 velS, acc; float leanF, leanS, offL, offR, ikW, actT = 4, actW; int act; Transform pelvis, hipL, hipR, kneeL, kneeR, footL, footR; bool ikInit;
    public int forceAct = -1;

    // ivmeye göre yaslanma: kalkışta öne, duruşta geriye, dönüşte yana
    void Lean(Vector3 dv, float dt)
    {
        if (dt <= 0) return; var v = transform.InverseTransformDirection(dv / dt); if (v.sqrMagnitude > 200) return; var v2 = Vector3.Lerp(velS, v, 1 - Mathf.Exp(-dt * 9)); acc = Vector3.Lerp(acc, (v2 - velS) / dt, 1 - Mathf.Exp(-dt * 8)); velS = v2;
        leanF = Mathf.Lerp(leanF, Mathf.Clamp(acc.z * 1.1f + velS.z * 0.9f, -9, 13), 1 - Mathf.Exp(-dt * 7)); leanS = Mathf.Lerp(leanS, Mathf.Clamp(acc.x * 1.1f, -9, 9), 1 - Mathf.Exp(-dt * 7)); rig.Turn("torso", new Vector3(leanF, 0, -leanS)); rig.Turn("head", new Vector3(-leanF * 0.6f, 0, leanS * 0.5f));
    }

    // dururken: ağırlık değiştirme, kollarını kavuşturma, çene sıvazlama, gerinme
    void IdleLife(float dt, float move)
    {
        float still = (1 - Mathf.Clamp01(move * 4)) * (1 - wFight) * (once == "" ? 1 : 0) * (1 - wCrouch) * (1 - gestW); if (breed != "" || !rig.Visible) return;
        float sw = Mathf.Sin(time * 0.31f + phase * 6), sm = Mathf.SmoothStep(-1, 1, (sw + 1) / 2); rig.Shift("pelvis", new Vector3(sm * 0.045f, 0, 0) * still); rig.Turn("torso", new Vector3(0, 0, sm * 1.4f) * still);
        bool free = wkind is "" or "fist"; if ((actT -= dt) < 0) { act = act == 0 && still > 0.9f ? free && Random.value < 0.5f ? 1 : 2 : 0; actT = act == 0 ? Random.Range(5f, 13f) : act == 1 ? Random.Range(8f, 16f) : 4.2f; }
        int a = forceAct >= 0 ? forceAct : act; if (a != 0) lastAct = a; actW = Mathf.MoveTowards(actW, a != 0 && still > 0.6f ? 1 : 0, dt * 1.9f); float w = Mathf.SmoothStep(0, 1, actW); if (w <= 0) return;
        // 1: kollarını kavuşturur, 2: iki yana bakınır
        if (lastAct == 1) rig.Sample("u_fold", time / 3.3f, w, true, true, Vector3.SqrMagnitude(Camera.main.transform.position - transform.position) < 225);
        else { float k = Mathf.Clamp01(1 - actT / 4.2f), y = Mathf.Sin(Mathf.SmoothStep(0, 1, k) * Mathf.PI * 2); rig.Turn("torso", new Vector3(0, y * 11, 0) * w); rig.Turn("head", new Vector3(2, y * 24, 0) * w); }
    }
    int lastAct = 1;

    // ayakları zemine oturt: her ayağın altındaki yükseklik ölçülür, gerekirse kalça iner, dizler bükülür
    void Plant(float dt, bool near)
    {
        if (!ikInit) { ikInit = true; pelvis = rig.Bone("pelvis"); hipL = rig.Bone("leg_upper_L"); hipR = rig.Bone("leg_upper_R"); kneeL = rig.Bone("leg_lower_L"); kneeR = rig.Bone("leg_lower_R"); footL = rig.Bone("foot_L"); footR = rig.Bone("foot_R"); }
        if (!footL || !footR || !pelvis) return; ikW = Mathf.MoveTowards(ikW, near && wAir < 0.3f && rig.Visible ? Mathf.Lerp(1, 0.55f, runW) : 0, dt * 4); if (ikW <= 0.01f) { offL = offR = 0; return; }
        float y0 = transform.position.y, sc = transform.lossyScale.y; Vector3 nL = Vector3.up, nR = Vector3.up;
        float G(Transform f, ref Vector3 n) { var p = f.position; return Physics.Raycast(new Vector3(p.x, y0 + 0.55f * sc, p.z), Vector3.down, out var h, 1.15f * sc, 1, QueryTriggerInteraction.Ignore) && h.normal.y > 0.6f ? (n = h.normal, Mathf.Clamp(h.point.y - y0, -0.4f * sc, 0.4f * sc)).Item2 : 0; }
        float k = 1 - Mathf.Exp(-dt * 14); offL = Mathf.Lerp(offL, G(footL, ref nL), k); offR = Mathf.Lerp(offR, G(footR, ref nR), k); if (Mathf.Abs(offL) < 0.012f && Mathf.Abs(offR) < 0.012f) return;
        Vector3 tL = footL.position + Vector3.up * offL * ikW, tR = footR.position + Vector3.up * offR * ikW; Quaternion rL = footL.rotation, rR = footR.rotation; pelvis.position += Vector3.up * Mathf.Min(0, Mathf.Min(offL, offR)) * ikW;
        Bend(hipL, kneeL, footL, tL); Bend(hipR, kneeR, footR, tR); footL.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, nL), ikW * 0.8f) * rL; footR.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, nR), ikW * 0.8f) * rR;
    }

    // iki kemikli çözüm: diz kendi düzleminde bükülür, ayak hedefe ulaşır
    void Bend(Transform a, Transform b, Transform c, Vector3 t)
    {
        Vector3 A = a.position, B = b.position, C = c.position; float ab = (B - A).magnitude, cb = (C - B).magnitude, at = Mathf.Clamp((t - A).magnitude, 0.01f, ab + cb - 0.004f); var ax = Vector3.Cross(C - A, B - A); if (ax.sqrMagnitude < 1e-7f) ax = -transform.right; ax.Normalize();
        float Ac(float v) => Mathf.Acos(Mathf.Clamp(v, -1, 1)) * Mathf.Rad2Deg; float h0 = Vector3.Angle(C - A, B - A), k0 = Vector3.Angle(A - B, C - B), h1 = Ac((ab * ab + at * at - cb * cb) / (2 * ab * at)), k1 = Ac((ab * ab + cb * cb - at * at) / (2 * ab * cb));
        a.rotation = Quaternion.AngleAxis(h1 - h0, ax) * a.rotation; b.rotation = Quaternion.AngleAxis(k1 - k0, ax) * b.rotation; a.rotation = Quaternion.FromToRotation(c.position - A, t - A) * a.rotation;
    }
}
