using Synaptrace.Player;
using UnityEngine;

namespace Synaptrace.Systems
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class JumpPad : MonoBehaviour
    {
        [SerializeField] private float launchVelocity = 17.5f;
        [SerializeField, Range(0f, 1f)] private float horizontalRetention = 0.82f;
        [SerializeField] private float retriggerDelay = 0.18f;

        private float nextLaunchTime;

        private void Reset()
        {
            BoxCollider2D padCollider = GetComponent<BoxCollider2D>();
            padCollider.isTrigger = true;
            padCollider.size = new Vector2(1.3f, 0.18f);
            padCollider.offset = new Vector2(0f, 0.22f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryLaunch(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryLaunch(other);
        }

        public static Vector2 ResolveLaunchVelocity(
            Vector2 incomingVelocity,
            float verticalLaunchVelocity,
            float retainedHorizontalMovement)
        {
            return new Vector2(
                incomingVelocity.x * Mathf.Clamp01(retainedHorizontalMovement),
                Mathf.Max(incomingVelocity.y, Mathf.Max(0f, verticalLaunchVelocity)));
        }

        public void Configure(float newLaunchVelocity, float newHorizontalRetention, float newRetriggerDelay)
        {
            launchVelocity = Mathf.Max(0f, newLaunchVelocity);
            horizontalRetention = Mathf.Clamp01(newHorizontalRetention);
            retriggerDelay = Mathf.Max(0f, newRetriggerDelay);
        }

        private void TryLaunch(Collider2D other)
        {
            if (Time.time < nextLaunchTime)
            {
                return;
            }

            PlayerController player = other.GetComponentInParent<PlayerController>();

            if (player == null)
            {
                return;
            }

            Rigidbody2D body = player.GetComponent<Rigidbody2D>();

            if (body == null || body.linearVelocity.y > launchVelocity * 0.45f)
            {
                return;
            }

            body.linearVelocity = ResolveLaunchVelocity(
                body.linearVelocity,
                launchVelocity,
                horizontalRetention);
            nextLaunchTime = Time.time + retriggerDelay;
        }
    }
}
