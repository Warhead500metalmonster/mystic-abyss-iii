using UnityEngine;

// Vurulabilen (düşman) ve etkileşilebilen (NPC, sandık, eşya...) nesneler.
public interface IHittable
{
    bool Dead { get; }
    bool IsUnaware();
    void Hurt(float dmg, Vector3 from, bool power);
    void Volume(out Vector3 a, out Vector3 b, out float r);   // gövde: a-b arasında r yarıçaplı kapsül
    Transform transform { get; }
}

public interface IInteractable
{
    string Prompt();
    void Interact(PlayerController p);
}

// Ganimet kabı: ceset veya sandık
public interface ILootable
{
    string LootName { get; }
    System.Collections.Generic.List<InvEntry> Loot { get; }
    int LootGold { get; set; }
    bool IsGear { get; }
}
