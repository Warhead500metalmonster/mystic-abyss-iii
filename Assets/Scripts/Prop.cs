using System;
using System.Collections.Generic;
using UnityEngine;

// Etkileşimli nesne: yerde eşya, sandık, kullanılabilir nesne, tetikleyici bölge.
// mode: "use" (E ile çağrı), "pickup", "chest", "trigger" (oyuncu girince)
public class Prop : MonoBehaviour, IInteractable, ILootable
{
    public string mode = "use", text = "";
    public Action action;
    public bool once = true, used, looted, gear;
    public string sid = "";      // kayıt kimliği
    public string itemId = "";
    public int itemN = 1;
    readonly List<InvEntry> loot = new();
    int lootGold;
    string lootName = "Sandık";
    public string LootName => lootName;
    public List<InvEntry> Loot => loot;
    public int LootGold { get => lootGold; set => lootGold = value; }
    public bool IsGear => gear;

    public static Prop Make(Transform parent, Vector3 worldPos, Vector3 size, string mode, string text = "", Action act = null)
    {
        var g = new GameObject("Prop-" + mode);
        g.transform.SetParent(parent, true);
        g.transform.position = worldPos;
        var p = g.AddComponent<Prop>();
        p.mode = mode; p.text = text; p.action = act; p.sid = Save.NextId();
        var bc = g.AddComponent<BoxCollider>();
        bc.isTrigger = true; bc.size = size; bc.center = new Vector3(0, size.y * 0.5f, 0);
        if (mode == "trigger")
        {
            var rb = g.AddComponent<Rigidbody>();
            rb.isKinematic = true;
        }
        return p;
    }

    public static Prop Pickup(Transform parent, Vector3 worldPos, string id, int n = 1)
    {
        var p = Make(parent, worldPos, new Vector3(0.7f, 0.5f, 0.7f), "pickup");
        p.itemId = id; p.itemN = n;
        var it = Data.ITEMS[id];
        p.lootName = it.name;
        var t = p.transform;
        switch (it.type)
        {
            case "weapon":
                var path = it.kind switch { "bow" => "mini/weapon-bow", "staff" => "mini/weapon-spear", "mace" => "survival/tool-hammer", "axe" => "survival/tool-axe", "dagger" => "mini/weapon-dagger", _ => "mini/weapon-sword" };
                var w = Gfx.ModelPivoted(path, t, it.kind == "dagger" ? 0.45f : 0.85f, new Vector3(0.5f, 0.5f, 0.5f));
                w.localRotation = Quaternion.Euler(90, UnityEngine.Random.Range(0, 360), 0); w.localPosition = new Vector3(0, 0.06f, 0);
                break;
            case "armor":
                Gfx.Box(t, new Vector3(0.5f, 0.12f, 0.4f), new Vector3(0, 0.06f, 0), it.col);
                break;
            case "potion":
                if (id == "bread" || id == "apple") Gfx.Sphere(t, 0.1f, new Vector3(0, 0.1f, 0), id == "bread" ? new Color(0.63f, 0.44f, 0.23f) : new Color(0.8f, 0.15f, 0.1f));
                else
                {
                    var b = Gfx.ModelPivoted("survival/bottle", t, 0.25f, new Vector3(0.5f, 0, 0.5f));
                    var pc = it.heal > 0 && it.stam == 0 ? new Color(0.9f, 0.2f, 0.2f) : it.mana > 0 ? new Color(0.2f, 0.4f, 1f) : new Color(0.3f, 0.85f, 0.3f);
                    foreach (var r in b.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Gfx.Mat(pc, 0.25f);
                }
                break;
            case "note":
                Gfx.Box(t, new Vector3(0.3f, 0.02f, 0.38f), new Vector3(0, 0.01f, 0), new Color(0.91f, 0.86f, 0.72f), new Vector3(0, UnityEngine.Random.Range(0, 360), 0), 0.3f);
                break;
            default:
                if (id == "stick")
                {
                    var s = Gfx.ModelPivoted("nature/log", t, 0.12f, new Vector3(0.5f, 0, 0.5f));
                    s.localRotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0);
                }
                else Gfx.Box(t, Vector3.one * 0.15f, new Vector3(0, 0.08f, 0), id == "abyss_shard" ? new Color(0.7f, 0.3f, 1f) : new Color(0.54f, 0.42f, 0.23f), new Vector3(30, 40, 0), id == "abyss_shard" ? 2 : 0);
                break;
        }
        return p;
    }

    public static Prop Chest(Transform parent, Vector3 worldPos, float rotY, List<InvEntry> items, int gold, string name = "Sandık")
    {
        var p = Make(parent, worldPos, new Vector3(1.1f, 0.9f, 0.8f), "chest");
        p.transform.rotation = Quaternion.Euler(0, rotY, 0);
        p.loot.AddRange(items); p.lootGold = gold; p.lootName = name;
        var m = Gfx.ModelPivoted("survival/chest", p.transform, 0.75f, new Vector3(0.5f, 0, 0.5f));
        var solid = new GameObject("Solid"); solid.transform.SetParent(p.transform, false);
        var bc = solid.AddComponent<BoxCollider>(); bc.size = new Vector3(0.95f, 0.65f, 0.6f); bc.center = new Vector3(0, 0.33f, 0);
        return p;
    }

    public ObjSave Capture() => new() { id = sid, used = used, looted = looted, gold = lootGold, loot = new List<InvEntry>(loot) };
    public void Restore(ObjSave o)
    {
        if (o.gone) { sid = ""; Destroy(gameObject); return; }
        used = o.used; looted = o.looted; lootGold = o.gold;
        loot.Clear(); loot.AddRange(o.loot);
    }

    void OnTriggerEnter(Collider c)
    {
        if (mode != "trigger" || (used && once)) return;
        if (c.GetComponentInParent<PlayerController>())
        {
            used = true;
            action?.Invoke();
        }
    }

    public string Prompt()
    {
        switch (mode)
        {
            case "pickup": return $"[E] Al: {lootName}{(itemN > 1 ? " x" + itemN : "")}";
            case "chest":
                if (looted && loot.Count == 0 && lootGold == 0) return $"{lootName} (boş)";
                return $"[E] Aç: {lootName}";
            case "use": return used && once ? "" : text;
        }
        return "";
    }

    public void Interact(PlayerController p)
    {
        switch (mode)
        {
            case "pickup":
                Game.AddItem(itemId, itemN);
                Sfx.Play("pickup");
                action?.Invoke();
                if (sid != "") Save.world[sid] = new ObjSave { id = sid, gone = true };
                sid = "";
                Destroy(gameObject);
                break;
            case "chest":
                if (!looted) { Sfx.Play("chest"); Sfx.Play("creak", 1.2f, 0.6f); looted = true; }
                UI.I.OpenLoot(this);
                break;
            case "use":
                if (used && once) return;
                used = true;
                action?.Invoke();
                break;
        }
    }
}
