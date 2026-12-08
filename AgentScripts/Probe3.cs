using UnityEngine;
using System.Text;

public static class Probe3
{
    static string Path(Transform t)
    {
        string s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    public static string Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("PROBE3");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            var b = r.bounds;
            var c = b.center;
            if (c.x < 78f || c.x > 116f) continue;
            if (c.z < 12f || c.z > 52f) continue;
            if (b.size.x < 1.5f && b.size.y < 1.5f) continue;
            string mat = r.sharedMaterial != null ? r.sharedMaterial.name : "";
            sb.AppendLine("OBJ " + Path(r.transform) + " c=" + c.ToString("F2") +
                          " size=" + b.size.ToString("F2") + " mat=" + mat +
                          " active=" + r.gameObject.activeInHierarchy + " en=" + r.enabled);
        }
        return sb.ToString();
    }
}
