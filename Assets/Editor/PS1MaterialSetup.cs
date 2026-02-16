using UnityEngine;
using UnityEditor;
using System.IO;

public class PS1MaterialSetup : MonoBehaviour
{
    [MenuItem("ThePale/Setup PS1 Materials")]
    static void SetupPS1Materials()
    {
        // Create Materials folder if needed
        string materialsPath = "Assets/Materials";
        if (!AssetDatabase.IsValidFolder(materialsPath))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        // Create base PS1 material using URP Lit
        Material baseMaterial = CreatePS1Material("PS1_Base", new Color(0.6f, 0.55f, 0.5f, 1f));
        Material stoneMaterial = CreatePS1Material("PS1_Stone", new Color(0.5f, 0.45f, 0.4f, 1f));
        Material woodMaterial = CreatePS1Material("PS1_Wood", new Color(0.55f, 0.4f, 0.3f, 1f));
        Material metalMaterial = CreatePS1Material("PS1_Metal", new Color(0.4f, 0.42f, 0.45f, 1f));
        Material organicMaterial = CreatePS1Material("PS1_Organic", new Color(0.4f, 0.5f, 0.35f, 1f));
        Material fleshMaterial = CreatePS1Material("PS1_Flesh", new Color(0.65f, 0.5f, 0.45f, 1f));
        
        Debug.Log("PS1 Materials created in Assets/Materials/");
        AssetDatabase.Refresh();
    }

    static Material CreatePS1Material(string name, Color baseColor)
    {
        string materialPath = $"Assets/Materials/{name}.mat";
        
        // Check if material already exists
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (existing != null)
        {
            // Update existing material
            SetupPS1MaterialProperties(existing, baseColor);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        // Find URP Lit shader
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            Debug.LogError("Could not find URP Lit shader!");
            return null;
        }

        Material mat = new Material(litShader);
        mat.name = name;
        SetupPS1MaterialProperties(mat, baseColor);
        
        AssetDatabase.CreateAsset(mat, materialPath);
        return mat;
    }

    static void SetupPS1MaterialProperties(Material mat, Color baseColor)
    {
        // Base color
        mat.SetColor("_BaseColor", baseColor);
        
        // PS1 style: no smoothness, low specular
        mat.SetFloat("_Smoothness", 0f);
        mat.SetFloat("_Metallic", 0f);
        
        // Enable shadows
        mat.SetFloat("_ReceiveShadows", 1f);
    }

    [MenuItem("ThePale/Apply Materials to Models")]
    static void ApplyMaterialsToModels()
    {
        // Load materials
        Material stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PS1_Stone.mat");
        Material organicMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PS1_Organic.mat");
        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PS1_Wood.mat");
        Material metalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PS1_Metal.mat");
        Material fleshMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PS1_Flesh.mat");
        Material baseMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PS1_Base.mat");

        if (stoneMat == null)
        {
            Debug.LogError("Run 'Setup PS1 Materials' first!");
            return;
        }

        string modelsPath = "Assets/Models/ThePale";
        string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { modelsPath });
        
        int updated = 0;
        foreach (string guid in fbxGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;

            // Determine material based on folder/name
            Material assignMat = baseMat;
            string lowerPath = path.ToLower();
            
            if (lowerPath.Contains("/architecture/") || lowerPath.Contains("wall") || lowerPath.Contains("floor") || lowerPath.Contains("column"))
                assignMat = stoneMat;
            else if (lowerPath.Contains("/nature/") || lowerPath.Contains("mushroom") || lowerPath.Contains("fungal") || lowerPath.Contains("organic"))
                assignMat = organicMat;
            else if (lowerPath.Contains("/furniture/") || lowerPath.Contains("chest") || lowerPath.Contains("table") || lowerPath.Contains("shelf"))
                assignMat = woodMat;
            else if (lowerPath.Contains("/weapons/") || lowerPath.Contains("sword") || lowerPath.Contains("axe") || lowerPath.Contains("/lighting/"))
                assignMat = metalMat;
            else if (lowerPath.Contains("/characters/") || lowerPath.Contains("enemy") || lowerPath.Contains("corpse"))
                assignMat = fleshMat;

            // Set import settings for PS1 look
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            
            updated++;
        }

        Debug.Log($"Updated {updated} model import settings");
        AssetDatabase.Refresh();
    }
}
