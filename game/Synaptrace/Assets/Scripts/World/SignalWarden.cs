using Synaptrace.Adaptation;
using Synaptrace.Combat;
using Synaptrace.Core;
using Synaptrace.Enemies;
using Synaptrace.Player;
using Synaptrace.Presentation;
using UnityEngine;

namespace Synaptrace.World
{
    public sealed class SignalWarden : MonoBehaviour
    {
        public static SignalWarden Instance { get; private set; }
        public bool IsEngaged { get; private set; }
        public float Health01 => health != null ? health.HealthNormalized : 0f;
        public string PhaseName => Health01 > .66f ? "I / SENTINEL" : Health01 > .33f ? "II / FRACTURE" : "III / LAST SIGNAL";
        private OpenWorldProgression owner;
        private EnemyHealth health;
        private SpriteRenderer sprite;
        private BoxCollider2D hurtbox;
        private Vector2 origin;
        private float attackAt;
        private float telegraphUntil;
        private bool telegraphing;
        private bool notified;
        private Vector2 aim;
        private Transform attacks;

        public static SignalWarden Create(OpenWorldProgression owner, Vector2 position)
        {
            var go = new GameObject("Signal Warden"); go.transform.position = position;
            var body = go.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            var hurtbox = go.AddComponent<BoxCollider2D>(); hurtbox.isTrigger = true; hurtbox.size = new Vector2(2.1f,3.2f);
            var visual = EnemyVisualFactory.Create(go.transform,EnemyArchetype.Brute);
            visual.localScale = new Vector3(2.8f,2.8f,1);
            // Brute frames use a foot-aligned pivot. Match the visible feet to the
            // bottom of the hurtbox so contact never kills below a floating sprite.
            visual.localPosition = new Vector3(0f, -hurtbox.size.y * .5f - .05f, 0f);
            var health = go.AddComponent<EnemyHealth>(); health.Configure(1100f); health.ConfigureHealthBar(3f,2.2f);
            var boss = go.AddComponent<SignalWarden>(); boss.owner = owner; boss.origin = position;
            boss.health = health; boss.sprite = visual.GetComponent<SpriteRenderer>(); boss.hurtbox = hurtbox;
            hurtbox.enabled = false;
            boss.attacks = new GameObject("Warden projectiles").transform;
            boss.ResetEncounter(); return boss;
        }

        private void Awake() { Instance = this; }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (attacks != null) Destroy(attacks.gameObject);
        }

        public void ResetEncounter()
        {
            if (notified || health == null || health.IsDead) return;
            IsEngaged = false; telegraphing = false;
            health.Configure(1100); transform.position = origin;
            attackAt = Time.time + 2.5f;
            if (attacks != null) foreach (Transform projectile in attacks) Destroy(projectile.gameObject);
        }

        private void Update()
        {
            if(DeveloperSession.Instance?.FreezeEnemies==true) { attackAt=Time.time+1;telegraphing=false;return; }
            if (health == null || owner == null) return;
            if (health.IsDead)
            {
                if (!notified) { notified = true; IsEngaged = false; owner.NotifyBossDefeated(); }
                return;
            }
            bool playing = GameFlowController.Instance != null && GameFlowController.Instance.IsGameplayActive;
            if (!playing || owner.Player == null) return;
            Vector2 player = owner.Player.transform.position;
            bool inArena = player.x > 377f && player.y > 7f;
            if (!inArena) { if (IsEngaged) ResetEncounter(); hurtbox.enabled = false; return; }
            hurtbox.enabled = true;
            if (!IsEngaged) { IsEngaged = true; attackAt = Time.time + 2.2f; owner.Notify("SIGNAL WARDEN / Watch the bright wind-up. Jump the low pulses; phase through the fan."); }
            transform.position = origin + new Vector2(Mathf.Sin(Time.time * .7f) * 1.8f, Mathf.Sin(Time.time * 1.2f) * .2f);
            sprite.flipX = player.x < transform.position.x;
            sprite.color = telegraphing ? Color.Lerp(Color.white, new Color(1,.18f,.45f),Mathf.PingPong(Time.time * 6f,1f)) : Color.white;
            if (telegraphing && Time.time >= telegraphUntil)
            { Fire(); telegraphing = false; attackAt = Time.time + (Health01 > .66f ? 2.4f : Health01 > .33f ? 1.9f : 1.45f); }
            else if (!telegraphing && Time.time >= attackAt)
            {
                telegraphing = true;
                var difficulty = owner.GetComponent<DifficultyManager>();
                int tier = difficulty != null ? difficulty.CurrentTier : 2;
                telegraphUntil = Time.time + Mathf.Lerp(1.15f,.68f,tier / 4f);
                aim = (player - (Vector2)transform.position).normalized;
            }
        }

        private void Fire()
        {
            int count = Health01 > .66f ? 1 : Health01 > .33f ? 3 : 5;
            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * .5f) * 18f;
                Vector2 direction = Quaternion.Euler(0,0,angle) * aim;
                SpawnPulse(transform.position, direction * (Health01 > .33f ? 5.8f : 6.6f));
            }
            if (Health01 < .66f)
            {
                SpawnPulse(new Vector2(transform.position.x,8.25f),Vector2.left * 5f);
                SpawnPulse(new Vector2(transform.position.x,8.25f),Vector2.right * 5f);
            }
        }

        private void SpawnPulse(Vector2 position, Vector2 velocity)
        {
            var go = new GameObject("Warden pulse"); go.transform.SetParent(attacks,false); go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = WorldShapeLibrary.Square;
            renderer.color = new Color(1,.18f,.45f); renderer.sortingOrder = 25;
            go.transform.localScale = new Vector3(.35f,.35f,1); go.transform.rotation = Quaternion.Euler(0,0,45);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = velocity; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = go.AddComponent<CircleCollider2D>(); collider.isTrigger = true;
            go.AddComponent<WardenPulse>(); Destroy(go,5f);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if(DeveloperSession.Instance?.FreezeEnemies==true) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (IsEngaged && player != null) player.GetComponent<PlayerVitality>()?.TakeDamage(26,"Signal Warden contact",false,player.transform.position-transform.position);
        }
    }

    public sealed class WardenPulse : MonoBehaviour
    {
        private Vector2 savedVelocity;
        private bool frozen;
        private void Update()
        {
            bool freeze=DeveloperSession.Instance?.FreezeEnemies==true;
            var body=GetComponent<Rigidbody2D>();
            if(freeze && !frozen) { savedVelocity=body.linearVelocity;body.linearVelocity=Vector2.zero; }
            else if(!freeze && frozen) body.linearVelocity=savedVelocity;
            frozen=freeze;
        }
        private void OnTriggerEnter2D(Collider2D other)
        {
            if(DeveloperSession.Instance?.FreezeEnemies==true) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                player.GetComponent<PlayerVitality>()?.TakeDamage(20,"Warden pulse",false,player.transform.position-transform.position);
                Destroy(gameObject);
            }
            else if (!other.isTrigger) Destroy(gameObject);
        }
    }
}
