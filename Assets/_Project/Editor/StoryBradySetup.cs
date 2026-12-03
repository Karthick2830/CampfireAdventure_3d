using CampfireAdventure.Story;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Puts Brady (the imported character in Animations/Characters/Brady) on the story character in place of the first
/// model. The old model stays in the hierarchy, switched off, so nothing that points at it breaks. Safe to run again.
/// </summary>
public static class StoryBradySetup
{
    private const string MaterialPath = "Assets/_Project/Art/Materials/Characters/M_Brady.mat";
    private const float HeadOfFirstCharacter = 0.96f;   // metres, the old model's head height at scale 1.5
    public const float Height = 1.85f;                  // how tall Brady stands in this world (he is 1.81 m as imported)

    [MenuItem("Campfire/Story/Use Brady")]
    public static void Menu() => Debug.Log(Apply());

    public static string Apply()
    {
        var stage = Object.FindFirstObjectByType<StoryStage>(FindObjectsInactive.Include);
        if (stage == null) return "No StoryStage.";
        var root = stage.Character;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(StoryClipBuilder.BradyModel);
        if (model == null) return "Brady's model was not found.";

        var old = root.Find("Character");
        var brady = root.Find("Brady");
        if (brady == null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            go.name = "Brady";
            brady = go.transform;
        }
        brady.localPosition = Vector3.zero; brady.localRotation = Quaternion.identity;
        brady.localScale = Vector3.one * (Height / 1.81f);
        var animator = brady.GetComponent<Animator>();
        animator.applyRootMotion = false;
        var body = brady.GetComponentInChildren<SkinnedMeshRenderer>();
        body.sharedMaterial = BradyMaterial(body.sharedMaterial);
        body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; body.receiveShadows = true;
        body.updateWhenOffscreen = true;

        // the pack that goes on his back: a copy sits on his skeleton (the old one is part of the old model's prefab and cannot be moved)
        var chestBone = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest);
        var worn = FindDeep(chestBone, "Backpack_Worn");
        if (worn == null)
        {
            var carried = FindDeep(root, "Carried");
            var original = carried != null ? FindDeep(carried, "Backpack") : null;
            if (original != null)
            {
                float k = (animator.GetBoneTransform(HumanBodyBones.Head).position.y - root.position.y) / HeadOfFirstCharacter;
                Quaternion oldRot = old != null ? old.rotation : root.rotation; Vector3 oldPos = old != null ? old.position : root.position;
                Vector3 relPos = Quaternion.Inverse(oldRot) * (original.position - oldPos);
                Quaternion relRot = Quaternion.Inverse(oldRot) * original.rotation;
                var copy = Object.Instantiate(original.gameObject, chestBone);
                copy.name = "Backpack_Worn";
                copy.transform.rotation = brady.rotation * relRot;
                copy.transform.position = root.position + brady.rotation * (relPos * k);
                copy.transform.position += Vector3.up * 0.1f;   // up on the back, not down at the hips
                copy.transform.localScale = original.lossyScale * k * (chestBone.lossyScale.x > 0f ? 1f / chestBone.lossyScale.x : 1f);
                copy.SetActive(false);
                worn = copy.transform;
            }
        }
        if (worn != null)
        {
            var stageSo = new SerializedObject(stage); stageSo.FindProperty("carriedBackpack").objectReferenceValue = worn.gameObject; stageSo.ApplyModifiedPropertiesWithoutUndo();
        }
        if (old != null) old.gameObject.SetActive(false);

        var player = brady.GetComponent<StoryClipPlayer>() ?? brady.gameObject.AddComponent<StoryClipPlayer>();
        var so = new SerializedObject(player); so.FindProperty("animator").objectReferenceValue = animator; so.FindProperty("blend").floatValue = 0.2f; so.ApplyModifiedPropertiesWithoutUndo();

        var driver = root.GetComponent<CampfireAdventure.Player.PlayerAnimationDriver>();
        if (driver != null) { var d = new SerializedObject(driver); d.FindProperty("animator").objectReferenceValue = animator; d.ApplyModifiedPropertiesWithoutUndo(); }

        EditorUtility.SetDirty(root.gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        return "Brady is on the story character (" + Height.ToString("F2") + " m tall).";
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }

    // a URP Lit material with Brady's diffuse picture
    private static Material BradyMaterial(Material imported)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Materials/Characters")) AssetDatabase.CreateFolder("Assets/_Project/Art/Materials", "Characters");
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Brady" };
        Texture tex = imported != null ? imported.mainTexture : null;
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Smoothness", 0.15f); m.SetFloat("_Metallic", 0f);
        AssetDatabase.CreateAsset(m, MaterialPath);
        return m;
    }
}

