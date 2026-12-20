#if !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Abyss
{
    // The optional standalone run logs three fixed-camera samples for the test report.
    public sealed class PerformanceSample : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-abyss-performance") < 0) return;
            new GameObject("Performance sample").AddComponent<PerformanceSample>();
        }

        string captureDirectory;

        IEnumerator Start()
        {
            Application.runInBackground = true;
            var arguments = Environment.GetCommandLineArgs();
            int captureOption = Array.IndexOf(arguments, "-abyss-captures");
            if (captureOption >= 0 && captureOption + 1 < arguments.Length)
            {
                captureDirectory = arguments[captureOption + 1];
                Directory.CreateDirectory(captureDirectory);
            }
            var flow = FindAnyObjectByType<GameFlow>();
            var player = FindAnyObjectByType<FirstPerson>();
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            flow.Play();
            Debug.Log($"ABYSS sample resolution {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}");

            yield return Sample(player.transform, new Vector3(0,-.20f,15.3f), "DESCENT");
            yield return Sample(player.transform, new Vector3(56,.06f,102), "COLLAPSE");
            yield return Sample(player.transform, new Vector3(54,3.72f,169.2f), "ASCENSION");
            if (captureDirectory != null)
            {
                player.transform.SetPositionAndRotation(new Vector3(48,6.11f,215.5f), Quaternion.identity);
                yield return new WaitForSecondsRealtime(.75f);
                ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory, "exit.png"));
                yield return new WaitForSecondsRealtime(.75f);
            }
            Application.Quit();
        }

        IEnumerator Sample(Transform cameraRig, Vector3 position, string zone)
        {
            cameraRig.SetPositionAndRotation(position, Quaternion.identity);
            yield return new WaitForSecondsRealtime(2f);
            double start = Time.realtimeSinceStartupAsDouble;
            int frames = 0;
            do
            {
                yield return null;
                frames++;
            } while (Time.realtimeSinceStartupAsDouble - start < 5.0);

            double elapsed = Time.realtimeSinceStartupAsDouble - start;
            if (captureDirectory != null)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory, zone.ToLowerInvariant() + ".png"));
                yield return new WaitForSecondsRealtime(.35f);
            }
            Debug.Log($"ABYSS sample {zone}: {frames / elapsed:F1} FPS ({frames} frames)");
        }
    }
}
#endif
