using System.Collections;
using UnityEngine;

// --auto=anim: her hareketi yandan altı kare olarak çeker (a_<hareket>_<kare>.png).
public static class AnimTest
{
    public static IEnumerator Run(string dir)
    {
        var m = Main.I; var p = PlayerController.I; m.story.enabled = false; UI.I.ShowHud(false); p.vm.gameObject.SetActive(false); p.invuln = true; p.frozen = true; m.world.enabled = false; p.cc.enabled = false;
        foreach (var e in Enemy.All.ToArray()) e.gameObject.SetActive(false);
        var o = new Vector3(0, 400, 0); Gfx.Box(null, new Vector3(90, 0.2f, 60), o - Vector3.up * 0.1f, new Color(0.3f, 0.32f, 0.3f));
        for (int i = -40; i < 40; i++) Gfx.Box(null, new Vector3(0.04f, 0.02f, 8), o + new Vector3(i * 0.5f, 0, 0), new Color(0.5f, 0.5f, 0.45f));
        foreach (var (n, v, w, sh, yaw) in new[] { ("walk", new Vector3(1.5f, 0, 0), "", false, 90f), ("walksword", new Vector3(2f, 0, 0), "sword", true, 90f), ("run", new Vector3(5.5f, 0, 0), "sword", false, 90f), ("back", new Vector3(-1.8f, 0, 0), "sword", true, 90f), ("strafe", new Vector3(2.4f, 0, 0), "sword", false, 180f), ("jump", new Vector3(3, 0, 0), "", false, 90f), ("crouch", new Vector3(1.4f, 0, 0), "dagger", false, 90f), ("block", Vector3.zero, "sword", true, 150f), ("attack", Vector3.zero, "sword", false, 130f), ("attack2", Vector3.zero, "sword", false, 150f), ("attack3", Vector3.zero, "axe", false, 150f), ("talk", Vector3.zero, "", false, 160f) })
        {
            var g = new GameObject("NPC-" + n); g.transform.position = o; g.transform.rotation = Quaternion.Euler(0, yaw, 0); var c = CharModel.Spawn(n == "talk" ? "mini/character-female-a" : "mini/character-male-a", g.transform, 1.75f); if (w != "") c.SetWeapon(w); c.SetShield(sh); c.crouch = n == "crouch"; c.block = n == "block";
            float t = 0, shot = 0.8f; int k = 0; if (n == "talk") c.Play("interact-right");
            while (k < 6)
            {
                t += Time.deltaTime; var q = o + v * t; if (n == "jump" && t > 0.6f) { float a = t - 0.6f; q.y += Mathf.Max(0, 6.2f * a - 10 * a * a); c.air = q.y > o.y + 0.02f; }
                g.transform.position = q; p.transform.position = new Vector3(q.x, o.y + 1.05f - p.head.localPosition.y, o.z - 3.1f); p.yaw = 0; p.pitch = 2; p.cam.fieldOfView = 50; if (n.StartsWith("attack") && k == 0 && t > 0.72f && shot > 0.79f) { c.SetSwing(n == "attack" ? 2 : n == "attack2" ? 0 : 1); c.PlayOnce("attack-melee-right", 1); shot = 0.78f; }
                if (t > shot) { Main.Shot($"{dir}/a_{n}_{k++}.png"); shot += n == "run" || n.StartsWith("attack") ? 0.085f : n == "walk" || n == "walksword" || n == "back" ? 0.17f : 0.14f; }
                yield return null;
            }
            yield return null; Object.Destroy(g);
        }
        Application.Quit();
    }
}
