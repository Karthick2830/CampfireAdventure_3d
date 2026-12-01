#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Direction signs used to flip the whole picture on one face to turn the arrow, which mirrored the lettering. This gives
// such faces their own "_Back" texture (arrow reversed, text normal) on an ordinary quad. Safe to run any number of times.
public static class EnvArtSigns
{
    [MenuItem("Tools/Environment Art/Fix Mirrored Sign Faces")]
    public static string Fix()
    {
        var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx"); int n = 0;
        foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!f.sharedMesh || f.sharedMesh.name != "Story_MirroredQuad") continue;
            var r = f.GetComponent<MeshRenderer>(); var front = r.sharedMaterial; if (!front || !front.mainTexture) continue;
            string tex = "Assets/_Project/Art/Textures/Story/" + front.mainTexture.name + "_Back.png";
            var back = AssetDatabase.LoadAssetAtPath<Texture2D>(tex); if (!back) { Debug.LogWarning("No back texture " + tex); continue; }
            string path = "Assets/_Project/Art/Materials/Environment/" + front.name + "_Back.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(front); AssetDatabase.CreateAsset(m, path); }
            m.CopyPropertiesFromMaterial(front); m.SetTexture("_BaseMap", back); EditorUtility.SetDirty(m);
            f.sharedMesh = quad; r.sharedMaterial = m; EditorUtility.SetDirty(f); EditorUtility.SetDirty(r); n++;
        }
        if (n > 0) { AssetDatabase.SaveAssets(); var s = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); }
        return "sign faces fixed=" + n;
    }
}
#endif
