using UnityEngine;

public static class DumpTown
{
    public static void Run()
    {
        var root = GameObject.Find("TownRow");
        if (root == null) { Debug.Log("DUMP no TownRow"); return; }
        foreach (Transform t in root.transform)
        {
            Debug.Log("TOWN " + t.name + " pos=" + t.position.ToString("F2") + " euler=" + t.eulerAngles.ToString("F1"));
        }
    }
}
