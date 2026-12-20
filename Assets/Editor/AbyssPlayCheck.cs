using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Abyss;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class AbyssPlayCheck
{
    const string Running = "Abyss.PlayCheck.Running";
    static IEnumerator steps;
    static double deadline;

    static AbyssPlayCheck() => EditorApplication.playModeStateChanged += PlayModeChanged;

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/ABYSS.unity");
        var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        var view = (EditorWindow)ScriptableObject.CreateInstance(type);
        view.titleContent = new GUIContent("ABYSS Game View");
        view.position = new Rect(40, 45, 1280, 805);
        view.ShowUtility();
        view.Focus();
        SessionState.SetBool(Running, true);
        EditorApplication.EnterPlaymode();
    }

    static void PlayModeChanged(PlayModeStateChange change)
    {
        if (!SessionState.GetBool(Running, false) || change != PlayModeStateChange.EnteredPlayMode) return;
        try { SelectWideGameView(); }
        catch (Exception error) { Debug.LogWarning("Game View size selection unavailable: " + error.Message); }
        steps = Check();
        deadline = EditorApplication.timeSinceStartup + 100;
        EditorApplication.update += Tick;
    }

    static void SelectWideGameView()
    {
        var assembly = typeof(EditorWindow).Assembly;
        var viewType = assembly.GetType("UnityEditor.GameView");
        var sizes = assembly.GetType("UnityEditor.GameViewSizes");
        var singleton = sizes.BaseType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
        var group = sizes.GetProperty("currentGroup").GetValue(singleton);
        var groupType = group.GetType();
        var getSize = groupType.GetMethod("GetGameViewSize");
        int total = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
        for (int index = 0; index < total; index++)
        {
            var size = getSize.Invoke(group, new object[] { index });
            var type = size.GetType();
            var width = (int)type.GetProperty("width").GetValue(size);
            var height = (int)type.GetProperty("height").GetValue(size);
            if (width != 1920 || height != 1080) continue;
            foreach (var window in Resources.FindObjectsOfTypeAll(viewType))
                viewType.GetProperty("selectedSizeIndex").SetValue(window, index);
            return;
        }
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
        Directory.CreateDirectory("docs/screenshots/atmosphere");
        var flow = Object.FindAnyObjectByType<GameFlow>();
        var player = Object.FindAnyObjectByType<FirstPerson>();
        var shuttle = GameObject.Find("East shuttle").GetComponent<MovingPlatform>();
        var lift = GameObject.Find("Ascending shuttle").GetComponent<MovingPlatform>();
        var fracture = GameObject.Find("Fracture A").GetComponent<FadingPlatform>();
        var floor = fracture.GetComponentInChildren<BoxCollider>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        mouse.MakeCurrent();
        keyboard.MakeCurrent();
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Application.runInBackground = true;
        Require(!flow.IsPlaying && GameObject.Find("Start Screen"), "start screen");
        foreach (var frame in Wait(.5f, true)) yield return frame;
        foreach (var frame in Capture("menu.png")) yield return frame;
        Click("PLAY");
        Require(flow.IsPlaying && Read("Zone title").Contains("DESCENT"), "PLAY and first zone");
        Teleport(player, new Vector3(0,.04f,11.15f));
        foreach (var frame in Wait(.2f)) yield return frame;
        InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(50, 0));
        foreach (var frame in Wait(.1f)) yield return frame;
        Require(Mathf.Abs(Mathf.DeltaAngle(0, player.transform.eulerAngles.y)) > 2f, "mouse look");
        player.transform.rotation = Quaternion.identity;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.Space));
        float highest = 0f;
        for (float until = Time.time + .65f; Time.time < until;)
        {
            highest = Mathf.Max(highest, player.transform.position.y);
            yield return null;
        }
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        foreach (var frame in Wait(.41f)) yield return frame;
        Require(highest > 1.1f && player.transform.position.z > 14.2f &&
            Mathf.Abs(player.transform.position.y + .25f) < .17f, "first gap with W and Space");
        foreach (var frame in Capture("descent.png")) yield return frame;

        Teleport(player, new Vector3(0,-21,0));
        foreach (var frame in Wait(.28f)) yield return frame;
        Require(Mathf.Abs(player.transform.position.z) < .15f && Read("Run HUD").Contains("DEATHS  01"),
            "fall returns to arrival and increments death counter");

        Teleport(player, new Vector3(-4,-1.33f,90));
        foreach (var frame in Wait(.30f)) yield return frame;
        Require(Read("Notice").Contains("CHECKPOINT"), "first checkpoint trigger and HUD");
        Teleport(player, new Vector3(0,-21,0));
        foreach (var frame in Wait(.30f)) yield return frame;
        Require(Vector3.Distance(player.transform.position, new Vector3(-4,-1.4f,90)) < .25f, "first checkpoint respawn");

        Teleport(player, new Vector3(8,-.89f,93), 90);
        foreach (var frame in Wait(.51f)) yield return frame;
        Require(Read("Zone title").Contains("COLLAPSE"), "second zone trigger");
        foreach (var frame in Capture("collapse.png")) yield return frame;

        Teleport(player, shuttle.transform.position + Vector3.up*.065f, 90);
        float initial = shuttle.transform.position.x;
        foreach (var frame in WaitFor(() => Mathf.Abs(shuttle.transform.position.x - initial) > 1.6f, 5f)) yield return frame;
        Require(Mathf.Abs(shuttle.transform.position.x - initial) > 1.6f &&
            Mathf.Abs(shuttle.transform.position.x - player.transform.position.x) < .7f, "horizontal shuttle carries player");

        Teleport(player, fracture.transform.position + Vector3.up*.07f, 90);
        foreach (var frame in Wait(.47f)) yield return frame;
        foreach (var frame in Capture("fracture-warning.png")) yield return frame;
        foreach (var frame in WaitFor(() => !floor.enabled, 2f)) yield return frame;
        Require(!floor.enabled, "fracture warning leads to collider disappearing");
        Teleport(player, new Vector3(34,-.88f,93), 90);
        foreach (var frame in WaitFor(() => floor.enabled, 3f)) yield return frame;
        Require(floor.enabled, "fracture recovers after delay");
        Teleport(player, fracture.transform.position + Vector3.up*.07f, 90);
        foreach (var frame in WaitFor(() => !floor.enabled, 2f)) yield return frame;
        Require(!floor.enabled, "fracture can be triggered again");
        player.Hit();
        foreach (var frame in Wait(.25f)) yield return frame;
        Require(floor.enabled && Vector3.Distance(player.transform.position,new Vector3(-4,-1.4f,90)) < .25f,
            "death immediately restores fracture and respawns");

        Teleport(player, new Vector3(56,.06f,102));
        foreach (var frame in Capture("drop-gallery.png")) yield return frame;
        FallingBlock falling = null;
        foreach (var frame in WaitFor(() =>
        {
            falling = Object.FindObjectsByType<FallingBlock>(FindObjectsSortMode.None)
                .FirstOrDefault(block => block.transform.position.y >= 5.2f);
            return falling;
        }, 5f)) yield return frame;
        Require(falling && falling.GetComponent<Rigidbody>().useGravity, "Instantiate and Rigidbody");
        var point = falling.transform.position;
        Teleport(player, new Vector3(point.x,.06f,point.z));
        foreach (var frame in Wait(1.35f)) yield return frame;
        Require(Vector3.Distance(player.transform.position,new Vector3(-4,-1.4f,90)) < .3f, "block contact causes respawn");
        foreach (var frame in WaitFor(() => !falling,5f)) yield return frame;
        Require(!falling, "Destroy removes block");

        Teleport(player, new Vector3(54,.61f,139));
        foreach (var frame in Wait(.29f)) yield return frame;
        Require(Read("Notice").Contains("CHECKPOINT"), "second checkpoint trigger");
        Teleport(player, new Vector3(0,-21,0));
        foreach (var frame in Wait(.29f)) yield return frame;
        Require(Vector3.Distance(player.transform.position,new Vector3(54,.55f,139)) < .25f, "second checkpoint respawn");

        Teleport(player, new Vector3(54,1.11f,150));
        foreach (var frame in Wait(.46f)) yield return frame;
        Require(Read("Zone title").Contains("ASCENSION"), "third zone trigger");
        foreach (var frame in Capture("ascension.png")) yield return frame;

        Teleport(player, lift.transform.position + Vector3.up*.065f);
        initial = lift.transform.position.y;
        foreach (var frame in WaitFor(() => Mathf.Abs(lift.transform.position.y - initial) > .72f, 5f)) yield return frame;
        Require(Mathf.Abs(lift.transform.position.y - initial) > .72f &&
            Mathf.Abs(lift.transform.position.y - player.transform.position.y) < .32f &&
            Mathf.Abs(lift.transform.position.z - player.transform.position.z) < .75f, "ascending shuttle carries player");

        var stats = GameObject.Find("Run HUD").GetComponent<Text>();
        string beforePause = stats.text;
        Require(!beforePause.StartsWith("00:00") && beforePause.Contains("DEATHS  05"), "live timer and cumulative deaths");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        foreach (var frame in Wait(.25f, true)) yield return frame;
        Require(!flow.IsPlaying && GameObject.Find("Pause Screen"), "Escape pause");
        string pausedTime = stats.text;
        foreach (var frame in Wait(1.12f,true)) yield return frame;
        Require(stats.text == pausedTime, "timer stops in pause");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        Click("RESUME");
        Require(flow.IsPlaying, "resume button");

        Teleport(player, new Vector3(48,6.11f,215.5f));
        foreach (var frame in Wait(1.6f)) yield return frame;
        foreach (var frame in Capture("exit.png")) yield return frame;
        Teleport(player, new Vector3(48,6.11f,230.6f));
        foreach (var frame in Wait(.28f,true)) yield return frame;
        Require(!flow.IsPlaying && GameObject.Find("Completion Screen") &&
            Read("Run statistics").Contains("DEATHS  05"), "finish trigger and final statistics");
        foreach (var frame in Capture("complete.png")) yield return frame;
        Click("RESTART");
        foreach (var frame in Wait(.7f,true)) yield return frame;
        Require(GameObject.Find("Start Screen"), "restart loads a fresh run");
        Click("PLAY");
        foreach (var frame in Wait(.24f,true)) yield return frame;
        player = Object.FindAnyObjectByType<FirstPerson>();
        player.Hit();
        foreach (var frame in Wait(.24f,true)) yield return frame;
        Require(Read("Run HUD").StartsWith("00:00") && Read("Run HUD").Contains("DEATHS  01") &&
            Vector3.Distance(player.transform.position,Vector3.zero) < .2f, "restart resets clock, deaths and checkpoint");
        InputSystem.RemoveDevice(keyboard);
        InputSystem.RemoveDevice(mouse);
    }

    static IEnumerable Wait(float seconds, bool unscaled = false)
    {
        float end = (unscaled ? Time.unscaledTime : Time.time) + seconds;
        while ((unscaled ? Time.unscaledTime : Time.time) < end) yield return null;
    }

    static IEnumerable WaitFor(Func<bool> ready, float seconds)
    {
        for (float end = Time.time + seconds; Time.time < end && !ready();) yield return null;
    }

    static IEnumerable Capture(string file)
    {
        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine("docs","screenshots","atmosphere",file));
            for (int i = 0; i < 4; i++) yield return null;
        }
    }

    static string Read(string name) => GameObject.Find(name).GetComponent<Text>().text;
    static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

    static void Teleport(FirstPerson player, Vector3 at, float yaw = 0f)
    {
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.SetPositionAndRotation(at, Quaternion.Euler(0,yaw,0));
        controller.enabled = true;
        Physics.SyncTransforms();
    }

    static void Require(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException("ABYSS play check failed: " + name);
        Debug.Log("ABYSS play check passed: " + name);
    }
}
