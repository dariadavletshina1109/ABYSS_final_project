using System.Collections.Generic;
using UnityEngine;

namespace Abyss
{
    public sealed class BlockSpawner : MonoBehaviour
    {
        [SerializeField] FallingBlock prefab;
        [SerializeField] Transform[] lanes;
        [SerializeField] Renderer[] warnings;
        [SerializeField] Material idle, warning;
        [SerializeField, Min(2f)] float interval = 3.2f;
        [SerializeField, Min(1)] int maximum = 4;
        readonly List<FallingBlock> live = new();
        float remaining = 1.3f;
        int lane;

        public void Configure(FallingBlock block, Transform[] points, Renderer[] signals, Material low, Material bright)
        {
            prefab = block;
            lanes = points;
            warnings = signals;
            idle = low;
            warning = bright;
        }

        void Update()
        {
            remaining -= Time.deltaTime;
            warnings[lane].sharedMaterial = remaining < .85f ? warning : idle;
            if (remaining > 0f) return;

            live.RemoveAll(block => !block);
            if (live.Count >= maximum) return;

            live.Add(Instantiate(prefab, lanes[lane].position, lanes[lane].rotation, transform));
            warnings[lane].sharedMaterial = idle;
            lane = (lane + 1) % lanes.Length;
            remaining = interval;
        }
    }
}
