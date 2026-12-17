using UnityEngine;

namespace Synaptrace.World
{
    /// <summary>Dimensional atmosphere built from batched geometry: deep skyline, near skyline,
    /// volumetric-looking haze, foreground framing and subtle drifting motes.</summary>
    public sealed class OpenWorldAtmosphere : MonoBehaviour
    {
        private Camera target;
        private OpenWorldRegion[] regions;
        private Transform horizon;
        private Transform distantCity;
        private Transform mist;
        private Transform motes;
        private Vector3 initialCamera;

        public void Initialize(Camera camera, OpenWorldRegion[] worldRegions)
        {
            target = camera;
            regions = worldRegions;
            if (target == null) return;
            initialCamera = target.transform.position;
            Transform root = new GameObject("The Severed City - dimensional atmosphere").transform;
            root.SetParent(transform, false);
            OpenWorldMeshBuilder sky = new OpenWorldMeshBuilder();
            sky.QuadGradient(-160f, -30f, 780f, 95f, new Color(0.10f, 0.17f, 0.24f), new Color(0.014f, 0.024f, 0.06f));
            sky.Disc(new Vector2(18f, 10f), 4.4f, new Color(0.58f, 0.75f, 0.83f, 0.022f));
            sky.Disc(new Vector2(18f, 10f), 3.6f, new Color(0.65f, 0.86f, 0.89f, 0.055f));
            sky.Disc(new Vector2(18f, 10f), 3f, new Color(0.71f, 0.89f, 0.89f, 0.14f));
            for (int i = 0; i < 180; i++)
            {
                float x = -110f + Hash(i, 14) % 6800 / 10f;
                float y = 4f + Hash(i, 42) % 480 / 10f;
                sky.Quad(x, y, 0.045f, 0.045f, new Color(0.6f, 0.78f, 0.89f, 0.18f + (i % 4) * 0.1f));
            }
            horizon = sky.Create("Orbital haze and broken moon", root, -60);
            OpenWorldMeshBuilder city = new OpenWorldMeshBuilder();
            for (int i = -16; i < 84; i++)
            {
                float x = i * 7.1f;
                float height = 6f + Hash(i, 31) % 160 / 10f;
                float width = 2.1f + Hash(i, 21) % 30 / 10f;
                Color face = new Color(0.045f, 0.075f, 0.12f);
                city.QuadGradient(x, -9f, width, height, new Color(0.075f, 0.135f, 0.19f), face);
                city.Quad(x + width, -9f, width * 0.22f, height - 0.35f, new Color(0.027f, 0.044f, 0.07f));
                city.Triangle(new Vector2(x, height - 9f), new Vector2(x + width * 0.5f, height - 6.3f), new Vector2(x + width, height - 9f), face);
                city.Quad(x + width * 0.48f, height - 7f, 0.07f, 3f, face);
                for (int y = 0; y < height - 2f; y += 2)
                {
                    Color light = new Color(0.14f, 0.43f, 0.53f, (i + y) % 4 == 0 ? 0.3f : 0.07f);
                    city.Quad(x + 0.45f, y - 7f, width * 0.6f, 0.065f, light);
                }
            }
            distantCity = city.Create("Distant towers and extruded faces", root, -45);
            OpenWorldMeshBuilder fog = new OpenWorldMeshBuilder();
            fog.QuadGradient(-150f, -7f, 770f, 15f, new Color(0.08f, 0.27f, 0.38f, 0.18f), new Color(0.06f, 0.15f, 0.26f, 0f));
            for (int i = 0; i < 12; i++)
                fog.QuadGradient(i * 46f - 70f, 0f, 12f, 28f, new Color(0.2f, 0.56f, 0.66f, 0f), new Color(0.2f, 0.56f, 0.66f, 0.028f));
            mist = fog.Create("Layered atmospheric haze", root, -31);
            OpenWorldMeshBuilder foreground = new OpenWorldMeshBuilder();
            for (int i = 0; i < 5; i++)
            {
                float x = i * 80f + 1f;
                Color c = new Color(0.025f, 0.04f, 0.065f, 0.86f);
                foreground.Quad(x, -8f, 0.6f, 24f, c);
                foreground.Quad(x - 0.35f, 13.5f, 6f, 0.5f, c);
                foreground.Line(new Vector2(x, 13.5f), new Vector2(x + 4f, 11f), 0.13f, c);
                foreground.Quad(i * 80f, -8f, 80f, 0.4f, c);
            }
            foreground.Create("Foreground framing - near field", root, 25);
            OpenWorldMeshBuilder particles = new OpenWorldMeshBuilder();
            for (int i = 0; i < 70; i++)
            {
                float x = Hash(i, 6) % 440 / 10f - 22f;
                float y = Hash(i, 8) % 300 / 10f - 12f;
                float alpha = 0.03f + (i % 5) * 0.018f;
                particles.Quad(x, y, 0.012f + (i % 3) * 0.01f, 0.025f, new Color(0.5f, 0.94f, 0.91f, alpha));
            }
            motes = particles.Create("Floating neural dust", root, 24);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 delta = target.transform.position - initialCamera;
            horizon.localPosition = new Vector3(delta.x * 0.75f, delta.y * 0.25f, 0f);
            distantCity.localPosition = new Vector3(delta.x * 0.15f, delta.y * 0.08f, 0f);
            mist.localPosition = new Vector3(delta.x * 0.05f + Mathf.Sin(Time.time * 0.05f) * 0.6f, 0f, 0f);
            motes.position = new Vector3(target.transform.position.x + Mathf.Sin(Time.time * 0.08f), target.transform.position.y + Time.time * 0.05f % 3f, 0f);
            int region = Mathf.Clamp(Mathf.FloorToInt(target.transform.position.x / 80f), 0, 4);
            Color sky = Color.Lerp(new Color(0.025f, 0.045f, 0.07f), regions[region].Accent, 0.06f);
            target.backgroundColor = Color.Lerp(target.backgroundColor, sky, Time.deltaTime * 0.4f);
        }

        private static int Hash(int value, int seed) => (int)((uint)(value * 73856093 ^ seed * 19349663) & 0x7fffffff);
    }
}
