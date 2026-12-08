using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Automated Play Mode check for the Kampung map: drives the first-person
// controller with synthetic input, captures frames and reports the results.
public class KampungPlaytestRuntime : MonoBehaviour
{
    const string Root = @"C:\Users\fazri\My project";
    const int W = 1600, H = 900;

    Transform player;
    CharacterController cc;
    Keyboard kb;
    Mouse mouse;

    string phase = "";
    Vector3 startPos;
    float groundY;
    float peakY;
    int shots;
    int frames;
    float started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Requested()) return;
        // the harness runs while the editor window is in the background, so the
        // player loop has to keep ticking or every WaitForSeconds stalls
        Application.runInBackground = true;
        var go = new GameObject("KampungPlaytestRuntime");
        DontDestroyOnLoad(go);
        go.AddComponent<KampungPlaytestRuntime>();
    }

    static bool Requested()
    {
#if UNITY_EDITOR
        return UnityEditor.SessionState.GetBool("KampungAutoPlaytest", false);
#else
        return Array.IndexOf(Environment.GetCommandLineArgs(), "-kampungPlaytest") >= 0;
#endif
    }

    void Start()
    {
        player = GameObject.Find("Player") != null ? GameObject.Find("Player").transform : null;
        cc = player != null ? player.GetComponent<CharacterController>() : null;
        kb = Keyboard.current;
        mouse = Mouse.current;
        Debug.Log("PLAYTEST start scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
            + " player=" + (player != null) + " keyboard=" + (kb != null) + " mouse=" + (mouse != null)
            + " camera=" + (Camera.main != null));
        StartCoroutine(Run());
    }

    void Update()
    {
        if (player == null) return;
        frames++;
        if (started <= 0f) started = Time.realtimeSinceStartup;
        peakY = Mathf.Max(peakY, player.position.y);
        if (kb == null) return;
        switch (phase)
        {
            case "walk":
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W));
                break;
            case "run":
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W, Key.LeftShift));
                break;
            case "jump":
                // alternate press/release so wasPressedThisFrame always fires
                InputSystem.QueueStateEvent(kb,
                    Time.frameCount % 2 == 0 ? new KeyboardState(Key.Space) : new KeyboardState());
                break;
            default:
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                break;
        }
        if (phase == "look" && mouse != null)
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(5f, 0f));
    }

    IEnumerator Run()
    {
        yield return new WaitForSeconds(0.8f);
        startPos = player.position;
        groundY = player.position.y;
        peakY = groundY;
        yield return Shot("Play_Start.png");

        // look down the road to check the tree corridor
        player.rotation = Quaternion.Euler(0f, 272f, 0f);
        yield return new WaitForSeconds(0.25f);
        yield return Shot("Play_Road.png");

        // and down at the verge to check the grass tufts and shrubs
        player.rotation = Quaternion.Euler(24f, 272f, 0f);
        yield return new WaitForSeconds(0.25f);
        yield return Shot("Play_Grass.png");
        player.rotation = Quaternion.Euler(24f, 32f, 0f);
        yield return new WaitForSeconds(0.2f);
        yield return Shot("Play_Grass2.png");
        player.rotation = Quaternion.Euler(24f, 152f, 0f);
        yield return new WaitForSeconds(0.2f);
        yield return Shot("Play_Grass3.png");

        // keep the movement test on rails even if a stray mouse delta lands
        player.rotation = Quaternion.Euler(0f, 184f, 0f);

        // jump on open ground before touching the fence
        Vector3 beforeJump = player.position;
        peakY = beforeJump.y;
        phase = "jump";
        yield return new WaitForSeconds(0.35f);
        phase = "";
        yield return new WaitForSeconds(0.8f);
        Debug.Log("PLAYTEST jump rise=" + (peakY - beforeJump.y).ToString("F2")
            + " grounded=" + (cc != null && cc.isGrounded));

        player.rotation = Quaternion.Euler(0f, 184f, 0f);
        phase = "walk";
        yield return new WaitForSeconds(2.0f);
        phase = "";
        yield return new WaitForSeconds(0.25f);
        Vector3 afterWalk = player.position;
        Debug.Log("PLAYTEST walk from " + F(startPos) + " to " + F(afterWalk)
            + " distance=" + Vector3.Distance(startPos, afterWalk).ToString("F2")
            + " grounded=" + (cc != null && cc.isGrounded));
        yield return Shot("Play_Walk.png");

        // keep pushing forward into the boundary fence; it should stop the player
        phase = "walk";
        yield return new WaitForSeconds(1.5f);
        phase = "";
        yield return new WaitForSeconds(0.25f);
        Vector3 atFence = player.position;
        Debug.Log("PLAYTEST fence z=" + atFence.z.ToString("F2")
            + " blocked=" + (atFence.z > 9.5f)
            + " moved=" + Vector3.Distance(afterWalk, atFence).ToString("F2"));

        phase = "look";
        yield return new WaitForSeconds(1.2f);
        phase = "";
        Debug.Log("PLAYTEST look yaw=" + player.eulerAngles.y.ToString("F1"));
        yield return Shot("Play_Look.png");

        phase = "run";
        yield return new WaitForSeconds(1.5f);
        phase = "";
        Vector3 afterRun = player.position;
        Debug.Log("PLAYTEST run distance=" + Vector3.Distance(beforeJump, afterRun).ToString("F2"));

        // ---- warung shopfront: step onto the slab and get blocked by the goods
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(-34f, 0.16f, 19.9f);
            player.rotation = Quaternion.Euler(0f, 0f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.4f);
        Vector3 shopStart = player.position;
        phase = "walk";
        yield return new WaitForSeconds(1.6f);
        phase = "";
        yield return new WaitForSeconds(0.25f);
        Vector3 atShop = player.position;
        Debug.Log("PLAYTEST warung from " + F(shopStart) + " to " + F(atShop)
            + " slab_y=" + atShop.y.ToString("F2")
            + " blocked=" + (atShop.z > 22.6f && atShop.z < 24.2f));
        yield return Shot("Play_Warung.png");

        // ---- house B: walk in through its gate and hit the front wall
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(-19.5f, 0.60f, 13.2f);
            player.rotation = Quaternion.Euler(0f, 180f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.4f);
        Vector3 bStart = player.position;
        phase = "walk";
        yield return new WaitForSeconds(2.2f);
        phase = "";
        yield return new WaitForSeconds(0.25f);
        Vector3 atHouseB = player.position;
        Debug.Log("PLAYTEST houseB from " + F(bStart) + " to " + F(atHouseB)
            + " blocked=" + (atHouseB.z > 2.8f && atHouseB.z < 4.2f));

        // step back into the yard so the frame shows the neighbour's facade
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(-19.5f, 0.60f, 9.0f);
            player.rotation = Quaternion.Euler(0f, 180f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_HouseB.png");

        // ---- warteg across the road, framed on its own
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(-1.6f, 0.30f, 13.0f);
            player.rotation = Quaternion.Euler(-5f, 0f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.6f);
        yield return Shot("Play_RukoWarteg.png");

        // second pair (workshop + phone shop) from an angle down the road
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(11.0f, 0.30f, 10.5f);
            player.rotation = Quaternion.Euler(-4f, 58f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_RukoRow.png");

        // ---- walk straight into the workshop front: the wall must stop us
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(22.0f, 0.30f, 20.4f);
            player.rotation = Quaternion.Euler(0f, 0f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.45f);
        Vector3 shopFrontStart = player.position;
        phase = "walk";
        yield return new WaitForSeconds(1.8f);
        phase = "";
        yield return new WaitForSeconds(0.25f);
        Vector3 atShopFront = player.position;
        Debug.Log("PLAYTEST ruko from " + F(shopFrontStart) + " to " + F(atShopFront)
            + " blocked=" + (atShopFront.z > 21.6f && atShopFront.z < 22.6f));

        // close view of the phone shop facade and its balcony
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(28.8f, 0.30f, 17.4f);
            player.rotation = Quaternion.Euler(-3f, 0f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_RukoCell.png");

        // and the minimarket + laundry pair past the junction, 1.25 m apart
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(48.6f, 0.30f, 16.6f);
            player.rotation = Quaternion.Euler(-2f, 0f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_RukoIndo.png");

        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(57.2f, 0.30f, 16.6f);
            player.rotation = Quaternion.Euler(-2f, 0f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_RukoLaundry.png");

        // ---- town row: north shops (Berkah Cell .. Toko Elektronik)
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(62f, 0.30f, 12.4f);
            player.rotation = Quaternion.Euler(-2f, 24f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_Town_Shops.png");

        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(92f, 0.30f, 12.6f);
            player.rotation = Quaternion.Euler(-2f, 14f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_Town_ShopsEast.png");

        // workshop pair on the west end of the north shoulder
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(-51f, 0.30f, 12.8f);
            player.rotation = Quaternion.Euler(-2f, -14f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_Town_Bengkel.png");

        // ---- town row: south houses
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(56f, 0.30f, 13.4f);
            player.rotation = Quaternion.Euler(-2f, 158f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_Town_Houses.png");

        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(91f, 0.30f, 13.4f);
            player.rotation = Quaternion.Euler(-2f, 162f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_Town_HousesEast.png");

        // ---- the closed kontrakan on the corner lot before the junction
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(27f, 0.30f, 12.6f);
            player.rotation = Quaternion.Euler(-2f, 180f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_Town_Kontrakan.png");

        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(27f, 0.30f, 9.6f);
            player.rotation = Quaternion.Euler(-4f, 180f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_Town_KontrakanClose.png");

        // ---- walk straight into the kontrakan front: the wall must stop us
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(27f, 0.30f, 12.0f);
            player.rotation = Quaternion.Euler(0f, 180f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.45f);
        Vector3 kontrakanStart = player.position;
        phase = "walk";
        yield return new WaitForSeconds(2.2f);
        phase = "";
        yield return new WaitForSeconds(0.25f);
        Vector3 atKontrakan = player.position;
        Debug.Log("PLAYTEST kontrakan from " + F(kontrakanStart) + " to " + F(atKontrakan)
            + " blocked=" + (atKontrakan.z > 5.4f && atKontrakan.z < 6.2f));

        // ---- walk straight into Berkah Cell: the shopfront must stop the player
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(70f, 0.30f, 16.0f);
            player.rotation = Quaternion.Euler(0f, 0f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.45f);
        Vector3 townStart = player.position;
        phase = "walk";
        yield return new WaitForSeconds(2.0f);
        phase = "";
        yield return new WaitForSeconds(0.25f);
        Vector3 atTown = player.position;
        Debug.Log("PLAYTEST townShop from " + F(townStart) + " to " + F(atTown)
            + " blocked=" + (atTown.z > 24.0f && atTown.z < 25.4f));

        // and into the tiled-roof house on the south shoulder
        if (cc != null)
        {
            cc.enabled = false;
            player.position = new Vector3(52f, 0.30f, 14.5f);
            player.rotation = Quaternion.Euler(0f, 180f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.45f);
        Vector3 houseStart = player.position;
        phase = "walk";
        yield return new WaitForSeconds(2.4f);
        phase = "";
        yield return new WaitForSeconds(0.25f);
        Vector3 atTownHouse = player.position;
        Debug.Log("PLAYTEST townHouse from " + F(houseStart) + " to " + F(atTownHouse)
            + " blocked=" + (atTownHouse.z > 6.1f && atTownHouse.z < 7.4f));

        // back to the yard for the closing frame
        if (cc != null)
        {
            cc.enabled = false;
            player.position = atFence;
            player.rotation = Quaternion.Euler(0f, 180f, 0f);
            cc.enabled = true;
        }
        yield return new WaitForSeconds(0.5f);
        yield return Shot("Play_Final.png");
        Debug.Log("PLAYTEST_FPS " + (frames / Mathf.Max(0.01f, Time.realtimeSinceStartup - started)).ToString("F1"));
        Debug.Log("PLAYTEST_DONE shots=" + shots + " final=" + F(player.position)
            + " height=" + player.position.y.ToString("F2"));
        yield return new WaitForSeconds(0.3f);
        Quit();
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        var cam = Camera.main;
        if (cam == null) { Debug.LogWarning("PLAYTEST no camera for " + name); yield break; }
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.antiAliasing = 2;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        string path = Path.Combine(Root, name);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        Destroy(rt);
        Destroy(tex);
        shots++;
        Debug.Log("PLAYTEST shot " + path);
    }

    static string F(Vector3 v) => "(" + v.x.ToString("F2") + ", " + v.y.ToString("F2") + ", " + v.z.ToString("F2") + ")";

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
