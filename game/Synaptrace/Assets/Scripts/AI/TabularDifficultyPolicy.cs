using System;

namespace Synaptrace.Adaptation
{
    /// <summary>Versioned, portable model contract shared with ml/train.py.</summary>
    [Serializable]
    public sealed class DifficultyModel
    {
        public string schema = TabularDifficultyPolicy.Schema;
        public string modelId = "untrained";
        public string provenance = "No training data";
        public int stateCount = TabularDifficultyPolicy.StateCount;
        public int actionCount = TabularDifficultyPolicy.ActionCount;
        public int seed;
        public int trainingEpisodes;
        public int trainingUpdates;
        public int onlineUpdates;
        public float learningRate = 0.08f;
        public float discount = 0.85f;
        public float[] qValues = new float[TabularDifficultyPolicy.StateCount * TabularDifficultyPolicy.ActionCount];
        public int[] visits = new int[TabularDifficultyPolicy.StateCount * TabularDifficultyPolicy.ActionCount];
    }

    [Serializable]
    public sealed class DifficultyObservation
    {
        public int deaths;
        public int hazardHits;
        public int progressCells;
        public int encountersCompleted;
        public int enemiesDefeated;
        public int successfulHits;
        public float activeCombatSeconds;
        public float windowSeconds;

        public bool IsEngaged => activeCombatSeconds > 0f || encountersCompleted > 0 || enemiesDefeated > 0 || successfulHits > 0;
        public int DeathBucket => Clamp(deaths, 0, 2);
        public int ProgressBucket => encountersCompleted > 0 || enemiesDefeated > 0 || progressCells >= 3 || successfulHits >= 4 ? 2 : progressCells > 0 || successfulHits > 0 ? 1 : 0;

        private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
    }

    /// <summary>Bounded tabular Q-learning. No Unity or third-party inference dependencies.</summary>
    public sealed class TabularDifficultyPolicy
    {
        public const string Schema = "synaptrace.qlearning.v1";
        public const int TierCount = 5;
        public const int StateCount = 3 * 3 * 2 * TierCount;
        public const int ActionCount = 3;
        public const int Ease = 0;
        public const int Hold = 1;
        public const int Challenge = 2;

        public DifficultyModel Model { get; private set; }

        public TabularDifficultyPolicy(DifficultyModel model)
        {
            if (!IsValid(model)) throw new ArgumentException("Incompatible or corrupt difficulty model.", nameof(model));
            Model = model;
        }

        public static bool IsValid(DifficultyModel model)
        {
            int count = StateCount * ActionCount;
            if (model == null || model.schema != Schema || model.stateCount != StateCount || model.actionCount != ActionCount
                || model.qValues == null || model.qValues.Length != count || model.visits == null || model.visits.Length != count
                || !Finite(model.learningRate) || model.learningRate <= 0f || model.learningRate > 1f
                || !Finite(model.discount) || model.discount < 0f || model.discount >= 1f
                || model.onlineUpdates < 0 || model.trainingUpdates < 0 || model.trainingEpisodes < 0) return false;
            for (int i = 0; i < count; i++)
                if (!Finite(model.qValues[i]) || Math.Abs(model.qValues[i]) > 100f || model.visits[i] < 0) return false;
            return true;
        }

        public static int Encode(DifficultyObservation observation, int tier)
        {
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            return (((observation.DeathBucket * 3 + observation.ProgressBucket) * 2 + (observation.IsEngaged ? 1 : 0)) * TierCount) + ClampTier(tier);
        }

        public static bool IsActionAllowed(int state, int action)
        {
            if (state < 0 || state >= StateCount || action < 0 || action >= ActionCount) return false;
            int tier = state % TierCount;
            int engagement = (state / TierCount) % 2;
            int progress = (state / (TierCount * 2)) % 3;
            int deaths = state / (TierCount * 2 * 3);
            if (action == Hold) return true;
            if (engagement == 0) return false;
            if (action == Ease) return tier > 0;
            // Never escalate after a death or without clear progress in an active encounter.
            return tier < TierCount - 1 && deaths == 0 && progress == 2;
        }

        public int SelectAction(int state, double exploration, Random random)
        {
            if (state < 0 || state >= StateCount) throw new ArgumentOutOfRangeException(nameof(state));
            if (random != null && exploration > 0d && random.NextDouble() < Math.Min(1d, exploration))
            {
                int[] available = new int[ActionCount];
                int count = 0;
                for (int a = 0; a < ActionCount; a++) if (IsActionAllowed(state, a)) available[count++] = a;
                return available[random.Next(count)];
            }

            // Neutral is the deterministic tie-break, including a missing-model fallback.
            int best = Hold;
            float value = Model.qValues[state * ActionCount + Hold];
            for (int action = 0; action < ActionCount; action++)
            {
                if (!IsActionAllowed(state, action)) continue;
                float candidate = Model.qValues[state * ActionCount + action];
                if (candidate > value + 0.000001f) { value = candidate; best = action; }
            }
            return best;
        }

        public void Learn(int state, int action, float reward, int nextState, bool terminal)
        {
            if (!IsActionAllowed(state, action)) throw new ArgumentException("State/action violates policy bounds.");
            if (nextState < 0 || nextState >= StateCount || !Finite(reward)) throw new ArgumentException("Invalid transition.");
            int index = state * ActionCount + action;
            int bestNext = SelectAction(nextState, 0d, null);
            float target = Math.Max(-5f, Math.Min(5f, reward)) + (terminal ? 0f : Model.discount * Model.qValues[nextState * ActionCount + bestNext]);
            Model.qValues[index] += Model.learningRate * (target - Model.qValues[index]);
            Model.visits[index]++;
            Model.onlineUpdates++;
        }

        public static float Reward(DifficultyObservation observation, int tier, int previousAction)
        {
            if (!observation.IsEngaged) return 0f;
            float reward = observation.ProgressBucket * 0.6f;
            reward += Math.Min(2, Math.Max(0, observation.encountersCompleted)) * 0.4f;
            reward += Math.Min(3, Math.Max(0, observation.enemiesDefeated)) * 0.15f;
            reward -= Math.Min(3, Math.Max(0, observation.deaths)) * 1.75f;
            reward -= Math.Min(3, Math.Max(0, observation.hazardHits)) * 0.15f;
            if (observation.ProgressBucket > 0) reward += (ClampTier(tier) - 2) * 0.18f;
            else reward -= 0.4f;
            if (previousAction != Hold) reward -= 0.04f;
            return Math.Max(-5f, Math.Min(5f, reward));
        }

        public static int RuleBasedAction(DifficultyObservation observation, int tier)
        {
            if (!observation.IsEngaged) return Hold;
            if ((observation.deaths > 0 || observation.ProgressBucket == 0) && tier > 0) return Ease;
            if (observation.ProgressBucket == 2 && observation.deaths == 0 && tier < TierCount - 1) return Challenge;
            return Hold;
        }

        public static int ApplyAction(int tier, int action) => ClampTier(tier + Math.Max(-1, Math.Min(1, action - 1)));
        public static int ClampTier(int tier) => Math.Max(0, Math.Min(TierCount - 1, tier));
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
