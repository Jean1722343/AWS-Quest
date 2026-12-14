using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Menú "AWS Quest" del editor: prepara el proyecto y compila para Android o para la web.</summary>
public static class AwsQuestSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("AWS Quest/1. Preparar proyecto (escena + Android)")]
    public static void Setup()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // El juego crea todo por código. Estas figuras desactivadas solo sirven para que
        // la compilación incluya los materiales y colisionadores que se usan en tiempo de ejecución.
        var keepers = new GameObject("IncluirEnBuild");
        var types = new[] { PrimitiveType.Cube, PrimitiveType.Sphere, PrimitiveType.Capsule, PrimitiveType.Cylinder, PrimitiveType.Plane };
        foreach (var type in types)
            GameObject.CreatePrimitive(type).transform.SetParent(keepers.transform, false);
        keepers.SetActive(false);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.companyName = "AWSQuest";
        PlayerSettings.productName = "AWS Quest";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.awsquest.dino");

        AssetDatabase.SaveAssets();
        Debug.Log("AWS Quest: proyecto preparado.");
        if (Application.isBatchMode) return;

        EditorUtility.DisplayDialog("AWS Quest",
            "Proyecto listo.\n\n• Pulsa Play para probar (flechas o WASD, o arrastra el joystick con el ratón).\n" +
            "• Para el celular: File > Build Profiles (o Build Settings) > Android > Switch Platform > Build And Run.",
            "Entendido");
    }

    [MenuItem("AWS Quest/2. Compilar APK para Android")]
    public static void BuildAndroid()
    {
        UseInstalledJdk();
        // IL2CPP + ARM64: obligatorio para la mayoría de celulares actuales.
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.awsquest.cody");
        PlayerSettings.productName = "AWS Quest";
        PlayerSettings.bundleVersion = "2.0";
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon.png");
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        SetAndroidIcons(icon);
        // Rendimiento en móvil: animación de personajes en la GPU y renderizado en varios hilos
        PlayerSettings.gpuSkinning = true;
        PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android, true);
        Build(BuildTarget.Android, "Builds/AwsQuest.apk");
    }

    /// <summary>
    /// Si el módulo OpenJDK de Unity no está instalado, usa un JDK del sistema (17 o superior).
    /// </summary>
    static void UseInstalledJdk()
    {
        string bundled = System.IO.Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer/OpenJDK");
        if (System.IO.Directory.Exists(bundled)) return;
        // JDK oficial de Unity descomprimido en la carpeta del usuario (no requiere permisos de administrador)
        string jdk = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), "UnityJDK", "OpenJDK");
        if (!System.IO.Directory.Exists(jdk)) jdk = System.Environment.GetEnvironmentVariable("JAVA_HOME");
        if (string.IsNullOrEmpty(jdk) || !System.IO.Directory.Exists(jdk))
            foreach (var root in new[] { @"C:\Program Files\Eclipse Adoptium", @"C:\Program Files\Java", @"C:\Program Files\Microsoft" })
                if (System.IO.Directory.Exists(root))
                    foreach (var d in System.IO.Directory.GetDirectories(root, "jdk-*"))
                        if (d.Contains("jdk-17") || d.Contains("jdk-21")) jdk = d;
        if (string.IsNullOrEmpty(jdk)) return;
        var type = System.Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions");
        var prop = type != null ? type.GetProperty("jdkRootPath") : null;
        if (prop != null) prop.SetValue(null, jdk);
        EditorPrefs.SetString("JdkPath", jdk);
        EditorPrefs.SetBool("JdkUseEmbedded", false);
        Debug.Log("AWS Quest: usando el JDK " + jdk);
    }

    /// <summary>Versión web: backend/deploy.py la sube a S3 y la sirve con CloudFront.</summary>
    [MenuItem("AWS Quest/3. Compilar versión web (WebGL)")]
    public static void BuildWebGL()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.nameFilesAsHashes = true;
        PlayerSettings.WebGL.template = "PROJECT:AwsQuest";
        Build(BuildTarget.WebGL, "Builds/WebGL");
    }

    static void Build(BuildTarget target, string output)
    {
        if (!System.IO.File.Exists(ScenePath)) Setup();
        System.IO.Directory.CreateDirectory("Builds");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = target,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        Debug.Log("AWS Quest: compilación " + target + " " + summary.result + " (" + summary.totalErrors + " errores) en " + summary.outputPath);
        if (Application.isBatchMode)
            EditorApplication.Exit(summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        else if (summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorUtility.RevealInFinder(summary.outputPath);
    }

    [MenuItem("AWS Quest/4. Borrar progreso guardado")]
    public static void ClearProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("AWS Quest: progreso borrado.");
    }

    /// <summary>Ícono de Cody en el lanzador de Android: adaptativo (fondo + Cody), redondo y clásico.</summary>
    static void SetAndroidIcons(Texture2D icon)
    {
        if (icon == null) return;
        var bg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon_bg.png");
        var fg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon_fg.png");
        var target = NamedBuildTarget.Android;
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
        {
            var icons = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (var pi in icons)
            {
                // Adaptativo: fondo + Cody (+ capa monocroma si la plataforma la pide); el resto, el ícono completo
                if (pi.maxLayerCount >= 2 && bg != null && fg != null)
                {
                    var layers = new Texture2D[Mathf.Clamp(Mathf.Max(2, pi.minLayerCount), 2, pi.maxLayerCount)];
                    layers[0] = bg;
                    for (int k = 1; k < layers.Length; k++) layers[k] = fg;
                    pi.SetTextures(layers);
                }
                else pi.SetTexture(icon);
            }
            PlayerSettings.SetPlatformIcons(target, kind, icons);
        }
    }
}
