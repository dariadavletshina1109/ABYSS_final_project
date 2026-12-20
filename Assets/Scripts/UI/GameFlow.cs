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
        [SerializeField] Text notice, result;
        enum Screen { Start, Playing, Paused, Complete }
        Screen screen;
        float elapsed, noticeUntil;
        int falls;

        public bool IsPlaying => screen == Screen.Playing;

        public void Configure(GameObject intro, GameObject paused, GameObject victory, GameObject overlay,
            Text notification, Text statistics)
        {
            start = intro;
            pause = paused;
            complete = victory;
            hud = overlay;
            notice = notification;
            result = statistics;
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
            if (elapsed >= noticeUntil) notice.text = "";
        }

        public void Play() => Show(Screen.Playing);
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

        public void Checkpoint() => Notify("CHECKPOINT  SAVED");
        public void Fell()
        {
            falls++;
            Notify("RETURNED TO LAST SAFE POINT");
        }

        public void Complete()
        {
            var time = System.TimeSpan.FromSeconds(elapsed);
            result.text = $"{time.Minutes:00}:{time.Seconds:00}     /     FALLS  {falls:00}";
            Show(Screen.Complete);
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
