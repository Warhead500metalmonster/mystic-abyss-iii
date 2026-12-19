using UnityEngine;

// Eşya adlarının indirilen CC0 modellerdeki karşılıkları. Kodla model üretilmez: adı olmayan eşya hata yazar.
public static partial class Gfx
{
    public static Material DM(string tex, Color tint) => MatTex(Tex(tex), tint, 0, true);

    public static Transform ModelPivoted(string path, Transform parent, float height, Vector3 anchor)
    {
        var g = Deco.Build(path);
        var b = RenderBounds(g);
        float s = height / Mathf.Max(0.01f, b.size.y);
        var pivot = new GameObject(path).transform;
        g.transform.SetParent(pivot, false);
        g.transform.localScale = Vector3.one * s;
        g.transform.localPosition = -(b.min + Vector3.Scale(b.size, anchor)) * s;
        pivot.SetParent(parent, false);
        return pivot;
    }
}

public static class Deco
{
    static readonly System.Collections.Generic.Dictionary<string, GameObject> cache = new();
    static Transform store;

    // aynı eşya bir kez üretilir, sonra aynı mesh'lerle kopyalanır
    public static GameObject Build(string path)
    {
        if (!store) { cache.Clear(); store = new GameObject("DecoCache").transform; store.gameObject.SetActive(false); }
        if (!cache.TryGetValue(path, out var src) || !src)
        {
            src = BuildNew(path); src.transform.SetParent(store, false); cache[path] = src;
        }
        var g = Object.Instantiate(src); g.name = src.name; g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
        return g;
    }

    static readonly System.Collections.Generic.Dictionary<string, (string rig, string part, float rot)> PACK = new() {
        { "barrel", ("tavern", "barrel", 0) }, { "box-large", ("props", "crate", 0) }, { "chest", ("props", "chest_1", 0) }, { "cart", ("props", "cart", 0) }, { "log", ("props", "wooden_log", 0) },
        { "fountain-square", ("build", "well", 0) }, { "candle-multiple", ("tavern", "candle_plate", 0) }, { "fence-fortified", ("build", "wall_wood", 90) }, { "fence", ("build", "fence_wood", 0) },
        { "campfire_stones", ("props", "campfire", 0) }, { "campfire_logs", ("tavern", "firewood_burning", 0) }, { "fire-basket", ("props", "brazier_stone", 0) }, { "altar-wood", ("ext", "altar-blood", 0) },
        { "column-large", ("ext", "pillar-large", 0) }, { "bedroll", ("props", "bed_wood", 0) }, { "bottle", ("ext", "potion_red", 0) },
        { "weapon-sword", ("w", "sword", 0) }, { "weapon-dagger", ("w", "dagger", 0) }, { "weapon-bow", ("w", "bow", 0) }, { "weapon-spear", ("w", "staff", 0) }, { "tool-hammer", ("w", "mace", 0) }, { "tool-axe", ("w", "axe", 0) }, { "shield-round", ("w", "shield", 0) },
    };

    static GameObject BuildNew(string path)
    {
        string n = path.Contains("/") ? path.Substring(path.LastIndexOf('/') + 1) : path;
        if (n == "weapon-sword-glow") return Gfx.Weapon("sword", true);
        if (n.StartsWith("plant_bush"))
        {
            Trees.Ensure(); var mb = new MB { texel = 1.5f }; if (n.EndsWith("Small")) for (int i = 0; i < 3; i++) mb.Tree(Trees.all[Trees.DOCK], Vector3.zero, i * 2.1f, 1 - i * 0.12f, Color.white, true); else mb.Tree(Trees.all[Trees.BUSH], Vector3.zero, 0, 1, Color.white, true);
            return Gfx.MeshObj(null, mb, n);
        }
        if (n.StartsWith("pk:")) { var q = n.Substring(3).Split(':'); return RigData.Static(q[0], q[1]); }
        if (Ext.Has(n)) return RigData.Static("ext", n);
        if (!PACK.TryGetValue(n, out var pk)) { Debug.LogError("[deco] modeli yok: " + n); pk = ("props", "crate", 0); }
        if (pk.rig == "w") return Gfx.Weapon(pk.part);
        var w = new GameObject(n); var pg = RigData.Static(pk.rig, pk.part).transform; pg.SetParent(w.transform, false); pg.localRotation = Quaternion.Euler(0, pk.rot, 0); return w;
    }
}

// Pikselli alev sprite'ı: yalnızca Y ekseninde kameraya döner, titrer
public class FlameFx : MonoBehaviour
{
    float h, seed; static Mesh mesh;
    public static Transform Make(Transform parent, Vector3 local, float height)
    {
        if (!mesh)
        {
            mesh = new Mesh { vertices = new[] { new Vector3(-0.25f, 0, 0), new Vector3(0.25f, 0, 0), new Vector3(0.25f, 1, 0), new Vector3(-0.25f, 1, 0) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up } };
            mesh.triangles = new[] { 0, 3, 2, 0, 2, 1 };
        }
        var g = new GameObject("Flame"); g.transform.SetParent(parent, false); g.transform.localPosition = local;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Gfx.MatTex(Gfx.Tex("flame"), Color.white, 0, false, 0.5f, true); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var f = g.AddComponent<FlameFx>(); f.h = height; f.seed = Random.value * 50;
        return g.transform;
    }
    void LateUpdate()
    {
        var c = Camera.main; if (!c) return;
        var d = transform.position - c.transform.position; d.y = 0; if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        float t = Mathf.Floor((Time.time + seed) * 10); float k = Mathf.Repeat(Mathf.Sin(t * 12.9898f) * 43758.5f, 1);
        transform.localScale = new Vector3(h * (0.92f + k * 0.25f) * (t % 2 == 0 ? 1 : -1), h * (0.85f + k * 0.35f), 1);
    }
}
