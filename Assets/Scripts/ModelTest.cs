using System.Collections;
using UnityEngine;

// --auto=models: bütün karakter, yaratık, silah ve eşyaları yan yana dizip görüntüler.
public static class ModelTest
{
    public static IEnumerator Run(string dir)
    {
        var m = Main.I; var p = PlayerController.I; m.story.enabled = false; UI.I.ShowHud(false); p.vm.gameObject.SetActive(false); p.invuln = true; p.frozen = true; m.world.enabled = false;
        foreach (var e in Enemy.All.ToArray()) e.gameObject.SetActive(false);
        var o = new Vector3(0, 400, 0); Gfx.Box(null, new Vector3(60, 0.2f, 60), o - Vector3.up * 0.1f, new Color(0.3f, 0.32f, 0.3f)); p.cc.enabled = false;
        var root = new GameObject("Line").transform;
        CharModel C(string who, string spec, float x, string w = "", bool sh = false, float yaw = 180) { var g = new GameObject(who); g.transform.SetParent(root); g.transform.position = o + new Vector3(x, 0, 0); g.transform.rotation = Quaternion.Euler(0, yaw, 0); var c = CharModel.Spawn(spec, g.transform, 1.75f); if (w != "") c.SetWeapon(w); if (sh) c.SetShield(true); return c; }
        void Clear() { foreach (Transform t in root) Object.Destroy(t.gameObject); }
        IEnumerator Snap(string n, Vector3 pos, float yaw, float pitch, float fov = 45) { p.transform.position = o + pos - Vector3.up * p.head.localPosition.y; p.yaw = yaw; p.pitch = pitch; p.cam.fieldOfView = fov; yield return new WaitForSeconds(0.7f); Main.Shot($"{dir}/m_{n}.png"); yield return new WaitForSeconds(0.15f); }
        bool ow = Main.I.Arg("only") == "weap"; if (!ow) {
        string[] a = { "NPC-bram", "NPC-osric", "NPC-marta", "NPC-tilda", "NPC-halvard", "NPC-edwin", "NPC-greta", "NPC-fenwick" }; string[] s = { "mini/character-male-e", "mini/character-worker", "mini/character-female-d", "mini/character-female-b", "mini/character-male-f", "graveyard/character-keeper", "mini/character-female-e", "mini/character-male-c" };
        for (int i = 0; i < 8; i++) C(a[i], s[i], -4.2f + i * 1.2f, i == 0 ? "axe" : i == 1 ? "mace" : "");
        { var cs = root.GetComponentsInChildren<CharModel>(); for (int i = 0; i < cs.Length; i++) cs[i].forceAct = i % 4; yield return new WaitForSeconds(1.2f); p.transform.position = o; yield return Snap("act", new Vector3(-2.2f, 1.35f, -2.6f), 0, 6); foreach (var c in cs) c.forceAct = 0; }
        yield return Snap("npc", new Vector3(0, 1.15f, -4.3f), 0, 4); yield return Snap("face1", new Vector3(-3, 1.6f, -2.2f), 0, 0, 50); yield return Snap("face2", new Vector3(1.8f, 1.6f, -2.2f), 0, 0, 50); Clear();
        var e1 = new[] { C("Enemy-guard", "mini/character-soldier", -4.2f, "sword", true), C("NPC-vg", "mini/character-knight", -3, "sword", true), C("Enemy-bandit", "mini/character-raider", -1.8f, "axe"), C("Enemy-bandit", "mini/character-raider", -0.6f, "sword"), C("Enemy-skeleton", "graveyard/character-skeleton", 0.6f, "sword"), C("Enemy-zombie", "graveyard/character-zombie", 1.8f), C("Enemy-draugr", "graveyard/character-vampire", 3, "sword"), C("Enemy-skeleton", "graveyard/character-skeleton", 4.2f, "sword", false, 120) };
        yield return Snap("foes", new Vector3(0, 1.15f, -4.3f), 0, 4); yield return Snap("foes2", new Vector3(1.6f, 1.5f, -2.5f), 0, 3, 50);
        foreach (var c in e1) c.PlayOnce("attack-melee-right", 0.3f); yield return Snap("attack", new Vector3(0, 1.15f, -4.3f), 0, 4); yield return new WaitForSeconds(1); foreach (var c in e1) c.PlayOnce("die"); yield return new WaitForSeconds(1); yield return Snap("dead", new Vector3(0, 2f, -3.6f), 0, 26); Clear();
        Game.cls = "warrior"; int k = 0; foreach (var (w, ar) in new[] { ("sword", "rags"), ("sword", "armor_leather"), ("mace", "armor_chain"), ("staff", "robe_blue"), ("mace", "robe_white"), ("bow", "armor_leather"), ("dagger", ""), ("bow", "armor_chain") }) { Game.eqArmor = ar; Game.look = k % 6; Game.sex = k % 2; C("Player", Game.HeroModel(), -4.2f + k++ * 1.2f, w, k < 4); }
        yield return Snap("hero", new Vector3(0, 1.15f, -4.3f), 0, 4); yield return Snap("hero2", new Vector3(0, 1.15f, 4.3f), 180, 4); Clear();
        }
        string[] wp = { "sword", "axe", "mace", "dagger", "staff", "bow" }; for (int i = 0; i < 6; i++) for (int j = 0; j < 2; j++) { var c = C("NPC-w" + i, "mini/character-knight", -3.2f + i * 1.3f, wp[i], i < 2, j == 0 ? 180 : 100); c.transform.parent.position += Vector3.up * (j * 2.1f); c.ready = true; }
        yield return new WaitForSeconds(0.5f); yield return Snap("weap", new Vector3(-1.9f, 2.1f, -3f), 0, 3); yield return Snap("weapB", new Vector3(1.9f, 2.1f, -3f), 0, 3); foreach (var c in root.GetComponentsInChildren<CharModel>()) c.PlayOnce("attack-melee-right", 0.35f); yield return Snap("weap2", new Vector3(-1.9f, 2.1f, -3f), 0, 3); foreach (var c in root.GetComponentsInChildren<CharModel>()) c.PlayOnce("attack-melee-right", 0.35f); yield return Snap("weap2B", new Vector3(1.9f, 2.1f, -3f), 0, 3); if (Main.I.Arg("only") == "weap") { Application.Quit(); yield break; } Clear();
        // yürüyüş ve koşu
        var mv = new[] { C("NPC-a", "mini/character-male-a", -3, "", false, 90), C("NPC-b", "mini/character-female-a", -3, "", false, 90), C("Enemy-guard", "mini/character-soldier", -3, "sword", true, 90), C("NPC-edwin", "graveyard/character-keeper", -3, "", false, 90) }; float[] sp = { 1.6f, 2.2f, 5, 1.6f };
        for (int i = 0; i < 4; i++) mv[i].transform.parent.position += new Vector3(i == 2 ? -3 : 0, 0, i * 1.1f); float t = 0; int sh2 = 0; p.transform.position = o + new Vector3(0, 1.6f - p.head.localPosition.y, -5); p.yaw = 0; p.pitch = 5; p.cam.fieldOfView = 55;
        while (t < 2.1f) { t += Time.deltaTime; for (int i = 0; i < 4; i++) mv[i].transform.parent.position += Vector3.right * sp[i] * Time.deltaTime; if (t > 1.2f + sh2 * 0.22f) Main.Shot($"{dir}/m_walk{sh2++}.png"); yield return null; }
        Clear();
        GameObject B(string kd, float x, float yaw) { var g = Gfx.Creature(kd, kd == "wolf" ? new Color32(0x5e, 0x5a, 0x55, 255) : kd == "rat" ? new Color32(0x4a, 0x3a, 0x46, 255) : new Color32(0x5a, 0x2c, 0x6a, 255)); g.transform.SetParent(root); g.transform.position = o + new Vector3(x, 0, 0); g.transform.rotation = Quaternion.Euler(0, yaw, 0); return g; }
        var be = new[] { (B("wolf", -3, 150), "wolf"), (B("wolf", -1.2f, 90), "wolf"), (B("rat", 0.5f, 150), "rat"), (B("rat", 1.7f, 90), "rat"), (B("crawler", 3.2f, 150), "crawler") };
        for (int f = 0; f < 3; f++) { t = 0; bool sn = false; while (t < 0.9f) { t += Time.deltaTime; foreach (var (g, kd) in be) Gfx.AnimateCreature(g, kd, t * 9, f, f == 2 ? t / 0.9f : -1); if (t > 0.5f && !sn) { sn = true; Main.Shot($"{dir}/m_beast{f}.png"); } p.transform.position = o + new Vector3(0, 1.3f - p.head.localPosition.y, -4.6f); p.yaw = 0; p.pitch = 8; p.cam.fieldOfView = 50; yield return null; } }
        Clear();
        foreach (var r in Main.I.Arg("only") is string on && on != "" && on != "weap" ? new[] { on } : new[] { "props", "tavern", "craft", "build" })
        {
            float x = -6, z = 0, rowZ = 0; foreach (var n in RigData.Load(r).parts.Keys) { var g = RigData.Static(r, n); g.transform.SetParent(root); g.transform.localScale = Vector3.one * 0.44f; var bd = Gfx.RenderBounds(g); if (x + bd.size.x > 7) { x = -6; z += rowZ + 0.4f; rowZ = 0; } g.transform.position = o + new Vector3(x, 0, z) - new Vector3(bd.min.x, bd.min.y, bd.min.z); x += bd.size.x + 0.35f; rowZ = Mathf.Max(rowZ, bd.size.z); }
            yield return Snap("pk_" + r, new Vector3(0, 5f, -6f), 0, 30); Clear(); yield return null;
        }
        Application.Quit();
    }
}
