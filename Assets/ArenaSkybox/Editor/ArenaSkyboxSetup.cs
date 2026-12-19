using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ArenaSkyboxSetup
{
    private const string TexturePath = "Assets/ArenaSkybox/ArenaPanorama.png";
    private const string MaterialPath = "Assets/ArenaSkybox/ArenaSkybox.mat";

    static ArenaSkyboxSetup()
    {
        EditorApplication.delayCall += RepairIfNeeded;
    }

    private static void RepairIfNeeded()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null) return;
        if (material.shader == null || material.shader.name == "Hidden/InternalErrorShader" ||
            material.shader.name == "Skybox/Show Arena Panorama")
            Apply();
    }

    [MenuItem("Show Arena/Configure arena skybox")]
    public static void Apply()
    {
        var importer = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
        if (importer != null && (importer.textureType != TextureImporterType.Default ||
            importer.textureShape != TextureImporterShape.Texture2D ||
            importer.wrapModeU != TextureWrapMode.Repeat || importer.wrapModeV != TextureWrapMode.Clamp))
        {
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        var shader = Shader.Find("Skybox/Panoramic");
        if (texture == null || material == null || shader == null)
        {
            Debug.LogError("Arena skybox could not find its texture, material or panoramic shader.");
            return;
        }

        material.shader = shader;
        material.SetTexture("_MainTex", texture);
        material.SetColor("_Tint", new Color(.5f, .5f, .5f, .5f));
        material.SetFloat("_Exposure", 1f);
        material.SetFloat("_Rotation", 0f);
        if (material.HasProperty("_Mapping")) material.SetFloat("_Mapping", 0f);
        if (material.HasProperty("_ImageType")) material.SetFloat("_ImageType", 0f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);

        // Keep any other unsaved edits in the open scene intact.
        var scene = SceneManager.GetActiveScene();
        if ((scene.name == "BobGameScene" || scene.name == "BobTitleScene") && RenderSettings.skybox != material)
        {
            RenderSettings.skybox = material;
            EditorSceneManager.MarkSceneDirty(scene);
            SceneView.RepaintAll();
        }
    }
}
