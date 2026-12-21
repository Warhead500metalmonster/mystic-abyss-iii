using System;
using System.Collections.Generic;
using UnityEngine;

// Etkileşimli nesne: yerde eşya, sandık, kullanılabilir nesne, tetikleyici bölge.
// mode: "use" (E ile çağrı), "pickup", "chest", "trigger" (oyuncu girince)
public class Prop : MonoBehaviour, IInteractable, ILootable
{
    public string mode = "use", text = "";
    public Action action;
    public bool once = true, used, looted, gear; public int lockLv;   // kilit: 0 yok, 1 kolay ... 4 usta; used = açıldı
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
            default:
                var im = Ext.Item(id).transform; im.SetParent(t, false); im.localPosition = new Vector3(0, id == "arrows" ? 0.07f : 0.01f, 0); im.localRotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0);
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

    public static readonly string[] LOCKS = { "", "Kolay", "Orta", "Zor", "Usta" };
    public bool Locked => mode == "chest" && lockLv > 0 && !used;
    // konuma göre sabit: aynı sandık her açılışta aynı kilide sahip; bazılarında maymuncuk çıkar
    public Prop AutoLock(int tier)
    {
        var q = transform.position; uint h = (uint)(Mathf.RoundToInt(q.x * 3) * 73856093 ^ Mathf.RoundToInt(q.z * 3) * 19349663); if (h % 100 < 30 + tier * 18) lockLv = Mathf.Clamp(1 + tier + (int)(h / 100 % 3) - 1, 1, 4); if (h / 7 % 3 == 0) loot.Add(new InvEntry { id = "lockpick", n = 1 + (int)(h % 2) }); return this;
    }
    // kayıt kimliği almayan kullanım noktası: örs, simya masası
    public static Prop Station(Transform parent, Vector3 worldPos, Vector3 size, string text, Action act) { var g = new GameObject("Station"); g.transform.SetParent(parent, true); g.transform.position = worldPos; var p = g.AddComponent<Prop>(); p.mode = "use"; p.once = false; p.text = text; p.action = act; var bc = g.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size; bc.center = new Vector3(0, size.y * 0.5f, 0); return p; }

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
                if (Locked) return Game.Count("lockpick") > 0 ? $"[E] Kilidi aç: {lootName} ({LOCKS[lockLv]})" : $"{lootName}: kilitli ({LOCKS[lockLv]}), maymuncuğun yok";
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
                if (Locked) { if (Game.Count("lockpick") > 0) UI.I.OpenLock(this); else { Game.Msg("Maymuncuğun yok."); Sfx.Play("block", 1.5f, 0.4f); } break; }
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
