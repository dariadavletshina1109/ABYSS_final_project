using UnityEngine;

namespace Abyss
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class FallingBlock : MonoBehaviour
    {
        [SerializeField] float lifetime = 5f;
        [SerializeField] float lowerBoundary = -26f;

        void Start() => Destroy(gameObject, lifetime);

        void Update()
        {
            if (transform.position.y < lowerBoundary) Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision)
        {
            var player = collision.collider.GetComponentInParent<FirstPerson>();
            if (player) player.Hit();
            Destroy(gameObject, .65f);
        }

        void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<FirstPerson>();
            if (player) player.Hit();
        }
    }
}
