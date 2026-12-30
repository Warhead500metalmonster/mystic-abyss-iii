using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// Hacimsel sis: gölge haritasından süzülen gerçek ışık huzmeleri ve meşale haleleri. Ayar: Cfg "vfog" (0 kapalı, 1-3).
// Aynı 3B gürültü dokusunu hacimsel bulutlar da kullanır; arka planda hesaplanır, açılışı bekletmez.
public class Volumetric : ScriptableRenderPass
{
    static Volumetric I; static Material mat; static Camera target; static Texture3D noise; static Task<byte[]> job;
    public static bool NoiseReady => noise; public static bool On => Cfg.Get("vfog") > 0.5f && noise && !World.underwater && World.vistaFog < 0;

    const int S = 64;
    static byte[] Bake()
    {
        float H(int x, int y, int z, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777215f; } }
        float Val(float x, float y, float z, int f, int s)
        {
            x *= f; y *= f; z *= f; int a = (int)x, b = (int)y, c = (int)z; x -= a; y -= b; z -= c; x = x * x * (3 - 2 * x); y = y * y * (3 - 2 * y); z = z * z * (3 - 2 * z); float q(int i, int j, int k) => H((a + i) % f, (b + j) % f, (c + k) % f, s);
            float l(float p, float r, float t) => p + (r - p) * t; return l(l(l(q(0, 0, 0), q(1, 0, 0), x), l(q(0, 1, 0), q(1, 1, 0), x), y), l(l(q(0, 0, 1), q(1, 0, 1), x), l(q(0, 1, 1), q(1, 1, 1), x), y), z);
        }
        float Wor(float x, float y, float z, int f, int s)
        {
            x *= f; y *= f; z *= f; int a = (int)x, b = (int)y, c = (int)z; float m = 9; for (int k = -1; k <= 1; k++) for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                    { int u = (a + i + f) % f, v = (b + j + f) % f, w = (c + k + f) % f; float dx = a + i + H(u, v, w, s) - x, dy = b + j + H(u, v, w, s + 1) - y, dz = c + k + H(u, v, w, s + 2) - z; float d = dx * dx + dy * dy + dz * dz; if (d < m) m = d; } return 1 - Mathf.Min(1, Mathf.Sqrt(m));
        }
        var o = new byte[S * S * S]; Parallel.For(0, S, new ParallelOptions { MaxDegreeOfParallelism = 3 }, z =>
        {
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                { float u = x / (float)S, v = y / (float)S, w = z / (float)S; float p = Val(u, v, w, 4, 1) * 0.5f + Val(u, v, w, 8, 2) * 0.3f + Val(u, v, w, 16, 3) * 0.2f, r = Wor(u, v, w, 4, 10) * 0.6f + Wor(u, v, w, 8, 20) * 0.28f + Wor(u, v, w, 16, 30) * 0.12f; o[(z * S + y) * S + x] = (byte)Mathf.Clamp((p * 0.45f + r * 0.75f) * 255, 0, 255); }
        }); return o;
    }
    // her karede çağrılır: gürültü hazır olunca dokuya aktarılır
    public static void Tick()
    {
        if (noise) return; job ??= Task.Run(Bake); if (!job.IsCompleted) return; if (job.IsFaulted) { Debug.LogError("[sis] gürültü: " + job.Exception); job = Task.FromResult(new byte[S * S * S]); return; }
        noise = new Texture3D(S, S, S, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "MA_Noise3" }; noise.SetPixelData(job.Result, 0); noise.Apply(false, true); Shader.SetGlobalTexture("_MA_Noise3", noise); job = null;
    }

    public static void Hook(Camera cam)
    {
        target = cam; if (I != null) return; var sh = Resources.Load<Shader>("Shaders/Volumetric"); if (!sh || !sh.isSupported) { Debug.LogError("[sis] shader yok"); return; }
        mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; I = new Volumetric { renderPassEvent = RenderPassEvent.AfterRenderingTransparents, requiresIntermediateTexture = true }; I.ConfigureInput(ScriptableRenderPassInput.Depth);
        RenderPipelineManager.beginCameraRendering += (c, cm) => { if (cm == target && On && cm.TryGetComponent<UniversalAdditionalCameraData>(out var u) && u.scriptableRenderer != null) u.scriptableRenderer.EnqueuePass(I); };
    }

    class Data { public TextureHandle col, dep, a, b; public Material m; }
    static readonly int DEP = Shader.PropertyToID("_VFDep"), TEX = Shader.PropertyToID("_VFTex"), STEP = Shader.PropertyToID("_VF_Step");
    public override void RecordRenderGraph(RenderGraph rg, ContextContainer fd)
    {
        var rd = fd.Get<UniversalResourceData>(); var cd = fd.Get<UniversalCameraData>(); if (rd.isActiveTargetBackBuffer || !rd.cameraDepthTexture.IsValid()) return;
        var ds = cd.cameraTargetDescriptor; int w = Mathf.Max(1, ds.width / 2), h = Mathf.Max(1, ds.height / 2), q = Mathf.RoundToInt(Cfg.Get("vfog")); var cam = cd.camera; var vp = GL.GetGPUProjectionMatrix(cam.projectionMatrix, true) * cam.worldToCameraMatrix; bool ins = RayLight.inside; var p = cam.transform.position;
        float gy = Main.I && Main.I.world && PlayerController.I ? Mathf.Lerp(World.WATER_Y, PlayerController.I.transform.position.y, 0.75f) : p.y - 2;
        mat.SetMatrix("_VF_IVP", vp.inverse); mat.SetVector("_VF_Size", new Vector4(w, h, 1f / w, 1f / h)); mat.SetVector("_VF_Cam", p);
        mat.SetVector("_VF_A", ins ? new Vector4(0.0055f, 0.18f, gy, q switch { 1 => 10, 2 => 16, _ => 26 }) : new Vector4(0.0022f + 0.0085f * Mood.mist, 0.085f, gy, q switch { 1 => 12, 2 => 20, _ => 32 }));
        mat.SetVector("_VF_B", ins ? new Vector4(0, 0.6f, 28, Time.frameCount % 64) : new Vector4(Main.I && Main.I.world && Main.I.world.SunUp ? 2.1f : 0.45f, 0.9f, 85, Time.frameCount % 64)); Vector4 fc = RenderSettings.fogColor.linear * (ins ? 0.12f : 1.05f); fc.w = !ins && Main.I && Main.I.world ? 1 : 0; mat.SetVector("_VF_Col", fc);

        using var bd = rg.AddUnsafePass<Data>("MA Hacimsel Sis", out var d); TextureHandle T(string n) => bd.CreateTransientTexture(new TextureDesc(w, h) { name = n, colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Bilinear });
        d.m = mat; d.col = rd.activeColorTexture; d.dep = rd.cameraDepthTexture; d.a = T("MA_VFa"); d.b = T("MA_VFb"); bd.UseTexture(d.col, AccessFlags.ReadWrite); bd.UseTexture(d.dep); bd.UseAllGlobalTextures(true); bd.AllowPassCulling(false); bd.AllowGlobalStateModification(true);
        bd.SetRenderFunc((Data x, UnsafeGraphContext ctx) =>
        {
            var c = CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd); void Draw(TextureHandle to, int pass, bool keep = false) { c.SetRenderTarget((RenderTargetIdentifier)to, keep ? RenderBufferLoadAction.Load : RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store); c.DrawProcedural(Matrix4x4.identity, x.m, pass, MeshTopology.Triangles, 3); }
            c.SetGlobalTexture(DEP, x.dep); Draw(x.a, 0); c.SetGlobalTexture(TEX, x.a); c.SetGlobalFloat(STEP, 1); Draw(x.b, 1); c.SetGlobalTexture(TEX, x.b); c.SetGlobalFloat(STEP, 2); Draw(x.a, 1); c.SetGlobalTexture(TEX, x.a); Draw(x.col, 2, true);
        });
    }
}
