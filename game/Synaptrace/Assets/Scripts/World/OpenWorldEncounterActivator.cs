using Synaptrace.Enemies;
using UnityEngine;

namespace Synaptrace.World
{
    /// <summary>Only nearby guards simulate. Geometry and actors retain their state while travelling.</summary>
    public sealed class OpenWorldEncounterActivator : MonoBehaviour
    {
        private Transform player;
        private RushEnemyController controller;
        private Rigidbody2D body;
        private float radius = 23f;
        private float nextCheck;

        public void Configure(Transform target, float activeDistance)
        {
            player = target;
            radius = activeDistance;
            controller = GetComponent<RushEnemyController>();
            body = GetComponent<Rigidbody2D>();
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.3f;
            Refresh();
        }

        private void Refresh()
        {
            if (player == null || controller == null) return;
            bool nearby = Mathf.Abs(player.position.x - transform.position.x) < radius;
            controller.enabled = nearby;
            if (body != null) body.simulated = nearby;
        }
    }
}
