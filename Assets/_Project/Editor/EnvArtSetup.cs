#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Environment art replacement (Phase 2): creates URP materials + prefab variants in _Project.
// Source packs are never modified; variants reference the pack prefabs and only override materials.
public static class EnvArtSetup
{
    public const string MatDir = "Assets/_Project/Art/Materials/Environment";
    public const string PrefabDir = "Assets/_Project/Prefabs/Environment";
    const string Occa = "Assets/OccaSoftware/Low Poly Fantasy Village/Prefabs/";
    const string Panda = "Assets/Pandazole_Ultimate_Pack/Pandazole Nature Environment Pack/Prefabs/";

    static Material MakeMat(string name, Texture tex)
    {
        Directory.CreateDirectory(MatDir);
        string p = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0f); m.SetFloat("_Metallic", 0f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static string Variant(string srcPath, string newName, Material mat)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
        if (src == null) return "MISSING " + srcPath + "; ";
        Directory.CreateDirectory(PrefabDir);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = mat; r.sharedMaterials = mats;
        }
        PrefabUtility.SaveAsPrefabAsset(inst, PrefabDir + "/" + newName + ".prefab");
        Object.DestroyImmediate(inst);
        return "";
    }

    [MenuItem("Tools/Environment Art/Create Materials And Variants")]
    public static string CreateAll()
    {
        var gradient = AssetDatabase.LoadAssetAtPath<Texture>("Assets/OccaSoftware/Low Poly Fantasy Village/Textures/Gradient.png");
        var panda = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Pandazole_Ultimate_Pack/Pandazole Nature Environment Pack/Textures/PandaMat.png");
        var mOcca = MakeMat("M_Env_Occa_Palette", gradient);
        var mPanda = MakeMat("M_Env_Panda_URP", panda);
        string err = "";
        for (int i = 1; i <= 8; i++) err += Variant(Occa + "Tree_" + i + ".prefab", "Env_Tree_" + i, mOcca);
        for (int i = 1; i <= 5; i++) err += Variant(Occa + "Pine Tree_" + i + ".prefab", "Env_Pine_" + i, mOcca);
        for (int i = 1; i <= 4; i++) err += Variant(Occa + "Rock_" + i + ".prefab", "Env_Rock_Occa_" + i, mOcca);
        for (int i = 1; i <= 8; i++) err += Variant(Panda + "Bush_" + i.ToString("00") + ".prefab", "Env_Bush_" + i, mPanda);
        for (int i = 1; i <= 6; i++) err += Variant(Panda + "HardRock_" + i.ToString("00") + ".prefab", "Env_Rock_Hard_" + i, mPanda);
        for (int i = 1; i <= 6; i++) err += Variant(Panda + "SoftRock_" + i.ToString("00") + ".prefab", "Env_Rock_Soft_" + i, mPanda);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return "variants=" + Directory.GetFiles(PrefabDir, "Env_*.prefab").Length + " " + err;
    }

    [MenuItem("Tools/Environment Art/Create SimpleNature Lit Variants")]
    public static string CreateSimpleNatureLit()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GetAssetPath(AssetDatabase.LoadAssetAtPath<Material>("Assets/SimpleNaturePack/Materials/SimpleNaturePack_Texture_01.mat").GetTexture("_BaseMap") ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/SimpleNaturePack/Materials/SimpleNaturePack_Texture_01.mat").GetTexture("_MainTex")));
        var m = MakeMat("M_Env_SimpleNature_Lit", tex);
        string err = "";
        for (int i = 1; i <= 5; i++) err += Variant("Assets/SimpleNaturePack/Prefabs/Tree_0" + i + ".prefab", "Env_SN_Tree_" + i, m);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return "SN variants done " + err;
    }
}
#endif
