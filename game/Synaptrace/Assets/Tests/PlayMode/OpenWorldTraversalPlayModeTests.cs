using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Synaptrace.PlayMode.Tests
{
    /// <summary>Runs the actual campaign collision geometry through Box2D, with the same
    /// player hitbox, jump velocity and gravity as normal play. No frame-rate waits required.</summary>
    public sealed class OpenWorldTraversalPlayModeTests
    {
        private readonly List<Behaviour> suspended = new List<Behaviour>();
        private readonly List<Collider2D> suspendedTriggers = new List<Collider2D>();
        private SimulationMode2D previousSimulation;
        private Rigidbody2D player;
        private BoxCollider2D playerCollider;
        private BoxCollider2D[] terrain;
        private bool simulationChanged;
        private const float Step = 0.02f;

        [UnityTest]
        public IEnumerator EveryRelayCanBeReachedWithOrdinaryPlayerJumps()
        {
            yield return LoadAndPrepare();
            string[] regions = { "transit-hub", "wreckage-basin", "sunken-district", "neural-facility" };
            foreach (string region in regions)
            {
                BoxCollider2D previous = Ground(region, "Arrival concourse");
                JumpAndLand(previous, Ground(region, "Service avenue"));
                JumpAndLand(Ground(region, "Service avenue"), Ground(region, "Outbound viaduct"));
                BoxCollider2D[] stairs = terrain.Where(t => t.name.StartsWith(region + " / Ascension "))
                    .OrderBy(t => t.bounds.min.x).ToArray();
                Assert.That(stairs.Length, Is.GreaterThanOrEqualTo(5), region);
                foreach (BoxCollider2D stair in stairs)
                {
                    JumpAndLand(previous, stair);
                    previous = stair;
                }
                JumpAndLand(previous, Ground(region, "Relay observatory"));
            }
        }

        [UnityTest]
        public IEnumerator SignalSpireStairwayAndBothArenaCoverDecksArePhysicallyReachable()
        {
            yield return LoadAndPrepare();
            BoxCollider2D previous = Ground("signal-spire", "Spire approach");
            foreach (BoxCollider2D stair in terrain.Where(t => t.name.StartsWith("signal-spire / Spire ascent ")).OrderBy(t => t.bounds.min.x))
            {
                JumpAndLand(previous, stair);
                previous = stair;
            }
            BoxCollider2D arena = Ground("signal-spire", "Warden arena");
            JumpAndLand(previous, arena);
            JumpAndLand(arena, Ground("signal-spire", "Warden cover west"));
            JumpAndLand(arena, Ground("signal-spire", "Warden cover east"));
        }

        [UnityTest]
        public IEnumerator EveryUndergroundLiftLaunchesThePlayerThroughItsOpeningAndBackToStreet()
        {
            yield return LoadAndPrepare();
            for (int region = 0; region < 4; region++)
            foreach (bool west in new[] { true, false })
            {
                float opening = region * 80f + (west ? 26f : 56f);
                // Begin on the authored lower stair. The jump enters a real JumpPad trigger;
                // the test never directly supplies the lift's 20-unit launch velocity.
                player.position = new Vector2(opening + (west ? -2.5f : 3.5f), -4.5f + 0.63f);
                player.linearVelocity = Vector2.zero;
                Physics2D.SyncTransforms();
                Simulate(5);
                player.linearVelocity = new Vector2(west ? 9f : -9f, 13f);
                bool lifted = false;
                bool clearedStreet = false;
                bool landed = false;
                float targetStreetX = opening + 3f;
                for (int frame = 0; frame < 180; frame++)
                {
                    float targetX = clearedStreet ? targetStreetX : opening;
                    SteerToward(targetX);
                    Physics2D.Simulate(Step);
                    if (player.linearVelocity.y > 17f) lifted = true;
                    if (lifted && playerCollider.bounds.min.y > 0.14f) clearedStreet = true;
                    if (clearedStreet && Mathf.Abs(player.position.x - targetStreetX) < 0.18f &&
                        Mathf.Abs(playerCollider.bounds.min.y) < 0.06f && Mathf.Abs(player.linearVelocity.y) < 0.1f)
                    { landed = true; break; }
                }
                string label = "region " + region + (west ? " west" : " east");
                Assert.That(lifted, Is.True, label + " lift never fired its actual trigger");
                Assert.That(clearedStreet, Is.True, label + " lift hit an obstruction before clearing the street");
                Assert.That(landed, Is.True, label + " lift failed safe street landing; player at " + player.position);
            }
        }

        private IEnumerator LoadAndPrepare()
        {
            yield return SceneManager.LoadSceneAsync("OpenWorld", LoadSceneMode.Single);
            yield return null;
            Type playerType = RuntimeType("Synaptrace.Player.PlayerController");
            Component actor = (Component)UnityEngine.Object.FindFirstObjectByType(playerType);
            Assert.That(actor, Is.Not.Null);
            player = actor.GetComponent<Rigidbody2D>();
            playerCollider = actor.GetComponent<BoxCollider2D>();
            Assert.That(player.gravityScale, Is.EqualTo(3.2f).Within(0.001f));
            Assert.That(playerCollider.size, Is.EqualTo(new Vector2(0.78f, 1.18f)));
            terrain = UnityEngine.Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None)
                .Where(c => !c.isTrigger && c.gameObject.layer == LayerMask.NameToLayer("Ground")).ToArray();
            Assert.That(terrain.Length, Is.GreaterThan(90));
            // Retain the real solid colliders and service-lift callbacks. Combat, UI and
            // input cannot interfere with deterministic traversal, and are restored after.
            foreach (MonoBehaviour component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (component.GetType().Namespace?.StartsWith("Synaptrace") != true || !component.enabled) continue;
                if (component.GetType().FullName == "Synaptrace.Systems.JumpPad") continue;
                component.enabled = false;
                suspended.Add(component);
            }
            Type padType = RuntimeType("Synaptrace.Systems.JumpPad");
            foreach (Collider2D collider in UnityEngine.Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
            {
                if (!collider.enabled || !collider.isTrigger || collider.GetComponent(padType) != null) continue;
                collider.enabled = false;
                suspendedTriggers.Add(collider);
            }
            previousSimulation = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
            simulationChanged = true;
            Time.timeScale = 1f;
            Physics2D.SyncTransforms();
        }

        private void JumpAndLand(BoxCollider2D source, BoxCollider2D target)
        {
            float targetX = target.bounds.min.x + Mathf.Min(target.bounds.size.x * 0.5f, 1.4f);
            float takeoffX = Mathf.Min(source.bounds.max.x - 0.5f, target.bounds.min.x - 1.1f);
            takeoffX = Mathf.Max(source.bounds.min.x + 0.5f, takeoffX);
            player.position = new Vector2(takeoffX, source.bounds.max.y + 0.63f);
            player.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            Simulate(6);
            Assert.That(playerCollider.bounds.min.y, Is.EqualTo(source.bounds.max.y).Within(0.06f), "No takeoff support: " + source.name);
            player.linearVelocity = new Vector2(9f, 13f);
            bool landed = false;
            for (int frame = 0; frame < 100; frame++)
            {
                SteerToward(targetX);
                Physics2D.Simulate(Step);
                if (frame > 10 && Mathf.Abs(player.position.x - targetX) < 0.12f &&
                    Mathf.Abs(playerCollider.bounds.min.y - target.bounds.max.y) < 0.06f && Mathf.Abs(player.linearVelocity.y) < 0.1f)
                { landed = true; break; }
            }
            Assert.That(landed, Is.True, source.name + " -> " + target.name + " failed; final player position " + player.position);
            player.linearVelocity = Vector2.zero;
            Simulate(8);
            Assert.That(playerCollider.bounds.min.y, Is.EqualTo(target.bounds.max.y).Within(0.06f), "Unstable landing: " + target.name);
        }

        private void SteerToward(float targetX)
        {
            float distance = targetX - player.position.x;
            float speed = Mathf.Abs(distance) < 0.04f ? 0f : Mathf.Clamp(distance / Step, -9f, 9f);
            player.linearVelocity = new Vector2(speed, player.linearVelocity.y);
        }

        private static void Simulate(int frames)
        {
            for (int i = 0; i < frames; i++) Physics2D.Simulate(Step);
        }

        private BoxCollider2D Ground(string region, string name)
        {
            BoxCollider2D ground = terrain.SingleOrDefault(c => c.name == region + " / " + name);
            Assert.That(ground, Is.Not.Null, region + " / " + name);
            return ground;
        }

        private static Type RuntimeType(string name)
        {
            Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
            Assert.That(type, Is.Not.Null, name);
            return type;
        }

        [TearDown]
        public void RestorePhysicsAndComponents()
        {
            if (simulationChanged) Physics2D.simulationMode = previousSimulation;
            simulationChanged = false;
            foreach (Behaviour component in suspended) if (component != null) component.enabled = true;
            foreach (Collider2D collider in suspendedTriggers) if (collider != null) collider.enabled = true;
            suspended.Clear();
            suspendedTriggers.Clear();
            Time.timeScale = 1f;
        }
    }
}
