using UnityEngine;

namespace Abyss
{
    public sealed class FadingPlatform : MonoBehaviour
    {
        [SerializeField] Collider surface;
        [SerializeField] Renderer[] pieces;
        [SerializeField] Material warning;
        [SerializeField, Min(.1f)] float warningSeconds = 1.4f;
        [SerializeField, Min(.1f)] float hiddenSeconds = 2.1f;
        Material[] original;
        float remaining;
        enum State { Stable, Warning, Hidden }
        State state;

        public void Configure(Collider floor, Renderer[] visuals, Material signal)
        {
            surface = floor;
            pieces = visuals;
            warning = signal;
        }

        void Awake()
        {
            original = new Material[pieces.Length];
            for (int i = 0; i < pieces.Length; i++) original[i] = pieces[i].sharedMaterial;
        }

        public void StepOn()
        {
            if (state != State.Stable) return;
            state = State.Warning;
            remaining = warningSeconds;
            for (int i = 1; i < pieces.Length; i++) pieces[i].sharedMaterial = warning;
        }

        void Update()
        {
            if (state == State.Stable) return;
            remaining -= Time.deltaTime;
            if (state == State.Warning)
            {
                bool bright = Mathf.Repeat(remaining * 4f, 1f) > .25f;
                for (int i = 1; i < pieces.Length; i++) pieces[i].enabled = bright;
                if (remaining > 0f) return;
                state = State.Hidden;
                remaining = hiddenSeconds;
                surface.enabled = false;
                foreach (var piece in pieces) piece.enabled = false;
            }
            else if (remaining <= 0f) ResetPlatform();
        }

        public void ResetPlatform()
        {
            state = State.Stable;
            surface.enabled = true;
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].enabled = true;
                pieces[i].sharedMaterial = original[i];
            }
        }
    }
}
