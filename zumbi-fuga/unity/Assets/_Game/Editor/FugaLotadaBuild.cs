using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FugaLotada.EditorTools
{
    /// <summary>Menu "Outbreak Lot": configura o projeto para celular e gera os arquivos das lojas.</summary>
    public static class FugaLotadaBuild
    {
        // O identificador é PERMANENTE depois da primeira publicação.
        const string AppId = "com.beraldex.outbreaklot";
        const string Company = "Beraldex";
        const string ScenePath = "Assets/_Game/Main.unity";

        [MenuItem("Outbreak Lot/1. Configurar projeto")]
        public static void Configure()
        {
            if (!File.Exists(ScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = Company;
            PlayerSettings.productName = "Outbreak Lot";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Icon/icone.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            AssetDatabase.SaveAssets();
            Debug.Log("Outbreak Lot: projeto configurado.");
        }

        [MenuItem("Outbreak Lot/2. Gerar APK de teste (Android)")]
        public static void BuildApk()
        {
            // Ferramentas do Android instaladas fora do Unity Hub.
            var tools = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.Android.AndroidExternalToolsSettings")).FirstOrDefault(t => t != null);
            foreach (var (variable, property) in new[] { ("OUTBREAK_JDK", "jdkRootPath"), ("OUTBREAK_SDK", "sdkRootPath"), ("OUTBREAK_NDK", "ndkRootPath") })
            {
                string folder = Environment.GetEnvironmentVariable(variable);
                if (tools != null && !string.IsNullOrEmpty(folder)) tools.GetProperty(property).SetValue(null, folder);
            }
            PlayerSettings.bundleVersion = Argument("versao") ?? PlayerSettings.bundleVersion;
            if (int.TryParse(Argument("numero"), out int code)) PlayerSettings.Android.bundleVersionCode = code;
            // A assinatura fica fora do projeto: caminho e senha chegam pelo ambiente de quem compila.
            string key = Environment.GetEnvironmentVariable("OUTBREAK_KEYSTORE"), pass = Environment.GetEnvironmentVariable("OUTBREAK_KEYPASS");
            bool signed = !string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(pass);
            PlayerSettings.Android.useCustomKeystore = signed;
            if (signed)
            {
                PlayerSettings.Android.keystoreName = key;
                PlayerSettings.Android.keyaliasName = "outbreaklot";
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = pass;
            }
            try { Build(BuildTarget.Android, "Builds/OutbreakLot.apk", false); }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = "";
                AssetDatabase.SaveAssets();
            }
        }

        static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-" + name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        [MenuItem("Outbreak Lot/3. Gerar AAB para o Google Play")]
        public static void BuildBundle() => Build(BuildTarget.Android, "Builds/FugaLotada.aab", true);

        [MenuItem("Outbreak Lot/4. Gerar projeto Xcode (iPhone)")]
        public static void BuildIos() => Build(BuildTarget.iOS, "Builds/iOS", false);

        [MenuItem("Outbreak Lot/5. Gerar versão para Windows (teste no PC)")]
        public static void BuildWindows()
        {
            Configure();
            // Janela em pé, como um celular.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 506;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            // Só esta versão, de teste no PC, fala com um servidor local sem criptografia.
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/OutbreakLot.exe",
                target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"Outbreak Lot: build {report.summary.result} para Windows");
            // Na linha de comando, a falha precisa aparecer no código de saída.
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        /// <summary>Versão de teste com progressos prontos. Tem outro nome, então nunca toca no progresso do jogo instalado.</summary>
        [MenuItem("Outbreak Lot/7. Gerar versão de teste do refúgio")]
        public static void BuildDemo()
        {
            Configure();
            string name = PlayerSettings.productName;
            var http = PlayerSettings.insecureHttpOption;
            PlayerSettings.productName = "Honk Refugio Teste";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 506;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            UnityEditor.Build.Reporting.BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = "Builds/Refugio/HonkRefugioTeste.exe",
                    target = BuildTarget.StandaloneWindows64,
                    extraScriptingDefines = new[] { "HONK_DEMO" }
                });
            }
            finally
            {
                PlayerSettings.productName = name;
                PlayerSettings.insecureHttpOption = http;
                AssetDatabase.SaveAssets();
            }
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        [MenuItem("Outbreak Lot/6. Gerar versão para navegador")]
        public static void BuildWeb()
        {
            Configure();
            PlayerSettings.WebGL.template = "PROJECT:Honk";
            PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed;
            // Sem a passada extra de profundidade das sombras: cada objeto é desenhado duas vezes, não três.
            foreach (UnityEngine.Rendering.GraphicsTier tier in Enum.GetValues(typeof(UnityEngine.Rendering.GraphicsTier)))
            {
                var t = UnityEditor.Rendering.EditorGraphicsSettings.GetTierSettings(BuildTargetGroup.WebGL, tier);
                t.cascadedShadowMaps = false;
                t.hdr = false;
                UnityEditor.Rendering.EditorGraphicsSettings.SetTierSettings(BuildTargetGroup.WebGL, tier, t);
            }
            // A tela de abertura do Unity é opcional desde a versão 6; sem ela o jogo aparece antes.
            PlayerSettings.SplashScreen.show = PlayerSettings.SplashScreen.showUnityLogo = false;
            // O próprio jogo descompacta: funciona em qualquer hospedagem, sem configurar o servidor.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            // Formato de textura dos celulares; no computador o Unity converte ao abrir.
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Web",
                target = BuildTarget.WebGL
            });
            Debug.Log($"Outbreak Lot: build {report.summary.result} para navegador");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        static void Build(BuildTarget target, string path, bool bundle)
        {
            Configure();
            bool hasAdMob = AppDomain.CurrentDomain.GetAssemblies()
                .Any(a => a.GetType("GoogleMobileAds.Api.MobileAds") != null);
            if (!hasAdMob && !Application.isBatchMode && !EditorUtility.DisplayDialog("Sem AdMob",
                    "O plugin de anúncios não está instalado. O build terá o anúncio SIMULADO e não serve para publicar.",
                    "Gerar mesmo assim", "Cancelar"))
                return;

            if (target == BuildTarget.Android) EditorUserBuildSettings.buildAppBundle = bundle;
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target
            });
            Debug.Log($"Outbreak Lot: build {report.summary.result} em {path}");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
