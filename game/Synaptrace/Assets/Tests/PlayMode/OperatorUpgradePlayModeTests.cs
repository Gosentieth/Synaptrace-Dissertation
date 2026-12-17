using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Synaptrace.PlayMode.Tests
{
    public sealed class OperatorUpgradePlayModeTests
    {
        private object flow,health,role,weapon,dev;
        private Component player;
        private int savedClass;
        private static Type T(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
        private static object Find(string name)=>UnityEngine.Object.FindFirstObjectByType(T(name));
        private static object P(object value,string name)=>value.GetType().GetProperty(name).GetValue(value);
        private static object Call(object value,string name,params object[] args)=>value.GetType().GetMethod(name).Invoke(value,args);
        [UnitySetUp] public IEnumerator Setup()
        {
            savedClass=PlayerPrefs.GetInt("Synaptrace.Operator",0);PlayerPrefs.SetInt("Synaptrace.Operator",0);
            var old=Find("Synaptrace.Core.GameFlowController") as Component;if(old!=null) UnityEngine.Object.Destroy(old.gameObject);
            yield return null;yield return SceneManager.LoadSceneAsync("OpenWorld");yield return null;
            flow=Find("Synaptrace.Core.GameFlowController");Call(flow,"StartCampaign");
            yield return null;yield return null;yield return null;
            player=(Component)Find("Synaptrace.Player.PlayerController");
            health=player.GetComponent(T("Synaptrace.Player.PlayerVitality"));role=player.GetComponent(T("Synaptrace.Player.OperatorLoadout"));
            weapon=player.GetComponent(T("Synaptrace.Combat.PlayerWeaponController"));dev=Find("Synaptrace.Core.DeveloperSession");
            foreach(Component enemy in UnityEngine.Object.FindObjectsByType(T("Synaptrace.Enemies.RushEnemyController"),FindObjectsSortMode.None)) ((Behaviour)enemy).enabled=false;
            player.GetComponent<Rigidbody2D>().simulated=false;
            yield return new WaitForSeconds(1.35f);
        }
        [Test]
        public void CampaignUsesOriginalPixelLayersAndSixAnimatedCamps()
        {
            var sprites = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            Assert.That(sprites.Count(s => s.name == "Checkpoint camp" && s.sprite != null), Is.EqualTo(6));
            foreach (string id in new[] {"transit-hub", "wreckage-basin", "sunken-district", "neural-facility", "signal-spire"})
            foreach (string layer in new[] {"-vista", "-arch"})
            {
                var sprite = sprites.Single(s => s.name == id + layer).sprite;
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(560,270)));
                Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            }
        }

        [Test]
        public void EarlyReleaseShortensOnlyPlayerJumps()
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var type = player.GetType();
            var body = player.GetComponent<Rigidbody2D>();
            void Release(float speed, bool held)
            {
                type.GetField("jumpLaunchSpeed", flags).SetValue(player, 13f);
                type.GetField("jumpHeld", flags).SetValue(player, held);
                body.linearVelocity = new Vector2(8, speed);
                type.GetMethod("ApplyJumpRelease", flags).Invoke(player, null);
            }
            Release(13f, true);
            Assert.That(body.linearVelocity.y, Is.EqualTo(13f));
            Release(13f, false);
            Assert.That(body.linearVelocity.y, Is.EqualTo(7.28f).Within(.001f));
            Assert.That(body.linearVelocity.x, Is.EqualTo(8f));
            Release(20f, false);
            Assert.That(body.linearVelocity.y, Is.EqualTo(20f), "A lift owns this launch");
        }

        [Test]
        public void PilotMetadataRetainsStartingClassAndFlagsChanges()
        {
            var tracker = Find("Synaptrace.Telemetry.TelemetryTracker");
            Call(role, "Apply", Enum.Parse(T("Synaptrace.Player.OperatorRole"), "Engineer"));
            var json = (string)Call(tracker, "ToExperimentJson");
            Assert.That(json, Does.Contain("\"initialClass\": \"VANGUARD\""));
            Assert.That(json, Does.Contain("\"journeyStart\": \"new\""));
            Assert.That(json, Does.Contain("\"settingsChanged\": true"));
        }

        [UnityTest] public IEnumerator HitsAreNonlethalInvulnerabilityGatesRepeatsAndDeathRestoresHealth()
        {
            float max=(float)P(health,"Maximum");
            Assert.That(Call(health,"TakeDamage",20f,"test enemy",false,Vector2.zero),Is.EqualTo(true));
            Assert.That((float)P(health,"Current"),Is.EqualTo(max-16).Within(.01f));
            Assert.That(P(flow,"State").ToString(),Is.EqualTo("Playing"));
            Assert.That(Call(health,"TakeDamage",20f,"same contact frame",false,Vector2.zero),Is.EqualTo(false));
            yield return new WaitForSeconds(.9f);
            Call(dev,"SetOverride","god",true);
            Assert.That(Call(health,"TakeDamage",1000f,"protected",false,Vector2.zero),Is.EqualTo(false));
            Call(dev,"SetOverride","god",false);
            Assert.That(Call(health,"TakeDamage",1000f,"lethal",false,Vector2.zero),Is.EqualTo(true));
            yield return new WaitForSeconds(.9f);
            Assert.That((float)P(health,"Current"),Is.EqualTo(max));
            Assert.That(P(health,"IsInvulnerable"),Is.EqualTo(true));
        }
        [UnityTest] public IEnumerator ClassesHaveDistinctWeaponsAndEngineerRepairUsesCooldown()
        {
            Type roles=T("Synaptrace.Player.OperatorRole");
            Call(role,"Apply",Enum.Parse(roles,"Strider"));Call(weapon,"RefillAtCheckpoint");
            Assert.That(P(weapon,"ActiveWeaponName"),Is.EqualTo("PULSE CARBINE"));Assert.That(P(weapon,"MagazineAmmo"),Is.EqualTo(24));
            Assert.That(P(health,"Maximum"),Is.EqualTo(110f));
            Call(role,"Apply",Enum.Parse(roles,"Engineer"));Call(weapon,"RefillAtCheckpoint");
            Assert.That(P(weapon,"ActiveWeaponName"),Is.EqualTo("ARC RIFLE"));
            Assert.That(P(health,"Maximum"),Is.EqualTo(125f));
            Assert.That(Call(health,"TakeDamage",60f,"test",false,Vector2.zero),Is.EqualTo(true));
            float before=(float)P(health,"Current");
            Assert.That(Call(role,"UseAbility"),Is.EqualTo(true));Assert.That((float)P(health,"Current"),Is.EqualTo(before+50).Within(.01f));
            Assert.That(Call(role,"UseAbility"),Is.EqualTo(false));
            yield return null;
        }
        [UnityTest] public IEnumerator TestOverridesSuspendLearningAndExportLabelsAndAmmoPersists()
        {
            Call(dev,"SetOverride","ammo",true);Call(weapon,"RefillAtCheckpoint");
            int ammo=(int)P(weapon,"MagazineAmmo");
            Assert.That(Call(weapon,"TryFire",Vector2.right),Is.EqualTo(true));
            Assert.That(P(weapon,"MagazineAmmo"),Is.EqualTo(ammo));
            var ai=Find("Synaptrace.Adaptation.DifficultyManager");Assert.That(P(ai,"TestingSuspended"),Is.EqualTo(true));
            Call(dev,"ResetOverrides");Assert.That(P(dev,"Modified"),Is.EqualTo(true));Assert.That(P(ai,"TestingSuspended"),Is.EqualTo(true));
            string path=(string)Call(dev,"Export");Assert.That(Directory.Exists(path),Is.True);
            Assert.That(File.ReadAllText(Path.Combine(path,"manifest.json")),Does.Contain("\"modified\": true"));
            Assert.That(File.Exists(Path.Combine(path,"telemetry.json")),Is.True);Assert.That(File.Exists(Path.Combine(path,"samples.csv")),Is.True);Assert.That(File.Exists(Path.Combine(path,"decisions.jsonl")),Is.True);
            yield return null;
        }
        [UnityTest] public IEnumerator PauseRejectsDamageAndJointRigKeepsWeaponAttached()
        {
            Assert.That(player.GetComponentInChildren(T("Synaptrace.Player.OperatorRig")),Is.Not.Null);
            Assert.That(P(weapon,"HeldWeaponIsAnchored"),Is.EqualTo(true));
            Call(flow,"PauseGame");float hp=(float)P(health,"Current");
            Assert.That(Call(health,"TakeDamage",20f,"paused",false,Vector2.zero),Is.EqualTo(false));
            Assert.That(P(health,"Current"),Is.EqualTo(hp));
            Call(flow,"ResumeGame");yield return null;
            Vector3 hand=(Vector3)P(weapon,"TriggerHand");
            Assert.That(float.IsNaN(hand.x)||float.IsInfinity(hand.y),Is.False);
            Assert.That(Vector3.Distance(hand,player.transform.position),Is.LessThan(1f));
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            PlayerPrefs.SetInt("Synaptrace.Operator",savedClass);
            if(flow is Component component) UnityEngine.Object.Destroy(component.gameObject);
            Time.timeScale=1;yield return null;
        }
    }
}
