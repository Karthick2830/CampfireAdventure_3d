#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// TEMPORARY editor-only tool (Stages 6-7): lighting, review cameras and scene verification.
public static partial class GreyboxBuilder
{
    static void SetupLightingAndCameras(Transform lighting, Transform cameraG)
    {
        var sun = new GameObject("Sun_Directional_Warm");
        sun.transform.SetParent(lighting, false);
        sun.transform.rotation = Quaternion.Euler(46, -38, 0);
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional; l.color = new Color(1f, 0.92f, 0.76f); l.intensity = 1.25f; l.shadows = LightShadows.Soft;
        RenderSettings.sun = l;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.76f, 0.95f);
        RenderSettings.ambientEquatorColor = new Color(0.66f, 0.68f, 0.56f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.38f, 0.28f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 500f; RenderSettings.fogEndDistance = 1400f;
        RenderSettings.fogColor = new Color(0.78f, 0.87f, 0.95f);

        MakeCam(cameraG, "Cam_Overview", new Vector3(0, 330, -330), 48f, 0f, true);
        MakeCam(cameraG, "Cam_Overview_FromEast", new Vector3(380, 300, 0), 48f, -90f, false);
        MakeCam(cameraG, "Cam_Overview_FromNorth", new Vector3(0, 300, 380), 48f, 180f, false);
        MakeCam(cameraG, "Cam_Overview_FromWest", new Vector3(-380, 300, 0), 48f, 90f, false);
        MakeCam(cameraG, "Cam_Ch1_Campsite", new Vector3(-150, 110, -200), 45f, 0f, false);
        MakeCam(cameraG, "Cam_Ch2_HiddenForest", new Vector3(-10, 110, 40), 45f, 0f, false);
        MakeCam(cameraG, "Cam_Ch3_VillageTrail", new Vector3(100, 110, -85), 45f, 0f, false);
        MakeCam(cameraG, "Cam_Ch4_AlmostHome", new Vector3(20, 110, -250), 45f, 0f, false);

        var top = new GameObject("Cam_Map_TopDown");
        top.transform.SetParent(cameraG, false);
        top.transform.position = new Vector3(0, 600, 0); top.transform.rotation = Quaternion.Euler(90, 0, 0);
        var tc = top.AddComponent<Camera>();
        tc.orthographic = true; tc.orthographicSize = 235f; tc.farClipPlane = 1500f;
        tc.clearFlags = CameraClearFlags.SolidColor; tc.backgroundColor = new Color(0.62f, 0.80f, 0.95f);
        top.SetActive(false);

        // reuse the project's existing isometric follow camera for in-game style views
        foreach (var t in new[] { ("Cam_Iso_Day01", "PlayerSpawn_Day01"), ("Cam_Iso_Day20", "WP_Day_20_FinallyHome") })
        {
            var go = new GameObject(t.Item1);
            go.transform.SetParent(cameraG, false);
            go.SetActive(false);
            go.AddComponent<Camera>();
            var iso = go.AddComponent<CampfireAdventure.CameraSystem.IsometricCameraController>();
            var target = GameObject.Find(t.Item2);
            var so = new UnityEditor.SerializedObject(iso);
            so.FindProperty("target").objectReferenceValue = target ? target.transform : null;
            so.FindProperty("orthographicSize").floatValue = 22f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // Reads the built scene back and reports connectivity, scale and primitive-only compliance.
    static string VerifyScene()
    {
        var sb = new System.Text.StringBuilder();
        // 1. path legs: each leg's ends must sit at its two day centres
        var pathsRoot = GameObject.Find("Environment/Ground/Paths");
        int legs = 0, bad = 0;
        if (pathsRoot)
            foreach (Transform leg in pathsRoot.transform)
            {
                if (!leg.name.StartsWith("Path_D")) continue;
                int a = int.Parse(leg.name.Substring(6, 2)), b = int.Parse(leg.name.Substring(13, 2));
                Transform first = null, last = null;
                foreach (Transform seg in leg) { if (!seg.name.StartsWith("Seg_")) continue; if (first == null) first = seg; last = seg; }
                if (first == null) { sb.Append(leg.name + " has no segments; "); bad++; continue; }
                Vector3 p0 = first.position - first.forward * first.localScale.z * 0.5f;
                Vector3 p1 = last.position + last.forward * last.localScale.z * 0.5f;
                float d0 = Vector2.Distance(new Vector2(p0.x, p0.z), new Vector2(Days[a - 1].x, Days[a - 1].z));
                float d1 = Vector2.Distance(new Vector2(p1.x, p1.z), new Vector2(Days[b - 1].x, Days[b - 1].z));
                if (d0 > 12f || d1 > 12f) { sb.Append(leg.name + " end gap " + d0.ToString("0.0") + "/" + d1.ToString("0.0") + "; "); bad++; }
                legs++;
            }
        sb.Append("pathLegs=" + legs + " (bridge gap at D3 is intentional) badLegs=" + bad + "; ");
        // 2. day spacing and structure counts
        float minD = 9999, maxD = 0;
        for (int i = 0; i < 19; i++)
        {
            float d = Vector2.Distance(new Vector2(Days[i].x, Days[i].z), new Vector2(Days[i + 1].x, Days[i + 1].z));
            minD = Mathf.Min(minD, d); maxD = Mathf.Max(maxD, d);
        }
        sb.Append("daySpacing=" + minD.ToString("0") + "-" + maxD.ToString("0") + "m; ");
        int thin = 0;
        for (int i = 0; i < 20; i++)
        {
            var g = GameObject.Find(Days[i].group);
            if (!g || g.GetComponentsInChildren<Renderer>().Length < 20) thin++;
        }
        sb.Append("daysWithTooFewObjects=" + thin + "; ");
        // 3. primitive-only check
        var allowed = new HashSet<string> { "Cube", "Sphere", "Cylinder", "Capsule", "Plane", "Quad" };
        var other = new HashSet<string>(); int meshes = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            meshes++;
            string n = mf.sharedMesh ? mf.sharedMesh.name : "null";
            if (!allowed.Contains(n) && mf.GetComponent<TextMesh>() == null) other.Add(n);
        }
        sb.Append("meshObjects=" + meshes + " nonPrimitiveMeshes=[" + string.Join(",", other) + "]; ");
        int missingMat = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.sharedMaterial == null) missingMat++;
        sb.Append("missingMaterials=" + missingMat + "; ");
        sb.Append("scriptsInScene=" + CountScripts() + "; ");
        return sb.ToString();
    }

    static int CountScripts()
    {
        int n = 0;
        foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) n++;
        return n;
    }
}
#endif
#if UNITY_EDITOR
public static partial class GreyboxBuilder
{
    // Renders ONE review camera by name (gentler than Capture(), which renders all of them in one call).
    public static string CaptureCam(string camName, string suffix, int w, int h)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Screenshots/Greybox");
        System.IO.Directory.CreateDirectory(dir);
        Camera c = null;
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (cam.name == camName) c = cam;
        if (c == null) return "no camera " + camName;
        bool was = c.gameObject.activeSelf; c.gameObject.SetActive(true);
        var rt = new RenderTexture(w, h, 24); c.targetTexture = rt; c.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        string file = System.IO.Path.Combine(dir, camName + suffix + ".png");
        System.IO.File.WriteAllBytes(file, tex.EncodeToPNG());
        c.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        c.gameObject.SetActive(was);
        return file;
    }
}
#endif
