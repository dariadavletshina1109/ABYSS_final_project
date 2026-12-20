using UnityEngine;

namespace Abyss
{
    public sealed class RouteTrigger : MonoBehaviour
    {
        [SerializeField] Transform checkpoint;
        [SerializeField] GameFlow flow;
        bool activated;

        public void Configure(GameFlow game, Transform marker)
        {
            flow = game;
            checkpoint = marker;
        }

        void OnTriggerEnter(Collider other)
        {
            if (activated || !flow.IsPlaying || !other.GetComponentInParent<FirstPerson>()) return;
            activated = true;
            if (checkpoint) other.GetComponentInParent<FirstPerson>().SetCheckpoint(checkpoint);
            else flow.Complete();
        }
    }
}
