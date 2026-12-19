using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Komut satırından çalıştırılan araçlar:
//   -executeMethod BuildTool.Setup   malzemeler, sahne, ayarlar
//   -executeMethod BuildTool.Probe   model ölçüleri ve animasyon adları -> Logs/probe.txt
//   -executeMethod BuildTool.Build   Windows exe
public static class BuildTool
{
    const string MATS = "Assets/Resources/Mats";
    // çıktı yeri MA3_OUT ortam değişkeniyle değiştirilebilir
    static string OUT => System.Environment.GetEnvironmentVariable("MA3_OUT") ?? "Build/MysticAbyssIII/MysticAbyssIII.exe";

    static Material Save(Material m, string name)
    {
        string path = $"{MATS}/{name}.mat";
        var old = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (old) { old.shader = m.shader; old.CopyPropertiesFromMaterial(m); old.shaderKeywords = m.shaderKeywords; old.renderQueue = m.renderQueue; EditorUtility.SetDirty(old); return old; }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void MakeTransparent(Material m)
    {
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    public static void Setup()
    {
        Directory.CreateDirectory(MATS);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        var pUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var ps1 = new Material(Shader.Find("MA/PS1"));
        Save(ps1, "PS1");
        Save(new Material(Shader.Find("MA/PS1Terrain")), "PS1Terrain");
        Save(new Material(Shader.Find("MA/RetroScreen")), "RetroScreen");
        Save(new Material(lit), "Lit");
        var lt = new Material(lit); MakeTransparent(lt); Save(lt, "LitTransparent");
        Save(new Material(unlit), "Unlit");
        var ut = new Material(unlit); MakeTransparent(ut); Save(ut, "UnlitTransparent");
        // yumuşak duman dokusu
        string texPath = "Assets/Resources/Mats/soft.png";
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d)));
            }
        File.WriteAllBytes(texPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(texPath);
        var smoke = new Material(pUnlit);
        MakeTransparent(smoke);
        smoke.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        smoke.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.82f, 1));
        Save(smoke, "Smoke");
        var sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunSize", 0.04f); sky.SetFloat("_AtmosphereThickness", 1f);
        Save(sky, "Sky");
        Save(new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")), "Terrain");
        // sahne
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Main").AddComponent<Main>();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        PlayerSettings.companyName = "Mystic Abyss";
        PlayerSettings.productName = "Mystic Abyss III";
        PlayerSettings.bundleVersion = "0.1";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true; PlayerSettings.enableFrameTimingStats = true;
        AssetDatabase.SaveAssets();
        Debug.Log("[setup] tamam");
    }

    public static void Probe()
    {
        var sb = new StringBuilder();
        string[] models = {
            "mini/character-male-a", "mini/character-knight", "mini/character-soldier", "mini/character-raider", "graveyard/character-skeleton", "graveyard/character-vampire", "graveyard/character-keeper",
            "mini/weapon-sword", "mini/weapon-bow", "mini/shield-round", "mini/weapon-spear",
            "town/wall-wood", "town/wall-wood-door", "town/wall-wood-window-shutters", "town/wall", "town/roof-gable", "town/chimney", "town/fountain-round", "town/windmill", "town/stall-red", "town/fence", "town/banner-red", "town/lantern",
            "nature/tree_pineTallA", "nature/tree_oak", "nature/grass_large", "nature/rock_largeA", "nature/cliff_cave_rock", "nature/campfire_stones", "nature/log",
            "castle/tower-square", "castle/tower-hexagon-base", "castle/tower-hexagon-mid", "castle/tower-hexagon-top",
            "survival/chest", "survival/fence-fortified", "survival/tent", "survival/signpost", "survival/bedroll", "survival/bottle", "survival/tool-axe",
            "graveyard/pillar-obelisk", "graveyard/fire-basket", "graveyard/stone-wall", "graveyard/altar-stone",
        };
        foreach (var m in models)
        {
            var src = Resources.Load<GameObject>("Kenney/" + m);
            if (!src) { sb.AppendLine($"{m}: YOK"); continue; }
            var g = Object.Instantiate(src);
            var rs = g.GetComponentsInChildren<Renderer>();
            Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds();
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var an = g.GetComponentInChildren<Animation>();
            string clips = "";
            if (an) foreach (AnimationState s in an) clips += s.name + ",";
            sb.AppendLine($"{m}: size={b.size:F2} center={b.center:F2} min={b.min:F2} scale={g.transform.localScale} clips=[{clips}]");
            Object.DestroyImmediate(g);
        }
        File.WriteAllText("Logs/probe.txt", sb.ToString());
        Debug.Log("[probe] tamam");
    }

    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(OUT));
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = OUT,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var rep = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"[build] sonuç={rep.summary.result} hata={rep.summary.totalErrors} boyut={rep.summary.totalSize / (1024 * 1024)}MB");
        if (rep.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
