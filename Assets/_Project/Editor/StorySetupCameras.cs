using CampfireAdventure.Story;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Adds the third-person camera and the camera menu to the story, once (safe to run again).</summary>
public static class StorySetupCameras
{
    public static string Apply()
    {
        var stage = Object.FindFirstObjectByType<StoryStage>(FindObjectsInactive.Include);
        if (stage == null) return "No StoryStage in the scene.";
        var so = new SerializedObject(stage);
        var viewCamera = (Camera)so.FindProperty("viewCamera").objectReferenceValue;
        var character = stage.Character;

        var existing = so.FindProperty("thirdCamera").objectReferenceValue as Camera;
        if (existing == null)
        {
            var go = new GameObject("Cam_ThirdPerson");
            go.transform.SetParent(viewCamera.transform.parent, false);
            var cam = go.AddComponent<Camera>();
            UnityEditorInternal.ComponentUtility.CopyComponent(viewCamera);
            UnityEditorInternal.ComponentUtility.PasteComponentValues(cam);
            cam.orthographic = false; cam.fieldOfView = 55f;
            if (viewCamera.TryGetComponent<UniversalAdditionalCameraData>(out _))
            {
                var data = go.GetComponent<UniversalAdditionalCameraData>() ?? go.AddComponent<UniversalAdditionalCameraData>();
                var source = viewCamera.GetComponent<UniversalAdditionalCameraData>();
                UnityEditorInternal.ComponentUtility.CopyComponent(source);
                UnityEditorInternal.ComponentUtility.PasteComponentValues(data);
            }
            var rig = go.AddComponent<ThirdPersonRig>();
            var rigSo = new SerializedObject(rig);
            rigSo.FindProperty("body").objectReferenceValue = character;
            rigSo.ApplyModifiedPropertiesWithoutUndo();
            go.SetActive(false);
            so.FindProperty("thirdCamera").objectReferenceValue = cam;
            so.FindProperty("third").objectReferenceValue = rig;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // third-person framing: slightly higher and further back than the first version
        var rigRef = so.FindProperty("third").objectReferenceValue as ThirdPersonRig;
        if (rigRef != null)
        {
            var r = new SerializedObject(rigRef);
            r.FindProperty("distance").floatValue = 3.6f; r.FindProperty("height").floatValue = 2.6f; r.FindProperty("shoulder").floatValue = 0.2f;
            r.ApplyModifiedPropertiesWithoutUndo();
        }

        // the feet follow the real movement of the character (walking, direct steps and turning)
        var driver = stage.Character.GetComponent<CampfireAdventure.Player.PlayerAnimationDriver>();
        if (driver != null)
        {
            var d = new SerializedObject(driver);
            d.FindProperty("matchStrideToMovement").boolValue = true;
            d.ApplyModifiedPropertiesWithoutUndo();
        }

        if (stage.GetComponent<StoryCameraMenu>() == null)
        {
            var menu = stage.gameObject.AddComponent<StoryCameraMenu>();
            var menuSo = new SerializedObject(menu);
            menuSo.FindProperty("stage").objectReferenceValue = stage;
            menuSo.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(stage);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(stage.gameObject.scene);
        return "Cameras ready (isometric, first person, third person).";
    }

}
