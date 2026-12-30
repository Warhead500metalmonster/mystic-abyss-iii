using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

// Bütün ayarlar tek yerde: değerler PlayerPrefs'te saklanır, Apply() oyuna uygular.
// --stage ile açılan testler oyuncunun ayarlarını okumaz ve değiştirmez; --cfg=ad:değer,ad:değer ile ayar verilir.
public static class Cfg
{
    static readonly Dictionary<string, float> DEF = new() {
        // görüntü
        { "mode", 1 }, { "resW", 0 }, { "resH", 0 }, { "vsync", 1 }, { "cap", 0 }, { "fpsc", 0 }, { "bright", 1 }, { "contrast", 1 }, { "fov", 70 }, { "uiscale", 1 },
        // grafik
        { "lines", 360 }, { "fsr", 0 }, { "sharp", 0.6f }, { "retro", 0.7f }, { "jitter", 1 }, { "bloom", 0.6f }, { "rays", 0.7f }, { "halo", 1 }, { "motes", 1 }, { "mist", 1 }, { "clouds", 1 },
        { "shadow", 2 }, { "lshadow", 2 }, { "ao", 1 }, { "rt", 2 }, { "view", 5 }, { "grass", 1 }, { "grassd", 88 }, { "tree", 70 }, { "lights", 1 },
        { "aces", 0.6f }, { "pbr", 1 }, { "disp", 1 }, { "wind", 1 }, { "waves", 1 }, { "scat", 1 }, { "vcloud", 2 }, { "vfog", 2 }, { "aos", 1 }, { "poly", 1 },
        // ses
        { "master", 1 }, { "vol", 0.8f }, { "mus", 0.55f }, { "amb", 1 }, { "mute", 1 },
        // kontroller
        { "sens", 0.12f }, { "inv", 0 }, { "trun", 0 }, { "hcrouch", 0 }, { "smooth", 0 }, { "psens", 1 }, { "pdead", 0.14f }, { "rumble", 1 },
        // oynanış
        { "diff", 1 }, { "subs", 1 }, { "compass", 1 }, { "obj", 0 }, { "hints", 1 }, { "dmgn", 0 }, { "shake", 1 }, { "bob", 1 }, { "hud", 1 }, { "cross", 1 }, { "iso", 1 }, { "dayspd", 1 },
    };

    public static readonly (string id, string name, Key def)[] ACTIONS = {
        ("fwd", "İleri", Key.W), ("back", "Geri", Key.S), ("left", "Sola", Key.A), ("right", "Sağa", Key.D), ("run", "Koş", Key.LeftShift), ("auto", "Otomatik yürü", Key.X), ("dodge", "Takla / kaçın", Key.Space), ("jump", "Zıpla", Key.LeftAlt), ("kick", "Tekme", Key.F), ("lock", "Hedefe kilitlen", Key.Q), ("crouch", "Eğil / gizlen", Key.LeftCtrl),
        ("use", "Konuş / al / kullan", Key.E), ("cast", "Büyü yap", Key.R), ("spell", "Büyü değiştir", Key.T), ("pot1", "Şifa iksiri", Key.Digit1), ("pot2", "Mana iksiri", Key.Digit2), ("pot3", "Dayanıklılık", Key.Digit3),
        ("view", "Omuz değiştir", Key.V), ("inv", "Envanter", Key.I), ("journal", "Günlük", Key.J), ("map", "Harita", Key.M), ("level", "Beceriler", Key.K), ("fav", "Favoriler", Key.G), ("qsave", "Hızlı kayıt", Key.F5), ("qload", "Hızlı yükle", Key.F9) };

    static readonly Dictionary<string, float> val = new();
    static readonly Dictionary<string, Key> keys = new();
    static bool test, loaded;

    // sık okunan değerler
    public static float fov = 70, dmgIn = 1, dmgOut = 1, shake = 1, bob = 1, halo = 1, motes = 1, mist = 1, amb = 1, grass = 1, dayspd = 1;
    public static int view = 5;
    public static bool dmgNumbers = true, subs = true, toggleRun, holdCrouch, invertY, smooth;

    public static float Get(string k) => val.TryGetValue(k, out var v) ? v : DEF[k];
    public static bool On(string k) => Get(k) > 0.5f;

    public static void Set(string k, float v, bool apply = true)
    {
        val[k] = v;
        if (!test) PlayerPrefs.SetFloat("cfg_" + k, v);
        if (apply) Apply();
    }

    public static void Load(bool testMode, string over)
    {
        if (loaded) return;
        loaded = true; test = testMode;
        if (!test)
        {
            foreach (var k in DEF.Keys) if (PlayerPrefs.HasKey("cfg_" + k)) val[k] = PlayerPrefs.GetFloat("cfg_" + k);
            // 0.3 ve öncesinin ayarları
            if (!val.ContainsKey("sens") && PlayerPrefs.HasKey("sens")) val["sens"] = PlayerPrefs.GetFloat("sens");
            if (!val.ContainsKey("vol") && PlayerPrefs.HasKey("vol")) val["vol"] = PlayerPrefs.GetFloat("vol");
            if (!val.ContainsKey("mus") && PlayerPrefs.HasKey("mus")) val["mus"] = PlayerPrefs.GetFloat("mus");
            if (!val.ContainsKey("lines") && PlayerPrefs.HasKey("lines")) val["lines"] = PlayerPrefs.GetInt("lines");
            if (!val.ContainsKey("retro") && PlayerPrefs.HasKey("retro")) val["retro"] = PlayerPrefs.GetFloat("retro");
            Pad.Load(); foreach (var a in ACTIONS) if (PlayerPrefs.HasKey("key_" + a.id)) keys[a.id] = (Key)PlayerPrefs.GetInt("key_" + a.id);
        }
        if (!string.IsNullOrEmpty(over))
            foreach (var p in over.Split(',')) { var kv = p.Split(':'); if (DEF.ContainsKey(kv[0])) val[kv[0]] = float.Parse(kv[1], CultureInfo.InvariantCulture); }
    }

    public static void Reset(IEnumerable<string> ks)
    {
        foreach (var k in ks) { val.Remove(k); if (!test) PlayerPrefs.DeleteKey("cfg_" + k); }
        Apply();
    }

    // hazır grafik düzeyleri: 0 düşük, 1 orta, 2 yüksek, 3 ultra
    static readonly (string k, float[] v)[] PRESET = {
        ("lines", new[] { 240f, 360, 360, 540 }), ("shadow", new[] { 0f, 1, 2, 3 }), ("lshadow", new[] { 0f, 1, 2, 4 }), ("ao", new[] { 0f, 1, 1, 1 }), ("rt", new[] { 0f, 1, 2, 3 }), ("view", new[] { 3f, 4, 5, 6 }), ("grass", new[] { 0.3f, 0.7f, 1, 1 }), ("grassd", new[] { 45f, 70, 88, 110 }), ("tree", new[] { 35f, 55, 70, 110 }),
        ("bloom", new[] { 0f, 0.5f, 0.6f, 0.7f }), ("rays", new[] { 0f, 0.6f, 0.7f, 0.8f }), ("mist", new[] { 0f, 1, 1, 1 }), ("clouds", new[] { 0f, 1, 1, 1 }), ("halo", new[] { 1f, 1, 1, 1 }), ("motes", new[] { 0.4f, 1, 1, 1 }), ("lights", new[] { 0f, 1, 1, 1 }),
        ("pbr", new[] { 0f, 1, 1, 1 }), ("poly", new[] { 0f, 1, 1, 1 }), ("disp", new[] { 0f, 0, 1, 1 }), ("waves", new[] { 1f, 1, 1, 1 }), ("scat", new[] { 0f, 1, 1, 1 }), ("vcloud", new[] { 0f, 1, 2, 3 }), ("vfog", new[] { 0f, 1, 2, 3 }) };
    public static void Preset(int p) { foreach (var (k, v) in PRESET) Set(k, v[p], false); Set("fsr", 0); }
    public static int CurrentPreset()
    {
        for (int p = 0; p < 4; p++) { bool ok = !On("fsr"); foreach (var (k, v) in PRESET) if (Mathf.Abs(Get(k) - v[p]) > 0.001f) ok = false; if (ok) return p; }
        return -1;
    }

    static float lastGrass = -1, lastGrassD = -1;
    public static void Apply()
    {
        fov = Get("fov"); shake = Get("shake"); bob = Get("bob"); halo = Get("halo"); motes = Get("motes"); mist = Get("mist"); amb = Get("amb"); grass = Get("grass"); dayspd = Get("dayspd");
        view = Mathf.Clamp((int)Get("view"), 2, 6); dmgNumbers = On("dmgn"); subs = On("subs"); toggleRun = On("trun"); holdCrouch = On("hcrouch"); invertY = On("inv"); smooth = On("smooth");
        int d = (int)Get("diff"); dmgIn = new[] { 0.6f, 1, 1.45f, 2.2f }[d]; dmgOut = new[] { 1.3f, 1, 0.85f, 0.7f }[d];
        Sfx.volume = Get("vol"); Sfx.musicVol = Get("mus"); AudioListener.volume = Get("master");
        QualitySettings.vSyncCount = On("vsync") ? 1 : 0;
        Application.targetFrameRate = Get("cap") > 0 ? (int)Get("cap") : -1;
        Application.runInBackground = true;
        Shader.SetGlobalFloat("_MA_Clouds", Get("clouds"));
        Shader.SetGlobalFloat("_MA_LightQ", Get("lights"));
        Shader.SetGlobalVector("_MA_Fx", new Vector4(Get("aces"), Get("pbr"), Get("disp"), Get("wind"))); Shader.SetGlobalFloat("_MA_Waves", Get("waves")); Shader.SetGlobalFloat("_MA_Scat", Get("scat")); Shader.SetGlobalFloat("_MA_VSteps", (int)Get("vcloud") switch { 1 => 14, 2 => 24, _ => 40 });
        Trees.SetLod(Get("tree"));
        var m = Main.I;
        if (!m) return;
        m.sens = Get("sens"); if (PlayerController.I) PlayerController.I.sens = m.sens;
        m.ApplyScreen();
        if (UI.I) UI.I.ApplyCfg();
        if (m.world && (lastGrass != grass || lastGrassD != Get("grassd"))) m.world.RefreshGrass();
        lastGrass = grass; lastGrassD = Get("grassd");
    }

    // pencere kipi ve çözünürlük yalnızca istenince değişir
    public static void ApplyWindow()
    {
        int w = (int)Get("resW"), h = (int)Get("resH");
        if (w == 0 || h == 0) { w = Display.main.systemWidth; h = Display.main.systemHeight; if ((int)Get("mode") == 2) { w = w * 2 / 3; h = h * 2 / 3; } }
        Screen.SetResolution(w, h, (int)Get("mode") switch { 0 => FullScreenMode.ExclusiveFullScreen, 1 => FullScreenMode.FullScreenWindow, _ => FullScreenMode.Windowed });
    }

    // ------------------------------------------------------------------ tuşlar
    public static Key KeyOf(string a) { if (keys.TryGetValue(a, out var k)) return k; foreach (var x in ACTIONS) if (x.id == a) return x.def; return Key.None; }
    public static bool Down(string a) { if (Pad.Down(a)) return true; var kb = Keyboard.current; var k = KeyOf(a); return kb != null && k != Key.None && kb[k].wasPressedThisFrame; }
    public static bool Held(string a) { if (Pad.Held(a)) return true; var kb = Keyboard.current; var k = KeyOf(a); return kb != null && k != Key.None && kb[k].isPressed; }

    // aynı tuş başka bir eylemdeyse ikisi yer değiştirir
    public static void Bind(string a, Key k)
    {
        var old = KeyOf(a);
        foreach (var x in ACTIONS) if (x.id != a && KeyOf(x.id) == k) SaveKey(x.id, old);
        SaveKey(a, k);
    }
    static void SaveKey(string a, Key k) { keys[a] = k; if (!test) PlayerPrefs.SetInt("key_" + a, (int)k); }
    public static void ResetKeys() { keys.Clear(); if (!test) foreach (var x in ACTIONS) PlayerPrefs.DeleteKey("key_" + x.id); }

    public static string KeyName(string a)
    {
        var k = KeyOf(a);
        return k switch
        {
            Key.Space => "Boşluk", Key.LeftShift => "Shift", Key.RightShift => "Sağ Shift", Key.LeftCtrl => "Ctrl", Key.RightCtrl => "Sağ Ctrl", Key.LeftAlt => "Alt", Key.RightAlt => "AltGr", Key.Enter => "Enter", Key.Backspace => "Geri Sil",
            Key.UpArrow => "↑", Key.DownArrow => "↓", Key.LeftArrow => "←", Key.RightArrow => "→", Key.CapsLock => "Caps", Key.None => "-",
            >= Key.Digit1 and <= Key.Digit9 => ((int)k - (int)Key.Digit1 + 1).ToString(), Key.Digit0 => "0",
            _ => Keyboard.current != null && !string.IsNullOrEmpty(Keyboard.current[k].displayName) ? Keyboard.current[k].displayName.ToUpperInvariant() : k.ToString()
        };
    }

    // metinlerdeki varsayılan tuş adlarını oyuncunun tuşlarına çevirir
    public static string Keys(string s)
    {
        if (string.IsNullOrEmpty(s) || s.IndexOf('[') < 0) return s;
        if (Pad.On) return Pad.Text(s);
        return System.Text.RegularExpressions.Regex.Replace(s, @"\[([^\]]+)\]", m => TAGS.TryGetValue(m.Groups[1].Value, out var a) ? $"[{KeyName(a)}]" : m.Value);
    }
    static readonly Dictionary<string, string> TAGS = new() { { "E", "use" }, { "I", "inv" }, { "J", "journal" }, { "M", "map" }, { "L", "level" }, { "Shift", "run" }, { "R", "cast" }, { "T", "spell" }, { "V", "view" }, { "F5", "qsave" }, { "F9", "qload" }, { "Boşluk", "dodge" }, { "Alt", "jump" }, { "F", "kick" }, { "Q", "lock" }, { "Ctrl", "crouch" }, { "G", "fav" } };
    public static void BindPad(string a, Pad.B b) => Pad.Bind(a, b, !test); public static void ResetPad() => Pad.Reset(!test);
}
