using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The story props made for the first two days had their colliders switched off, so the character walked straight through
/// posts, fence panels and crates. This gives the tall ones simple invisible boxes (in a child called "Solid"), which the
/// navigation mesh and the story stage's keep-out then respect. Safe to run again.
/// </summary>
public static class StorySetupSolids
{
    private static readonly HashSet<string> SolidProps = new HashSet<string> { "Post", "Key_Post", "Wall_Panel", "Crate", "Collect_Crate" };
    private static readonly string[] CampSolids = { "Cold_Fire_Pit", "Cooking_Frame_Fallen", "Stool_Tipped" };

    public static string Apply()
    {
        int made = 0;
        var chapter = GameObject.Find("Chapter_01_Campsite");
        if (chapter == null) return "No chapter.";
        foreach (var dayName in new[] { "Day_01_PicnicEnds", "Day_02_ForgottenCampsite" })
        {
            var day = chapter.transform.Find(dayName);
            if (day == null) continue;
            var beats = day.Find("Story_Beats");
            if (beats != null)
                foreach (var t in beats.GetComponentsInChildren<Transform>(true))
                {
                    if (t == null || t.name == "Solid" || t.name.StartsWith("Pillar_")) continue;
                    if (SolidProps.Contains(t.name) && t.GetComponentInChildren<MeshFilter>(true) != null) made += Box(t, false);
                    else if (t.name == "RockGate") made += Box(t, true);
                }
            var camp = day.Find("Forgotten_Camp");
            if (camp != null)
                foreach (var n in CampSolids)
                {
                    var t = camp.Find(n);
                    if (t != null && !HasEnabledCollider(t)) made += Box(t, false);
                }
        }
        EditorUtility.SetDirty(chapter);
        return "Solids: " + made + " boxes.";
    }

    private static bool HasEnabledCollider(Transform t)
    {
        foreach (var c in t.GetComponentsInChildren<Collider>(true)) if (c.enabled && c.name != "Solid") return true;
        return false;
    }

    // a box round the prop's meshes, in the prop's own space; for a gate, only the two pillars (the way through stays open)
    private static int Box(Transform root, bool gate)
    {
        foreach (var old in new List<Transform>(root.GetComponentsInChildren<Transform>(true)))
            if (old != null && old != root && (old.name == "Solid" || old.name.StartsWith("Pillar_"))) Object.DestroyImmediate(old.gameObject);

        bool any = false; Bounds b = new Bounds();
        foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null) continue;
            var m = f.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = m.center + Vector3.Scale(m.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var local = root.InverseTransformPoint(f.transform.TransformPoint(corner));
                if (!any) { b = new Bounds(local, Vector3.zero); any = true; } else b.Encapsulate(local);
            }
        }
        if (!any) return 0;

        if (!gate) return AddBox(root, "Solid", b.center, b.size);
        bool alongX = b.size.x * Mathf.Abs(root.lossyScale.x) >= b.size.z * Mathf.Abs(root.lossyScale.z);
        float len = alongX ? b.size.x : b.size.z, pillar = len * 0.22f;
        int made = 0;
        foreach (float side in new[] { -1f, 1f })
        {
            var centre = b.center + (alongX ? Vector3.right : Vector3.forward) * (side * (len * 0.5f - pillar * 0.5f));
            var size = alongX ? new Vector3(pillar, b.size.y, b.size.z) : new Vector3(b.size.x, b.size.y, pillar);
            made += AddBox(root, "Pillar_" + (side < 0 ? "A" : "B"), centre, size);
        }
        return made;
    }

    private static int AddBox(Transform parent, string name, Vector3 centre, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var box = go.AddComponent<BoxCollider>();
        box.center = centre; box.size = size;
        return 1;
    }
}
