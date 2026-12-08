using UnityEngine;
using System.IO;

public static class PreviewShot
{
    static RenderTexture rt;

    public static void SetAmbient(float sr, float sg, float sb, float er, float eg, float eb, float gr, float gg, float gb)
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(sr, sg, sb);
        RenderSettings.ambientEquatorColor = new Color(er, eg, eb);
        RenderSettings.ambientGroundColor = new Color(gr, gg, gb);
        DynamicGI.UpdateEnvironment();
        Debug.Log("AMBIENT sky=" + sr + "," + sg + "," + sb + " eq=" + er + "," + eg + "," + eb + " gnd=" + gr + "," + gg + "," + gb);
    }

    public static void ShotAmb(string name, float x, float y, float z, float yaw, float pitch, float fov, float eqScale)
    {
        var baseSky = new Color(0.060f, 0.078f, 0.118f);
        var baseEq = new Color(0.034f, 0.038f, 0.052f);
        var baseGnd = new Color(0.014f, 0.016f, 0.022f);
        SetAmbient(baseSky.r * eqScale, baseSky.g * eqScale, baseSky.b * eqScale,
                   baseEq.r * eqScale, baseEq.g * eqScale, baseEq.b * eqScale,
                   baseGnd.r * eqScale, baseGnd.g * eqScale, baseGnd.b * eqScale);
        Shot(name, x, y, z, yaw, pitch, fov);
    }

    public static void Shot(string name, float x, float y, float z, float yaw, float pitch, float fov)
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogWarning("PREVIEW no Camera.main"); return; }
        var parent = cam.transform.parent;
        var lp = cam.transform.localPosition;
        var lr = cam.transform.localRotation;
        var oldFov = cam.fieldOfView;
        cam.transform.SetParent(null, true);
        cam.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, 0f));
        cam.fieldOfView = fov;

        int W = 1600, H = 900;
        if (rt == null) rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;

        var bytes = tex.EncodeToPNG();
        string path = Path.Combine(Application.dataPath, "..", name);
        File.WriteAllBytes(path, bytes);
        Object.DestroyImmediate(tex);

        cam.targetTexture = null;
        cam.transform.SetParent(parent, false);
        cam.transform.localPosition = lp;
        cam.transform.localRotation = lr;
        cam.fieldOfView = oldFov;
        Debug.Log("PREVIEW shot=" + path);
    }
}
