using UnityEditor;

/// <summary>Importa los monstruos animados (Quaternius, CC0) con animaciones "Legacy" para reproducirlas sin controlador.</summary>
public class MonsterImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("Resources/Monsters/")) return;
        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.importAnimation = true;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.Contains("Resources/Monsters/")) return;
        var importer = (ModelImporter)assetImporter;
        var clips = importer.defaultClipAnimations;
        foreach (var c in clips)
        {
            string n = c.name.ToLowerInvariant();
            c.loopTime = !(n.Contains("death") || n.Contains("attack") || n.Contains("hit"));
            c.wrapMode = c.loopTime ? UnityEngine.WrapMode.Loop : UnityEngine.WrapMode.Once;
        }
        importer.clipAnimations = clips;
    }
}
