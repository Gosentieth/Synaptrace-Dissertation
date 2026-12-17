using System;
using System.IO;
using System.Text.Json;
using Synaptrace.Adaptation;

internal static class PolicyRuntimeTests
{
    private static int assertions;

    private static void Assert(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }

    private static void Main(string[] args)
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        DifficultyModel model = JsonSerializer.Deserialize<DifficultyModel>(File.ReadAllText(args[0]), options);
        Assert(TabularDifficultyPolicy.IsValid(model), "Actual exported model rejected by C# runtime");
        var policy = new TabularDifficultyPolicy(model);
        using JsonDocument vectors = JsonDocument.Parse(File.ReadAllText(args[1]));
        foreach (JsonElement vector in vectors.RootElement.EnumerateArray())
        {
            DifficultyObservation observation = JsonSerializer.Deserialize<DifficultyObservation>(vector.GetProperty("observation").GetRawText(), options);
            int tier = vector.GetProperty("tier").GetInt32();
            int state = TabularDifficultyPolicy.Encode(observation, tier);
            Assert(state == vector.GetProperty("state").GetInt32(), "Python/C# state encoding mismatch");
            Assert(policy.SelectAction(state, 0, null) == vector.GetProperty("action").GetInt32(), "Python/C# inference mismatch");
            float expectedReward = vector.GetProperty("reward").GetSingle();
            Assert(Math.Abs(TabularDifficultyPolicy.Reward(observation, tier, TabularDifficultyPolicy.Hold) - expectedReward) < 0.00001f, "Python/C# reward mismatch");
            Assert(TabularDifficultyPolicy.RuleBasedAction(observation, tier) == vector.GetProperty("rule_action").GetInt32(), "Python/C# baseline mismatch");
        }
        var random = new Random(42);
        for (int state = 0; state < TabularDifficultyPolicy.StateCount; state++)
        {
            for (int sample = 0; sample < 20; sample++)
            {
                int action = policy.SelectAction(state, 1, random);
                Assert(TabularDifficultyPolicy.IsActionAllowed(state, action), "Unsafe exploration action");
                Assert(Math.Abs(TabularDifficultyPolicy.ApplyAction(state % 5, action) - state % 5) <= 1, "Tier skipped");
                if (state / 30 > 0) Assert(action != TabularDifficultyPolicy.Challenge, "Escalation after death");
            }
        }
        var neutral = new TabularDifficultyPolicy(new DifficultyModel());
        var engaged = new DifficultyObservation { progressCells = 3, activeCombatSeconds = 20 };
        int initial = TabularDifficultyPolicy.Encode(engaged, 2);
        Assert(neutral.SelectAction(initial, 0, null) == TabularDifficultyPolicy.Hold, "Neutral fallback must hold");
        neutral.Model.qValues[initial * 3 + 1] = 10f;
        neutral.Learn(initial, 1, 1f, initial, true);
        Assert(Math.Abs(neutral.Model.qValues[initial * 3 + 1] - 9.28f) < 0.00001f, "Terminal update bootstrapped future value");
        Assert(neutral.Model.onlineUpdates == 1 && neutral.Model.visits[initial * 3 + 1] == 1, "Update counters incorrect");
        neutral.Model.qValues[0] = float.NaN;
        Assert(!TabularDifficultyPolicy.IsValid(neutral.Model), "NaN model accepted");
        Console.WriteLine(JsonSerializer.Serialize(new { status = "passed", assertions, source = "actual Unity TabularDifficultyPolicy.cs", model = model.modelId }));
    }
}
