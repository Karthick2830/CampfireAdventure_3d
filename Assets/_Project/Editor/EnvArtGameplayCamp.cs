#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

// Copies the camp from Gameplay.unity (visuals only) onto the Day 1 location and lights its campfire with real particle fire.
// Gameplay.unity is opened additively and closed again without saving.
public static class EnvArtGameplayCamp
{
    const string GameplayPath = "Assets/_Project/Scenes/Gameplay/Gameplay.unity";
    const string TexPath = "Assets/_Project/Art/Textures/Environment/T_Fire_Soft.png";
    const string FireMatPath = "Assets/_Project/Art/VFX/M_VFX_FireFlames.mat";

    [MenuItem("Tools/Environment Art/Copy Gameplay Camp To Day 1")]
    public static string Build()
    {
        var grey = SceneManager.GetActiveScene();
        string backup = grey.path.Replace(".unity", "_PreGameplayCamp_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(grey.path, backup);
        var day = GameObject.Find("Day_01_PicnicEnds").transform;
        var wp = GameObject.Find("WP_Day_01_PicnicEnds"); var C = wp ? new Vector3(wp.transform.position.x, 0, wp.transform.position.z) : new Vector3(-150, 0, -160);
        var oldCopy = day.Find("Gameplay_Camp"); if (oldCopy) Object.DestroyImmediate(oldCopy.gameObject);
        var fireMat = FireMaterial();

        // ---- copy the camp (keeps prefab links) ----
        var gp = EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Additive);
        GameObject src = null;
        foreach (var r in gp.GetRootGameObjects()) if (r.name == "Environment") { var t = r.transform.Find("Campsite"); if (t) src = t.gameObject; }
        if (src == null) { EditorSceneManager.CloseScene(gp, true); return "Campsite not found in Gameplay scene"; }
        var copy = Object.Instantiate(src); copy.name = "Gameplay_Camp";
        SceneManager.MoveGameObjectToScene(copy, grey);
        // re-link prefab instances so the copy uses the same prefabs (and material overrides) as the original
        int relinked = Relink(src.transform, copy.transform);
        EditorSceneManager.CloseScene(gp, true);
        SceneManager.SetActiveScene(grey);
        copy.transform.SetParent(day, true);
        var camp = copy.transform;
        camp.position = new Vector3(C.x, 0f, C.z - 9f);       // trail leaves through the north gate

        // ---- remove what the new camp replaces; move the story objects just outside the fence ----
        foreach (var n in new[] { "Camp_Detail" }) { var t = day.Find(n); if (t) Object.DestroyImmediate(t.gameObject); }
        var kill = new List<GameObject>();
        foreach (Transform c in day) if (c.name.StartsWith("Env_Picnic_Table") || c.name.StartsWith("Env_Bench_") || c.name.StartsWith("Env_Campfire")) kill.Add(c.gameObject);
        foreach (var k in kill) Object.DestroyImmediate(k);
        MoveTo(day.Find("Broken_Vehicle"), C + new Vector3(16.5f, 0, -4f));
        MoveTo(day.Find("Picnic_Blanket"), C + new Vector3(-16f, 0, -3f));
        MoveTo(day.Find("Picnic_Basket_Interactable"), C + new Vector3(-16f, 0, -3f));
        // yellow greybox cubes and the day pole are hidden (objects stay for gameplay)
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name == "Picnic_Basket_Interactable" || t.name == "Vehicle_Interactable_Marker" || t.name.StartsWith("DayMarker_") || t.name == "DayLabel")
                foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;

        // ---- clear vegetation from the footprint ----
        int cleared = 0; var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.IsChildOf(camp)) continue;
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || t.GetComponentInChildren<Renderer>() == null) continue;
            if (!(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            float x = t.position.x - C.x, z = t.position.z - C.z; if (Mathf.Abs(x) > 24 || z > 8 || z < -30) continue;
            float m = (t.name.StartsWith("Env_GPTree") ? 3.5f : 0.8f);
            bool inCamp = Mathf.Abs(x) < 11.5f + m && z > -20.5f - m && z < 2.0f + m * 0.5f;
            bool atCar = new Vector2(x - 16.5f, z + 4f).magnitude < 3.8f + m, atBlanket = new Vector2(x + 16f, z + 3f).magnitude < 3.0f + m;
            if (inCamp || atCar || atBlanket) victims.Add(t.gameObject);
        }
        foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }

        // ---- strip gameplay-only components, light the fire ----
        foreach (var mb in camp.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue; var tn = mb.GetType().Name;
            if (tn == "CompletionFlourish") Object.DestroyImmediate(mb);
        }
        foreach (var mb in camp.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue; var tn = mb.GetType().Name;
            if (tn == "CampfireController" || tn == "NavMeshModifier") Object.DestroyImmediate(mb);
        }
        var fire = camp.Find("Campfire"); string fireMsg = "no campfire";
        if (fire != null)
        {
            foreach (var n in new[] { "IgnitionSparks", "CompletionSparks" }) { var t = fire.Find(n); if (t) t.gameObject.SetActive(false); }
            var coals = fire.Find("Coals"); if (coals) { var hot = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_Fire_CoalsHot.mat"); if (hot) coals.GetComponent<Renderer>().sharedMaterial = hot; }
            var lit = fire.Find("Lit");
            if (lit != null)
            {
                lit.gameObject.SetActive(true);
                if (lit.GetComponent<CampfireAdventure.Environment.EnvCampfireLit>() == null) lit.gameObject.AddComponent<CampfireAdventure.Environment.EnvCampfireLit>();
                foreach (var ps in lit.GetComponentsInChildren<ParticleSystem>(true)) { var main = ps.main; main.playOnAwake = true; main.loop = true; ps.gameObject.SetActive(true); }
                var oldF = lit.Find("Fire_Flames"); if (oldF) Object.DestroyImmediate(oldF.gameObject);
                MakeFlames(lit, fire.position, fireMat);
                var light = lit.GetComponentInChildren<Light>(true); if (light) { light.enabled = true; light.intensity = 9f; light.range = Mathf.Max(light.range, 12f); }
                fireMsg = "fire lit";
            }
        }
        var spawn = GameObject.Find("PlayerSpawn_Day01"); if (spawn) spawn.transform.position = C + new Vector3(0, 0.1f, -3.5f);
        var player = GameObject.Find("GreyboxTestPlayer"); if (player && spawn) player.transform.position = spawn.transform.position + Vector3.up * 1.2f;

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(grey); EditorSceneManager.SaveScene(grey);
        return "camp copied, prefabs relinked=" + relinked + ", vegetation cleared=" + cleared + ", " + fireMsg;
    }

    static void MoveTo(Transform t, Vector3 xz) { if (t != null) t.position = new Vector3(xz.x, t.position.y, xz.z); }

    // Instantiate() drops prefab connections; recreate them for outermost prefab roots, preserving transform, materials and active state.
    static int Relink(Transform src, Transform dst)
    {
        int n = 0;
        int count = Mathf.Min(src.childCount, dst.childCount);
        var pairs = new List<(Transform s, Transform d)>();
        for (int i = 0; i < count; i++) pairs.Add((src.GetChild(i), dst.GetChild(i)));
        foreach (var pr in pairs)
        {
            if (PrefabUtility.IsOutermostPrefabInstanceRoot(pr.s.gameObject))
            {
                var asset = PrefabUtility.GetCorrespondingObjectFromSource(pr.s.gameObject);
                if (asset == null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, pr.d.parent);
                inst.name = pr.d.name; inst.transform.SetSiblingIndex(pr.d.GetSiblingIndex());
                inst.transform.localPosition = pr.d.localPosition; inst.transform.localRotation = pr.d.localRotation; inst.transform.localScale = pr.d.localScale;
                inst.SetActive(pr.d.gameObject.activeSelf); inst.layer = pr.d.gameObject.layer;
                var sr = pr.d.GetComponentsInChildren<Renderer>(true); var ir = inst.GetComponentsInChildren<Renderer>(true);
                for (int k = 0; k < Mathf.Min(sr.Length, ir.Length); k++) { ir[k].sharedMaterials = sr[k].sharedMaterials; ir[k].enabled = sr[k].enabled; }
                if (inst.GetComponentsInChildren<Transform>(true).Length >= pr.d.GetComponentsInChildren<Transform>(true).Length) { Object.DestroyImmediate(pr.d.gameObject); n++; }
                else Object.DestroyImmediate(inst);     // the scene added children: keep the plain copy
            }
            else n += Relink(pr.s, pr.d);
        }
        return n;
    }

    // ---------- fire ----------
    static Material FireMaterial()
    {
        int N = 128; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false); var px = new Color[N * N];
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
            float wob = Mathf.PerlinNoise(u * 3.1f + 9f, v * 3.1f + 4f);
            // teardrop: narrow at the top, round at the bottom, soft noisy edge
            float width = Mathf.Lerp(0.78f, 0.12f, Mathf.Clamp01((v + 0.35f) / 1.25f));
            float dx = u / Mathf.Max(0.05f, width), dy = (v + 0.2f) / (v > -0.2f ? 1.05f : 0.65f);
            float d = Mathf.Sqrt(dx * dx + dy * dy) + (wob - 0.5f) * 0.55f;
            float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
            px[y * N + x] = new Color(1f, 1f, 1f, a);
        }
        tex.SetPixels(px); tex.Apply(); Directory.CreateDirectory(Path.GetDirectoryName(TexPath)); File.WriteAllBytes(TexPath, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(TexPath, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath); imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
        var baseMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/M_VFX_Additive.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(FireMatPath);
        if (m == null) { m = new Material(baseMat); AssetDatabase.CreateAsset(m, FireMatPath); }
        m.shader = baseMat.shader; m.CopyPropertiesFromMaterial(baseMat);
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath); m.mainTexture = t; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
        EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); return m;
    }

    static void MakeFlames(Transform parent, Vector3 pos, Material mat)
    {
        var go = new GameObject("Fire_Flames"); go.transform.SetParent(parent, false); go.transform.position = pos + Vector3.up * 0.35f;
        go.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.playOnAwake = true; main.prewarm = true; main.duration = 2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.25f); main.startRotation = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
        main.maxParticles = 160; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 55f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.34f;
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.92f, 0.55f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.10f), 0.35f), new GradientColorKey(new Color(0.85f, 0.18f, 0.02f), 0.75f), new GradientColorKey(new Color(0.35f, 0.04f, 0f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.12f), new GradientAlphaKey(0.55f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.65f), new Keyframe(0.25f, 1f), new Keyframe(1, 0.15f)));
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.28f; noise.frequency = 1.3f; noise.scrollSpeed = 0.8f;
        var pr = go.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = mat; pr.renderMode = ParticleSystemRenderMode.Billboard; pr.shadowCastingMode = ShadowCastingMode.Off; pr.sortingFudge = -1f;
        ps.Play();
    }
}
#endif
