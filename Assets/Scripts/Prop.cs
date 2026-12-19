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
                Ext.Make("sack_2", t, Vector3.zero, UnityEngine.Random.Range(0, 360), 0.34f, Color.Lerp(Color.white, it.col, 0.5f), 0, "tavern");
                break;
            case "potion":
                if (id == "bread" || id == "apple") Ext.Make(id, t, Vector3.zero, UnityEngine.Random.Range(0, 360), id == "bread" ? 0.13f : 0.11f);
                else
                {
                    string pb = it.heal > 0 && it.stam == 0 ? "potion_red" : it.mana > 0 ? "potion_blue" : it.stam > 0 ? "potion_green" : "potion_violet"; Ext.Make(pb, t, Vector3.zero, UnityEngine.Random.Range(0, 360), 0.27f, null, 0.18f);
                }
                break;
            case "note":
                Ext.Make(id.Contains("book") || id.Contains("diary") ? "book" : "scroll", t, new Vector3(0, 0.02f, 0), UnityEngine.Random.Range(0, 360), id.Contains("book") ? 0.08f : 0.075f, null, 0.15f);
                break;
            default:
                if (id == "stick")
                {
                    var s = Gfx.ModelPivoted("nature/log", t, 0.12f, new Vector3(0.5f, 0, 0.5f));
                    s.localRotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0);
                }
                else if (id == "abyss_shard") Ext.Make("crystal_pink", t, Vector3.zero, 40, 0.34f, new Color(1.5f, 1f, 1.9f), 1.6f);
                else if (id.StartsWith("gem")) { var g = Ext.Make("crystal", t, new Vector3(0.06f, 0.05f, 0), 30, 0.24f, id.Contains("ruby") ? new Color(1.6f, 0.2f, 0.25f) : new Color(0.6f, 0.9f, 1.5f), 0.5f); g.transform.localRotation = Quaternion.Euler(0, 30, 78); }
                else if (id == "arrows") { var g = Ext.Make("quiver_arrow_1", t, new Vector3(0, 0.07f, 0), UnityEngine.Random.Range(0, 360), 0, null, 0, "weapons"); }
                else Ext.Make("sack_2", t, Vector3.zero, UnityEngine.Random.Range(0, 360), 0.26f, null, 0, "tavern");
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
