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
    public sealed class OpenWorldFlowPlayModeTests
    {
        private static Type T(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static object Find(string name) => UnityEngine.Object.FindFirstObjectByType(T(name));
        private static object P(object o, string name) => o.GetType().GetProperty(name).GetValue(o);
        private static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name).Invoke(o,args);
        private static object Kind(string name) => Enum.Parse(T("Synaptrace.World.WorldInteractionKind"),name);

        [UnityTest]
        public IEnumerator RelaysSaveResumeCheckpointAndWardenGateCompleteTheJourney()
        {
            var old = Find("Synaptrace.Core.GameFlowController") as Component;
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("OpenWorld");
            yield return null;
            var flow = Find("Synaptrace.Core.GameFlowController");
            Assert.That(P(flow,"State").ToString(),Is.EqualTo("Title"));
            Call(flow,"StartCampaign");
            yield return null;
            yield return null;
            yield return null;
            var world = Find("Synaptrace.World.OpenWorldProgression");
            Assert.That(P(flow,"State").ToString(),Is.EqualTo("Playing"));
            Assert.That((int)P(world,"RelayCount"),Is.Zero);
            Assert.That(Call(world,"Interact",Kind("Exit"),"signal-spire"),Is.EqualTo(false),"Exit must remain sealed before relay restoration.");
            string[] regions = { "transit-hub","wreckage-basin","sunken-district","neural-facility" };
            foreach (string region in regions)
            {
                Assert.That(Call(world,"Interact",Kind("Relay"),region),Is.EqualTo(true));
                Assert.That(Call(world,"Interact",Kind("Relay"),region),Is.EqualTo(false),"Relay cannot be counted twice.");
            }
            Assert.That(Call(world,"Interact",Kind("Fragment"),"sunken-district"),Is.EqualTo(true));
            Call(world,"ActivateCheckpoint","sunken-district");
            Call(world,"SaveGame");
            Call(flow,"PauseGame");
            Assert.That(Time.timeScale,Is.Zero);
            Call(flow,"ReturnToTitle");
            Call(flow,"ContinueCampaign");
            yield return null;
            yield return null;
            yield return null;
            world = Find("Synaptrace.World.OpenWorldProgression");
            Assert.That((int)P(world,"RelayCount"),Is.EqualTo(4));
            Assert.That((int)P(world,"FragmentCount"),Is.EqualTo(1));
            Assert.That(P(world,"CheckpointName"),Is.EqualTo("Sunken District"));
            Assert.That(Call(world,"Interact",Kind("Exit"),"signal-spire"),Is.EqualTo(false),"All relays alone must not bypass the boss.");
            var player = (Component)P(world,"Player");
            Call(player,"RespawnAt",new Vector3(380,8.75f,0));
            yield return null;
            yield return null;
            var boss = (Component)Find("Synaptrace.World.SignalWarden");
            Assert.That(boss,Is.Not.Null);
            Assert.That(P(boss,"IsEngaged"),Is.EqualTo(true));
            var health = boss.GetComponent(T("Synaptrace.Combat.EnemyHealth"));
            Call(health,"TakeDamage",2000f,new Vector2(389,9),Vector2.right);
            yield return null;
            yield return null;
            Assert.That(P(world,"BossDefeated"),Is.EqualTo(true));
            Assert.That(Call(world,"Interact",Kind("Exit"),"signal-spire"),Is.EqualTo(true));
            Assert.That(P(flow,"State").ToString(),Is.EqualTo("CampaignComplete"));
            Assert.That(P(player,"ControlsEnabled"),Is.EqualTo(false));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            var flow = Find("Synaptrace.Core.GameFlowController") as Component;
            if (flow != null) UnityEngine.Object.Destroy(flow.gameObject);
            Time.timeScale = 1f;
            yield return null;
        }
    }
}
