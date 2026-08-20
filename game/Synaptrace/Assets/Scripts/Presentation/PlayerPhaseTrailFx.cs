using Synaptrace.Player;
using UnityEngine;

namespace Synaptrace.Presentation
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerPhaseTrailFx : MonoBehaviour
    {
        [SerializeField, Min(0.02f)] private float emissionInterval = 0.045f;

        private PlayerController controller;
        private float nextEmissionTime;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
        }

        private void Update()
        {
            if (controller == null || !controller.IsPhasing || Time.time < nextEmissionTime)
            {
                return;
            }

            nextEmissionTime = Time.time + emissionInterval;
            PixelCombatFx.EmitPhaseTrail(transform.position + Vector3.up * 0.05f, controller.FacingDirection);
        }
    }
}
