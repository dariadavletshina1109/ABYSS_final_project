#if !UNITY_EDITOR
using System;
using System.Collections;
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

        IEnumerator Start()
        {
            Application.runInBackground = true;
            var flow = FindAnyObjectByType<GameFlow>();
            var player = FindAnyObjectByType<FirstPerson>();
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            flow.Play();
            Debug.Log($"ABYSS sample resolution {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}");

            yield return Sample(player.transform, new Vector3(0,-.20f,15.3f), "DESCENT");
            yield return Sample(player.transform, new Vector3(56,.06f,102), "COLLAPSE");
            yield return Sample(player.transform, new Vector3(54,3.72f,169.2f), "ASCENSION");
            Application.Quit();
        }

        static IEnumerator Sample(Transform cameraRig, Vector3 position, string zone)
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
            Debug.Log($"ABYSS sample {zone}: {frames / elapsed:F1} FPS ({frames} frames)");
        }
    }
}
#endif
