#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Light-green ground and Gameplay.unity-style trails (colours taken from that scene's materials). Materials only +
// hides the orange leaf-litter cards, so it is easy to revert.
public static class EnvArtGameplayGround
{
    const string MatDir = "Assets/_Project/Art/Materials/Greybox/";

    static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }

    [MenuItem("Tools/Environment Art/Gameplay Style Ground And Paths")]
    public static string Apply()
    {
        var ground = Shader.Find("EnvArt/GroundToon"); var path = Shader.Find("EnvArt/PathToon");
        if (ground == null || path == null) return "shader not found";

        // Gameplay.unity greens (M_Env_GrassPatchC/A/B) lifted towards a lighter green
        var baseG = Hex("5C9E55"); var darkG = Hex("539149"); var lightG = Hex("69AD5C");
        int g = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Art/Materials/Greybox" }))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)); string n = m.name;
            bool isGround = (n.StartsWith("GB_Ch") && (n.Contains("Forest") || n.Contains("Farmland") || n.Contains("Residential"))) || n == "GB_InnerForest" || n == "GB_Grass"
                            || n == "GB_Hill" || n == "GB_HillDark" || n.StartsWith("GB_Clearing_Ch") || n.StartsWith("GB_Transition_");
            if (!isGround) continue;
            // gentle per-zone shading so chapters still read, but all light green
            float v = 1.0f;
            if (n.Contains("Dense") || n == "GB_InnerForest" || n == "GB_Transition_Ch3_Inner" || n == "GB_Transition_Ch1_Inner") v = 0.90f;
            else if (n.Contains("Farmland") || n.Contains("Residential") || n.StartsWith("GB_Transition_Ch2_Ch3")) v = 1.05f;
            if (n.StartsWith("GB_Clearing")) v = 1.10f;
            if (n == "GB_HillDark") v = 0.84f;
            m.shader = ground;
            m.SetColor("_BaseColor", baseG * v); m.SetColor("_PatchA", darkG * v); m.SetColor("_PatchB", lightG * v);
            m.SetFloat("_PatchScale", n.StartsWith("GB_Clearing") ? 0.22f : 0.16f); m.SetFloat("_Grain", 0.045f);
            EditorUtility.SetDirty(m); g++;
        }

        int p = 0;
        foreach (var n in new[] { "GB_Path_Dirt", "GB_Path_Dirt_Joint", "GB_Road", "GB_Road_Joint" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat"); if (m == null) continue;
            m.shader = path; bool road = n.StartsWith("GB_Road");
            m.SetColor("_BaseColor", Hex(road ? "A88A60" : "9E8057")); m.SetColor("_LightColor", Hex("B08F63")); m.SetColor("_DarkColor", Hex("8A6A46"));
            m.SetColor("_RutColor", Hex("75593B")); m.SetColor("_FootColor", Hex("856645"));
            m.SetColor("_BlobA", darkG); m.SetColor("_BlobB", Hex("467D40"));
            m.SetFloat("_RutAmount", road ? 1f : 0.85f); m.SetFloat("_FootAmount", road ? 0.5f : 1f); m.SetFloat("_EdgeSize", 1f);
            m.SetFloat("_EdgeMode", n.EndsWith("_Joint") ? 1f : 0f);
            EditorUtility.SetDirty(m); p++;
        }
        AssetDatabase.SaveAssets();

        // orange leaf-litter cards fight the light-green look: hide them (kept in the hierarchy)
        var floor = GameObject.Find("Environment/Vegetation/ForestFloor");
        if (floor) floor.SetActive(false);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "groundMats=" + g + " pathMats=" + p + " leafLitterHidden=" + (floor != null);
    }
}
#endif
