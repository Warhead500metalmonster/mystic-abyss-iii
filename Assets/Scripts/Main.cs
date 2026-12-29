using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Giriş noktası: önyükleme, seviye yükleme, zaman akışı, hızlı yolculuk, test argümanları.
public class Main : MonoBehaviour
{
    public static Main I;
    public string state = "menu";
    public string levelName = "";
    public Story story;
    public World world;
    public Dungeon dungeon;
    public float sens = 0.12f;
    readonly Dictionary<string, string> args = new();
    float shotT = -1, quitT = -1;
    public bool loading;
    public string Arg(string k) => args.GetValueOrDefault(k, "");
    public bool HasArg(string k) => args.ContainsKey(k);

    void Awake()
    {
        I = this;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a.StartsWith("--")) { var kv = a.Substring(2).Split(new[] { '=' }, 2); args[kv[0]] = kv.Length > 1 ? kv[1] : ""; }
        if (args.ContainsKey("shot")) shotT = float.Parse(args.GetValueOrDefault("shot-after", "6"), System.Globalization.CultureInfo.InvariantCulture);
        if (args.ContainsKey("quit-after")) quitT = float.Parse(args["quit-after"], System.Globalization.CultureInfo.InvariantCulture);
        if (args.ContainsKey("stage")) Save.dir = Path.Combine(Application.temporaryCachePath, "test_saves_" + System.Diagnostics.Process.GetCurrentProcess().Id);
        if (args.TryGetValue("savedir", out var sd)) Save.dir = sd;
        Cfg.Load(args.ContainsKey("stage"), args.GetValueOrDefault("cfg", ""));
        Phys.Setup(); Gfx.Init(); Mood.Ensure(); Dev.Ensure();
        if (Sfx.I == null) Sfx.Create();
        UI.Create().transform.SetParent(transform);
        story = gameObject.AddComponent<Story>();
        Cfg.Apply();
        Shader.SetGlobalColor("_MA_Ambient", new Color(0.35f, 0.33f, 0.38f));
    }

    void Start()
    {
        if (Save.pending != null) { var d = Save.pending; Save.pending = null; StartCoroutine(LoadCo(d)); }
        else if (args.TryGetValue("stage", out var st)) StartCoroutine(DebugStart(st));
        else
        {
            UI.I.ShowMainMenu();
            if (args.GetValueOrDefault("menu", "") == "create") UI.I.ShowCreate();
            if (args.GetValueOrDefault("auto", "") == "continue") StartCoroutine(SaveTest.Continue(false));
        }
        UpdateCursor();
    }

    // PS1 görünümü: iç çözünürlük ~240 satır, noktasal büyütme, köşe titremesi ızgarası
    public static int lowLines = 360;
    public float retro = 0.7f; Material retroMat;
    // iç çözünürlük: FSR açıkken ekrana orantılı, kapalıyken piksel boyutu ayarı
    static readonly float[] FSR = { 1, 2f, 1.7f, 1.5f, 1.3f };
    int fsr;
    public void ApplyScreen()
    {
        fsr = FSR1Ok ? (int)Cfg.Get("fsr") : 0; lowLines = fsr > 0 ? Mathf.RoundToInt(Screen.height / FSR[fsr]) : (int)Cfg.Get("lines"); retro = Cfg.Get("retro");
        PS1Settings();
        if (!retroMat) return;
        retroMat.SetFloat("_Amount", retro); retroMat.SetFloat("_Bloom", Cfg.Get("bloom")); retroMat.SetFloat("_Bright", Cfg.Get("bright")); retroMat.SetFloat("_Contrast", Cfg.Get("contrast"));
    }
    static bool FSR1Ok => SystemInfo.graphicsShaderLevel >= 45;
    int lastH, lastW;
    void PS1Settings()
    {
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
        {
            urp.renderScale = 1;
            urp.msaaSampleCount = 1;
            int sq = (int)Cfg.Get("shadow"); urp.shadowDistance = sq == 0 ? 0 : sq == 1 ? 45 : sq == 2 ? 85 : 140; urp.mainLightShadowmapResolution = sq >= 3 ? 4096 : sq == 1 ? 1024 : 2048; urp.shadowCascadeCount = sq == 1 ? 1 : 3;
            foreach (var rd in urp.rendererDataList) if (rd) foreach (var rf in rd.rendererFeatures) if (rf) rf.SetActive(Cfg.On("ao") && !RayLight.On);
        }
        float lines = Mathf.Min(lowLines, Screen.height);
        if (!Cfg.On("jitter")) Shader.SetGlobalVector("_MA_SnapRes", new Vector4(8192, 8192, 0, 0));
        else Shader.SetGlobalVector("_MA_SnapRes", new Vector4(lines * Screen.width / (float)Mathf.Max(1, Screen.height), lines, 0, 0));
        lastH = Screen.height;
        UpdateLowRes();
    }

    // kamera düşük çözünürlüklü dokuya çizer, doku ekrana keskin piksellerle büyütülür
    RenderTexture lowRT; UnityEngine.UI.RawImage lowImg;
    void UpdateLowRes()
    {
        if (lowImg == null)
        {
            var cg = new GameObject("LowRes"); cg.transform.SetParent(transform);
            var cv = cg.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = -100;
            var rg = new GameObject("Img", typeof(RectTransform)); rg.transform.SetParent(cg.transform, false);
            lowImg = rg.AddComponent<UnityEngine.UI.RawImage>(); lowImg.raycastTarget = false;
            retroMat = new Material(Resources.Load<Material>("Mats/RetroScreen")); retroMat.SetFloat("_Amount", retro); lowImg.material = retroMat;
            var r = (RectTransform)rg.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var clr = new GameObject("ClearCam").AddComponent<Camera>(); clr.transform.SetParent(transform);
            clr.clearFlags = CameraClearFlags.SolidColor; clr.backgroundColor = Color.black; clr.cullingMask = 0; clr.depth = -100;
        }
        var cam = PlayerController.I ? PlayerController.I.cam : null;
        lowImg.enabled = cam != null;
        if (cam == null) return;
        int h = Mathf.Min(lowLines, Screen.height), w = Mathf.RoundToInt(h * Screen.width / (float)Mathf.Max(1, Screen.height));
        if (lowRT == null || lowRT.width != w || lowRT.height != h)
        {
            if (lowRT) { cam.targetTexture = null; lowRT.Release(); Destroy(lowRT); }
            lowRT = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point, antiAliasing = 1, useMipMap = true, autoGenerateMips = false };
        }
        if (cam.targetTexture != lowRT) cam.targetTexture = lowRT; RayLight.Hook(cam); Volumetric.Hook(cam);
        foreach (var r in new[] { fsrA, fsrB, fsrC }) if (r) { r.Release(); Destroy(r); }
        fsrA = fsrB = fsrC = null;
        if (fsr > 0 && h < Screen.height)
        {
            RenderTexture Make(int rw, int rh, RenderTextureReadWrite rwm) { var r = new RenderTexture(rw, rh, 0, RenderTextureFormat.ARGB32, rwm) { filterMode = FilterMode.Bilinear }; r.Create(); return r; }
            fsrA = Make(w, h, RenderTextureReadWrite.Linear); fsrB = Make(Screen.width, Screen.height, RenderTextureReadWrite.Linear); fsrC = Make(Screen.width, Screen.height, RenderTextureReadWrite.sRGB);
            if (!fsrMat) fsrMat = new Material(Resources.Load<Shader>("Shaders/FSR1"));
        }
        lowImg.texture = fsrC ? fsrC : lowRT; retroMat.SetTexture("_GlowTex", lowRT); retroMat.SetFloat("_Lines", fsrC ? 360 : h);
        if (!camHook) { camHook = true; RenderPipelineManager.endCameraRendering += AfterCam; }
    }

    // oyuncu kamerası çizildikten sonra: parıltı için küçük kopyalar, FSR açıksa büyütme ve keskinleştirme
    RenderTexture fsrA, fsrB, fsrC; Material fsrMat; bool camHook; CommandBuffer post;
    static readonly int FSRIN = Shader.PropertyToID("_FsrIn");
    void OnDestroy() { if (camHook) RenderPipelineManager.endCameraRendering -= AfterCam; }
    void AfterCam(ScriptableRenderContext ctx, Camera cam)
    {
        if (!lowRT || cam.targetTexture != lowRT) return;
        post ??= new CommandBuffer { name = "MA Son İşlem" }; post.Clear();
        post.GenerateMips(lowRT);
        if (fsrC)
        {
            void Pass(RenderTexture from, RenderTexture to, int pass) { post.SetRenderTarget(to); post.SetGlobalTexture(FSRIN, from); post.DrawProcedural(Matrix4x4.identity, fsrMat, pass, MeshTopology.Triangles, 3); }
            Pass(lowRT, fsrA, 0);
            var si = new Vector2(lowRT.width, lowRT.height); FSRUtils.SetEasuConstants(post, si, si, new Vector2(fsrB.width, fsrB.height)); Pass(fsrA, fsrB, 1);
            FSRUtils.SetRcasConstantsLinear(post, Cfg.Get("sharp")); Pass(fsrB, fsrC, 2);
        }
        ctx.ExecuteCommandBuffer(post); ctx.Submit();
    }

    void LateUpdate()
    {
        Volumetric.Tick(); if (!retroMat) return;
        retroMat.SetFloat("_Under", World.underwater ? 1 : 0); retroMat.SetFloat("_Wet", WaterFx.wet);
        retroMat.SetFloat("_Thr", Mathf.Lerp(0.74f, 0.2f, Mathf.Clamp01(Mood.dark * 1.25f)));
        float k = 0; var cam = PlayerController.I ? PlayerController.I.cam : null;
        if (cam && world && world.sunRays > 0.01f)
        {
            var v = cam.WorldToViewportPoint(cam.transform.position + world.sunDir * 500);
            if (v.z > 0) { float off = Mathf.Max(Mathf.Abs(v.x - 0.5f), Mathf.Abs(v.y - 0.5f)); k = world.sunRays * Cfg.Get("rays") * Mathf.Clamp01((1.1f - off) / 0.6f); retroMat.SetVector("_SunCol", world.sunCol); }
            retroMat.SetVector("_Sun", new Vector4(v.x, v.y, k, Screen.width / (float)Screen.height));
        }
        else retroMat.SetVector("_Sun", Vector4.zero);
    }

    void OnApplicationFocus(bool on) { if (!on) Pad.Stop(); AudioListener.volume = on || Cfg.Get("mute") < 0.5f ? Cfg.Get("master") : Cfg.Get("master") * 0.1f; }

    void SetupPost()
    {
        var g = new GameObject("PostFX"); g.transform.SetParent(transform);
        var v = g.AddComponent<Volume>(); v.isGlobal = true;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        var ca = prof.Add<ColorAdjustments>(true); ca.contrast.Override(6f); ca.saturation.Override(4f);
        var vg = prof.Add<Vignette>(true); vg.intensity.Override(0.18f);
        v.profile = prof;
    }

    public void StartGame()
    {
        state = "play";
        Save.NewGame();
        UI.I.ShowHud(true);
        story.StartNew();
        UpdateCursor();
    }

    // temiz sahnede kayıttan devam: dünya siyah ekran ardında kurulur
    IEnumerator LoadCo(SaveData d)
    {
        loading = true; state = "play";
        Save.RestoreGame(d);
        UI.I.CloseMenu(); UI.I.ShowHud(true); UI.I.SetBlack(1);
        EnsurePlayer();
        var p = PlayerController.I;
        p.frozen = true; p.invuln = true;
        p.Teleport(d.pos, d.yaw);
        LoadLevel(d.levelName);
        if (world) world.Prebuild(d.pos, 1);
        p.Teleport(d.pos + Vector3.up * 0.05f, d.yaw); p.pitch = d.pitch;
        yield return null;
        // yakındaki yapılar arka planda hazırlanan araziyi bekler
        for (float t = 0; world && t < 10 && !world.NearBuilt(d.pos); t += Time.unscaledDeltaTime) yield return null;
        yield return null; yield return null;
        story.Restore(d);
        p.crouch = d.crouch; p.SetTp(d.tp);
        p.Teleport(d.pos + Vector3.up * 0.05f, d.yaw); p.pitch = d.pitch;
        Game.hp = Mathf.Max(1, d.hp); Game.mp = d.mp; Game.sp = d.sp; Game.Changed_();
        p.frozen = false; p.invuln = args.ContainsKey("god"); loading = false;
        UpdateCursor();
        UI.I.Fade(0, 0.8f);
        Game.Msg("Kayıt yüklendi.");
        if (args.GetValueOrDefault("auto", "") == "save") StartCoroutine(SaveTest.AfterLoad());
        if (args.GetValueOrDefault("auto", "") == "continue") StartCoroutine(SaveTest.Continue(true));
    }

    public string PlaceName()
    {
        if (levelName == "dungeon") return "Uçurum, 30. kat";
        string best = "Yabanda"; float bd = 130; var pp = PlayerController.I.transform.position;
        foreach (var po in world.pois.Values) { float q = Vector2.Distance(new Vector2(pp.x, pp.z), new Vector2(po.pos.x, po.pos.z)); if (q < bd && (!World.Wild(po) || q < 45)) { bd = q; best = po.name; } }
        return best;
    }

    void OnApplicationQuit() { Pad.Stop(); if (Save.Can()) Save.Write(Save.AUTO); }

    public void UpdateCursor()
    {
        bool cap = state == "play" && !UI.I.AnyMenuOpen() && PlayerController.I && !PlayerController.I.dead;
        Cursor.lockState = cap ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !cap && !Pad.On;
    }

    void EnsurePlayer()
    {
        if (PlayerController.I) return;
        var p = PlayerController.Create();
        p.sens = sens;
        p.OnDied = () => { UpdateCursor(); story.OnDeath(); };
        p.OnHurt = a => UI.I.FlashDamage(a);
        var cd = p.cam.GetUniversalAdditionalCameraData();
        cd.renderPostProcessing = false;
        cd.antialiasing = AntialiasingMode.None;
    }

    public void LoadLevel(string nm)
    {
        if (dungeon) { Destroy(dungeon.gameObject); dungeon = null; }
        if (world) { Destroy(world.gameObject); world = null; }
        foreach (var e in Enemy.All.ToArray()) if (e) e.gameObject.SetActive(false);
        Enemy.All.Clear(); Npc.All.Clear();
        levelName = nm;
        EnsurePlayer();
        var p = PlayerController.I;
        if (nm == "dungeon")
        {
            dungeon = Dungeon.Create();
            dungeon.OnExit = () => story.DungeonExit();
            p.Teleport(dungeon.spawn + Vector3.up * 0.2f, 0);
        }
        else
        {
            world = World.Create();
            p.cam.clearFlags = CameraClearFlags.Skybox;
            world.Prebuild(p.transform.position, 1);
        }
    }

    public void FastTravel(Vector3 pos, string nm) => StartCoroutine(FastTravelCo(pos, nm));

    IEnumerator FastTravelCo(Vector3 pos, string nm)
    {
        var p = PlayerController.I;
        if (story.stage != "free" || world == null) yield break;
        foreach (var e in Enemy.All)
            if (e.aggro && Vector3.Distance(e.transform.position, p.transform.position) < 40) { Game.Msg("Yakında düşmanlar varken yolculuk edemezsin."); yield break; }
        UI.I.CloseMenu();
        p.frozen = true;
        yield return UI.I.FadeCo(1, 0.6f);
        float dist = Vector3.Distance(p.transform.position, pos);
        float minutes = dist / 4f;
        Game.Advance(minutes);
        var off = -pos; off.y = 0;
        off = off.magnitude > 1 ? off.normalized * 30 : new Vector3(0, 0, -30);
        if (nm.StartsWith("Halden Geçidi")) off = new Vector3(-62, 0, 0);
        var target = pos + off;
        world.Prebuild(target, 1);
        p.Teleport(world.Ground(target) + Vector3.up * 0.4f);
        yield return null;
        Game.Msg($"{nm} yolculuğu {Mathf.Max(1, (int)(minutes / 60))} saat sürdü.");
        yield return UI.I.FadeCo(0, 0.8f);
        p.frozen = false;
    }

    void Update()
    {
        var p = PlayerController.I;
        if (state == "play" && p && !p.dead && !UI.I.AnyMenuOpen() && !story.busy && !loading)
        {
            string s = story.stage;
            if (s == "surface" || s == "village_arrive" || s == "to_hall" || s == "escape" || s == "night_sticks" || s == "camp" || s == "free")
                Game.Advance(Time.deltaTime * Game.timeScale * Cfg.dayspd);
        }
        if (state == "play" && !loading && Time.timeScale > 0) Save.Tick(Time.unscaledDeltaTime);
        musT -= Time.unscaledDeltaTime; if (musT <= 0) { musT = 1; PickMusic(); }
        if (Screen.height != lastH || Screen.width != lastW) { lastW = Screen.width; ApplyScreen(); }
        if (PlayerController.I && (lowRT == null || PlayerController.I.cam.targetTexture != lowRT)) UpdateLowRes();
        // pencereye tıklayınca imleci yeniden yakala
        var ms = UnityEngine.InputSystem.Mouse.current;
        if ((ms != null && ms.leftButton.wasPressedThisFrame || Pad.On && Pad.Hit(Pad.B.A)) && state == "play" && Cursor.lockState != CursorLockMode.Locked && !UI.I.AnyMenuOpen() && p && !p.dead) UpdateCursor();
        if (args.ContainsKey("fps") && Time.frameCount % 120 == 0) Debug.Log($"[test] fps {1f / Time.smoothDeltaTime:F0}");
        if (shotT >= 0) { shotT -= Time.unscaledDeltaTime; if (shotT < 0) Shot(args["shot"]); }
        if (quitT >= 0) { quitT -= Time.unscaledDeltaTime; if (quitT < 0) { Debug.Log("[test] quit"); Application.Quit(); } }
    }

    float musT, battleT;
    // duruma göre müzik ve ortam sesi
    void PickMusic()
    {
        if (state != "play") { Sfx.Music("mus_night"); return; }
        var p = PlayerController.I; if (!p) return;
        bool fight = false; foreach (var e in Enemy.All) if (e && e.aggro && !e.dead && Vector3.Distance(e.transform.position, p.transform.position) < 30) { fight = true; break; }
        battleT = fight ? battleT + 1 : Mathf.Max(0, Mathf.Min(battleT, 6) - 1);
        if (battleT >= 3) { Sfx.Music("mus_battle"); return; }
        if (levelName == "dungeon") { Sfx.Music("mus_dungeon"); return; }
        bool town = false; if (world) foreach (var po in world.pois.Values) if ((po.kind == "town" || po.kind == "village" && !Game.Flag("dunmere_hostile")) && Vector3.Distance(new Vector3(po.pos.x, p.transform.position.y, po.pos.z), p.transform.position) < 65) town = true;
        bool night = Game.IsNight();
        Sfx.Music(town ? "mus_town" : night ? "mus_night" : "mus_explore");
        if (story.stage == "free" || story.stage == "surface") Sfx.Ambient(night ? "amb_night" : "amb_forest", "amb_wind");
    }

    public static void Shot(string path)
    {
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("[test] shot " + path);
    }

    // ------------------------------------------------------------------ test başlangıçları
    public void DevStage(string st) { StopAllCoroutines(); story.StopAllCoroutines(); story.busy = false; story.enabled = true; if (PlayerController.I) PlayerController.I.frozen = false; UI.I.SetBlack(0); StartCoroutine(DebugStart(st)); }
    IEnumerator DebugStart(string st)
    {
        Game.cls = args.GetValueOrDefault("cls", "warrior");
        Game.race = args.GetValueOrDefault("race", "human");
        Game.pname = "Test";
        Game.NewCharacter(); Save.NewGame();
        state = "play";
        UI.I.CloseMenu();
        UI.I.ShowHud(true);
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        switch (st)
        {
            case "dungeon": story.StartNew(); break;
            case "dungeon2":
                story.stage = "dungeon"; LoadLevel("dungeon"); Game.GiveClassKit(); story.gearTaken = true; UI.I.SetBlack(0);
                Sfx.Ambient("amb_cave");
                break;
            default:
                Game.GiveClassKit(); story.gearTaken = true;
                Game.SetTime(float.Parse(args.GetValueOrDefault("time", "10"), inv));
                var pos = st switch { "village" => new Vector3(40, 0, 320), "tower" => new Vector3(-372, 0, -455), "varnhold" => new Vector3(560, 0, -140), "camp" => new Vector3(330, 0, 230), _ => new Vector3(0, 0, 8) };
                EnsurePlayer();
                PlayerController.I.Teleport(pos);
                LoadLevel("world");
                world.Prebuild(pos, 1);
                PlayerController.I.Teleport(world.Ground(pos) + Vector3.up * 0.5f, float.Parse(args.GetValueOrDefault("yaw", "0"), inv));
                PlayerController.I.pitch = float.Parse(args.GetValueOrDefault("pitch", "0"), inv);
                story.stage = st == "world" || st == "village" ? "surface" : "free";
                if (st != "world" && st != "village") { world.freeRoam = true; Game.SetFlag("dunmere_hostile"); }
                Sfx.Ambient("amb_forest", "amb_wind");
                break;
        }
        if (args.ContainsKey("nohud")) { UI.I.ShowHud(false); PlayerController.I.vm.gameObject.SetActive(false); }
        if (args.ContainsKey("novsync")) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
        if (args.ContainsKey("tp")) PlayerController.I.SetTp(true);
        if (args.ContainsKey("god")) PlayerController.I.invuln = true;
        UpdateCursor();
        if (args.TryGetValue("auto", out var auto)) yield return AutoPlay(auto);
    }

    IEnumerator AutoPlay(string what)
    {
        yield return new WaitForSeconds(2);
        string dir = args.GetValueOrDefault("shotdir", Application.dataPath + "/../Logs");
        Directory.CreateDirectory(dir);
        var p = PlayerController.I;
        switch (what)
        {
            case "full":
                p.Teleport(world.Ground(new Vector3(75, 0, 330)) + Vector3.up, -30);
                int shots = 0;
                for (int i = 0; i < 400; i++)
                {
                    yield return new WaitForSeconds(0.5f);
                    if (UI.I.DialogOpen)
                    {
                        if (i % 3 == 0 && shots < 12) Shot($"{dir}/f{shots++:00}.png");
                        UI.I.Pick(0);
                    }
                    if (story.stage == "to_hall") { yield return new WaitForSeconds(2); p.Teleport(world.Ground(world.DunmereRoot + new Vector3(0, 0, 10)) + Vector3.up, 0); }
                    if (story.stage == "escape")
                    {
                        Debug.Log("[test] escape"); yield return new WaitForSeconds(3); Shot($"{dir}/escape.png");
                        yield return new WaitForSeconds(0.3f);
                        p.Teleport(world.Ground(world.DunmereRoot + new Vector3(0, 0, -220)) + Vector3.up);
                    }
                    if (story.stage == "night_sticks")
                    {
                        Debug.Log("[test] night"); yield return new WaitForSeconds(4); Shot($"{dir}/night.png");
                        yield return new WaitForSeconds(0.3f);
                        foreach (var s in story.sticks.ToArray()) if (s) s.Interact(p);
                        yield return new WaitForSeconds(1);
                    }
                    if (story.stage == "camp" && story.fireProp)
                    {
                        foreach (var e in Enemy.All.ToArray()) if (e.kind == "wolf") Destroy(e.gameObject);
                        yield return null;
                        if (!story.fireProp.used) story.fireProp.Interact(p);
                        yield return new WaitForSeconds(2); Shot($"{dir}/camp.png");
                        yield return new WaitForSeconds(0.3f);
                        yield return story.SleepCampCo();
                    }
                    if (story.stage == "free")
                    {
                        yield return new WaitForSeconds(2); Shot($"{dir}/free.png");
                        yield return new WaitForSeconds(0.5f);
                        Debug.Log("[test] stage " + story.stage); Application.Quit(); yield break;
                    }
                }
                break;
            case "exit": // zindanı yürüyerek çık
                {
                    while (story.stage != "dungeon") yield return null;
                    Debug.Log("[test] uyandı"); Shot($"{dir}/x_wake.png");
                    foreach (var pr in FindObjectsByType<Prop>()) if (pr.gear) { foreach (var it in pr.Loot) Game.AddItem(it.id, it.n); pr.Loot.Clear(); }
                    story.OnGearTaken(); p.invuln = true; var path = dungeon.PathOut(); Debug.Log($"[test] yol {path.Count} hücre, silah {Game.Weapon().name}");
                    int n = 0; float stuck = 0;
                    foreach (var w in path)
                    {
                        float t0 = Time.time;
                        while (story.stage == "dungeon")
                        {
                            var d = w - p.transform.position; d.y = 0; if (d.magnitude < 0.7f) break;
                            p.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; p.cc.Move(d.normalized * 9 * Time.deltaTime);
                            foreach (var en in Enemy.All.ToArray()) if (!en.dead && Vector3.Distance(en.transform.position, p.transform.position) < 2.2f) en.Hurt(40, p.transform.position, true);
                            if (Time.time - t0 > 6) { stuck++; Debug.Log($"[test] TAKILDI {w} konum {p.transform.position}"); break; }
                            yield return null;
                        }
                        if (++n % 9 == 0) Shot($"{dir}/x_{n:00}.png");
                    }
                    for (int i = 0; i < 400 && story.stage == "dungeon"; i++) { p.cc.Move(Vector3.forward * 5 * Time.deltaTime); yield return null; }
                    yield return new WaitForSeconds(9); Shot($"{dir}/x_surface.png"); Debug.Log($"[test] çıkış stage={story.stage} level={levelName} takılma={stuck}");
                    yield return new WaitForSeconds(0.5f); Application.Quit(); break;
                }
            case "quest": // Varnhold -> kule -> demo sonu + sistemler
                {
                    Game.SetFlag("c1_gate"); Game.SetQuest("main", "Uçurumun Sırrı", "Halden Geçidi'ne git.", World.VARNHOLD); Game.gold = 300;
                    yield return new WaitForSeconds(1);
                    story.OnTalk(world.npcs["greta"]); yield return new WaitForSeconds(0.6f); Shot($"{dir}/q_greta.png"); yield return new WaitForSeconds(0.2f);
                    for (int i = 0; i < 6 && UI.I.DialogOpen; i++) { UI.I.Pick(0); yield return new WaitForSeconds(0.25f); }
                    for (int i = 0; i < 10 && UI.I.DialogOpen; i++) { UI.I.Pick(Mathf.Max(0, UI.I.DialogOptionCount - 1)); yield return new WaitForSeconds(0.25f); }
                    Debug.Log($"[test] greta görevi={Game.Flag("greta_tower")} diyalog açık={UI.I.DialogOpen}");
                    UI.I.OpenTrade(world.npcs["fenwick"]); yield return new WaitForSeconds(0.4f); Shot($"{dir}/q_trade.png"); yield return new WaitForSeconds(0.2f); UI.I.CloseMenu();
                    UI.I.OpenTabs("map"); yield return new WaitForSeconds(0.6f); Shot($"{dir}/q_map.png"); yield return new WaitForSeconds(0.2f); UI.I.CloseMenu();
                    // yay ve büyü
                    Game.AddItem("bow_long"); Game.arrows = 10; Game.Equip("bow_long"); yield return new WaitForSeconds(0.4f); p.Demo(0.9f); yield return new WaitForSeconds(0.02f); Shot($"{dir}/q_bow.png");
                    p.Teleport(world.Ground(World.VARNHOLD + new Vector3(-90, 0, 0)) + Vector3.up * 0.4f, -90); yield return null;
                    var tw = Enemy.Spawn("wolf", p.transform.position + new Vector3(-9, 0.3f, 0), world.transform, 1); yield return new WaitForSeconds(0.1f);
                    for (int i = 0; i < 12 && tw && !tw.dead; i++) { var d = tw.transform.position + Vector3.up * 0.6f - p.head.position; p.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; p.pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; yield return null; p.ShootArrow(1); if (i == 1) { yield return new WaitForSeconds(0.1f); Shot($"{dir}/q_arrow.png"); } yield return new WaitForSeconds(0.4f); }
                    Debug.Log($"[test] kurt öldü={tw.dead} kalan ok={Game.arrows}");
                    Game.spells.Clear(); Game.spells.Add("firebolt"); if (!Data.SPELLS.ContainsKey("firebolt")) { Game.spells.Clear(); foreach (var k in Data.SPELLS.Keys) Game.spells.Add(k); }
                    float mp0 = Game.mp; p.TryCast(); yield return new WaitForSeconds(0.3f); Debug.Log($"[test] büyü mana {mp0:F0}->{Game.mp:F0}");
                    // ölüm / dirilme
                    p.invuln = false; story.cp = ("world", p.transform.position, 0); p.TakeDamage(9999, null, true); yield return new WaitForSeconds(3.5f); Shot($"{dir}/q_death.png"); yield return new WaitForSeconds(0.2f); Debug.Log($"[test] öldü={p.dead}"); story.Respawn(); yield return new WaitForSeconds(3); Debug.Log($"[test] dirildi={!p.dead} can={Game.hp:F0} menü={UI.I.curMenu}");
                    // kule, hızlı yolculuk, not
                    p.invuln = true; Game.SetFlag("disc_tower"); foreach (var e in Enemy.All) e.aggro = false;
                    FastTravel(World.TOWER, "Eski Gözcü Kulesi"); yield return new WaitForSeconds(5); Shot($"{dir}/q_tower.png"); Debug.Log($"[test] kule uzaklık {Vector3.Distance(p.transform.position, world.Ground(World.TOWER)):F0} m, düşman {Enemy.All.Count}");
                    Prop chest = null; foreach (var pr in FindObjectsByType<Prop>()) if (pr.LootName == "Münzevinin Sandığı") chest = pr;
                    chest.Interact(p); yield return new WaitForSeconds(0.4f); foreach (var it in chest.Loot) Game.AddItem(it.id, it.n); UI.I.CloseMenu();
                    UI.I.ShowNote("note_hermit"); yield return new WaitForSeconds(0.4f); Shot($"{dir}/q_note.png"); yield return new WaitForSeconds(0.2f); UI.I.CloseMenu(); story.OnNoteRead("note_hermit");
                    yield return new WaitForSeconds(6); Shot($"{dir}/q_end.png"); Debug.Log($"[test] demo sonu menü={UI.I.curMenu}"); yield return new WaitForSeconds(0.4f); Application.Quit(); break;
                }
            case "ch1": yield return Ch1Test.Run(dir); break;
            case "gfx": yield return GfxTest.Run(dir, int.Parse(args.GetValueOrDefault("part", "0"))); break;
            case "trailer": yield return Trailer.Run(); break;
            case "teaser": yield return levelName == "dungeon" ? Teaser.Heart() : Teaser.Run(dir); break;
            case "wild": yield return WildTest.Run(dir); break;
            case "beasts": yield return WildTest.Beasts(dir); break;
            case "souls": yield return SoulsTest.Run(int.Parse(args.GetValueOrDefault("part", "0")), dir); break;
            case "pad": yield return PadTest.Run(int.Parse(args.GetValueOrDefault("part", "0")), dir); break;
            case "moves": yield return PadTest.Moves(int.Parse(args.GetValueOrDefault("part", "0")), dir); break;
            case "wildkeep": yield return WildTest.Keep(); break;
            case "wildrun": yield return WildTest.Cross(dir); break;
            case "feet": yield return FeetTest.Run(dir); break;
            case "water": yield return WaterFx.Test(dir); break;
            case "camps": yield return SaveTest.Camps(); break;
            case "anim": yield return AnimTest.Run(dir); break;
            case "ui": yield return UITest.Run(dir); break;
            case "phys": yield return PhysTest.Run(dir); break;
            case "models": yield return ModelTest.Run(dir); break;
            case "save": yield return SaveTest.Run(args.GetValueOrDefault("stage", "")); break;
            case "run": // performans: 60 sn'lik koşu, kare süresi dağılımı
                story.enabled = false; p.invuln = true; p.frozen = true;
                var from = new Vector3(40, 0, 340); var to = new Vector3(560, 0, -140); var ms = new List<float>(); float runT = 0; string peaks = ""; var ft = new FrameTiming[1]; var cpu = new List<float>(); var gpu = new List<float>();
                world.Prebuild(from, 1);
                while (runT < 40)
                {
                    runT += Time.unscaledDeltaTime; float f = runT / 40;
                    var q = Vector3.Lerp(from, to, f); p.cc.enabled = false; p.transform.position = world.Ground(q) + Vector3.up * 0.3f; p.yaw = 133;
                    yield return null;
                    FrameTimingManager.CaptureFrameTimings(); if (runT > 2 && FrameTimingManager.GetLatestTimings(1, ft) > 0) { cpu.Add((float)ft[0].cpuMainThreadFrameTime); gpu.Add((float)ft[0].gpuFrameTime); }
                    float m = Time.unscaledDeltaTime * 1000; if (runT > 2) { ms.Add(m); if (m > 25) peaks += $"{runT:F1}s:{m:F0}ms "; }
                }
                cpu.Sort(); gpu.Sort(); if (cpu.Count > 10) Debug.Log($"[test] süre: işlemci p50={cpu[cpu.Count / 2]:F1} p99={cpu[(int)(cpu.Count * 0.99f)]:F1} ms, ekran kartı p50={gpu[gpu.Count / 2]:F1} p99={gpu[(int)(gpu.Count * 0.99f)]:F1} ms");
                ms.Sort(); Debug.Log($"[test] kare={ms.Count} ort={ms.Count / 38f:F0}fps p50={ms[ms.Count / 2]:F1}ms p99={ms[(int)(ms.Count * 0.99f)]:F1}ms max={ms[^1]:F1}ms tepe: {peaks}");
                Application.Quit();
                break;
            case "combat":
                Enemy target = null;
                foreach (var e in Enemy.All) if (e.kind == args.GetValueOrDefault("foe", "skeleton")) { target = e; break; }
                if (!target) { target = Enemy.Spawn(args.GetValueOrDefault("foe", "skeleton"), p.transform.position + p.transform.forward * 4, world ? world.transform : dungeon.transform, 1); yield return null; }
                p.Teleport(target.transform.position + new Vector3(0, 0.3f, -2.4f));
                for (int i = 0; i < 40 && target && !target.dead; i++)
                {
                    yield return new WaitForSeconds(0.35f);
                    var d = target.transform.position - p.transform.position;
                    p.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; p.pitch = 10;
                    if (p.act == PlayerController.Act.None) { if (i % 6 == 5) p.Press(PlayerController.Act.Kick); else p.StartSwing(i % 4 == 3); }
                    if (i == 3) Shot($"{dir}/c_fight.png"); if (i < 3) { yield return new WaitForSeconds(0.24f); Shot($"{dir}/c_hit{i}.png"); yield return null; }
                    Debug.Log($"[test] foe hp {(int)target.hp} player hp {(int)Game.hp}");
                }
                Debug.Log($"[test] foe dead {target.dead} melee {Game.Skill("melee")}");
                yield return new WaitForSeconds(1.5f);
                UI.I.OpenLoot(target); yield return new WaitForSeconds(0.5f); Shot($"{dir}/c_loot.png"); yield return new WaitForSeconds(0.3f);
                foreach (var t in new[] { "inv", "char", "journal" }) { UI.I.OpenTabs(t); yield return new WaitForSeconds(0.4f); Shot($"{dir}/c_tab_{t}.png"); yield return new WaitForSeconds(0.3f); }
                Application.Quit();
                break;
            case "tour":
                // önemli yerlerin görüntüleri
                (string n, Vector3 pos, float yaw, float pitch)[] spots = {
                    ("t_abyss", new Vector3(0, 0, 25), 180, 0), ("t_road", new Vector3(22, 0, 262), 0, 0), ("t_village", new Vector3(40, 0, 340), 0, -2), ("t_square", new Vector3(46, 0, 366), -8, -3),
                    ("t_forest", new Vector3(150, 0, 180), 60, 0), ("t_shrine", new Vector3(230, 0, 50), 0, 0), ("t_gate", new Vector3(555, 0, -140), 90, -3), ("t_town", new Vector3(612, 0, -158), 10, -4),
                    ("t_inn", new Vector3(616, 0, -148.5f), 18, 2), ("t_smith", new Vector3(33, 0, 376), -55, 4), ("t_lab", new Vector3(-379, 0, -479), 130, 8), ("t_tower", new Vector3(-372, 0, -455), 200, -10), ("t_camp", new Vector3(330, 0, 237), 0, 0), ("t_ruin", new Vector3(-220, 0, 100), 0, 0) };
                story.enabled = false; p.invuln = true;
                if (args.TryGetValue("only", out var only)) spots = System.Array.FindAll(spots, x => only.Contains(x.n));
                string suf = args.GetValueOrDefault("suffix", "");
                foreach (var (n, pos, yaw, pitch) in spots)
                {
                    world.Prebuild(pos, 1);
                    p.Teleport(world.Ground(pos) + Vector3.up * 0.5f, yaw); p.pitch = pitch;
                    UI.I.HideDialog();
                    yield return new WaitForSeconds(2.2f);
                    Shot($"{dir}/{n}{suf}.png");
                    yield return new WaitForSeconds(0.15f);
                }
                Application.Quit();
                break;
        }
    }
}
