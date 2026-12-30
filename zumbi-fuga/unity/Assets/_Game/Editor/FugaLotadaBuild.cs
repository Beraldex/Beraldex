using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FugaLotada.EditorTools
{
    /// <summary>Menu "Fuga Lotada": configura o projeto para celular e gera os arquivos das lojas.</summary>
    public static class FugaLotadaBuild
    {
        // O identificador é PERMANENTE depois da primeira publicação.
        const string AppId = "com.beraldex.fugalotada";
        const string Company = "Beraldex";
        const string ScenePath = "Assets/_Game/Main.unity";

        [MenuItem("Fuga Lotada/1. Configurar projeto")]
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
            PlayerSettings.productName = "Fuga Lotada";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Icon/icone.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            AssetDatabase.SaveAssets();
            Debug.Log("Fuga Lotada: projeto configurado.");
        }

        [MenuItem("Fuga Lotada/2. Gerar APK de teste (Android)")]
        public static void BuildApk() => Build(BuildTarget.Android, "Builds/FugaLotada.apk", false);

        [MenuItem("Fuga Lotada/3. Gerar AAB para o Google Play")]
        public static void BuildBundle() => Build(BuildTarget.Android, "Builds/FugaLotada.aab", true);

        [MenuItem("Fuga Lotada/4. Gerar projeto Xcode (iPhone)")]
        public static void BuildIos() => Build(BuildTarget.iOS, "Builds/iOS", false);

        [MenuItem("Fuga Lotada/5. Gerar versão para Windows (teste no PC)")]
        public static void BuildWindows()
        {
            Configure();
            // Janela em pé, como um celular.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 506;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/FugaLotada.exe",
                target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"Fuga Lotada: build {report.summary.result} para Windows");
            // Na linha de comando, a falha precisa aparecer no código de saída.
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        static void Build(BuildTarget target, string path, bool bundle)
        {
            Configure();
            bool hasAdMob = AppDomain.CurrentDomain.GetAssemblies()
                .Any(a => a.GetType("GoogleMobileAds.Api.MobileAds") != null);
            if (!hasAdMob && !EditorUtility.DisplayDialog("Sem AdMob",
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
            Debug.Log($"Fuga Lotada: build {report.summary.result} em {path}");
        }
    }
}
