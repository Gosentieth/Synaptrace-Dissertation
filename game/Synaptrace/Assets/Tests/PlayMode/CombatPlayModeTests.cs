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
    public sealed class CombatPlayModeTests
    {
        [UnityTest]
        public IEnumerator FirstLevelProvidesWorkingTwoSlotArsenalAndDamage()
        {
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            yield return null;

            Type flowType = GetLoadedType("Synaptrace.Core.GameFlowController");
            Type playerType = GetLoadedType("Synaptrace.Player.PlayerController");
            Type weaponControllerType = GetLoadedType("Synaptrace.Combat.PlayerWeaponController");
            Type weaponPickupType = GetLoadedType("Synaptrace.Combat.WeaponPickup");
            Type weaponType = GetLoadedType("Synaptrace.Combat.WeaponType");
            Type healthType = GetLoadedType("Synaptrace.Combat.EnemyHealth");
            Type archetypeControllerType = GetLoadedType("Synaptrace.Enemies.RushEnemyController");
            Type pixelSnapType = GetLoadedType("Synaptrace.Presentation.PixelSnapCamera");
            Type pixelStylerType = GetLoadedType("Synaptrace.Presentation.PixelWorldStyler");

            object flow = InvokeStatic(flowType, "EnsureExists");
            Invoke(flow, "StartCampaign");
            yield return null;

            UnityEngine.Object player = FindOne(playerType);
            Assert.That(player, Is.Not.Null);
            Component arsenal = ((Component)player).GetComponent(weaponControllerType);
            Assert.That(arsenal, Is.Not.Null);
            Assert.That((string)Invoke(arsenal, "GetSlotName", 0), Is.EqualTo("SMG"));
            Assert.That((int)GetProperty(arsenal, "OccupiedSlotCount"), Is.EqualTo(1));
            Assert.That(FindAll(weaponPickupType), Has.Length.EqualTo(4));
            Assert.That(FindAll(archetypeControllerType), Has.Length.EqualTo(4));
            Assert.That(FindAll(pixelSnapType), Has.Length.EqualTo(1));
            Assert.That(FindAll(pixelStylerType), Has.Length.EqualTo(1));
            SpriteRenderer playerSprite = GameObject.Find("Protagonist Sprite").GetComponent<SpriteRenderer>();
            Assert.That(playerSprite.sprite, Is.Not.Null);
            Assert.That(playerSprite.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(playerSprite.transform.localPosition.y, Is.LessThanOrEqualTo(-0.09f));
            Component visualAnimator = GameObject.Find("Visual Root - Protagonist")
                .GetComponent(GetLoadedType("Synaptrace.Player.PlayerVisualAnimator"));
            Assert.That((int)GetProperty(visualAnimator, "PixelRunFrameCount"), Is.EqualTo(8));
            Assert.That((int)GetProperty(visualAnimator, "PixelActionFrameCount"), Is.EqualTo(8));
            Assert.That((bool)GetProperty(arsenal, "HeldWeaponIsAnchored"), Is.True);

            object shotgun = Enum.Parse(weaponType, "Shotgun");
            object[] pickupArguments = { shotgun, null };
            bool pickedUp = (bool)arsenal.GetType().GetMethod("TryPickup").Invoke(arsenal, pickupArguments);
            Assert.That(pickedUp, Is.True);
            Assert.That((string)GetProperty(arsenal, "ActiveWeaponName"), Is.EqualTo("SHOTGUN"));
            Assert.That((int)GetProperty(arsenal, "OccupiedSlotCount"), Is.EqualTo(2));

            Invoke(arsenal, "SelectSlot", 0);
            int fullMagazine = (int)GetProperty(arsenal, "MagazineAmmo");

            GameObject target = new GameObject("Combat Test Target");
            target.transform.position = ((Component)player).transform.position + Vector3.right * 2f;
            BoxCollider2D targetCollider = target.AddComponent<BoxCollider2D>();
            targetCollider.size = Vector2.one;
            targetCollider.isTrigger = true;
            Component health = target.AddComponent(healthType);
            Invoke(health, "Configure", 10f);
            Physics2D.SyncTransforms();

            Assert.That((bool)Invoke(arsenal, "TryFire", Vector2.right), Is.True);
            Assert.That((bool)GetProperty(health, "IsDead"), Is.True);
            Assert.That(GameObject.Find("Pixel Muzzle Particles"), Is.Not.Null);
            Assert.That(GameObject.Find("Pixel Enemy Destruction"), Is.Not.Null);
            Assert.That((int)GetProperty(arsenal, "MagazineAmmo"), Is.EqualTo(fullMagazine - 1));
            Assert.That((bool)Invoke(arsenal, "BeginReload"), Is.True);
            Invoke(arsenal, "CompleteReloadImmediatelyForTests");
            Assert.That((int)GetProperty(arsenal, "MagazineAmmo"), Is.EqualTo(fullMagazine));
        }

        [UnityTest]
        public IEnumerator SecondLevelContainsAllWeaponPickupsAndThreeEnemyDesigns()
        {
            yield return SceneManager.LoadSceneAsync(1, LoadSceneMode.Single);
            yield return null;

            Type weaponPickupType = GetLoadedType("Synaptrace.Combat.WeaponPickup");
            Type archetypeControllerType = GetLoadedType("Synaptrace.Enemies.RushEnemyController");
            Type healthType = GetLoadedType("Synaptrace.Combat.EnemyHealth");
            Type weaponControllerType = GetLoadedType("Synaptrace.Combat.PlayerWeaponController");

            Assert.That(FindAll(weaponPickupType), Has.Length.EqualTo(4));
            Assert.That(FindAll(archetypeControllerType), Has.Length.EqualTo(3));
            Assert.That(FindAll(healthType), Has.Length.EqualTo(3));
            Assert.That(FindAll(weaponControllerType), Has.Length.EqualTo(1));
            Type healthBarType = GetLoadedType("Synaptrace.Combat.EnemyHealthBar");
            Assert.That(FindAll(healthBarType), Has.Length.EqualTo(3));
            SpriteRenderer playerSprite = GameObject.Find("Protagonist Sprite").GetComponent<SpriteRenderer>();
            Assert.That(playerSprite.sprite, Is.Not.Null);
            Assert.That(playerSprite.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));

            string[] archetypes = FindAll(archetypeControllerType)
                .Select(enemy => GetProperty(enemy, "Archetype").ToString())
                .Distinct()
                .ToArray();
            Assert.That(archetypes, Is.EquivalentTo(new[] { "Skitter", "Sentinel", "Brute" }));

            foreach (Component enemy in FindAll(archetypeControllerType).Cast<Component>())
            {
                Assert.That((bool)GetProperty(enemy, "IsGroundedToPlatform"), Is.True, enemy.name);
                Assert.That((int)GetProperty(enemy, "ActiveAnimationFrame"), Is.InRange(0, 7), enemy.name);
                Assert.That(enemy.transform.Cast<Transform>().Any(child => child.name == "Enemy HP Bar"), Is.True, enemy.name);
            }
        }

        [UnityTearDown]
        public IEnumerator RestoreTimeScale()
        {
            Time.timeScale = 1f;
            yield return null;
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

        private static UnityEngine.Object FindOne(Type type)
        {
            return FindAll(type).FirstOrDefault();
        }

        private static object InvokeStatic(Type type, string methodName, params object[] arguments)
        {
            return type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static).Invoke(null, arguments);
        }

        private static object Invoke(object instance, string methodName, params object[] arguments)
        {
            return instance.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance).Invoke(instance, arguments);
        }

        private static object GetProperty(object instance, string propertyName)
        {
            return instance.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance).GetValue(instance);
        }
    }
}
