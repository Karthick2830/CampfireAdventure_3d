#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static EnvArtDay01Story;

// A ring of low-poly mountains just outside the edge of the map (the ground ends at about +-250 m), two rows deep,
// with a green foot, grey rock and snow caps. Visual only: no colliders, no shadows, so the world, the paths and the
// navigation mesh are untouched. The meshes are saved as assets; the ring is rebuilt (not duplicated) on every run.
public static class EnvArtMountains
{
    const string MeshFolder = "Assets/_Project/Art/Meshes/Mountains";
    const int Variants = 6;

    [MenuItem("Tools/Environment Art/Add Mountain Ring")]
    public static string Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "CampfireWorld_Greybox") return "open CampfireWorld_Greybox first";
        string backup = scene.path.Replace(".unity", "_PreMountains_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);

        if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/_Project/Art/Meshes", "Mountains");
        var foot = Lit("M_Env_MountainFoot", new Color(0.26f, 0.4f, 0.24f)); var rock = Lit("M_Env_MountainRock", new Color(0.5f, 0.5f, 0.47f));
        var snow = Lit("M_Env_MountainSnow", new Color(0.94f, 0.96f, 0.98f));
        foreach (var m in new[] { foot, rock, snow }) { m.SetFloat("_Smoothness", 0f); EditorUtility.SetDirty(m); }

        var meshes = new Mesh[Variants];
        for (int i = 0; i < Variants; i++)
        {
            string path = MeshFolder + "/Mountain_" + (i + 1).ToString("00") + ".asset";
            var built = Build(1000 + i * 37, "Mountain_" + (i + 1).ToString("00"));
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null) { AssetDatabase.CreateAsset(built, path); saved = built; }
            else { EditorUtility.CopySerialized(built, saved); Object.DestroyImmediate(built); }
            meshes[i] = saved;
        }

        var env = GameObject.Find("Environment").transform;
        var old = env.Find("Mountain_Ring"); if (old) Object.DestroyImmediate(old.gameObject);
        var ring = Group("Mountain_Ring", env);
        var rng = new System.Random(77); float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        int count = 0;
        // front row hugs the map edge; the back row is taller and fills the gaps
        foreach (var row in new[] { (half: 335f, step: 62f, radius: new Vector2(55f, 75f), height: new Vector2(65f, 115f), baseY: -9f),
                                    (half: 410f, step: 95f, radius: new Vector2(85f, 115f), height: new Vector2(120f, 185f), baseY: -14f) })
        {
            float perimeter = row.half * 8f; int n = Mathf.RoundToInt(perimeter / row.step);
            for (int i = 0; i < n; i++)
            {
                float u = (i + R(-0.25f, 0.25f)) / n * 4f; int side = Mathf.FloorToInt(u) % 4; float along = (u - Mathf.Floor(u)) * 2f - 1f; // -1..1 along this side
                Vector2 p = side == 0 ? new Vector2(along, -1f) : side == 1 ? new Vector2(1f, along) : side == 2 ? new Vector2(-along, 1f) : new Vector2(-1f, -along);
                p *= row.half; p += new Vector2(R(-8f, 8f), R(-8f, 8f));
                var go = new GameObject("Mountain_" + (++count)); go.transform.SetParent(ring, false);
                float rad = R(row.radius.x, row.radius.y), h = R(row.height.x, row.height.y);
                go.transform.position = new Vector3(p.x, row.baseY, p.y); go.transform.rotation = Quaternion.Euler(0f, R(0f, 360f), 0f);
                go.transform.localScale = new Vector3(rad, h, rad);
                go.AddComponent<MeshFilter>().sharedMesh = meshes[rng.Next(Variants)];
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { foot, rock, snow };
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic);
            }
        }

        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "mountain ring built: " + count + " mountains, " + Variants + " shapes";
    }

    // One mountain on a unit base and unit height: a main peak with two lower shoulders, flat shaded, in three parts
    // (submeshes): green foot, rock, snow. Its base is sunk below the ground line so no gap shows.
    static Mesh Build(int seed, string name)
    {
        var rng = new System.Random(seed); float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        var verts = new List<Vector3>(); var normals = new List<Vector3>(); var parts = new[] { new List<int>(), new List<int>(), new List<int>() };

        void Cone(Vector2 centre, float radius, float height)
        {
            const int rings = 5; int segs = 9 + rng.Next(3);
            var grid = new Vector3[rings + 1, segs];
            for (int k = 0; k <= rings; k++)
                for (int s = 0; s < segs; s++)
                {
                    float t = k / (float)rings;
                    float angle = (s + R(-0.25f, 0.25f)) * Mathf.PI * 2f / segs;
                    float r = radius * t * (k == 0 ? 0f : 1f + R(-0.2f, 0.25f));
                    float y = k == rings ? -0.3f : height * (1f - Mathf.Pow(t, 1.25f)) + (k == 0 ? 0f : height * R(-0.07f, 0.07f));
                    grid[k, s] = new Vector3(centre.x + Mathf.Cos(angle) * r, y, centre.y + Mathf.Sin(angle) * r);
                }
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 mid = (a + b + c) / 3f, n = Vector3.Cross(b - a, c - a);
                Vector3 outward = new Vector3(mid.x - centre.x, 0f, mid.z - centre.y);
                if (Vector3.Dot(n, outward) < 0f) { var tmp = b; b = c; c = tmp; n = -n; }
                n.Normalize();
                int part = mid.y > height * 0.66f ? 2 : mid.y < height * 0.22f ? 0 : 1;
                int i0 = verts.Count; verts.Add(a); verts.Add(b); verts.Add(c); normals.Add(n); normals.Add(n); normals.Add(n);
                parts[part].Add(i0); parts[part].Add(i0 + 1); parts[part].Add(i0 + 2);
            }
            for (int s = 0; s < segs; s++)
            {
                int s2 = (s + 1) % segs;
                Tri(grid[0, s], grid[1, s2], grid[1, s]);
                for (int k = 1; k < rings; k++) { Tri(grid[k, s], grid[k, s2], grid[k + 1, s]); Tri(grid[k, s2], grid[k + 1, s2], grid[k + 1, s]); }
            }
        }

        Cone(Vector2.zero, 1f, 1f);
        for (int i = 0; i < 2; i++)
        {
            float a = R(0f, Mathf.PI * 2f) + i * Mathf.PI; float d = R(0.55f, 0.8f);
            Cone(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d, R(0.5f, 0.7f), R(0.45f, 0.75f));
        }

        var mesh = new Mesh { name = name, subMeshCount = 3 };
        mesh.SetVertices(verts); mesh.SetNormals(normals);
        for (int i = 0; i < 3; i++) mesh.SetTriangles(parts[i], i);
        mesh.RecalculateBounds();
        return mesh;
    }
}
#endif
