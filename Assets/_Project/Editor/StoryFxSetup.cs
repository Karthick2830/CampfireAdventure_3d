using System.IO;
using UnityEditor;
using UnityEngine;
using CampfireAdventure.Story;

/// <summary>Creates the small particle materials and puts the StoryFx (sounds + particles) on the story character.</summary>
public static class StoryFxSetup
{
    const string TexPath = "Assets/_Project/Art/Textures/T_Fx_SoftDot.png";
    const string PuffPath = "Assets/_Project/Art/Materials/Fx/M_Fx_Puff.mat", SparkPath = "Assets/_Project/Art/Materials/Fx/M_Fx_Spark.mat";

    [MenuItem("Campfire/Story/Add effects and sounds")]
    public static string Apply()
    {
        // (the particle materials from the first version are gone: only sounds remain)
        foreach (var path in new[] { PuffPath, SparkPath, TexPath }) if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        var stage = Object.FindFirstObjectByType<StoryStage>(FindObjectsInactive.Include);
        var root = stage.Character.gameObject;
        var fx = root.GetComponent<StoryFx>() ?? root.AddComponent<StoryFx>();
        var so = new SerializedObject(fx);
        var brady = stage.Character.Find("Brady");
        if (brady != null) so.FindProperty("animator").objectReferenceValue = brady.GetComponent<Animator>();
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(fx); AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return "Effects and sounds added to " + root.name;
    }
}
