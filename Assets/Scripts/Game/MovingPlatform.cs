using UnityEngine;

namespace Abyss
{
    [DefaultExecutionOrder(-200)]
    public sealed class MovingPlatform : MonoBehaviour
    {
        [SerializeField] Vector3 travel;
        [SerializeField, Min(.25f)] float transitSeconds = 3.4f;
        [SerializeField, Min(0f)] float dwellSeconds = 1.1f;
        Vector3 origin;
        float elapsed;

        public void Configure(Vector3 offset) => travel = offset;

        void Awake() => origin = transform.position;

        void Update()
        {
            elapsed += Time.deltaTime;
            float halfCycle = transitSeconds + dwellSeconds;
            float phase = Mathf.Repeat(elapsed, 2f * halfCycle);
            float progress = Mathf.Clamp01((phase % halfCycle - dwellSeconds) / transitSeconds);
            if (phase >= halfCycle) progress = 1f - progress;
            transform.position = origin + travel * Mathf.SmoothStep(0f, 1f, progress);
            Physics.SyncTransforms();
        }
    }
}
