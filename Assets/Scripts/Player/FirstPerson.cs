using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPerson : MonoBehaviour
    {
        public const float Speed = 6.4f;
        public const float Gravity = 19f;
        public const float JumpHeight = 1.65f;

        [SerializeField] Transform eyes;
        [SerializeField] GameFlow flow;
        CharacterController controller;
        MovingPlatform carrier;
        Vector3 carrierPosition;
        Pose respawn;
        float pitch, verticalSpeed;
        bool grounded, pendingRespawn;

        public void Configure(Transform view, GameFlow game)
        {
            eyes = view;
            flow = game;
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            respawn = new Pose(transform.position, transform.rotation);
        }

        void Update()
        {
            if (!flow.IsPlaying) return;
            if (pendingRespawn || transform.position.y < -19f)
            {
                Respawn();
                return;
            }

            Vector2 look = Mouse.current == null ? Vector2.zero : Mouse.current.delta.ReadValue() * 0.11f;
            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -82f, 82f);
            eyes.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            var keyboard = Keyboard.current;
            Vector2 input = Vector2.zero;
            bool wantsJump = false;
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                input.y = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
                wantsJump = keyboard.spaceKey.wasPressedThisFrame;
            }

            Vector3 carry = carrier ? carrier.transform.position - carrierPosition : Vector3.zero;
            if (grounded) verticalSpeed = wantsJump ? Mathf.Sqrt(2f * Gravity * JumpHeight) : -2f;
            verticalSpeed -= Gravity * Time.deltaTime;

            var movement = transform.rotation * new Vector3(input.x, 0f, input.y).normalized * Speed;
            movement.y = verticalSpeed;
            var hits = controller.Move(carry + movement * Time.deltaTime);
            grounded = (hits & CollisionFlags.Below) != 0 && verticalSpeed < 0f;
            if ((hits & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;

            carrier = null;
            if (grounded && Physics.SphereCast(transform.position + Vector3.up * .36f, .24f,
                Vector3.down, out var ground, .29f, ~0, QueryTriggerInteraction.Ignore))
                {
                carrier = ground.collider.GetComponentInParent<MovingPlatform>();
                var fading = ground.collider.GetComponentInParent<FadingPlatform>();
                if (fading) fading.StepOn();
            }
            if (carrier) carrierPosition = carrier.transform.position;
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.collider.GetComponent<FallingBlock>()) Hit();
        }

        public void Hit() => pendingRespawn = true;

        public void SetCheckpoint(Transform marker)
        {
            respawn = new Pose(marker.position, marker.rotation);
            flow.Checkpoint();
        }

        void Respawn()
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(respawn.position, respawn.rotation);
            eyes.localRotation = Quaternion.identity;
            controller.enabled = true;
            verticalSpeed = pitch = 0f;
            grounded = pendingRespawn = false;
            carrier = null;
            flow.Fell();
        }
    }
}
