using UnityEngine;

namespace Synaptrace.Presentation
{
    public static class PixelCombatFx
    {
        private static Material pixelMaterial;

        public static void EmitMuzzle(Vector2 position, Vector2 direction, Color color, int intensity = 1)
        {
            EmitDirected(
                "Pixel Muzzle Particles",
                position,
                color,
                Mathf.Clamp(4 + intensity * 2, 4, 10),
                direction,
                0.55f,
                2.8f + intensity * 0.25f,
                0.035f,
                0.075f,
                0f,
                0.07f,
                0.16f);
        }

        public static void EmitImpact(Vector2 position, Color color, Vector2 surfaceDirection)
        {
            EmitDirected(
                "Pixel Impact Sparks",
                position,
                Color.Lerp(color, Color.white, 0.22f),
                7,
                surfaceDirection,
                1.05f,
                2.1f,
                0.025f,
                0.06f,
                0.55f,
                0.1f,
                0.24f);
        }

        public static void EmitShell(Vector2 position, Vector2 firingDirection, int count = 1)
        {
            Vector2 ejectionDirection = new Vector2(-firingDirection.x * 0.4f, 1f).normalized;
            EmitDirected(
                "Pixel Shell Casings",
                position,
                new Color(1f, 0.58f, 0.08f, 1f),
                Mathf.Clamp(count, 1, 3),
                ejectionDirection,
                0.42f,
                1.6f,
                0.025f,
                0.045f,
                1.7f,
                0.34f,
                0.62f);
        }

        public static void EmitPickup(Vector2 position, Color color)
        {
            EmitRadial("Pixel Pickup Burst", position, color, 18, 2.2f, 0.04f, 0.085f, 0.18f, 0.42f);
        }

        public static void EmitEnemyHit(Vector2 position, Vector2 incomingDirection)
        {
            EmitDirected(
                "Pixel Corruption Hit",
                position,
                new Color(1f, 0.08f, 0.34f, 1f),
                9,
                incomingDirection,
                1.25f,
                1.8f,
                0.035f,
                0.07f,
                0.35f,
                0.12f,
                0.3f);
        }

        public static void EmitEnemyDeath(Vector2 position)
        {
            EmitRadial(
                "Pixel Enemy Destruction",
                position,
                new Color(1f, 0.04f, 0.38f, 1f),
                26,
                3.3f,
                0.045f,
                0.11f,
                0.22f,
                0.58f);
            EmitRadial(
                "Pixel Enemy Signal Fragments",
                position,
                new Color(0.12f, 0.94f, 1f, 1f),
                12,
                2.1f,
                0.025f,
                0.055f,
                0.16f,
                0.42f);
        }

        public static void EmitEnemyAttack(Vector2 position, Vector2 direction, bool heavy)
        {
            EmitDirected(
                heavy ? "Pixel Brute Attack" : "Pixel Enemy Attack",
                position,
                new Color(1f, 0.04f, 0.38f, 1f),
                heavy ? 22 : 12,
                direction,
                heavy ? 1.15f : 0.58f,
                heavy ? 3.2f : 2.5f,
                heavy ? 0.055f : 0.035f,
                heavy ? 0.13f : 0.085f,
                heavy ? 1.1f : 0.2f,
                0.12f,
                heavy ? 0.48f : 0.32f);
        }

        public static void EmitPhaseTrail(Vector2 position, float facingDirection)
        {
            Vector2 wakeDirection = new Vector2(-Mathf.Sign(facingDirection), Random.Range(-0.18f, 0.18f));
            EmitDirected(
                "Pixel Phase Trail",
                position,
                new Color(0.12f, 0.94f, 1f, 0.72f),
                5,
                wakeDirection,
                0.7f,
                1.15f,
                0.05f,
                0.12f,
                0f,
                0.12f,
                0.28f);
        }

        private static void EmitRadial(
            string objectName,
            Vector2 position,
            Color color,
            int count,
            float speed,
            float minSize,
            float maxSize,
            float minLifetime,
            float maxLifetime)
        {
            ParticleSystem particles = CreateSystem(objectName, position, count, maxLifetime, 0.45f);

            for (int i = 0; i < count; i++)
            {
                Vector2 direction = Random.insideUnitCircle.normalized;
                EmitParticle(particles, direction * Random.Range(speed * 0.55f, speed), color, minSize, maxSize, minLifetime, maxLifetime);
            }

            particles.Play();
        }

        private static void EmitDirected(
            string objectName,
            Vector2 position,
            Color color,
            int count,
            Vector2 direction,
            float spread,
            float speed,
            float minSize,
            float maxSize,
            float gravity,
            float minLifetime,
            float maxLifetime)
        {
            ParticleSystem particles = CreateSystem(objectName, position, count, maxLifetime, gravity);
            Vector2 normalizedDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;

            for (int i = 0; i < count; i++)
            {
                Vector2 velocityDirection = (normalizedDirection + Random.insideUnitCircle * spread).normalized;
                EmitParticle(
                    particles,
                    velocityDirection * Random.Range(speed * 0.55f, speed),
                    color,
                    minSize,
                    maxSize,
                    minLifetime,
                    maxLifetime);
            }

            particles.Play();
        }

        private static ParticleSystem CreateSystem(string objectName, Vector2 position, int maxParticles, float lifetime, float gravity)
        {
            GameObject effectObject = new GameObject(objectName);
            effectObject.transform.position = position;
            ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.05f;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = 0.06f;
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.maxParticles = Mathf.Max(8, maxParticles);

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingOrder = 34;

            if (PixelMaterial != null)
            {
                renderer.sharedMaterial = PixelMaterial;
            }

            Object.Destroy(effectObject, lifetime + 0.7f);
            return particles;
        }

        private static void EmitParticle(
            ParticleSystem particles,
            Vector2 velocity,
            Color color,
            float minSize,
            float maxSize,
            float minLifetime,
            float maxLifetime)
        {
            ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
            {
                velocity = velocity,
                startColor = Random.value > 0.7f ? Color.Lerp(color, Color.white, 0.55f) : color,
                startSize = Random.Range(minSize, maxSize),
                startLifetime = Random.Range(minLifetime, maxLifetime),
                rotation = Random.Range(0f, 360f)
            };
            particles.Emit(emit, 1);
        }

        private static Material PixelMaterial
        {
            get
            {
                if (pixelMaterial != null)
                {
                    return pixelMaterial;
                }

                Shader shader = Shader.Find("Sprites/Default");

                if (shader != null)
                {
                    pixelMaterial = new Material(shader)
                    {
                        name = "Synaptrace Pixel Particle Material",
                        hideFlags = HideFlags.HideAndDontSave
                    };
                }

                return pixelMaterial;
            }
        }
    }
}
