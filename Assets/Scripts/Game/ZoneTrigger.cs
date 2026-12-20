using UnityEngine;

namespace Abyss
{
    public sealed class ZoneTrigger : MonoBehaviour
    {
        [SerializeField] GameFlow flow;
        [SerializeField] string title;

        public void Configure(GameFlow game, string zoneTitle)
        {
            flow = game;
            title = zoneTitle;
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<FirstPerson>()) flow.EnterZone(title);
        }
    }
}
