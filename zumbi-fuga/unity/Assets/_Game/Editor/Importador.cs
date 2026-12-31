using UnityEditor;
using UnityEngine;

namespace FugaLotada.EditorTools
{
    /// <summary>Ajusta sozinho a importação dos modelos, texturas e sons em Resources.</summary>
    sealed class Importador : AssetPostprocessor
    {
        public override uint GetVersion() => 10;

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
            m.animationCompression = ModelImporterAnimationCompression.Optimal;
            m.importTangents = ModelImporterTangents.None;
            // O nome do material diz qual textura usar (ver Modelos.cs).
            m.materialImportMode = people ? ModelImporterMaterialImportMode.ImportStandard : ModelImporterMaterialImportMode.None;
            m.meshCompression = ModelImporterMeshCompression.Medium;
            // Slim precisa ler a malha.
            if (!anim && context.selectedBuildTarget == BuildTarget.WebGL) m.isReadable = true;
        }

        /// <summary>
        /// No navegador, malhas mais leves: o celular desenha todas a cada quadro, e as pessoas animadas ainda são
        /// recalculadas e reenviadas à placa de vídeo. De longe, a diferença não aparece.
        /// </summary>
        void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.Contains("_Game/Resources/M/") || assetPath.Contains("/Anim/")) return;
            // As construções do refúgio são poucas e vistas de perto: cortar racha os telhados e quase não alivia.
            if (assetPath.Contains("/Refugio/")) return;
            if (context.selectedBuildTarget != BuildTarget.WebGL) return;
            // Copa de árvore é feita de folhas soltas, e carrinho de compras, de arames: cortar deixa buracos.
            foreach (var tree in new[] { "/pinheiro", "/bordo", "/coqueiro", "/carrinho" }) if (assetPath.Contains(tree)) return;
            int most = assetPath.Contains("/Pessoas/") ? 1500 : assetPath.Contains("/Veiculos/") ? 3600
                : assetPath.Contains("/carro") ? 1800 : 1200;
            foreach (var f in model.GetComponentsInChildren<MeshFilter>()) Slim(f.sharedMesh, most);
            foreach (var s in model.GetComponentsInChildren<SkinnedMeshRenderer>()) Slim(s.sharedMesh, most);
        }

        void Slim(Mesh mesh, int most)
        {
            int parts = mesh.subMeshCount, before = 0;
            for (int i = 0; i < parts; i++) before += (int)mesh.GetIndexCount(i) / 3;
            if (before <= most) return;
            var copy = Object.Instantiate(mesh);
            MeshLodUtility.GenerateMeshLods(copy, -1);
            // O nível mais detalhado que cabe no limite, com uma folga.
            int level = 0, count = before;
            while (level + 1 < copy.lodCount && count > most * 1.25f)
            {
                level++; count = 0;
                for (int i = 0; i < parts; i++) count += (int)copy.GetLod(i, level).indexCount / 3;
            }
            if (level == 0) { Object.DestroyImmediate(copy); return; }
            // Os níveis dividem os mesmos vértices: guarda só os que sobraram, porque cada um custa na animação.
            var map = new System.Collections.Generic.Dictionary<int, int>();
            var old = new System.Collections.Generic.List<int>();
            var faces = new int[parts][];
            for (int i = 0; i < parts; i++)
            {
                faces[i] = copy.GetIndices(i, level, true);
                for (int k = 0; k < faces[i].Length; k++)
                {
                    if (!map.TryGetValue(faces[i][k], out int to)) { map[faces[i][k]] = to = old.Count; old.Add(faces[i][k]); }
                    faces[i][k] = to;
                }
            }
            T[] Keep<T>(T[] all) { if (all.Length == 0) return all; var kept = new T[old.Count]; for (int i = 0; i < kept.Length; i++) kept[i] = all[old[i]]; return kept; }
            if (!mesh.isReadable) throw new System.InvalidOperationException("Malha fechada para leitura: " + assetPath);
            var v = Keep(mesh.vertices); var n = Keep(mesh.normals); var uv = Keep(mesh.uv); var c = Keep(mesh.colors32); var w = Keep(mesh.boneWeights);
            var poses = mesh.bindposes; var bounds = mesh.bounds; int vertices = mesh.vertexCount;
            mesh.Clear();
            mesh.vertices = v; mesh.normals = n;
            if (uv.Length > 0) mesh.uv = uv;
            if (c.Length > 0) mesh.colors32 = c;
            if (w.Length > 0) { mesh.boneWeights = w; mesh.bindposes = poses; }
            mesh.subMeshCount = parts;
            for (int i = 0; i < parts; i++) mesh.SetTriangles(faces[i], i);
            mesh.bounds = bounds;
            Object.DestroyImmediate(copy);
            Debug.Log($"[malha] {assetPath}: {before} -> {mesh.triangles.Length / 3} triangulos, {vertices} -> {mesh.vertexCount} vertices");
        }

        /// <summary>No navegador, dedos e rosto ficam parados: não se veem deste tamanho e eram metade das contas da animação.</summary>
        void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!assetPath.Contains("_Game/Resources/M/Anim/") || context.selectedBuildTarget != BuildTarget.WebGL) return;
            int all = 0, cut = 0;
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                all++;
                string bone = b.path.Substring(b.path.LastIndexOf('/') + 1);
                bool small = b.path.Contains("Finger") || b.path.Contains("Toe") || bone != "Bip01 Head" && b.path.Contains("Bip01 Head/")
                    || b.propertyName.StartsWith("m_LocalScale");
                if (!small) continue;
                AnimationUtility.SetEditorCurve(clip, b, null);
                cut++;
            }
            Debug.Log($"[anima] {clip.name}: {all} curvas, {cut} a menos, {clip.length:F2} s");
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
            // Pessoas e objetos ocupam poucos pontos da tela: imagens maiores só demoram a baixar.
            web.maxTextureSize = !assetPath.Contains("/Resources/M/") || assetPath.Contains("Diffuse") ? 1024 : assetPath.Contains("/Veiculos/") ? 512 : 256;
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
