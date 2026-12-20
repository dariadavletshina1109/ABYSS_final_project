using System;
using System.Collections;
using System.IO;
using Abyss;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class AbyssPlayCheck
{
    const string Running = "Abyss.PlayCheck.Running";
    static IEnumerator steps;
    static double deadline;

    static AbyssPlayCheck()
    {
        EditorApplication.playModeStateChanged += PlayModeChanged;
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/ABYSS.unity");
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
        SessionState.SetBool(Running, true);
        EditorApplication.EnterPlaymode();
    }

    static void PlayModeChanged(PlayModeStateChange change)
    {
        if (!SessionState.GetBool(Running, false) || change != PlayModeStateChange.EnteredPlayMode) return;
        steps = Check();
        deadline = EditorApplication.timeSinceStartup + 70;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("ABYSS play check");
            if (!steps.MoveNext()) Finish(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Finish(1);
        }
    }

    static void Finish(int status)
    {
        EditorApplication.update -= Tick;
        SessionState.EraseBool(Running);
        Debug.Log("ABYSS play check exit " + status);
        EditorApplication.Exit(status);
    }

    static IEnumerator Check()
    {
        Directory.CreateDirectory("docs");
        var flow = Object.FindAnyObjectByType<GameFlow>();
        var player = Object.FindAnyObjectByType<FirstPerson>();
        var platform = Object.FindAnyObjectByType<MovingPlatform>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        mouse.MakeCurrent();
        keyboard.MakeCurrent();
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Application.runInBackground = true;
        Require(!flow.IsPlaying && GameObject.Find("Start Screen"), "start screen");
        Capture("screenshot-start.png");
        for (float until = Time.unscaledTime + .5f; Time.unscaledTime < until;) yield return null;
        GameObject.Find("PLAY").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Require(flow.IsPlaying, "PLAY button");
        Teleport(player, new Vector3(0,.04f,4f));
        for (float until = Time.time + .2f; Time.time < until;) yield return null;
        float originalYaw = player.transform.eulerAngles.y;
        InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(50, 0));
        yield return null;
        yield return null;
        Require(Mathf.Abs(Mathf.DeltaAngle(originalYaw, player.transform.eulerAngles.y)) > 2f, "mouse look");
        player.transform.rotation = Quaternion.identity;
        float baseY = player.transform.position.y;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.Space));
        float highest = baseY;
        for (float until = Time.time + .66f; Time.time < until;)
        {
            highest = Mathf.Max(highest, player.transform.position.y);
            yield return null;
        }
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        for (float until = Time.time + .33f; Time.time < until;) yield return null;
        Require(highest > baseY + 1.1f && player.transform.position.z > 7.5f &&
            Mathf.Abs(player.transform.position.y - .2f) < .17f, "WASD and Space cross the first gap");
        Capture("screenshot-platforms.png");

        Teleport(player, platform.transform.position + Vector3.up * .05f);
        float shuttleStart = platform.transform.position.z;
        for (float until = Time.time + 2.1f; Time.time < until;) yield return null;
        Require(Mathf.Abs(shuttleStart - platform.transform.position.z) > 1.5f &&
            Mathf.Abs(platform.transform.position.z - player.transform.position.z) < .65f, "shuttle carries player");

        Teleport(player, new Vector3(0, -21, 0));
        for (float until = Time.time + .32f; Time.time < until;) yield return null;
        Require(Mathf.Abs(player.transform.position.z) < .15f, "fall returns to arrival");

        Teleport(player, new Vector3(0, 1.20f, 49.1f));
        for (float until = Time.time + .3f; Time.time < until;) yield return null;
        var notice = GameObject.Find("Notice").GetComponent<UnityEngine.UI.Text>();
        Require(notice.text.Contains("CHECKPOINT"), "checkpoint trigger and HUD");
        Capture("screenshot-chamber.png");
        Teleport(player, new Vector3(0, -21, 0));
        for (float until = Time.time + .32f; Time.time < until;) yield return null;
        Require(Mathf.Abs(player.transform.position.z - 49.5f) < .25f, "checkpoint respawn");

        FallingBlock falling = null;
        for (float until = Time.time + 5f; Time.time < until && (!falling || falling.transform.position.y < 5.5f);)
        {
            falling = Object.FindAnyObjectByType<FallingBlock>();
            yield return null;
        }
        Require(falling && falling.transform.position.y >= 5.5f && falling.GetComponent<Rigidbody>().useGravity, "Instantiate and Rigidbody");
        var point = falling.transform.position;
        Teleport(player, new Vector3(point.x, 1.19f, point.z));
        for (float until = Time.time + 1.4f; Time.time < until;) yield return null;
        Require(Mathf.Abs(player.transform.position.z - 49.5f) < .25f, "block contact causes respawn");
        for (float until = Time.time + 4.3f; Time.time < until && falling;) yield return null;
        Require(!falling, "Destroy removes the spawned block");

        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        for (float until = Time.unscaledTime + .24f; Time.unscaledTime < until;) yield return null;
        Require(!flow.IsPlaying && GameObject.Find("Pause Screen"), "Escape pause");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        GameObject.Find("RESUME").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Require(flow.IsPlaying, "resume button");

        Teleport(player, new Vector3(0, 3.06f, 90.05f));
        Capture("screenshot-exit.png");
        for (float until = Time.time + .24f; Time.time < until;) yield return null;
        Teleport(player, new Vector3(0, 3.06f, 91.22f));
        for (float until = Time.unscaledTime + .35f; Time.unscaledTime < until;) yield return null;
        Require(!flow.IsPlaying && GameObject.Find("Completion Screen"), "finish trigger and completion screen");
        Capture("screenshot-complete.png");
        for (float until = Time.unscaledTime + .55f; Time.unscaledTime < until;) yield return null;
        GameObject.Find("RESTART").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        for (float until = Time.unscaledTime + .7f; Time.unscaledTime < until;) yield return null;
        Require(GameObject.Find("Start Screen"), "restart loads a fresh run");
        InputSystem.RemoveDevice(keyboard);
        InputSystem.RemoveDevice(mouse);
    }

    static void Teleport(FirstPerson player, Vector3 at)
    {
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.position = at;
        controller.enabled = true;
        Physics.SyncTransforms();
    }

    static void Capture(string file)
    {
        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            ScreenCapture.CaptureScreenshot(Path.Combine("docs", file));
    }

    static void Require(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException("ABYSS play check failed: " + name);
        Debug.Log("ABYSS play check passed: " + name);
    }
}
