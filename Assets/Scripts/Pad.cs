using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Gamepad: tuş eşlemesi, dokun / basılı tut ayrımı, titreşim, menü yönleri ve ekrandaki tuş adları.
// Son dokunulan aygıt geçerlidir: gamepad'e dokununca ipuçları gamepad'e, klavyeye dokununca klavyeye döner.
public static class Pad
{
    public enum B { None, A, B, X, Y, LB, RB, LT, RT, L3, R3, Up, Down, Left, Right, Start, Back }
    public static readonly (string id, string name, B def)[] ACTIONS = {
        ("atk", "Saldır / yayı ger", B.RB), ("heavy", "Ağır saldırı", B.RT), ("block", "Blok / sol el büyüsü", B.LB), ("cast", "Büyü yap", B.LT), ("dodge", "Takla (dokun)", B.B), ("run", "Koş (basılı tut)", B.B), ("jump", "Zıpla / yüksel", B.A), ("use", "Konuş / al / kullan", B.A), ("kick", "Tekme", B.X), ("spell", "Büyü değiştir", B.Y),
        ("lock", "Hedefe kilitlen", B.R3), ("crouch", "Eğil / dal", B.L3), ("fav", "Favoriler", B.Up), ("pot1", "Şifa iksiri", B.Left), ("pot2", "Mana iksiri", B.Right), ("pot3", "Dayanıklılık", B.Down) };
    static readonly Dictionary<string, B> map = new(); static readonly float[] downT = new float[17]; static readonly int[] tapF = new int[17]; static int frame = -1, menuF = -9; static bool had; static float rumT, rumLo, rumHi, repT; static Vector2Int navD, navOut;
    public static bool On { get; private set; }
    public static Gamepad G => Gamepad.current;

    static ButtonControl C(B b) { var g = G; return g == null ? null : b switch { B.A => g.buttonSouth, B.B => g.buttonEast, B.X => g.buttonWest, B.Y => g.buttonNorth, B.LB => g.leftShoulder, B.RB => g.rightShoulder, B.LT => g.leftTrigger, B.RT => g.rightTrigger, B.L3 => g.leftStickButton, B.R3 => g.rightStickButton, B.Up => g.dpad.up, B.Down => g.dpad.down, B.Left => g.dpad.left, B.Right => g.dpad.right, B.Start => g.startButton, B.Back => g.selectButton, _ => null }; }
    public static bool Hit(B b) { Tick(); var c = C(b); return c != null && c.wasPressedThisFrame; }
    public static bool Hold(B b) { var c = C(b); return c != null && c.isPressed; }

    static bool Menu => UI.I && (UI.I.AnyMenuOpen() || UI.I.DialogOpen);
    // menü kapanırken basılan tuş oyuna sızmaz
    static bool InGame => frame > menuF;

    public static void Tick()
    {
        if (frame == Time.frameCount) return; frame = Time.frameCount; if (Menu) menuF = frame; var g = G; navOut = default;
        var kb = Keyboard.current; var ms = Mouse.current; bool was = On;
        // oyun sırasında gamepad koparsa oyun durur
        if (had && g == null && was && UI.I && Main.I && Main.I.state == "play" && !Main.I.loading && UI.I.curMenu == "" && !UI.I.DialogOpen) { UI.I.OpenPause(); Game.Msg("Gamepad bağlantısı koptu."); } else if (!had && g != null && UI.I && Main.I && Main.I.state == "play") Game.Msg("Gamepad bağlandı."); had = g != null;
        if (g == null) On = false;
        else
        {
            bool any = g.leftStick.ReadValue().magnitude > 0.35f || g.rightStick.ReadValue().magnitude > 0.35f;
            for (int i = 1; i < downT.Length; i++) { var c = C((B)i); if (c == null) continue; if (c.wasPressedThisFrame) { any = true; downT[i] = InGame ? Time.unscaledTime : -1; } if (c.wasReleasedThisFrame) { if (downT[i] > 0 && InGame && Time.unscaledTime - downT[i] < 0.24f) tapF[i] = frame; downT[i] = 0; } }
            if (any) On = true; else if (kb != null && (kb.anyKey.wasPressedThisFrame || kb.wasUpdatedThisFrame && kb.anyKey.isPressed) || ms != null && (ms.leftButton.wasPressedThisFrame || ms.rightButton.wasPressedThisFrame || ms.delta.ReadValue().magnitude > 6)) On = false;
            // menü yönleri: yön tuşları ya da sol çubuk, basılı tutunca tekrarlar
            var s = g.leftStick.ReadValue(); var d = Vector2Int.zero; if (g.dpad.up.isPressed || s.y > 0.6f) d.y = 1; else if (g.dpad.down.isPressed || s.y < -0.6f) d.y = -1; else if (g.dpad.left.isPressed || s.x < -0.6f) d.x = -1; else if (g.dpad.right.isPressed || s.x > 0.6f) d.x = 1;
            if (d != navD) { navD = d; navOut = d; repT = 0.38f; } else if (d != Vector2Int.zero && (repT -= Time.unscaledDeltaTime) < 0) { repT = 0.1f; navOut = d; }
            rumT -= Time.unscaledDeltaTime; if (rumT <= 0 && rumLo + rumHi > 0) { rumLo = rumHi = 0; g.SetMotorSpeeds(0, 0); }
        }
        if (was != On) { if (!On) Stop(); if (UI.I) UI.I.PadChanged(); }
        if (Cursor.lockState != CursorLockMode.Locked && Cursor.visible == On) Cursor.visible = !On;
    }
    public static Vector2Int Nav { get { Tick(); return navOut; } }

    // ---------------------------------------------------------------- oyun eylemleri
    public static B Of(string a) { if (map.TryGetValue(a, out var b)) return b; foreach (var x in ACTIONS) if (x.id == a) return x.def; return B.None; }
    public static bool Down(string a)
    {
        Tick(); var b = Of(a); if (b == B.None || G == null || !InGame) return false; if (a == "dodge" && b == Of("run")) return tapF[(int)b] == frame; return C(b).wasPressedThisFrame;
    }
    public static bool Held(string a)
    {
        Tick(); var b = Of(a); if (b == B.None || G == null || !InGame || downT[(int)b] <= 0 || !C(b).isPressed) return false; if (b == Of("run") && b == Of("dodge")) return a == "run" && Time.unscaledTime - downT[(int)b] > 0.2f; return true;
    }
    static Vector2 Dead(Vector2 v) { float d = Cfg.Get("pdead"), m = v.magnitude; return m <= d ? Vector2.zero : v / m * Mathf.Clamp01((m - d) / (0.95f - d)); }
    public static Vector2 Move { get { Tick(); return G == null || !InGame ? Vector2.zero : Dead(G.leftStick.ReadValue()); } }
    public static Vector2 Look { get { Tick(); if (G == null) return Vector2.zero; var v = Dead(G.rightStick.ReadValue()); return v * Mathf.Pow(v.magnitude, 0.7f); } }

    public static void Rumble(float lo, float hi, float t)
    {
        if (!On || G == null || !Cfg.On("rumble")) return; lo = Mathf.Clamp01(lo); hi = Mathf.Clamp01(hi); if (rumT > 0 && lo + hi < rumLo + rumHi) return; rumLo = lo; rumHi = hi; rumT = t; G.SetMotorSpeeds(lo, hi);
    }
    public static void Stop() { rumT = rumLo = rumHi = 0; G?.SetMotorSpeeds(0, 0); }

    // ---------------------------------------------------------------- atama
    public static void Load() { foreach (var a in ACTIONS) if (PlayerPrefs.HasKey("pad_" + a.id)) map[a.id] = (B)PlayerPrefs.GetInt("pad_" + a.id); }
    static bool Pair(string a, string b) => (a, b) is ("dodge", "run") or ("run", "dodge") or ("jump", "use") or ("use", "jump");
    public static void Bind(string a, B b, bool save) { var old = Of(a); foreach (var x in ACTIONS) if (x.id != a && Of(x.id) == b && !Pair(a, x.id)) Put(x.id, old, save); Put(a, b, save); }
    static void Put(string a, B b, bool save) { map[a] = b; if (save) PlayerPrefs.SetInt("pad_" + a, (int)b); }
    public static void Reset(bool save) { map.Clear(); if (save) foreach (var a in ACTIONS) PlayerPrefs.DeleteKey("pad_" + a.id); }
    public static B AnyPressed() { for (int i = 1; i < 15; i++) { var c = C((B)i); if (c != null && c.wasPressedThisFrame) return (B)i; } return B.None; }

    // ---------------------------------------------------------------- adlar ve ipuçları
    static bool PS => G is UnityEngine.InputSystem.DualShock.DualShockGamepad;
    public static string Name(B b) => b switch
    {
        B.A => PS ? "Çarpı" : "A", B.B => PS ? "Daire" : "B", B.X => PS ? "Kare" : "X", B.Y => PS ? "Üçgen" : "Y", B.LB => PS ? "L1" : "LB", B.RB => PS ? "R1" : "RB", B.LT => PS ? "L2" : "LT", B.RT => PS ? "R2" : "RT",
        B.Up => "Yön ↑", B.Down => "Yön ↓", B.Left => "Yön ←", B.Right => "Yön →", B.Start => PS ? "Options" : "Menu", B.Back => PS ? "Share" : "View", B.None => "-", _ => b.ToString()
    };
    public static string Name(string a) => Name(Of(a));
    // simge: yazı tiplerine eklenen tuş çizimleri (_tools/padfont.py). 8 haneli renk parşömende mürekkebe dönmez
    static string G_(int c, string col = "f2ece0") => $"<color=#{col}ff>{(char)c}</color>";
    public static string Ico(B b) { bool p = PS; int s = p ? 2 : 0; return b switch
    {
        B.A => p ? G_(0xE050, "8fb4ea") : G_(0xE000, "7cc442"), B.B => p ? G_(0xE051, "ee7a72") : G_(0xE001, "e8523f"), B.X => p ? G_(0xE052, "e294c4") : G_(0xE002, "4a9de8"), B.Y => p ? G_(0xE053, "66cfa8") : G_(0xE003, "f4bd35"),
        B.LB => G_(0xE010 + s), B.RB => G_(0xE011 + s), B.LT => G_(0xE018 + s), B.RT => G_(0xE019 + s), B.L3 => G_(0xE020), B.R3 => G_(0xE021), B.Up => G_(0xE030), B.Down => G_(0xE031), B.Left => G_(0xE032), B.Right => G_(0xE033), B.Start => G_(0xE040), B.Back => G_(0xE041), _ => "-"
    }; }
    public static string Ico(string a) => Ico(Of(a)); public static readonly string LS = G_(0xE022), RS = G_(0xE023), UD = G_(0xE034), LR = G_(0xE035);
    static readonly Dictionary<string, string> TAG = new() { { "E", "use" }, { "Sol Tık", "atk" }, { "Sağ Tık", "block" }, { "Boşluk", "dodge" }, { "Alt", "jump" }, { "F", "kick" }, { "Q", "lock" }, { "R", "cast" }, { "T", "spell" }, { "Ctrl", "crouch" }, { "Shift", "run" }, { "G", "fav" }, { "Ağır", "heavy" } };
    public static string Text(string s) => Regex.Replace(s, @"\[([^\]]+)\]", m => { string k = m.Groups[1].Value; if (TAG.TryGetValue(k, out var a)) return Ico(a); return k switch { "I" or "J" or "M" or "L" or "Tab" => Ico(B.Back), "F10" => Ico(B.Back) + " + " + Ico(B.Start), _ => m.Value }; });
    // menülerin alt çubuğu
    static readonly Dictionary<string, B[]> BAR = new() { { "Sol tık", new[] { B.A } }, { "Sol tık / Enter", new[] { B.A } }, { "Sağ tık", new[] { B.X } }, { "F", new[] { B.Y } }, { "R", new[] { B.Y } }, { "Esc", new[] { B.B } }, { "E", new[] { B.A } }, { "A / D", new[] { B.LB, B.RB } } };
    public static string Bar(string s, bool pages)
    {
        if (!On) return s; s = Regex.Replace(s, @"\[([^\]]+)\]", m => { string k = m.Groups[1].Value; if (BAR.TryGetValue(k, out var l)) return string.Join(" ", System.Array.ConvertAll(l, Ico)); return k switch { "W / S" => UD, "Sürükle" => LS, "Tekerlek" => RS, _ => m.Value }; });
        return !pages ? s : s + $"      {Ico(B.LT)} {Ico(B.RT)} Sayfa";
    }
}
