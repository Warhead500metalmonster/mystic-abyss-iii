using UnityEditor;
using UnityEngine;

// İçe aktarma kuralları: Poly Haven dokuları PS1 tarzı için 64 piksele indirilir ve keskin (noktasal) süzgeçle kullanılır.
public class AssetImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        var ai = (AudioImporter)assetImporter; string p = assetPath.Replace('\\', '/');
        var st = ai.defaultSampleSettings; bool lng = p.Contains("/mus_") || p.Contains("/amb_");
        st.loadType = lng ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = 0.6f;
        ai.defaultSampleSettings = st; ai.loadInBackground = lng;
    }

    void OnPreprocessTexture()
    {
        var ti = (TextureImporter)assetImporter;
        string p = assetPath.Replace('\\', '/');
        if (p.Contains("/UI/Icons/")) { ti.isReadable = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Point; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; ti.alphaIsTransparency = true; }
        // ölçülmüş yüzey haritaları: renk değil sayı taşır
        if (p.Contains("/Tex/N/")) { ti.sRGBTexture = false; ti.alphaIsTransparency = false; ti.maxTextureSize = 256; ti.filterMode = FilterMode.Trilinear; ti.mipmapEnabled = true; ti.anisoLevel = 4; ti.wrapMode = TextureWrapMode.Repeat; ti.textureCompression = TextureImporterCompression.CompressedHQ; return; }
        if (p.Contains("/Resources/Tex/"))
        {
            bool veg = p.Contains("/Tex/Veg/");
            ti.maxTextureSize = p.Contains("/Tex/K/") || p.Contains("/Tex/P/") || p.Contains("/Tex/C/") || veg ? 256 : 64;
            ti.alphaIsTransparency = true; if (p.Contains("banner_")) ti.npotScale = TextureImporterNPOTScale.None;
            if (veg) { ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f; ti.wrapMode = TextureWrapMode.Clamp; }
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.anisoLevel = 0;
        }
    }
}
