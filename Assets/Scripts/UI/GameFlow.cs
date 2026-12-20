using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Abyss
{
    [DefaultExecutionOrder(-300)]
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] GameObject start, pause, complete, hud;
        [SerializeField] Text notice, result, stats, zone;
        [SerializeField] CanvasGroup zoneFade, deathFade;
        [SerializeField] FadingPlatform[] fadingPlatforms;
        enum Screen { Start, Playing, Paused, Complete }
        Screen screen;
        float elapsed, noticeUntil, zoneAge, deathFlash;
        int falls;
        string currentZone;
        bool started;

        public bool IsPlaying => screen == Screen.Playing;

        public void Configure(GameObject intro, GameObject paused, GameObject victory, GameObject overlay,
            Text notification, Text statistics, Text liveStats, Text zoneTitle, CanvasGroup titleFade,
            CanvasGroup flash, FadingPlatform[] platforms)
        {
            start = intro;
            pause = paused;
            complete = victory;
            hud = overlay;
            notice = notification;
            result = statistics;
            stats = liveStats;
            zone = zoneTitle;
            zoneFade = titleFade;
            deathFade = flash;
            fadingPlatforms = platforms;
        }

        void Awake() => Show(Screen.Start);

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (IsPlaying) Show(Screen.Paused);
                else if (screen == Screen.Paused) Play();
            }
            if (!IsPlaying) return;
            elapsed += Time.deltaTime;
            stats.text = FormatStats();
            if (elapsed >= noticeUntil) notice.text = "";
            zoneAge += Time.deltaTime;
            zoneFade.alpha = Mathf.Clamp01(zoneAge / .32f) * Mathf.Clamp01((3.4f - zoneAge) / .8f);
            deathFlash = Mathf.MoveTowards(deathFlash, 0f, Time.deltaTime * 2.8f);
            deathFade.alpha = deathFlash;
        }

        public void Play()
        {
            Show(Screen.Playing);
            if (started) return;
            started = true;
            EnterZone("01  /  DESCENT");
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void EnterZone(string title)
        {
            if (!IsPlaying || title == currentZone) return;
            currentZone = title;
            zone.text = title;
            zoneAge = 0f;
        }

        public void Checkpoint() => Notify("CHECKPOINT  SAVED");

        public void Fell()
        {
            falls++;
            foreach (var platform in fadingPlatforms) platform.ResetPlatform();
            deathFlash = .72f;
            deathFade.alpha = deathFlash;
            Notify("RETURNED  TO  CHECKPOINT");
        }

        public void Complete()
        {
            result.text = FormatStats();
            Show(Screen.Complete);
        }

        string FormatStats()
        {
            int seconds = Mathf.FloorToInt(elapsed);
            return $"{seconds / 60:00}:{seconds % 60:00}     /     DEATHS  {falls:00}";
        }

        void Notify(string message)
        {
            notice.text = message;
            noticeUntil = elapsed + 2.6f;
        }

        void Show(Screen next)
        {
            screen = next;
            start.SetActive(next == Screen.Start);
            pause.SetActive(next == Screen.Paused);
            complete.SetActive(next == Screen.Complete);
            hud.SetActive(IsPlaying);
            Time.timeScale = IsPlaying ? 1f : 0f;
            Cursor.lockState = IsPlaying ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !IsPlaying;
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
