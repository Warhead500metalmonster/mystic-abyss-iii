using System.Collections.Generic;
using UnityEngine;

// Ses: Kenney CC0 kayıtları (darbe, adım, kapı...) + OpenGameArt CC0 ortam kayıtları + Python DSP ile üretilmiş 3-4 katmanlı efektler ve müzik (D:/Unity/Projects/_audio/dsp.py).
public class Sfx : MonoBehaviour
{
    public static Sfx I;
    readonly Dictionary<string, List<AudioClip>> clips = new();
    AudioSource[] pool;
    int next;
    AudioSource ambA, ambB;
    string curAmb = "";
    public static float volume = 0.8f;

    // oyun içi kimlik -> Resources/Audio altındaki dosya önekleri
    static readonly Dictionary<string, string[]> MAP = new() {
        // 0.8.0: indirilen CC0 kayıt + DSP katmanları (_audio/sfx080.py)
        { "swing_big", new[] { "s8_swingbig_0", "s8_swingbig_1", "s8_swingbig_2" } },
        { "impact", new[] { "s8_impact_0", "s8_impact_1", "s8_impact_2" } },
        { "kick", new[] { "s8_kick_0", "s8_kick_1" } },
        { "roll", new[] { "s8_roll_0", "s8_roll_1" } },
        { "clash", new[] { "s8_clash_0", "s8_clash_1", "s8_clash_2", "s8_clash_3" } },
        { "parry", new[] { "s8_parry_0", "s8_parry_1" } },
        { "guard_break", new[] { "s8_break_0" } },
        { "warn", new[] { "s8_warn_0" } },
        { "tired", new[] { "s8_tired_0" } },
        { "cast_firebolt", new[] { "s8_cast_fire_0", "s8_cast_fire_1" } },
        { "fire_hit", new[] { "s8_hit_fire_0", "s8_hit_fire_1" } },
        { "burn", new[] { "s8_burn_0" } },
        { "cast_frost", new[] { "s8_cast_frost_0", "s8_cast_frost_1" } },
        { "ice_hit", new[] { "s8_hit_frost_0", "s8_hit_frost_1" } },
        { "cast_spark", new[] { "s8_cast_spark_0", "s8_cast_spark_1" } },
        { "cast_smite", new[] { "s8_cast_holy_0", "s8_cast_holy_1" } },
        { "holy_hit", new[] { "s8_hit_holy_0", "s8_hit_holy_1" } },
        { "charge_firebolt", new[] { "s8_charge_fire" } },
        { "charge_frost", new[] { "s8_charge_frost" } },
        { "charge_spark", new[] { "s8_charge_spark" } },
        { "charge_smite", new[] { "s8_charge_holy" } },
        { "charge_heal", new[] { "s8_charge_heal" } },
        { "swing", new[] { "s8_swing_0", "s8_swing_1", "s8_swing_2", "s8_swing_3" } }, { "bow", new[] { "w_bow_0", "w_bow_1" } }, { "cast", new[] { "w_fire_1", "w_fire_5", "w_fire_9", "w_fire_13" } }, { "heal", new[] { "heal" } },
        { "quest", new[] { "quest" } }, { "level", new[] { "level" } }, { "sting", new[] { "sting" } }, { "howl", new[] { "howl" } }, { "stone_door", new[] { "stone_door" } }, { "heart", new[] { "heart" } },
        { "wolf", new[] { "wolf_0", "w_beast_1", "w_beast_2", "w_beast_3" } }, { "rat", new[] { "rat_0", "rat_1", "w_bite_1", "w_bite_2", "w_bite_3" } }, { "bones", new[] { "bones_0", "bones_1", "bones_2" } }, { "zombie", new[] { "w_ogre_1", "w_ogre_2", "w_ogre_3", "w_ogre_4", "w_ogre_5" } }, { "crawler", new[] { "w_slime_1", "w_slime_2", "w_slime_3", "w_slime_4", "w_slime_5" } },
        { "bowdraw", new[] { "w_draw_0" } }, { "shade", new[] { "w_shade_1", "w_shade_2", "w_shade_3", "w_shade_4", "w_shade_5" } },
        { "grunt", new[] { "grunt_0", "grunt_1", "grunt_2" } }, { "fire", new[] { "fire" } }, { "amb_cave", new[] { "amb_cave" } }, { "amb_wind", new[] { "amb_wind" } }, { "amb_night", new[] { "amb_night" } }, { "amb_forest", new[] { "amb_forest" } },
        { "splash", new[] { "splash_big_0", "splash_big_1" } }, { "splash_s", new[] { "splash_small_0", "splash_small_1", "splash_small_2" } }, { "wade", new[] { "wade_0", "wade_1", "wade_2" } }, { "bubble", new[] { "bubble_0", "bubble_1", "bubble_2" } },
        { "smash_wood", new[] { "impactPlank_medium_000", "impactPlank_medium_002", "impactPlank_medium_004" } }, { "smash_clay", new[] { "impactGlass_heavy_000", "impactGlass_heavy_002" } },
        { "anvil", new[] { "impactMetal_medium_000", "impactMetal_medium_002", "impactMetal_medium_004" } },
        { "thud", new[] { "impactSoft_heavy_000", "impactSoft_heavy_001", "impactSoft_heavy_002", "impactSoft_heavy_003" } },
        { "hit", new[] { "impactPunch_heavy_000", "impactPunch_heavy_001", "impactPunch_heavy_002", "impactPunch_heavy_003" } },
        { "wood", new[] { "impactWood_heavy_000", "impactWood_heavy_001", "impactWood_heavy_002" } }, { "wood_s", new[] { "footstep_wood_000", "footstep_wood_002", "footstep_wood_004" } },
        { "bell", new[] { "bell" } }, { "whisper", new[] { "whisper" } }, { "ghost", new[] { "ghost" } }, { "rift", new[] { "rift" } }, { "rift_open", new[] { "rift_open" } }, { "rift_close", new[] { "rift_close" } },
        { "hit_wood", new[] { "impactWood_heavy_000", "impactWood_heavy_001", "impactWood_heavy_002" } },
        { "block", new[] { "s8_clash_0", "s8_clash_1", "impactMetal_heavy_001", "impactMetal_heavy_002" } },
        { "hurt", new[] { "hurt_0", "hurt_1" } },
        { "step", new[] { "footstep_grass_000", "footstep_grass_001", "footstep_grass_002", "footstep_grass_003", "footstep_grass_004" } },
        { "step_stone", new[] { "footstep_concrete_000", "footstep_concrete_001", "footstep_concrete_002", "footstep_concrete_003" } },
        { "pickup", new[] { "handleSmallLeather", "handleSmallLeather2" } },
        { "coins", new[] { "w_coin_1", "w_coin_2", "w_coin_3" } },
        { "creak", new[] { "creak1", "creak2", "creak3" } },
        { "door", new[] { "doorOpen_1", "doorOpen_2" } },
        { "chest", new[] { "metalLatch" } },
        { "book", new[] { "bookFlip1", "bookFlip2", "bookOpen" } },
        { "ui", new[] { "metalClick" } },
        { "draw", new[] { "w_unsheathe_1", "w_unsheathe_2", "w_unsheathe_3", "w_unsheathe_4", "w_unsheathe_5" } },
        { "slice", new[] { "flesh_0", "flesh_1", "flesh_2" } },
        { "drink", new[] { "drink_0", "drink_1" } },
        { "cloth", new[] { "cloth1", "cloth2", "cloth3" } },
    };

    public static Sfx Create()
    {
        var go = new GameObject("Sfx");
        DontDestroyOnLoad(go);
        I = go.AddComponent<Sfx>();
        return I;
    }

    void Awake()
    {
        pool = new AudioSource[20];
        for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
        ambA = gameObject.AddComponent<AudioSource>(); ambA.loop = true;
        ambB = gameObject.AddComponent<AudioSource>(); ambB.loop = true;
        foreach (var kv in MAP)
        {
            var l = new List<AudioClip>();
            foreach (var f in kv.Value) { var c = Resources.Load<AudioClip>("Audio/" + f); if (c) l.Add(c); }
            if (l.Count > 0) clips[kv.Key] = l;
        }
        musA = gameObject.AddComponent<AudioSource>(); musA.loop = true; musB = gameObject.AddComponent<AudioSource>(); musB.loop = true;
    }

    // ------------------------------------------------------------------ müzik: iki kaynak arasında yumuşak geçiş
    AudioSource musA, musB; string curMus = ""; float ambVolA, ambVolB;
    public static float musicVol = 0.55f;
    public static void Music(string id)
    {
        if (I == null || I.curMus == id) return;
        I.curMus = id;
        (I.musA, I.musB) = (I.musB, I.musA);
        var c = id == "" ? null : Resources.Load<AudioClip>("Audio/" + id);
        I.musA.clip = c; I.musA.volume = 0; if (c) I.musA.Play(); else I.musA.Stop();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        musA.volume = Mathf.MoveTowards(musA.volume, musicVol * 0.6f, dt * 0.2f);
        musB.volume = Mathf.MoveTowards(musB.volume, 0, dt * 0.3f);
        if (musB.volume <= 0 && musB.isPlaying) musB.Stop();
        ambA.volume = Mathf.MoveTowards(ambA.volume, ambVolA * volume * Cfg.amb, dt * 0.4f); ambB.volume = Mathf.MoveTowards(ambB.volume, ambVolB * volume * Cfg.amb, dt * 0.4f);
    }

    public static void Play(string id, float pitch = 1f, float vol = 1f, float pan = 0)
    {
        if (I == null || !I.clips.TryGetValue(id, out var l)) return;
        var s = I.pool[I.next]; I.next = (I.next + 1) % I.pool.Length;
        s.clip = l[Random.Range(0, l.Count)];
        s.pitch = pitch; s.panStereo = pan;
        s.volume = vol * volume;
        s.Play();
    }

    public static void PlayAt(string id, Vector3 pos, float pitch = 1f)
    {
        var cam = Camera.main;
        float dist = cam ? Vector3.Distance(cam.transform.position, pos) : 0;
        if (dist > 40) return;
        float vol = Mathf.Pow(Mathf.Clamp01(1f - dist / 40f), 1.5f);
        float pan = cam && dist > 0.5f ? Vector3.Dot(cam.transform.right, (pos - cam.transform.position) / dist) * 0.7f : 0;
        Play(id, pitch, vol, pan);
    }

    public static void Ambient(string id, string extra = "")
    {
        if (I == null || id == I.curAmb) return;
        I.curAmb = id;
        I.SetAmb(I.ambA, id, 0.5f);
        I.SetAmb(I.ambB, extra, 0.3f);
    }

    void SetAmb(AudioSource s, string id, float v)
    {
        if (s == ambA) ambVolA = v; else ambVolB = v;
        if (string.IsNullOrEmpty(id) || !clips.ContainsKey(id)) { s.Stop(); s.clip = null; return; }
        if (s.clip == clips[id][0] && s.isPlaying) return;
        s.clip = clips[id][0]; s.volume = 0; s.Play();
    }

    public static AudioSource Loop3D(GameObject host, string id, float range = 14f)
    {
        if (I == null || !I.clips.ContainsKey(id)) return null;
        var s = host.AddComponent<AudioSource>();
        s.clip = I.clips[id][0]; s.loop = true; s.spatialBlend = 1f; s.maxDistance = range; s.rolloffMode = AudioRolloffMode.Linear;
        s.volume = 0.5f * volume; s.Play();
        return s;
    }
}
