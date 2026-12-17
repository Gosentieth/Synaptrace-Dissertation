using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Synaptrace.World
{
    /// <summary>Batches hundreds of architectural shapes into one renderer and one draw call.</summary>
    public sealed class OpenWorldMeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();
        private static Material sharedMaterial;

        public void Quad(float x, float y, float width, float height, Color color)
        {
            QuadGradient(x, y, width, height, color, color);
        }

        public void QuadGradient(float x, float y, float width, float height, Color bottom, Color top)
        {
            int offset = vertices.Count;
            vertices.Add(new Vector3(x, y));
            vertices.Add(new Vector3(x + width, y));
            vertices.Add(new Vector3(x + width, y + height));
            vertices.Add(new Vector3(x, y + height));
            colors.Add(bottom); colors.Add(bottom); colors.Add(top); colors.Add(top);
            triangles.Add(offset); triangles.Add(offset + 2); triangles.Add(offset + 1);
            triangles.Add(offset); triangles.Add(offset + 3); triangles.Add(offset + 2);
        }

        public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int offset = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
            triangles.Add(offset); triangles.Add(offset + 1); triangles.Add(offset + 2);
        }

        public void Line(Vector2 from, Vector2 to, float thickness, Color color)
        {
            Vector2 normal = Vector2.Perpendicular((to - from).normalized) * thickness * 0.5f;
            Triangle(from - normal, from + normal, to - normal, color);
            Triangle(to - normal, from + normal, to + normal, color);
        }

        public void Disc(Vector2 center, float radius, Color color, int segments = 48)
        {
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                float b = (i + 1) * Mathf.PI * 2f / segments;
                Triangle(center, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius,
                    center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, color);
            }
        }

        public Transform Create(string name, Transform parent, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Mesh mesh = new Mesh { name = name + " mesh", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            // Mesh vertex colours bypass Unity's automatic material-colour conversion.
            // These palettes are authored in display space; without this conversion the
            // Linear project turns dark navy architecture into a flat pale blue wall.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
                for (int i = 0; i < colors.Count; i++) colors[i] = colors[i].linear;
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            if (sharedMaterial == null)
                sharedMaterial = new Material(Shader.Find("Sprites/Default")) { name = "Open world architecture (vertex colours)" };
            renderer.sharedMaterial = sharedMaterial;
            renderer.sortingOrder = order;
            go.AddComponent<OpenWorldMeshLifetime>();
            return go.transform;
        }
    }

    public sealed class OpenWorldMeshLifetime : MonoBehaviour
    {
        private void OnDestroy()
        {
            MeshFilter filter = GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                if (Application.isPlaying) Destroy(filter.sharedMesh);
                else DestroyImmediate(filter.sharedMesh);
            }
        }
    }
}
