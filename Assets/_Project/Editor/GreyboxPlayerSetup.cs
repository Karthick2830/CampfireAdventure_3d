#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TEMPORARY editor-only helper: makes the greybox walkable and adds a capsule test player + follow camera.
public static class GreyboxPlayerSetup
{
    [MenuItem("Tools/Greybox/Setup Test Player")]
    public static string Setup()
    {
        int removed = 0, meshified = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            var go = mf.gameObject; string n = go.name; var mesh = mf.sharedMesh; if (mesh == null) continue;
            var sc = go.transform.lossyScale;
            // decorative / flat pieces must not block: ground decals, path joints, puddles, clearing discs
            if (n.StartsWith("Joint_") || n.StartsWith("Bend_") || n.StartsWith("PlayArea_") || n.StartsWith("Footprint_") || n.StartsWith("Puddle_"))
            {
                var c = go.GetComponent<Collider>(); if (c) { Object.DestroyImmediate(c); removed++; }
                continue;
            }
            if (mesh.name == "Sphere")
            {
                float mx = Mathf.Max(sc.x, Mathf.Max(sc.y, sc.z)), mn = Mathf.Max(0.001f, Mathf.Min(sc.x, Mathf.Min(sc.y, sc.z)));
                var sph = go.GetComponent<SphereCollider>();
                if (sph != null && mx / mn > 1.6f) { Object.DestroyImmediate(sph); go.AddComponent<MeshCollider>().sharedMesh = mesh; meshified++; }
            }
            else if (mesh.name == "Cylinder")
            {
                var cap = go.GetComponent<CapsuleCollider>();
                float radius = Mathf.Max(sc.x, sc.z) * 0.5f, halfH = sc.y;
                if (cap != null && radius > halfH * 0.8f) { Object.DestroyImmediate(cap); go.AddComponent<MeshCollider>().sharedMesh = mesh; meshified++; }
            }
        }

        // rebuild player + camera
        var nav = GameObject.Find("Navigation").transform;
        var old = GameObject.Find("GreyboxTestPlayer"); if (old) Object.DestroyImmediate(old);
        var oldCam = GameObject.Find("Cam_Iso_Player"); if (oldCam) Object.DestroyImmediate(oldCam);

        var spawn = GameObject.Find("PlayerSpawn_Day01").transform;
        var player = new GameObject("GreyboxTestPlayer");
        player.transform.SetParent(nav, false);
        player.transform.position = spawn.position + Vector3.up * 1.2f;
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.6f; cc.slopeLimit = 55f; cc.skinWidth = 0.05f;
        var orange = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Greybox/GB_Orange.mat");
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule); body.name = "Capsule_Visual";
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.SetParent(player.transform, false);
        body.transform.localPosition = new Vector3(0, 0.9f, 0); body.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
        body.GetComponent<Renderer>().sharedMaterial = orange;
        var nose = GameObject.CreatePrimitive(PrimitiveType.Cube); nose.name = "Facing_Marker";
        Object.DestroyImmediate(nose.GetComponent<Collider>());
        nose.transform.SetParent(player.transform, false);
        nose.transform.localPosition = new Vector3(0, 1.35f, 0.4f); nose.transform.localScale = new Vector3(0.3f, 0.2f, 0.3f);
        nose.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Greybox/GB_Black.mat");

        var wps = new List<Transform>();
        foreach (Transform t in GameObject.Find("Waypoints").transform) wps.Add(t);
        wps.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        var mover = player.AddComponent<CampfireAdventure.GreyboxTest.GreyboxPlayerTestMover>();
        var so = new SerializedObject(mover);
        var arr = so.FindProperty("dayWaypoints"); arr.arraySize = wps.Count;
        for (int i = 0; i < wps.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = wps[i];
        so.FindProperty("spawn").objectReferenceValue = spawn;
        so.ApplyModifiedPropertiesWithoutUndo();

        // follow camera = the project's existing isometric controller, made the scene's main camera
        var camParent = GameObject.Find("Camera").transform;
        var oldMain = GameObject.Find("Cam_Overview");
        if (oldMain) { oldMain.tag = "Untagged"; var al = oldMain.GetComponent<AudioListener>(); if (al) Object.DestroyImmediate(al); oldMain.SetActive(false); }
        var camGo = new GameObject("Cam_Iso_Player");
        camGo.transform.SetParent(camParent, false);
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.farClipPlane = 1500f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.80f, 0.95f);
        camGo.AddComponent<AudioListener>();
        var iso = camGo.AddComponent<CampfireAdventure.CameraSystem.IsometricCameraController>();
        var cso = new SerializedObject(iso);
        cso.FindProperty("target").objectReferenceValue = player.transform;
        cso.FindProperty("orthographicSize").floatValue = 16f;
        cso.FindProperty("distance").floatValue = 120f;
        cso.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "collidersRemoved=" + removed + " convertedToMesh=" + meshified + " waypoints=" + wps.Count;
    }
}
#endif
