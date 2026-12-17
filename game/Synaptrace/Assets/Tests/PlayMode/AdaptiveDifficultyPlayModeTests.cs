using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Synaptrace.PlayMode.Tests
{
    public sealed class AdaptiveDifficultyPlayModeTests
    {
        private const string Preference = "Synaptrace.Adaptation.Mode";
        private GameObject managerObject;
        private GameObject telemetryObject;
        private bool hadPreference;
        private int previousPreference;

        [SetUp]
        public void SetUp()
        {
            hadPreference = PlayerPrefs.HasKey(Preference);
            previousPreference = PlayerPrefs.GetInt(Preference, 2);
        }

        [UnityTest]
        public IEnumerator OnlyReinforcementLearningUpdatesTheModelAndModeChangesDiscardTransitions()
        {
            Type managerType = Loaded("Synaptrace.Adaptation.DifficultyManager");
            Type telemetryType = Loaded("Synaptrace.Telemetry.TelemetryTracker");
            Type modelType = Loaded("Synaptrace.Adaptation.DifficultyModel");
            Type policyType = Loaded("Synaptrace.Adaptation.TabularDifficultyPolicy");
            Type modeType = Loaded("Synaptrace.Adaptation.AdaptationMode");
            Assert.That(Resources.Load<TextAsset>("Synaptrace/ML/difficulty-policy"), Is.Not.Null);
            telemetryObject = new GameObject("ML Test Telemetry");
            object tracker = telemetryObject.AddComponent(telemetryType);
            Invoke(tracker, "BeginLevel", "ML-isolation-test");
            managerObject = new GameObject("ML Test Manager");
            object manager = managerObject.AddComponent(managerType);
            SetField(manager, "automaticallyExportSession", false);
            // Tests use a fresh in-memory table and never save their artificial observations.
            SetField(manager, "policy", Activator.CreateInstance(policyType, Activator.CreateInstance(modelType)));
            SetField(manager, "telemetry", tracker);
            SetField(manager, "currentMode", Enum.ToObject(modeType, 2));
            Invoke(manager, "ResetWindow");
            ObserveCombat(manager, tracker);
            Assert.That(Get<int>(manager, "OnlineUpdateCount"), Is.Zero, "The first window has no preceding transition.");
            ObserveCombat(manager, tracker);
            Assert.That(Get<int>(manager, "OnlineUpdateCount"), Is.EqualTo(1));
            foreach (int mode in new[] { 0, 1 })
            {
                SetField(manager, "dirty", false);
                Invoke(manager, "SetMode", Enum.ToObject(modeType, mode));
                ObserveCombat(manager, tracker);
                ObserveCombat(manager, tracker);
                Assert.That(Get<int>(manager, "OnlineUpdateCount"), Is.EqualTo(1), "Baseline mode trained the Q table.");
                if (mode == 0) Assert.That(Get<int>(manager, "CurrentTier"), Is.EqualTo(2));
            }
            Invoke(manager, "SetMode", Enum.ToObject(modeType, 2));
            ObserveCombat(manager, tracker);
            Assert.That(Get<int>(manager, "OnlineUpdateCount"), Is.EqualTo(1), "Transition leaked across a mode boundary.");
            ObserveCombat(manager, tracker);
            Assert.That(Get<int>(manager, "OnlineUpdateCount"), Is.EqualTo(2));
            SetField(manager, "dirty", false);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PausePreventsObservationOrLearning()
        {
            Type flowType = Loaded("Synaptrace.Core.GameFlowController");
            object flow = flowType.GetMethod("EnsureExists").Invoke(null, null);
            PropertyInfo stateProperty = flowType.GetProperty("State");
            object oldState = stateProperty.GetValue(flow);
            float oldTimeScale = Time.timeScale;
            try
            {
                stateProperty.SetValue(flow, Enum.Parse(stateProperty.PropertyType, "Paused"));
                telemetryObject = new GameObject("Paused ML Test Telemetry");
                object tracker = telemetryObject.AddComponent(Loaded("Synaptrace.Telemetry.TelemetryTracker"));
                Invoke(tracker, "BeginLevel", "paused-test");
                managerObject = new GameObject("Paused ML Test Manager");
                object manager = managerObject.AddComponent(Loaded("Synaptrace.Adaptation.DifficultyManager"));
                SetField(manager, "automaticallyExportSession", false);
                SetField(manager, "configured", true);
                SetField(manager, "telemetry", tracker);
                SetField(manager, "windowTime", 19.99f);
                int updates = Get<int>(manager, "OnlineUpdateCount");
                Invoke(manager, "Update");
                Assert.That((float)Field(manager, "windowTime").GetValue(manager), Is.EqualTo(19.99f));
                Assert.That(Get<int>(manager, "DecisionCount"), Is.Zero);
                Assert.That(Get<int>(manager, "OnlineUpdateCount"), Is.EqualTo(updates));
            }
            finally
            {
                stateProperty.SetValue(flow, oldState);
                Time.timeScale = oldTimeScale;
            }
            yield return null;
        }

        [Test]
        public void EnemyPacingIsBoundedIdempotentAndRestoresItsBaseline()
        {
            var enemyObject = new GameObject("Adaptive pacing test enemy");
            try
            {
                enemyObject.AddComponent<BoxCollider2D>();
                enemyObject.AddComponent<Rigidbody2D>();
                object enemy = enemyObject.AddComponent(Loaded("Synaptrace.Enemies.RushEnemyController"));
                float originalRunSpeed = (float)Field(enemy, "runSpeed").GetValue(enemy);
                Invoke(enemy, "SetAdaptiveDifficulty", 0.1f, 5f);
                Invoke(enemy, "SetAdaptiveDifficulty", 0.1f, 5f);
                Assert.That(Get<float>(enemy, "AdaptiveMovementMultiplier"), Is.EqualTo(0.75f));
                Assert.That(Get<float>(enemy, "AdaptiveTimingMultiplier"), Is.EqualTo(1.45f));
                Assert.That((float)Field(enemy, "runSpeed").GetValue(enemy), Is.EqualTo(originalRunSpeed * 0.75f).Within(0.0001f));
                Invoke(enemy, "SetAdaptiveDifficulty", 1f, 1f);
                Assert.That((float)Field(enemy, "runSpeed").GetValue(enemy), Is.EqualTo(originalRunSpeed).Within(0.0001f));
            }
            finally { UnityEngine.Object.DestroyImmediate(enemyObject); }
        }

        [TearDown]
        public void TearDown()
        {
            if (managerObject != null)
            {
                Component manager = managerObject.GetComponent(Loaded("Synaptrace.Adaptation.DifficultyManager"));
                SetField(manager, "dirty", false);
                UnityEngine.Object.DestroyImmediate(managerObject);
            }
            if (telemetryObject != null) UnityEngine.Object.DestroyImmediate(telemetryObject);
            if (hadPreference) PlayerPrefs.SetInt(Preference, previousPreference);
            else PlayerPrefs.DeleteKey(Preference);
            PlayerPrefs.Save();
        }

        private static void ObserveCombat(object manager, object tracker)
        {
            Invoke(tracker, "RecordEnemyDefeat");
            SetField(manager, "windowTime", 20f);
            SetField(manager, "combatTime", 12f);
            Invoke(manager, "ObserveWindow", false);
        }

        private static Type Loaded(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static FieldInfo Field(object target, string name) => target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
        private static void SetField(object target, string name, object value) => Field(target, name).SetValue(target, value);
        private static T Get<T>(object target, string name) => (T)target.GetType().GetProperty(name).GetValue(target);
        private static object Invoke(object target, string name, params object[] args) => target.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);
    }
}
