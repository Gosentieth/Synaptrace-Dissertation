using System;
using System.Collections.Generic;
using UnityEngine;

namespace Synaptrace.Telemetry
{
    [Serializable]
    public sealed class LevelTelemetrySnapshot
    {
        public string levelId;
        public int deathCount;
        public int retryCount;
        public int jumpCount;
        public int dodgeCount;
        public int hazardHitCount;
        public float completionTime;
        public float elapsedTime;
        public bool completed;
        public string lastEvent;
    }

    [Serializable]
    public sealed class EncounterAttemptSnapshot
    {
        public string regionId;
        public string zoneId;
        public string encounterId;
        public string difficultyCondition;
        public int attemptNumber;
        public float elapsedTime;
        public int deaths;
        public int retries;
        public int jumps;
        public int dodges;
        public int hazardHits;
        public bool completed;
        public bool abandoned;
    }

    [Serializable]
    public sealed class ExperimentTelemetrySnapshot
    {
        public LevelTelemetrySnapshot level;
        public List<EncounterAttemptSnapshot> encounters;
    }

    public sealed class TelemetryTracker : MonoBehaviour
    {
        private string currentLevelId = "Prototype-01";
        private float levelStartTime;
        private float completionTime;
        private int deathCount;
        private int retryCount;
        private int jumpCount;
        private int dodgeCount;
        private int hazardHitCount;
        private bool running;
        private bool completed;
        private string lastEvent = "Waiting to start";
        private readonly List<EncounterAttemptSnapshot> encounterAttempts = new List<EncounterAttemptSnapshot>();
        private EncounterAttemptSnapshot activeEncounter;
        private float encounterStartTime;

        public IReadOnlyList<EncounterAttemptSnapshot> EncounterAttempts => encounterAttempts;

        public void BeginLevel(string levelId)
        {
            currentLevelId = string.IsNullOrWhiteSpace(levelId) ? "UnnamedLevel" : levelId;
            levelStartTime = Time.time;
            completionTime = 0f;
            deathCount = 0;
            retryCount = 0;
            jumpCount = 0;
            dodgeCount = 0;
            hazardHitCount = 0;
            running = true;
            completed = false;
            lastEvent = "Level started";
            encounterAttempts.Clear();
            activeEncounter = null;
        }

        public void RecordJump()
        {
            if (!running || completed)
            {
                return;
            }

            jumpCount++;
            if (activeEncounter != null) activeEncounter.jumps++;
            lastEvent = "Jump";
        }

        public void RecordHazardHit(string sourceName)
        {
            if (!running || completed)
            {
                return;
            }

            hazardHitCount++;
            if (activeEncounter != null) activeEncounter.hazardHits++;
            lastEvent = "Hazard hit: " + sourceName;
        }

        public void RecordDodge()
        {
            if (!running || completed)
            {
                return;
            }

            dodgeCount++;
            if (activeEncounter != null) activeEncounter.dodges++;
            lastEvent = "Phase dodge";
        }

        public void RecordDeath(string sourceName)
        {
            if (!running || completed)
            {
                return;
            }

            deathCount++;
            if (activeEncounter != null) activeEncounter.deaths++;
            lastEvent = "Death: " + sourceName;
        }

        public void RecordRetry(string reason)
        {
            if (!running || completed)
            {
                return;
            }

            retryCount++;
            if (activeEncounter != null)
            {
                activeEncounter.retries++;
                AbandonActiveEncounter();
            }
            lastEvent = "Retry: " + reason;
        }

        public void RecordCompletion()
        {
            if (!running || completed)
            {
                return;
            }

            completionTime = Time.time - levelStartTime;
            completed = true;
            running = false;
            lastEvent = "Level completed";
        }

        public LevelTelemetrySnapshot CreateSnapshot()
        {
            LevelTelemetrySnapshot snapshot = new LevelTelemetrySnapshot
            {
                levelId = currentLevelId,
                deathCount = deathCount,
                retryCount = retryCount,
                jumpCount = jumpCount,
                dodgeCount = dodgeCount,
                hazardHitCount = hazardHitCount,
                completionTime = completionTime,
                elapsedTime = GetElapsedTime(),
                completed = completed,
                lastEvent = lastEvent
            };

            return snapshot;
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(CreateSnapshot(), true);
        }

        public string ToExperimentJson()
        {
            return JsonUtility.ToJson(new ExperimentTelemetrySnapshot
            {
                level = CreateSnapshot(),
                encounters = new List<EncounterAttemptSnapshot>(encounterAttempts)
            }, true);
        }

        public void BeginEncounter(string regionId, string zoneId, string encounterId, string difficultyCondition)
        {
            if (!running || completed || string.IsNullOrWhiteSpace(encounterId)) return;
            if (activeEncounter != null && activeEncounter.encounterId == encounterId) return;
            AbandonActiveEncounter();

            int attempt = encounterAttempts.FindAll(item => item.encounterId == encounterId).Count + 1;
            activeEncounter = new EncounterAttemptSnapshot
            {
                regionId = regionId,
                zoneId = zoneId,
                encounterId = encounterId,
                difficultyCondition = string.IsNullOrWhiteSpace(difficultyCondition) ? "static" : difficultyCondition,
                attemptNumber = attempt
            };
            encounterStartTime = Time.time;
            encounterAttempts.Add(activeEncounter);
            lastEvent = "Encounter started: " + encounterId;
        }

        public void CompleteEncounter(string encounterId)
        {
            if (activeEncounter == null || activeEncounter.encounterId != encounterId) return;
            activeEncounter.elapsedTime = Time.time - encounterStartTime;
            activeEncounter.completed = true;
            activeEncounter = null;
            lastEvent = "Encounter completed: " + encounterId;
        }

        private void AbandonActiveEncounter()
        {
            if (activeEncounter == null) return;
            activeEncounter.elapsedTime = Time.time - encounterStartTime;
            activeEncounter.abandoned = true;
            activeEncounter = null;
        }

        private float GetElapsedTime()
        {
            if (completed)
            {
                return completionTime;
            }

            if (!running)
            {
                return 0f;
            }

            return Time.time - levelStartTime;
        }
    }
}
