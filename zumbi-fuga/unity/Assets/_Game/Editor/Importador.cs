using UnityEditor;
using UnityEngine;

namespace FugaLotada.EditorTools
{
    /// <summary>Ajusta sozinho a importação dos modelos, texturas e sons em Resources.</summary>
    sealed class Importador : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        void OnPreprocessModel()
        {
            var m = (ModelImporter)assetImporter;
            if (!assetPath.Contains("_Game/Resources/M/")) return;
            m.importCameras = m.importLights = false;
            m.importBlendShapes = false;
            m.preserveHierarchy = true;
            bool anim = assetPath.Contains("/Anim/"), people = assetPath.Contains("/Pessoas/");
            m.animationType = anim || people ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
            m.importAnimation = anim;
            m.animationWrapMode = WrapMode.Loop;
            m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            m.importTangents = ModelImporterTangents.None;
            // O nome do material diz qual textura usar (ver Modelos.cs).
            m.materialImportMode = people ? ModelImporterMaterialImportMode.ImportStandard : ModelImporterMaterialImportMode.None;
            m.meshCompression = ModelImporterMeshCompression.Medium;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("_Game/Resources/")) return;
            var t = (TextureImporter)assetImporter;
            bool ui = assetPath.Contains("/UI/") || assetPath.Contains("/Refugio/");
            t.mipmapEnabled = true;
            t.alphaIsTransparency = ui;
            t.npotScale = TextureImporterNPOTScale.None;
            t.wrapMode = assetPath.Contains("Diffuse") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (assetPath.Contains("/Pessoas/")) t.wrapMode = TextureWrapMode.Repeat;
            t.anisoLevel = 4;
            // Sem compressão: o canal alfa dos veículos separa a pintura, e borraria nas bordas.
            if (ui || assetPath.Contains("/Veiculos/")) t.textureCompression = TextureImporterCompression.Uncompressed;

            // No navegador o que conta é o tamanho do download: tudo vai comprimido.
            var web = t.GetPlatformTextureSettings("WebGL");
            web.overridden = true;
            web.maxTextureSize = 1024;
            web.format = assetPath.Contains("/Veiculos/") || assetPath.Contains("/UI/") ? TextureImporterFormat.ASTC_4x4
                : assetPath.Contains("Diffuse") ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6;
            t.SetPlatformTextureSettings(web);
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("_Game/Resources/Som/")) return;
            var a = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/m_");
            var s = a.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.35f : 0.6f;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            a.defaultSampleSettings = s;
            if (music)
            {
                s.quality = 0.15f;
                s.loadType = AudioClipLoadType.CompressedInMemory; // o navegador não toca por partes
                a.SetOverrideSampleSettings("WebGL", s);
            }
        }
    }
}
