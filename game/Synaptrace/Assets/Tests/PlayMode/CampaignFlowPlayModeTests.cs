using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Synaptrace.PlayMode.Tests
{
    public sealed class CampaignFlowPlayModeTests
    {
        [UnityTest]
        public IEnumerator FullCampaignMovesFromTitleThroughBothPlayableLevelsToResults()
        {
            var previousFlow = FindOne(GetLoadedType("Synaptrace.Core.GameFlowController")) as Component;
            if (previousFlow != null) UnityEngine.Object.Destroy(previousFlow.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;

            Type flowType = GetLoadedType("Synaptrace.Core.GameFlowController");
            Type levelManagerType = GetLoadedType("Synaptrace.Core.LevelManager");
            Type playerType = GetLoadedType("Synaptrace.Player.PlayerController");
            Type hudType = GetLoadedType("Synaptrace.UI.PrototypeHUD");
            Type goalType = GetLoadedType("Synaptrace.Systems.GoalZone");

            object flow = InvokeStatic(flowType, "EnsureExists");
            Invoke(flow, "SetTransitionDelayForTests", 0.05f);

            Assert.That(StateName(flow), Is.EqualTo("Title"));
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(FindAll(playerType), Has.Length.EqualTo(1));
            Assert.That(FindAll(hudType), Has.Length.EqualTo(1));
            Assert.That(FindAll(goalType), Has.Length.EqualTo(1));

            Invoke(flow, "StartCampaign");
            yield return null;

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Main"));
            Assert.That(StateName(flow), Is.EqualTo("Playing"));
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            object firstLevelManager = FindOne(levelManagerType);
            Assert.That(firstLevelManager, Is.Not.Null);
            Invoke(firstLevelManager, "CompleteLevel");

            Assert.That(StateName(flow), Is.EqualTo("LevelComplete"));
            yield return WaitForScene(2, 5f);
            yield return null;

            flow = InvokeStatic(flowType, "EnsureExists");
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("RuinedTransitHub"));
            Assert.That(StateName(flow), Is.EqualTo("Playing"));
            Assert.That(FindAll(playerType), Has.Length.EqualTo(1));
            Assert.That(FindAll(hudType), Has.Length.EqualTo(1));
            Assert.That(FindAll(goalType), Has.Length.EqualTo(1));
            Assert.That(GameObject.Find("WBasin_Goal_ExitGate"), Is.Not.Null);

            Invoke(flow, "PauseGame");
            Assert.That(StateName(flow), Is.EqualTo("Paused"));
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Invoke(flow, "ResumeGame");
            Assert.That(StateName(flow), Is.EqualTo("Playing"));
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            object secondLevelManager = FindOne(levelManagerType);
            Assert.That(secondLevelManager, Is.Not.Null);
            Invoke(secondLevelManager, "CompleteLevel");
            yield return null;

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("RuinedTransitHub"));
            Assert.That(StateName(flow), Is.EqualTo("CampaignComplete"));
            Assert.That((int)GetProperty(flow, "CompletedLevelCount"), Is.EqualTo(2));
            Assert.That(Time.timeScale, Is.EqualTo(0f));

            Invoke(flow, "ReturnToTitle");
            yield return WaitForScene(0, 5f);
            yield return null;
            Assert.That(StateName(flow), Is.EqualTo("Title"));
        }

        [UnityTearDown]
        public IEnumerator RestoreTimeScale()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        private static IEnumerator WaitForScene(int buildIndex, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;

            while (SceneManager.GetActiveScene().buildIndex != buildIndex && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().buildIndex, Is.EqualTo(buildIndex));
        }

        private static Type GetLoadedType(string fullName)
        {
            Type type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(fullName))
                .FirstOrDefault(candidate => candidate != null);

            Assert.That(type, Is.Not.Null, "Could not find runtime type " + fullName);
            return type;
        }

        private static UnityEngine.Object[] FindAll(Type type)
        {
            return UnityEngine.Object.FindObjectsByType(type, FindObjectsSortMode.None);
        }

        private static object FindOne(Type type)
        {
            return FindAll(type).FirstOrDefault();
        }

        private static object InvokeStatic(Type type, string methodName, params object[] arguments)
        {
            return type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, arguments);
        }

        private static object Invoke(object instance, string methodName, params object[] arguments)
        {
            return instance.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
                .Invoke(instance, arguments);
        }

        private static object GetProperty(object instance, string propertyName)
        {
            return instance.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance)
                .GetValue(instance);
        }

        private static string StateName(object flow)
        {
            return GetProperty(flow, "State").ToString();
        }
    }
}
