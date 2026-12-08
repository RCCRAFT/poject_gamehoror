using UnityEditor;
using UnityEngine;

public static class InspectShot
{
    public static void Stage(float x, float y, float z, float size, float yaw, float pitch, bool sceneLighting)
    {
        foreach (SceneView v in SceneView.sceneViews)
        {
            v.sceneLighting = sceneLighting;
            v.showGrid = false;
            v.drawGizmos = false;
            v.LookAt(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, 0), size, false);
            v.Repaint();
        }
        Debug.Log("INSPECT pivot=" + x + "," + y + "," + z + " size=" + size + " sceneLighting=" + sceneLighting);
    }

    public static void Ortho(float x, float y, float z, float size, float yaw, float pitch)
    {
        foreach (SceneView v in SceneView.sceneViews)
        {
            v.sceneLighting = false;
            v.showGrid = false;
            v.drawGizmos = false;
            v.LookAt(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, 0), size, true);
            v.Repaint();
        }
        Debug.Log("INSPECT ortho pivot=" + x + "," + y + "," + z + " size=" + size);
    }
}
