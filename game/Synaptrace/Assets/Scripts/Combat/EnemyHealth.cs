using System.Collections;
using Synaptrace.Enemies;
using Synaptrace.Presentation;
using UnityEngine;

namespace Synaptrace.Combat
{
    public sealed class EnemyHealth : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        private SpriteRenderer[] renderers;
        private Color[] baseColors;
        private EnemyHealthBar healthBar;

        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public float HealthNormalized => maxHealth > 0f ? Mathf.Clamp01(CurrentHealth / maxHealth) : 0f;
        public bool IsDead { get; private set; }
        public EnemyHealthBar HealthBar => healthBar;

        private void Awake()
        {
            CurrentHealth = maxHealth;
            CacheRenderers();
            healthBar = GetComponent<EnemyHealthBar>();

            if (healthBar == null)
            {
                healthBar = gameObject.AddComponent<EnemyHealthBar>();
            }
        }

        public void Configure(float health)
        {
            maxHealth = Mathf.Max(1f, health);
            CurrentHealth = maxHealth;
            IsDead = false;
            healthBar?.RefreshImmediate();
        }

        public void ConfigureHealthBar(float width, float localHeight)
        {
            if (healthBar == null)
            {
                healthBar = GetComponent<EnemyHealthBar>();

                if (healthBar == null)
                {
                    healthBar = gameObject.AddComponent<EnemyHealthBar>();
                }
            }

            healthBar.Configure(this, width, localHeight);
        }

        public void TakeDamage(float amount, Vector2 hitPoint, Vector2 direction)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            PixelCombatFx.EmitEnemyHit(hitPoint, direction);

            if (CurrentHealth <= 0f)
            {
                Die(direction);
                return;
            }

            StopAllCoroutines();
            StartCoroutine(FlashDamage());
        }

        private void Die(Vector2 direction)
        {
            IsDead = true;
            FindFirstObjectByType<Synaptrace.Telemetry.TelemetryTracker>()?.RecordEnemyDefeat();
            PixelCombatFx.EmitEnemyDeath(transform.position);
            RushEnemyController controller = GetComponent<RushEnemyController>();

            if (controller != null)
            {
                controller.SetKilled();
            }

            Collider2D[] colliders = GetComponentsInChildren<Collider2D>();

            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            Rigidbody2D body = GetComponent<Rigidbody2D>();

            if (body != null)
            {
                body.linearVelocity = new Vector2(direction.x * 2.5f, 2.2f);
            }

            StartCoroutine(DeathBurst());
        }

        private IEnumerator FlashDamage()
        {
            CacheRenderers();

            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].color = Color.white;
            }

            yield return new WaitForSeconds(0.06f);

            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].color = baseColors[i];
            }
        }

        private IEnumerator DeathBurst()
        {
            CacheRenderers();
            float elapsed = 0f;
            Vector3 startScale = transform.localScale;

            while (elapsed < 0.22f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / 0.22f);
                transform.localScale = Vector3.Lerp(startScale, new Vector3(startScale.x * 1.35f, 0.05f, 1f), t);

                for (int i = 0; i < renderers.Length; i++)
                {
                    Color color = Color.Lerp(Color.white, new Color(1f, 0.05f, 0.38f, 0f), t);
                    renderers[i].color = color;
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        private void CacheRenderers()
        {
            SpriteRenderer[] current = GetComponentsInChildren<SpriteRenderer>(true);

            if (renderers != null && renderers.Length == current.Length)
            {
                return;
            }

            renderers = current;
            baseColors = new Color[renderers.Length];

            for (int i = 0; i < renderers.Length; i++)
            {
                baseColors[i] = renderers[i].color;
            }
        }
    }
}
