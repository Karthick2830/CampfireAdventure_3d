#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CampfireAdventure.GreyboxTest;

// TEMPORARY editor-only walk of a short custom route during Play mode (e.g. climbing the watchtower stairs).
public static class GreyboxRouteTest
{
    static readonly List<Vector3> pts = new List<Vector3>();
    static int idx; static GreyboxPlayerTestMover mover; static Transform player; static float lastT; static Vector3 lastPos;
    public static string Status = "idle"; static string heights = "";

    public static string Begin(Vector3[] route)
    {
        pts.Clear(); pts.AddRange(route); idx = 1;
        player = GameObject.Find("GreyboxTestPlayer").transform; mover = player.GetComponent<GreyboxPlayerTestMover>();
        heights = ""; mover.TeleportTo(pts[0]); mover.UseScriptedInput = true; mover.ScriptedSprint = false;
        lastT = Time.time; lastPos = player.position; Status = "running";
        EditorApplication.update -= Tick; EditorApplication.update += Tick; return Status;
    }

    static void Finish(string why)
    {
        EditorApplication.update -= Tick; if (mover) { mover.UseScriptedInput = false; mover.ScriptedInput = Vector2.zero; }
        Status = "DONE(" + why + ") reached=" + idx + "/" + pts.Count + " at " + (player ? player.position.ToString("0.00") : "-") + " heights=" + heights;
    }

    static void Tick()
    {
        if (!Application.isPlaying || player == null) { Finish("playmode ended"); return; }
        EditorApplication.QueuePlayerLoopUpdate();   // keep frames coming when the Editor window is not focused
        if (idx >= pts.Count) { Finish("route complete"); return; }
        var d = pts[idx] - player.position; d.y = 0;
        if (d.magnitude < 0.7f) { heights += player.position.y.ToString("0.0") + " "; idx++; lastT = Time.time; lastPos = player.position; return; }
        var cam = Camera.main.transform; var f = cam.forward; f.y = 0; f.Normalize(); var r = new Vector3(f.z, 0, -f.x); d.Normalize();
        mover.ScriptedInput = new Vector2(Vector3.Dot(d, r), Vector3.Dot(d, f));
        if (Time.time - lastT > 3f)
        {
            if ((player.position - lastPos).magnitude < 0.5f) { Finish("stuck"); return; }
            lastT = Time.time; lastPos = player.position;
        }
    }
}
#endif
