#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 18 "The Familiar Road", laid out to the storyboard: the old tree and pond, the ribbon, the photograph, the
// view across the pond, the old stone pathway, the roadside lantern and the road home. No gameplay scripts or animations: later gameplay finds the props under
// Day_18_FamiliarRoad/Story_Beats and switches the "before / after" objects. Re-runnable (rebuilds "Familiar_Area",
// "Story_Beats" and "Story_Cameras").
public static class EnvArtDay18
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const float Y = 0.056f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    static Vector3 W(float x, float y, float z) { return new Vector3(C.x + x, y, C.z + z); }
    static Vector3 W(Vector2 p, float y) { return new Vector3(C.x + p.x, y, C.z + p.y); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static float G(float x, float z) { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(C.x + x, 400, C.z + z), Vector3.down, 800)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; }
    static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = new Bounds(g.transform.position, Vector3.zero); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } return b; }
    static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return Vector2.Distance(p, a + d * t); }
    static Transform Group(string n, Transform p) { var g = new GameObject(n).transform; g.SetParent(p, false); return g; }

    static GameObject Put(GameObject pf, string name, Transform parent, float x, float z, float yaw, float size, bool byHeight = false, bool collide = false, float y = Y, float sink = 0)
    {
        if (pf == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent); go.name = name;
        go.transform.position = W(x, y, z); go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
        var b0 = B(go); float cur = byHeight ? b0.size.y : Mathf.Max(b0.size.x, b0.size.z); if (cur > 0.001f) go.transform.localScale = Vector3.one * (size / cur);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var b = B(go); go.transform.position += new Vector3(C.x + x - b.center.x, y - sink - b.min.y, C.z + z - b.center.z);
        if (!collide) foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        return go;
    }
    static GameObject Prim(PrimitiveType t, string n, Transform p, Vector3 pos, Vector3 scale, Quaternion rot, Material m, bool collide = false)
    {
        var g = GameObject.CreatePrimitive(t); g.name = n; g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m; if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
    }
    static GameObject Cube(string n, Transform p, Vector3 pos, Vector3 size, Quaternion rot, Material m) { return Prim(PrimitiveType.Cube, n, p, pos, size, rot, m); }
    static GameObject Ball(string n, Transform p, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
    {
        var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = scale;
        g.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/Story_LowPolyBall.asset"); g.GetComponent<Renderer>().sharedMaterial = m; return g;
    }
    static void Beam(string n, Transform p, Vector3 a, Vector3 b, float dia, Material m)
    { var d = b - a; Prim(PrimitiveType.Cylinder, n, p, (a + b) * 0.5f, new Vector3(dia, d.magnitude * 0.5f, dia), Quaternion.FromToRotation(Vector3.up, d.normalized), m); }
    static void Ring(string n, Transform p, Vector3 centre, Vector3 a1, Vector3 a2, float radius, float dia, Material m, int steps = 14)
    { for (int k = 0; k < steps; k++) { float a = k * Mathf.PI * 2f / steps, b = (k + 1) * Mathf.PI * 2f / steps; Beam(n, p, centre + (a1 * Mathf.Cos(a) + a2 * Mathf.Sin(a)) * radius, centre + (a1 * Mathf.Cos(b) + a2 * Mathf.Sin(b)) * radius, dia, m); } }
    static Material Mat(string name, string shader, Color color, Texture2D map = null)
    {
        string path = Mats + "Environment/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); if (map != null) m.SetTexture("_BaseMap", map); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(m); return m;
    }
    static Material Lit(string name, Color c) { return Mat(name, "Universal Render Pipeline/Lit", c); }
    static Material Unlit(string name, Color c, string texture = null) { return Mat(name, "Universal Render Pipeline/Unlit", c, texture == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + texture)); }
    static Material Additive(string name, Color c, string texture)
    {
        var m = Mat(name, "Universal Render Pipeline/Particles/Unlit", c, AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + texture));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; EditorUtility.SetDirty(m); return m;
    }
    static void Halo(Transform p, Vector3 pos, float size, Material m)
    {
        var go = new GameObject("Halo", typeof(ParticleSystem)); go.transform.SetParent(p, false); go.transform.position = pos;
        var ps = go.GetComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.prewarm = true; main.duration = 2f; main.startLifetime = 2f; main.startSpeed = 0f; main.startSize = size; main.startColor = Color.white; main.maxParticles = 4;
        var em = ps.emission; em.rateOverTime = 1f; var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.35f, 0), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0.35f, 1) }); col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; ps.Play();
    }
    static void Anchor(Transform p, string name, Vector2 at, Vector2 look)
    { var t = Group(name, p); t.position = W(at, 0.09f); var d = new Vector3(look.x - at.x, 0, look.y - at.y); if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }
    static void StoryCam(Transform p, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = Group(name, p).gameObject; go.transform.position = pos; go.transform.LookAt(look);
        var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.farClipPlane = 600f; c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Camera.main ? Camera.main.backgroundColor : new Color(0.62f, 0.46f, 0.42f);
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
        go.SetActive(false);
    }
    static Transform Pickup(Transform p, string name, Vector2 at, Vector3 size)
    {
        var g = Group(name, p); g.position = W(at, Y);
        var col = g.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0, size.y * 0.5f, 0); col.size = size; return g;
    }
    const string ChildPrefab = "Assets/ToonyTinyPeople/TT_demo/prefabs/TT_demo_male_B.prefab";
    static void Aim(Transform bone, Transform child, Vector3 dir) { if (bone && child) bone.rotation = Quaternion.FromToRotation(child.position - bone.position, dir.normalized) * bone.rotation; }

    static Material Veil(string name, Color c, string texture)
    {
        var m = Mat(name, "Universal Render Pipeline/Particles/Unlit", c, AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + texture));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; EditorUtility.SetDirty(m); return m;
    }

    // a remembered child on the old swing: a posed copy of a character, drawn as a warm see-through shape
    static void MemoryChild(Transform parent, Vector3 seat, float yaw, Material gold)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(P(ChildPrefab), parent); go.name = "Remembered_Child"; go.transform.position = seat; go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one * 0.66f;
        var an = go.GetComponentInChildren<Animator>(); var t = go.transform;
        System.Func<HumanBodyBones, Transform> bone = b => an.GetBoneTransform(b);
        System.Func<float, float, float, Vector3> w = (x, y, z) => t.right * x + t.up * y + t.forward * z;
        foreach (var s in new[] { 1f, -1f })
        {
            var ul = bone(s > 0 ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg); var ll = bone(s > 0 ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg); var ft = bone(s > 0 ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
            Aim(ul, ll, w(s * 0.12f, -0.15f, 1f)); Aim(ll, ft, w(s * 0.04f, -1f, 0.35f));
            var ua = bone(s > 0 ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm); var la = bone(s > 0 ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm); var hand = bone(s > 0 ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Aim(ua, la, w(s * 0.85f, -0.35f, 0.25f)); Aim(la, hand, w(s * 0.05f, 0.9f, 0.1f));
        }
        var hips = bone(HumanBodyBones.Hips); if (hips) go.transform.position += seat + Vector3.up * 0.12f - hips.position;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name.StartsWith("w_")) { r.enabled = false; continue; }
            var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = gold; r.sharedMaterials = mats; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
    }

    [MenuItem("Tools/Environment Art/Detail Day 18 Familiar Road")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay18_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_18_FamiliarRoad").transform;
        var wp = GameObject.Find("WP_Day_18_FamiliarRoad"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(1818);
        foreach (var n in new[] { "Familiar_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
        {
            bool hide = t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing";
            if (hide) foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
        }
        var area = Group("Familiar_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f)); var branch = Lit("M_Story_TreeBranch", new Color(0.55f, 0.27f, 0.14f));
        var stone = Lit("M_Story_StepStone", new Color(0.62f, 0.6f, 0.54f)); var stoneD = Lit("M_Story_CulvertStone", new Color(0.42f, 0.4f, 0.36f)); var moss = Lit("M_Story_Moss", new Color(0.3f, 0.45f, 0.18f));
        var root = Lit("M_Story_TreeRoot", new Color(0.34f, 0.17f, 0.1f)); var oldStone = Lit("M_Story_OldStone", new Color(0.46f, 0.5f, 0.5f)); var red = Lit("M_Story_RibbonRed", new Color(0.86f, 0.08f, 0.1f)); red.SetFloat("_Smoothness", 0.35f); var cream = Lit("M_Story_Paper", new Color(0.93f, 0.89f, 0.8f)); var white = Lit("M_Story_PaintWhite", new Color(0.9f, 0.88f, 0.82f));
        var iron = Lit("M_Story_IronGreen", new Color(0.23f, 0.36f, 0.31f)); var glassOff = Lit("M_Story_GlassDim", new Color(0.3f, 0.36f, 0.38f)); glassOff.SetFloat("_Smoothness", 0.7f);
        var duck = Lit("M_Story_Duck", new Color(0.94f, 0.9f, 0.78f)); var beak = Lit("M_Story_Beak", new Color(0.95f, 0.55f, 0.08f)); var dark = Lit("M_Story_PostSlot", new Color(0.06f, 0.04f, 0.03f)); var willowM = Lit("M_Story_Willow", new Color(0.52f, 0.66f, 0.24f));
        var photoM = Unlit("M_Story_ChildhoodPhoto", new Color(0.86f, 0.83f, 0.78f), "T_Story_ChildhoodPhoto.png"); var photoBright = Unlit("M_Story_ChildhoodPhotoBright", new Color(1.15f, 1.08f, 0.94f), "T_Story_ChildhoodPhoto.png");
        var mileM = Unlit("M_Story_Milestone1", new Color(0.84f, 0.8f, 0.74f), "T_Story_Milestone1.png"); var carveM = Veil("M_Story_TreeCarving", new Color(0.92f, 0.86f, 0.74f, 1f), "T_Story_TreeCarving.png");
        var gold = Veil("M_Story_MemoryGold", new Color(2.2f, 1.45f, 0.5f, 0.62f), "T_Story_White.png");
        var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f));
        var haloGold = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png"); var haloFar = Additive("M_Story_HaloFar", new Color(1.2f, 0.85f, 0.35f, 0.4f), "T_Story_Halo.png"); var spill = Additive("M_Story_LightSpill", new Color(1.0f, 0.55f, 0.16f, 0.5f), "T_Story_Halo.png");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab"); var reed = P(Dir + "Env_Cover_Reed.prefab"); var lily = P(Dir + "Env_Cover_LilyPad.prefab"); var litter = P(Dir + "Env_Cover_LeafLitter.prefab");
        var bench = P(FCP + "FCP_Bench_Type1_Color1.prefab");

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;
        // the pond keeps its shape and collider, with the calm water the other ponds use
        var pond = day.Find("Small_Pond"); var still = M("Greybox/GB_Water_Pond"); if (pond && still) pond.GetComponent<Renderer>().sharedMaterial = still;

        // ---------- places ----------
        var treeAt = new Vector2(-6f, 15.6f); var pondAt = new Vector2(16f, 16f); const float pondR = 6f;
        var road = new[] { new Vector2(43.3f, 14.6f), new Vector2(23.2f, 9.3f), new Vector2(1.8f, 0.7f), new Vector2(-1.9f, 0.6f), new Vector2(-13.1f, 4.4f), new Vector2(-33.6f, 18.9f) };
        System.Func<Vector2, float> roadDist = q => { float best = 999; for (int i = 0; i + 1 < road.Length; i++) best = Mathf.Min(best, SegDist(q, road[i], road[i + 1])); return best; };
        var ribbonAt = new Vector2(-9.4f, 15.7f); var swingAt = new Vector2(-3.1f, 13.1f); var photoAt = new Vector2(8.5f, 13.1f); var lampAt = new Vector2(-6.5f, 6.0f); var mileAt = new Vector2(-10.9f, 7.5f); var lookAt = new Vector2(-9.6f, 2.9f);
        var viewL = new Vector2(8.3f, 19.0f); var viewR = new Vector2(12.2f, 8.7f); var farAt = new Vector2(22.6f, 21.4f);
        var stones = new[] { new Vector2(6.3f, 10.8f), new Vector2(3.7f, 9.1f), new Vector2(1.0f, 8.3f), new Vector2(-1.4f, 6.7f), new Vector2(-3.4f, 4.9f) };
        System.Func<Vector2, float> stoneDist = q => { float best = 999; for (int i = 0; i + 1 < stones.Length; i++) best = Mathf.Min(best, SegDist(q, stones[i], stones[i + 1])); return best; };

        // ---------- clear the story places and the sight lines ----------
        var focus = new[] { ribbonAt, new Vector2(-10.3f, 14.8f), swingAt, treeAt, photoAt, new Vector2(7.4f, 12.0f), viewL, viewR, stones[0], stones[2], stones[4], lampAt, lookAt, new Vector2(1.2f, 6.2f) };
        var views = new[] { new[] { new Vector2(9.5f, -2.2f), new Vector2(0f, 14f) }, new[] { new Vector2(-14.4f, 8.6f), ribbonAt }, new[] { new Vector2(3.4f, 8.2f), photoAt }, new[] { new Vector2(4.6f, 8.6f), new Vector2(21f, 21f) }, new[] { new Vector2(10.4f, 3.2f), stones[2] }, new[] { new Vector2(0f, -1.4f), lampAt }, new[] { new Vector2(3.4f, -1.8f), new Vector2(-30f, 18.5f) } };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 40 || q.y < -22 || q.y > 36) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush") || t.name.StartsWith("Tree"); bool cut = false; float m = tree ? 3.0f : 0.5f;
            if (Vector2.Distance(q, treeAt) < (tree ? 8.5f : 1.6f)) cut = true;                                              // the old tree stands alone
            if (Vector2.Distance(q, pondAt) < pondR + (tree ? 3.8f : 0.4f)) cut = true;
            if (Vector2.Distance(q, ribbonAt) < 1.8f + m || Vector2.Distance(q, swingAt) < 1.6f + m || Vector2.Distance(q, photoAt) < 1.6f + m || Vector2.Distance(q, lampAt) < 1.2f + m * 0.6f || Vector2.Distance(q, mileAt) < 1.2f + m * 0.6f) cut = true;
            if (Vector2.Distance(q, viewL) < 1.4f + m || Vector2.Distance(q, viewR) < 1.4f + m || Vector2.Distance(q, farAt) < 2.6f + m * 0.5f || stoneDist(q) < 1.3f + m * 0.6f) cut = true;
            if (roadDist(q) < (tree ? 4.2f : 2.8f) && q.x > -22f && q.x < 18f) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float sd = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && sd < 4.0f) cut = true; }
                for (int i = 0; i < views.Length; i++) if (SegDist(q, views[i][0], views[i][1]) < (i == 0 || i == views.Length - 1 ? 5.5f : 3.8f)) cut = true;
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- the pond's edge: bank stones, reeds, lilies and ducks ----------
        var shore = Group("Pond_Edge", area);
        System.Func<Vector2, bool> nearView = q => Vector2.Distance(q, photoAt) < 2.4f || Vector2.Distance(q, viewL) < 2.4f || Vector2.Distance(q, viewR) < 2.4f;
        for (int i = 0; i < 52; i++)
        {
            float a = i * Mathf.PI * 2f / 52f + R(-0.03f, 0.03f); var q = pondAt + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R(pondR - 0.05f, pondR + 0.35f);
            Put(rocks[i % 5], "Bank_Stone", shore, q.x, q.y, R(0, 360), R(0.45f, 0.95f) * (nearView(q) ? 0.55f : 1f), false, false, 0.04f, 0.08f);
            var o = pondAt + new Vector2(Mathf.Cos(a + 0.06f), Mathf.Sin(a + 0.06f)) * R(pondR + 0.55f, pondR + 1.4f);
            if (!nearView(o) && roadDist(o) > 2.9f) Put(i % 3 == 0 ? reed : (i % 5 == 0 ? flowers : (i % 2 == 0 ? tall : fern)), "Bank_Plant", shore, o.x, o.y, R(0, 360), R(0.7f, 1.15f), false, false, 0.0f, 0.04f);
        }
        foreach (var l in new[] { new Vector2(13.2f, 19.4f), new Vector2(14.1f, 18.6f), new Vector2(19.0f, 17.2f), new Vector2(18.1f, 13.0f), new Vector2(12.4f, 15.8f), new Vector2(16.8f, 20.4f) }) Put(lily, "Lily_Pad", shore, l.x, l.y, R(0, 360), R(0.7f, 1.0f), false, false, 0.14f);
        System.Action<Vector2, float, float> swim = (q, yaw, s) =>
        {
            var g = Group("Duck", shore); var rot = Quaternion.Euler(0, yaw, 0); var at = W(q, 0.12f);
            Ball("Duck_Body", g, at + Vector3.up * 0.14f * s, new Vector3(0.38f, 0.28f, 0.6f) * s, rot, duck); Ball("Duck_Tail", g, at + rot * new Vector3(0, 0.24f, -0.3f) * s, new Vector3(0.16f, 0.14f, 0.22f) * s, rot * Quaternion.Euler(-35f, 0, 0), duck);
            Ball("Duck_Head", g, at + rot * new Vector3(0, 0.42f, 0.24f) * s, Vector3.one * 0.24f * s, rot, duck); Cube("Beak", g, at + rot * new Vector3(0, 0.39f, 0.39f) * s, new Vector3(0.1f, 0.05f, 0.14f) * s, rot, beak);
            foreach (var e in new[] { -0.08f, 0.08f }) Ball("Eye", g, at + rot * new Vector3(e, 0.45f, 0.32f) * s, Vector3.one * 0.045f * s, rot, dark);
        };
        swim(new Vector2(15.1f, 16.8f), 250f, 1.15f); swim(new Vector2(16.2f, 17.3f), 262f, 0.7f); swim(new Vector2(16.9f, 16.6f), 245f, 0.65f);

        // ---------- the fence from childhood: flowers grow along it ----------
        var fenceG = Group("Fence_Flowers", area);
        for (int i = 0; i < 38; i++) { float x = -3.8f + i * 0.78f; Put(i % 3 == 0 ? tuft : flowers, "Fence_Plant", fenceG, x + R(-0.2f, 0.2f), -5.55f + R(-0.15f, 0.25f), R(0, 360), R(0.55f, 0.95f), false, false, 0.0f, 0.03f); }

        // ---------- Beat 1 (opening): the familiar tree beside the pond ----------
        var b1 = Group("Beat1_Opening_TreeAndPond", story);
        var memories = Group("Familiar_Tree", b1);
        var swingTop = W(swingAt, 3.45f);
        Beam("Swing_Branch", memories, W(treeAt.x + 0.1f, 3.3f, treeAt.y - 0.5f), W(swingAt.x + 0.85f, 3.55f, swingAt.y - 0.35f), 0.2f, branch);
        foreach (var s in new[] { -0.42f, 0.42f }) { var o = new Vector3(0.86f * s, 0, -0.5f * s); Beam("Swing_Rope", memories, swingTop + o + Vector3.up * (s * -0.04f), W(swingAt, 0.66f) + o, 0.045f, rope); }
        Cube("Swing_Seat", memories, W(swingAt, 0.63f), new Vector3(1.0f, 0.08f, 0.34f), Quaternion.Euler(0, 30f, 0), weatherL);
        var cq = Quaternion.LookRotation(new Vector3(0.88f, 0.02f, 0.475f));      // flat against the trunk face turned to the game camera
        Prim(PrimitiveType.Quad, "Carved_Heart", memories, W(-6.398f, 1.55f, 15.488f), new Vector3(0.45f, 0.45f, 1), cq, carveM).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (int i = 0; i < 9; i++) { float a = i * 40f * Mathf.Deg2Rad; var q = treeAt + new Vector2(Mathf.Cos(a), Mathf.Sin(a) - 0.25f) * R(0.65f, 1.05f); Beam("Old_Root", memories, W(treeAt.x, 0.14f, treeAt.y - 0.35f), W(q, -0.08f), R(0.14f, 0.22f), root); }
        for (int i = 0; i < 26; i++) { var q = treeAt + new Vector2(R(-4.5f, 4.5f), R(-4.5f, 3f)); if (Vector2.Distance(q, swingAt) < 1.2f || Vector2.Distance(q, ribbonAt) < 1.4f) continue; Put(i % 3 == 0 ? litter : (i % 2 == 0 ? flowers : tuft), "Under_Tree", memories, q.x, q.y, R(0, 360), R(0.55f, 1.0f), false, false, 0.0f, 0.02f); }

        // ---------- Beat 2 (arm raise): the ribbon on the low branch ----------
        var b2 = Group("Beat2_ArmRaise_TreeRibbon", story);
        var tip = W(ribbonAt, 2.78f);
        Beam("Ribbon_Branch", b2, W(treeAt.x - 0.35f, 3.2f, treeAt.y - 0.35f), tip + new Vector3(-0.16f, 0.0f, 0.0f), 0.2f, branch);
        Beam("Branch_Twig", b2, tip, tip + new Vector3(-0.55f, 0.28f, -0.05f), 0.09f, branch); Beam("Branch_Twig", b2, Vector3.Lerp(tip, W(treeAt, 3.1f), 0.35f), Vector3.Lerp(tip, W(treeAt, 3.1f), 0.35f) + new Vector3(0.1f, 0.45f, -0.45f), 0.08f, branch);
        var ribbon = Pickup(b2, "Pickup_Ribbon", ribbonAt, new Vector3(1.1f, 3.0f, 1.1f));
        var side = new Vector3(0.707f, 0, -0.707f);
        Ball("Ribbon_Knot", ribbon, tip + Vector3.down * 0.02f, new Vector3(0.24f, 0.2f, 0.24f), Quaternion.identity, red);
        foreach (var s in new[] { -1f, 1f })
        {
            Ring("Ribbon_Bow", ribbon, tip + side * (s * 0.17f) + Vector3.down * 0.03f, side, Vector3.up, 0.13f, 0.045f, red, 9);
            var prev = tip + side * (s * 0.04f);
            for (int k = 1; k <= 5; k++) { var next = tip + side * (s * (0.06f + k * 0.045f) + Mathf.Sin(k * 1.7f + s) * 0.07f) + Vector3.down * (k * (s > 0 ? 0.19f : 0.16f)); var d = next - prev; Cube("Ribbon_Tail", ribbon, (prev + next) * 0.5f, new Vector3(0.11f, d.magnitude * 1.08f, 0.02f), Quaternion.LookRotation(new Vector3(0.707f, 0, 0.707f), d.normalized), red); prev = next; }
        }
        var swingMemory = Group("Memory_Swing", b2);
        MemoryChild(swingMemory, W(swingAt, 0.66f), 210f, gold);
        Halo(swingMemory, W(swingAt.x + 0.35f, 1.3f, swingAt.y + 0.35f), 3.2f, haloFar);
        for (int i = 0; i < 12; i++) Ball("Memory_Mote", swingMemory, W(swingAt.x + R(-1.3f, 1.3f), R(0.5f, 2.8f), swingAt.y + R(-1.0f, 0.6f)), Vector3.one * R(0.05f, 0.1f), Quaternion.identity, glow);
        swingMemory.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): the old photograph near the pond ----------
        var b3 = Group("Beat3_Squat_OldPhotograph", story);
        var rest = Group("Photo_Rest", b3);
        Prim(PrimitiveType.Cylinder, "Flat_Rock", rest, W(photoAt, 0.1f), new Vector3(1.35f, 0.09f, 1.1f), Quaternion.Euler(0, 30f, 0), stone);
        Put(rocks[1], "Rest_Pebble", rest, photoAt.x + 0.8f, photoAt.y + 0.35f, 20f, 0.45f, false, false, 0.02f, 0.05f);
        var boatAt = new Vector2(9.5f, 11.9f);
        Cube("Paper_Boat_Hull", rest, W(boatAt, 0.16f), new Vector3(0.5f, 0.14f, 0.2f), Quaternion.Euler(0, 35f, 0), cream); Cube("Paper_Boat_Sail", rest, W(boatAt, 0.31f), new Vector3(0.2f, 0.2f, 0.03f), Quaternion.Euler(0, 35f, 45f), cream);
        var photo = Pickup(b3, "Pickup_Photograph", photoAt, new Vector3(1.4f, 0.7f, 1.4f));
        var pq = Quaternion.Euler(0, 45f, 0);
        Cube("Photo_Card", photo, W(photoAt, 0.2f), new Vector3(0.82f, 0.016f, 0.64f), pq, cream);
        Prim(PrimitiveType.Quad, "Photo_Face", photo, W(photoAt, 0.212f), new Vector3(0.8f, 0.625f, 1), Quaternion.Euler(90f, 45f, 0), photoM).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var photoMemory = Group("Memory_Photo", b3);
        var up = W(photoAt.x + 0.25f, 2.1f, photoAt.y + 0.25f); var vq = Quaternion.LookRotation(new Vector3(0.62f, -0.42f, 0.66f).normalized);
        Cube("Picture_Edge", photoMemory, up + vq * Vector3.forward * 0.03f, new Vector3(1.98f, 1.58f, 0.03f), vq, glow);
        Prim(PrimitiveType.Quad, "Picture", photoMemory, up, new Vector3(1.9f, 1.485f, 1), vq, photoBright).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Halo(photoMemory, up + vq * Vector3.forward * 0.5f, 3.4f, haloGold);
        photoMemory.gameObject.SetActive(false);

        // ---------- Beat 4 (side bend): looking across the pond to the willow and the little jetty ----------
        var b4 = Group("Beat4_SideBend_AcrossPond", story);
        foreach (var v in new[] { viewL, viewR }) { var g = Group("Viewing_Stones", b4); for (int k = 0; k < 7; k++) { float a = (k * 51f + 10f) * Mathf.Deg2Rad; Put(k % 3 == 0 ? flowers : rocks[k % 5], "View_Edge", g, v.x + Mathf.Cos(a) * 0.85f, v.y + Mathf.Sin(a) * 0.85f, R(0, 360), k % 3 == 0 ? 0.5f : 0.24f, false, false, 0.01f, 0.03f); } }
        var jetty = Group("Old_Jetty", b4); var jd = (pondAt - farAt).normalized; var jq = Quaternion.LookRotation(new Vector3(jd.x, 0, jd.y)); var js = new Vector2(jd.y, -jd.x);
        for (int i = 0; i < 13; i++) { var q = farAt + jd * (1.3f + i * 0.34f); Cube("Jetty_Plank", jetty, W(q, 0.42f + R(-0.015f, 0.015f)), new Vector3(1.35f, 0.08f, 0.3f), jq * Quaternion.Euler(0, R(-3, 3), 0), i % 2 == 0 ? weather : weatherL); }
        foreach (var k in new[] { 1.4f, 2.7f, 4.0f, 5.35f }) foreach (var s in new[] { -0.64f, 0.64f }) { var q = farAt + jd * k + js * s; Beam("Jetty_Post", jetty, W(q, -0.1f), W(q, k > 5f || k < 2f ? 0.9f : 0.52f), 0.15f, weather); }
        var boat = Group("Little_Rowing_Boat", b4); var bc = farAt + jd * 4.5f - js * 1.7f; var bq = jq * Quaternion.Euler(0, 24f, 0);
        System.Func<float, float, float, Vector3> onBoat = (x, y, z) => W(bc, y) + bq * new Vector3(x, 0, z);
        Cube("Boat_Floor", boat, onBoat(0, 0.17f, 0), new Vector3(0.7f, 0.08f, 1.3f), bq, weather);
        foreach (var s in new[] { -1f, 1f })
        {
            Cube("Boat_Side", boat, onBoat(s * 0.42f, 0.32f, 0), new Vector3(0.09f, 0.3f, 1.35f), bq * Quaternion.Euler(0, 0, s * -20f), weatherL); Cube("Boat_Rim", boat, onBoat(s * 0.48f, 0.47f, 0), new Vector3(0.12f, 0.07f, 1.37f), bq, red);
            foreach (var e in new[] { -1f, 1f }) { var a = onBoat(s * 0.45f, 0.33f, e * 0.66f); var b = onBoat(0, 0.36f, e * 1.18f); Cube("Boat_Bow", boat, (a + b) * 0.5f, new Vector3(0.09f, 0.3f, (b - a).magnitude + 0.04f), Quaternion.LookRotation(b - a), weatherL); Beam("Boat_Bow_Rim", boat, a + Vector3.up * 0.15f, b + Vector3.up * 0.13f, 0.09f, red); }
        }
        foreach (var z in new[] { -0.35f, 0.35f }) Cube("Boat_Seat", boat, onBoat(0, 0.37f, z), new Vector3(0.8f, 0.05f, 0.2f), bq, woodL);
        Beam("Oar", boat, onBoat(-0.75f, 0.5f, -0.5f), onBoat(0.6f, 0.45f, 0.55f), 0.06f, woodL); Cube("Oar_Blade", boat, onBoat(-0.86f, 0.5f, -0.6f), new Vector3(0.16f, 0.04f, 0.42f), bq * Quaternion.Euler(0, 52f, 0), woodL);
        var willow = Group("Old_Willow", b4); var wa = new Vector2(24.4f, 19.0f);
        Beam("Willow_Trunk", willow, W(wa, -0.1f), W(wa.x - 0.35f, 2.9f, wa.y), 0.55f, weather); Beam("Willow_Limb", willow, W(wa.x - 0.3f, 2.4f, wa.y), W(wa.x - 1.5f, 3.7f, wa.y - 0.5f), 0.22f, weather); Beam("Willow_Limb", willow, W(wa.x - 0.25f, 2.5f, wa.y), W(wa.x + 0.8f, 3.9f, wa.y + 0.4f), 0.22f, weather);
        var willowD = Lit("M_Story_WillowDark", new Color(0.4f, 0.54f, 0.2f));
        foreach (var c in new[] { new Vector3(-0.4f, 4.3f, 0f), new Vector3(-1.5f, 3.95f, -0.5f), new Vector3(0.8f, 4.05f, 0.35f), new Vector3(-0.2f, 3.95f, -1.1f), new Vector3(-0.6f, 3.9f, 1.05f), new Vector3(0.3f, 4.75f, -0.2f) })
            Ball("Willow_Crown", willow, W(wa.x + c.x, c.y, wa.y + c.z), new Vector3(R(2.0f, 2.6f), R(1.15f, 1.5f), R(1.9f, 2.5f)), Quaternion.Euler(0, R(0, 90), 0), rng.Next(3) == 0 ? willowD : willowM);
        for (int i = 0; i < 70; i++)
        {
            float a = i * 2.39996f, rad = i < 48 ? R(1.5f, 2.35f) : R(0.7f, 1.4f); var q = new Vector2(wa.x - 0.35f + Mathf.Cos(a) * rad, wa.y + Mathf.Sin(a) * rad * 0.95f); float len = R(1.0f, 2.5f), top = R(3.65f, 4.15f); var lean = Quaternion.Euler(Mathf.Sin(a) * -7f, R(0, 180), Mathf.Cos(a) * 7f);
            Ball("Willow_Drape", willow, W(q.x, top - len * 0.45f, q.y), new Vector3(R(0.24f, 0.4f), len, R(0.24f, 0.4f)), lean, i % 3 == 0 ? willowD : willowM);
        }
        var wcol = new GameObject("Willow_Collider", typeof(CapsuleCollider)); wcol.transform.SetParent(willow, false); wcol.transform.position = W(wa, 0); var wc = wcol.GetComponent<CapsuleCollider>(); wc.radius = 0.35f; wc.height = 3f; wc.center = Vector3.up * 1.4f;
        var known = Group("Landscape_Recognized", b4);
        Halo(known, W(wa.x - 1.0f, 3.2f, wa.y - 1.0f), 6.5f, haloFar); Halo(known, W(farAt.x - 1.6f, 0.9f, farAt.y - 1.6f), 3.4f, haloFar);
        for (int i = 0; i < 30; i++) { var q = Vector2.Lerp(new Vector2(11.6f, 12.4f), new Vector2(20.4f, 20.2f), R(0, 1)) + new Vector2(R(-1.6f, 1.6f), R(-1.6f, 1.6f)); Cube("Water_Glint", known, W(q, 0.15f), new Vector3(R(0.12f, 0.34f), 0.012f, 0.045f), Quaternion.Euler(0, -45f, 0), glow); }
        known.gameObject.SetActive(false);

        // ---------- Beat 5 (leg raise): the old stone pathway ----------
        var b5 = Group("Beat5_LegRaise_OldStonePath", story); var way = Group("Old_Stones", b5);
        {
            float total = 0; for (int i = 0; i + 1 < stones.Length; i++) total += Vector2.Distance(stones[i], stones[i + 1]);
            int n = 0;
            for (float d = 0.15f; d < total; d += 0.98f, n++)
            {
                float left = d; int s = 0; while (s + 2 < stones.Length && left > Vector2.Distance(stones[s], stones[s + 1])) { left -= Vector2.Distance(stones[s], stones[s + 1]); s++; }
                var dir = (stones[s + 1] - stones[s]).normalized; var q = stones[s] + dir * left + new Vector2(-dir.y, dir.x) * (n % 2 == 0 ? 0.18f : -0.18f);
                float h = 0.12f + (n % 3) * 0.045f; var rot = Quaternion.Euler(R(-5, 5), R(0, 180), R(-5, 5));
                Ball("Old_Stone", way, W(q, h * 0.25f), new Vector3(R(0.85f, 1.08f), h * 1.5f, R(0.68f, 0.9f)), rot, n % 3 == 1 ? stoneD : oldStone);
                Ball("Old_Stone_Chip", way, W(q.x + R(-0.5f, 0.5f), 0.02f, q.y + R(-0.5f, 0.5f)), new Vector3(R(0.22f, 0.4f), R(0.1f, 0.16f), R(0.2f, 0.34f)), Quaternion.Euler(0, R(0, 180), 0), oldStone);
                if (n % 2 == 0) Ball("Stone_Moss", way, W(q.x + R(-0.25f, 0.25f), h, q.y + R(-0.2f, 0.2f)), new Vector3(R(0.2f, 0.36f), 0.05f, R(0.16f, 0.3f)), rot, moss);
                foreach (var side2 in new[] { -1f, 1f }) { var o = q + new Vector2(-dir.y, dir.x) * (side2 * R(0.85f, 1.15f)); if (roadDist(o) > 2.8f) Put(n % 3 == 0 ? fern : tuft, "Stone_Edge_Plant", way, o.x, o.y, R(0, 360), R(0.45f, 0.75f), false, false, 0.0f, 0.04f); }
            }
        }

        // ---------- Beat 6 (jumping jacks): the familiar roadside lantern ----------
        var b6 = Group("Beat6_JumpingJacks_RoadLantern", story);
        var lamp = Group("Roadside_Lantern", b6); var lp = W(lampAt, 0); var toRoad = new Vector3(0.28f, 0, -0.96f).normalized; var head = lp + toRoad * 0.85f + Vector3.up * 2.75f;
        Prim(PrimitiveType.Cylinder, "Lamp_Foot", lamp, lp + Vector3.up * 0.12f, new Vector3(0.65f, 0.12f, 0.65f), Quaternion.identity, stoneD);
        Beam("Lamp_Post", lamp, lp, lp + Vector3.up * 3.35f, 0.17f, iron); Ball("Lamp_Finial", lamp, lp + Vector3.up * 3.45f, Vector3.one * 0.26f, Quaternion.identity, iron);
        Beam("Lamp_Arm", lamp, lp + Vector3.up * 3.25f, head + Vector3.up * 0.5f, 0.1f, iron); Beam("Lamp_Brace", lamp, lp + Vector3.up * 2.7f, Vector3.Lerp(lp + Vector3.up * 3.25f, head + Vector3.up * 0.5f, 0.6f), 0.06f, iron); Beam("Lamp_Drop", lamp, head + Vector3.up * 0.5f, head + Vector3.up * 0.34f, 0.04f, metal);
        Cube("Lamp_Cap", lamp, head + Vector3.up * 0.32f, new Vector3(0.62f, 0.1f, 0.62f), Quaternion.Euler(0, 45f, 0), iron); Cube("Lamp_Tray", lamp, head + Vector3.down * 0.3f, new Vector3(0.44f, 0.08f, 0.44f), Quaternion.Euler(0, 45f, 0), iron);
        foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -1f, 1f }) { var o = Quaternion.Euler(0, 45f, 0) * new Vector3(x * 0.19f, 0, z * 0.19f); Beam("Lamp_Frame", lamp, head + o + Vector3.down * 0.28f, head + o + Vector3.up * 0.28f, 0.035f, iron); }
        for (int i = 0; i < 14; i++) Ball("Ivy", lamp, lp + new Vector3(Mathf.Cos(i * 1.4f) * 0.11f, 0.2f + i * 0.11f, Mathf.Sin(i * 1.4f) * 0.11f), new Vector3(0.18f, 0.12f, 0.18f), Quaternion.Euler(0, i * 50f, 0), moss);
        var lcol = new GameObject("Lamp_Collider", typeof(CapsuleCollider)); lcol.transform.SetParent(lamp, false); lcol.transform.position = lp; var lc = lcol.GetComponent<CapsuleCollider>(); lc.radius = 0.2f; lc.height = 3.4f; lc.center = Vector3.up * 1.7f;
        var off = Group("Lantern_Off", b6); Cube("Glass_Dim", off, head, new Vector3(0.34f, 0.52f, 0.34f), Quaternion.Euler(0, 45f, 0), glassOff);
        var lit = Group("Lantern_On", b6); Cube("Glass_Lit", lit, head, new Vector3(0.35f, 0.53f, 0.35f), Quaternion.Euler(0, 45f, 0), glow); Halo(lit, head, 2.6f, haloGold);
        { var li = new GameObject("Lantern_Light", typeof(Light)); li.transform.SetParent(lit, false); li.transform.position = head + Vector3.down * 0.15f; var l = li.GetComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.66f, 0.26f); l.range = 7.5f; l.intensity = 9f; l.shadows = LightShadows.None; }
        { var q = Prim(PrimitiveType.Quad, "Light_On_Ground", lit, new Vector3(head.x, 0.085f, head.z), new Vector3(5.2f, 5.2f, 1), Quaternion.Euler(90f, 0, 0), spill); q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
        lit.gameObject.SetActive(false);

        // ---------- Beat 7 (closing): the road that leads straight home ----------
        var b7 = Group("Beat7_Closing_RoadHome", story);
        var marker = Group("Last_Milestone", b7); var mq = Quaternion.LookRotation(new Vector3(0.5f, 0, 0.866f));
        Cube("Milestone", marker, W(mileAt, 0.5f), new Vector3(0.8f, 1.0f, 0.36f), mq, stone);
        Prim(PrimitiveType.Cylinder, "Milestone_Top", marker, W(mileAt, 1.0f), new Vector3(0.8f, 0.18f, 0.8f), mq * Quaternion.Euler(90f, 0, 0), stone);
        Prim(PrimitiveType.Quad, "Milestone_Face", marker, W(mileAt, 0.62f) + mq * Vector3.back * 0.185f, new Vector3(0.7f, 0.8f, 1), mq, mileM);
        for (int i = 0; i < 7; i++) Put(i % 2 == 0 ? flowers : tuft, "Milestone_Plant", marker, mileAt.x + R(-1.0f, 1.0f), mileAt.y + R(0.2f, 1.0f), R(0, 360), R(0.5f, 0.85f), false, false, 0.0f, 0.03f);
        var home = Group("Road_Home_Revealed", b7);
        var lights = new[] { new Vector2(-13.9f, 8.3f), new Vector2(-14.6f, 1.9f), new Vector2(-19.4f, 11.9f), new Vector2(-20.9f, 6.2f), new Vector2(-25.2f, 16.1f), new Vector2(-26.9f, 10.4f), new Vector2(-31.2f, 20.4f), new Vector2(-32.8f, 14.8f) };
        foreach (var q in lights)
        {
            Beam("Path_Light_Post", home, W(q, -0.05f), W(q, 0.9f), 0.11f, weather); Cube("Path_Light_Cap", home, W(q, 1.2f), new Vector3(0.34f, 0.07f, 0.34f), Quaternion.Euler(0, 45f, 0), woodD);
            Ball("Path_Light", home, W(q, 1.02f), Vector3.one * 0.3f, Quaternion.identity, glow); Halo(home, W(q, 1.02f), 1.7f, haloGold);
        }
        Halo(home, W(-52f, 5f, 36f), 22f, haloFar); Halo(home, W(-52f, 4f, 36f), 9f, haloGold);
        home.gameObject.SetActive(false);

        // ---------- planting ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 620; i++)
        {
            var q = new Vector2(R(-20f, 16f), R(-12f, 24f)); float rd = roadDist(q);
            if (rd < 2.9f || stoneDist(q) < 1.4f || Vector2.Distance(q, pondAt) < pondR + 1.5f) continue;
            if (Vector2.Distance(q, treeAt) < 5.0f || Vector2.Distance(q, ribbonAt) < 1.8f || Vector2.Distance(q, new Vector2(-10.3f, 14.8f)) < 1.4f || Vector2.Distance(q, swingAt) < 1.4f || nearView(q) || Vector2.Distance(q, lampAt) < 1.0f || Vector2.Distance(q, mileAt) < 1.1f || Vector2.Distance(q, farAt) < 2.2f) continue;
            if (q.y > -6.6f && q.y < -4.9f && q.x > -4.5f) continue;
            bool near = rd < 5f || (q.x > -11f && q.x < 10f && q.y > 3f && q.y < 15f);
            Put(i % 7 == 0 ? flowers : (!near && i % 13 == 0 ? bushes[i % 3] : (i % 5 == 0 ? fern : (!near && i % 3 == 0 ? tall : tuft))), "Meadow_Plant", plants, q.x, q.y, R(0, 360), R(0.55f, 1.0f), false, false, G(q.x, q.y), 0.04f);
        }
        Put(bench, "Pond_Bench", plants, 6.6f, 20.6f, 120f, 1.6f, false, true, 0.0f);

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_PauseByTree", new Vector2(1.2f, 6.0f), treeAt);
        Anchor(spots, "Spot_Beat2_ReachRibbon", new Vector2(-10.25f, 14.85f), ribbonAt);
        Anchor(spots, "Spot_Beat3_PickPhoto", new Vector2(7.4f, 12.3f), photoAt);
        Anchor(spots, "Spot_Beat4_LookLeft", viewL, pondAt);
        Anchor(spots, "Spot_Beat4_LookRight", viewR, pondAt);
        Anchor(spots, "Spot_Beat5_StonesStart", new Vector2(6.8f, 11.2f), stones[1]);
        Anchor(spots, "Spot_Beat5_StonesEnd", new Vector2(-3.8f, 4.5f), lampAt);
        Anchor(spots, "Spot_Beat6_Lantern", new Vector2(-5.2f, 4.1f), lampAt);
        Anchor(spots, "Spot_Beat7_RoadHome", lookAt, new Vector2(-24f, 14f));
        StoryCam(cams, "Cam_D18_Opening", W(9.8f, 5.8f, -2.4f), W(3.2f, 2.3f, 15.4f), 54f);
        StoryCam(cams, "Cam_D18_Ribbon", W(-14.4f, 3.4f, 8.6f), W(-7.0f, 2.1f, 14.8f), 44f);
        StoryCam(cams, "Cam_D18_Photo", W(3.8f, 3.4f, 8.0f), W(8.9f, 0.9f, 13.5f), 46f);
        StoryCam(cams, "Cam_D18_AcrossPond", W(4.6f, 3.9f, 8.2f), W(18.5f, 0.9f, 19.0f), 48f);
        StoryCam(cams, "Cam_D18_StonePath", W(10.6f, 5.2f, 3.4f), W(0.8f, 0.2f, 8.4f), 46f);
        StoryCam(cams, "Cam_D18_Lantern", W(-0.2f, 3.4f, -1.6f), W(-6.2f, 2.0f, 5.6f), 46f);
        StoryCam(cams, "Cam_D18_Closing", W(3.6f, 4.8f, -2.4f), W(-22f, 1.4f, 13.6f), 46f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day18 built; cleared=" + cleared;
    }
}
#endif
