#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CampfireAdventure.GreyboxTest;

// TEMPORARY editor-only automated walk of the full greybox route (run during Play mode).
public static class GreyboxWalkthroughTest
{
    static List<Vector3> pts = new List<Vector3>();
    static int idx; static Transform player; static GreyboxPlayerTestMover mover; static Camera cam;
    static Vector3 lastPos; static float lastT; static float startT;
    public static string Status = "idle";
    static readonly List<string> Issues = new List<string>();
    static readonly HashSet<int> Visited = new HashSet<int>();
    static Transform[] wps;

    public static string Begin(float timeScale)
    {
        pts.Clear(); Issues.Clear(); Visited.Clear(); idx = 0;
        var paths = GameObject.Find("Environment/Ground/Paths").transform;
        var legs = new List<Transform>(); foreach (Transform t in paths) legs.Add(t);
        legs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        foreach (var leg in legs) foreach (Transform seg in leg) if (seg.name.StartsWith("Seg_")) pts.Add(seg.position);
        var w = new List<Transform>(); foreach (Transform t in GameObject.Find("Waypoints").transform) w.Add(t);
        w.Sort((a, b) => string.CompareOrdinal(a.name, b.name)); wps = w.ToArray();
        player = GameObject.Find("GreyboxTestPlayer").transform; mover = player.GetComponent<GreyboxPlayerTestMover>(); cam = Camera.main;
        mover.TeleportTo(GameObject.Find("PlayerSpawn_Day01").transform.position);
        mover.UseScriptedInput = true; mover.ScriptedSprint = true;
        Time.timeScale = timeScale; lastPos = player.position; lastT = Time.time; startT = Time.time;
        Status = "running"; EditorApplication.update -= Tick; EditorApplication.update += Tick;
        return "points=" + pts.Count;
    }

    static void Finish(string why)
    {
        EditorApplication.update -= Tick; mover.UseScriptedInput = false; mover.ScriptedInput = Vector2.zero; Time.timeScale = 1f;
        Status = "DONE(" + why + ") reachedPoints=" + idx + "/" + pts.Count + " daysVisited=" + Visited.Count + "/20 simTime=" + (Time.time - startT).ToString("0") + "s issues=" + Issues.Count + " :: " + string.Join(" | ", Issues);
    }

    static void Tick()
    {
        if (!Application.isPlaying || player == null) { Finish("playmode ended"); return; }
        EditorApplication.QueuePlayerLoopUpdate();   // keep frames coming when the Editor window is not focused
        for (int i = 0; i < wps.Length; i++) if (!Visited.Contains(i) && Vector2.Distance(new Vector2(wps[i].position.x, wps[i].position.z), new Vector2(player.position.x, player.position.z)) < 7f) Visited.Add(i);
        if (player.position.y < -3f) { Issues.Add("FELL below map near pt " + idx + " " + player.position); Finish("fell"); return; }
        if (idx >= pts.Count) { Finish("route complete"); return; }
        Vector3 d = pts[idx] - player.position; d.y = 0;
        if (d.magnitude < 2.5f) { idx++; lastPos = player.position; lastT = Time.time; return; }
        Vector3 fwd = cam.transform.forward; fwd.y = 0; fwd.Normalize(); Vector3 right = new Vector3(fwd.z, 0, -fwd.x);
        d.Normalize(); mover.ScriptedInput = new Vector2(Vector3.Dot(d, right), Vector3.Dot(d, fwd));
        if (Time.time - lastT > 3f)
        {
            if ((player.position - lastPos).magnitude < 1.5f)
            {
                Issues.Add("STUCK pt " + idx + " at (" + player.position.x.ToString("0") + "," + player.position.z.ToString("0") + ")");
                idx++;
            }
            lastPos = player.position; lastT = Time.time;
        }
        if (Time.time - startT > 400f) Finish("timeout");
    }
}
#endif
