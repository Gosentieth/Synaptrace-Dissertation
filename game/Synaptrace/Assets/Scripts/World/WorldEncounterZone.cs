using Synaptrace.Player;
using Synaptrace.Telemetry;
using UnityEngine;

namespace Synaptrace.World
{
    public enum EncounterBoundaryRole
    {
        Entry,
        Completion
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class WorldEncounterZone : MonoBehaviour
    {
        [SerializeField] private string regionId = string.Empty;
        [SerializeField] private string zoneId = string.Empty;
        [SerializeField] private string encounterId = string.Empty;
        [SerializeField] private string difficultyCondition = "static";
        [SerializeField] private EncounterBoundaryRole boundaryRole;

        public string RegionId => regionId;
        public string ZoneId => zoneId;
        public string EncounterId => encounterId;
        public string DifficultyCondition => difficultyCondition;
        public EncounterBoundaryRole BoundaryRole => boundaryRole;

#if UNITY_EDITOR
        public void ConfigureForEditor(string region, string zone, string encounter, string condition, EncounterBoundaryRole role)
        {
            regionId = region;
            zoneId = zone;
            encounterId = encounter;
            difficultyCondition = condition;
            boundaryRole = role;
            GetComponent<BoxCollider2D>().isTrigger = true;
        }
#endif

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null)
            {
                return;
            }

            TelemetryTracker tracker = FindFirstObjectByType<TelemetryTracker>();

            if (tracker == null)
            {
                return;
            }

            if (boundaryRole == EncounterBoundaryRole.Entry)
            {
                tracker.BeginEncounter(regionId, zoneId, encounterId, difficultyCondition);
            }
            else
            {
                tracker.CompleteEncounter(encounterId);
            }
        }

        private void OnDrawGizmos()
        {
            BoxCollider2D boundary = GetComponent<BoxCollider2D>();
            Gizmos.color = boundaryRole == EncounterBoundaryRole.Entry
                ? new Color(1f, 0.72f, 0.15f, 0.8f)
                : new Color(0.15f, 1f, 0.65f, 0.8f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(boundary.offset, boundary.size);
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
