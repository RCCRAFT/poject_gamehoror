using UnityEditor;
using UnityEngine;

public static class ShotCam
{
    public static void Stage(float x, float y, float z, float size, float yaw, float pitch)
    {
        foreach (SceneView v in SceneView.sceneViews)
        {
            v.LookAt(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, 0), size, false);
            v.Repaint();
        }
        Debug.Log("SHOTCAM pivot=" + x + "," + y + "," + z + " size=" + size + " yaw=" + yaw + " pitch=" + pitch);
    }
}
