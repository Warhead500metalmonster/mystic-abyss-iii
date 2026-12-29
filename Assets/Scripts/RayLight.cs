using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// Işın izlemeli ışık: opak çizimden sonra çalışır, oyun görüntüsü 360 satır olduğu için her piksele birkaç gerçek ışın düşer.
// Seken ışık + ortam kapanması + temas gölgesi + ıslak zemin yansıması; kareler arasında biriktirilir. Ayar: Cfg "rt" (0 kapalı, 1-3).
public class RayLight : ScriptableRenderPass
{
    static RayLight I; static Material mat; static Camera target; static int lastFrame = -1;
    public static bool inside; public static float wet, puddle = 0.55f; public static bool On => Cfg.Get("rt") > 0.5f;
    readonly RTHandle[] hist = new RTHandle[2], hd = new RTHandle[2]; int cur, w, h; Matrix4x4 prevVP; bool fresh = true;

    public static void Hook(Camera cam)
    {
        target = cam; if (I != null) return; var sh = Resources.Load<Shader>("Shaders/RayLight"); if (!sh || !sh.isSupported) { Debug.LogError("[ışın] shader yok"); return; }
        mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; I = new RayLight { renderPassEvent = RenderPassEvent.AfterRenderingOpaques, requiresIntermediateTexture = true }; I.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Color);
        RenderPipelineManager.beginCameraRendering += (c, cm) => { if (cm == target) Shader.SetGlobalFloat("_MA_RT", On ? 1 : 0); if (cm == target && On && cm.TryGetComponent<UniversalAdditionalCameraData>(out var u) && u.scriptableRenderer != null) u.scriptableRenderer.EnqueuePass(I); };
    }

    class Data { public TextureHandle col, dep, tmp, a, b, h0, h1, d0, d1; public Material m; public float rays; public int blur; public bool fresh; }
    static readonly int COL = Shader.PropertyToID("_RTCol"), DEP = Shader.PropertyToID("_RTDep"), GI = Shader.PropertyToID("_RTGi"), HI = Shader.PropertyToID("_RTHist"), HD = Shader.PropertyToID("_RTHistD"), STEP = Shader.PropertyToID("_RT_Step");

    public override void RecordRenderGraph(RenderGraph rg, ContextContainer fd)
    {
        var rd = fd.Get<UniversalResourceData>(); var cd = fd.Get<UniversalCameraData>(); if (rd.isActiveTargetBackBuffer || !rd.cameraDepthTexture.IsValid()) return;
        var ds = cd.cameraTargetDescriptor; if (w != ds.width || h != ds.height)
        {
            w = ds.width; h = ds.height; fresh = true; for (int i = 0; i < 2; i++) { hist[i]?.Release(); hd[i]?.Release(); hist[i] = RTHandles.Alloc(w, h, UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, name: "MA_RTHist" + i); hd[i] = RTHandles.Alloc(w, h, UnityEngine.Experimental.Rendering.GraphicsFormat.R32_SFloat, name: "MA_RTDepth" + i); }
        }
        var cam = cd.camera; var vp = GL.GetGPUProjectionMatrix(cam.projectionMatrix, true) * cam.worldToCameraMatrix; if (Time.frameCount - lastFrame > 2) fresh = true; lastFrame = Time.frameCount;
        int q = Mathf.RoundToInt(Cfg.Get("rt")); var sun = RenderSettings.sun; mat.SetMatrix("_RT_VP", vp); mat.SetMatrix("_RT_IVP", vp.inverse); mat.SetMatrix("_RT_PrevVP", fresh ? vp : prevVP); mat.SetVector("_RT_Size", new Vector4(w, h, 1f / w, 1f / h)); mat.SetVector("_RT_Cam", cam.transform.position);
        mat.SetVector("_RT_Sun", sun && !inside ? (Vector4)(-sun.transform.forward) + new Vector4(0, 0, 0, Mathf.Clamp01(sun.intensity)) : Vector4.zero); mat.SetVector("_RT_P", new Vector4(inside ? 7 : 5.5f, 1.1f, inside ? 1.15f : 0.95f, inside ? 45 : 60)); mat.SetVector("_RT_Wet", new Vector4(wet, puddle, inside ? 0.2f : 1));
        mat.SetFloat("_RT_AO", Cfg.On("ao") ? Cfg.Get("aos") : 0); mat.SetFloat("_RT_Frame", Time.frameCount % 1024); mat.SetFloat("_RT_Rays", q switch { 1 => 2, 2 => 4, _ => 8 }); mat.SetFloat("_RT_Keep", fresh ? 0 : q >= 3 ? 0.88f : 0.92f); prevVP = vp;

        using var bd = rg.AddUnsafePass<Data>("MA Işın", out var d); TextureHandle T(string n, bool col = false) { var td = new TextureDesc(w, h) { name = n, colorFormat = col ? ds.graphicsFormat : UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Bilinear }; return bd.CreateTransientTexture(td); }
        d.m = mat; d.blur = q >= 2 ? 3 : 2; d.fresh = fresh; d.col = rd.activeColorTexture; d.dep = rd.cameraDepthTexture; d.tmp = T("MA_RTCol", true); d.a = T("MA_RTa"); d.b = T("MA_RTb"); d.h0 = rg.ImportTexture(hist[cur]); d.h1 = rg.ImportTexture(hist[1 - cur]); d.d0 = rg.ImportTexture(hd[cur]); d.d1 = rg.ImportTexture(hd[1 - cur]); cur = 1 - cur; fresh = false;
        bd.UseTexture(d.col, AccessFlags.ReadWrite); bd.UseTexture(d.dep); bd.UseTexture(d.h0); bd.UseTexture(d.d0); bd.UseTexture(d.h1, AccessFlags.ReadWrite); bd.UseTexture(d.d1, AccessFlags.ReadWrite); bd.AllowPassCulling(false); bd.AllowGlobalStateModification(true);
        bd.SetRenderFunc((Data x, UnsafeGraphContext ctx) =>
        {
            var c = CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd); void Draw(TextureHandle to, int pass) { c.SetRenderTarget((RenderTargetIdentifier)to, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store); c.DrawProcedural(Matrix4x4.identity, x.m, pass, MeshTopology.Triangles, 3); }
            c.CopyTexture((RenderTargetIdentifier)x.col, (RenderTargetIdentifier)x.tmp); c.SetGlobalTexture(COL, x.tmp); c.SetGlobalTexture(DEP, x.dep); Draw(x.a, 0);
            c.SetGlobalTexture(GI, x.a); c.SetGlobalTexture(HI, x.h0); c.SetGlobalTexture(HD, x.d0); Draw(x.h1, 1); Draw(x.d1, 4);
            var s = x.h1; for (int i = 0; i < x.blur; i++) { c.SetGlobalTexture(GI, s); c.SetGlobalFloat(STEP, 1 << i); var to = i % 2 == 0 ? x.a : x.b; Draw(to, 2); s = to; }
            c.SetGlobalTexture(GI, s); Draw(x.col, 3);
        });
    }
}
