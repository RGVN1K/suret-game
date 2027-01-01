using System.Collections.Generic;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>The night that closes in on a summit when the time is up: everything outside of a circle turns dark.</summary>
    public sealed class ClosingCircle : MonoBehaviour
    {
        private const int Corners = 64;
        private const float Far = 900;

        private readonly List<Vector3> _points = new List<Vector3>();
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private readonly List<SpriteRenderer> _sparks = new List<SpriteRenderer>();

        public static ClosingCircle In(Transform parent)
        {
            var holder = new GameObject("Closing circle");
            holder.transform.SetParent(parent, false);
            var circle = holder.AddComponent<ClosingCircle>();
            circle.Build();
            return circle;
        }

        private void Build()
        {
            _mesh = new Mesh();
            var triangles = new int[Corners * 6];
            for (var i = 0; i < Corners; i++)
            {
                int inner = i * 2, next = (i + 1) % Corners * 2;
                new[] { inner, inner + 1, next, next, inner + 1, next + 1 }.CopyTo(triangles, i * 6);
            }
            Shape(0);
            _mesh.SetTriangles(triangles, 0);
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            // The material of an ordinary sprite is always part of the built game. One made from a shader's name may not be.
            var sprite = Stage.NewSprite("Spark", transform, Stage.Overlay + 21, Shapes.Box());
            _sparks.Add(sprite);
            _renderer.material = new Material(sprite.sharedMaterial) { mainTexture = Texture2D.whiteTexture, color = new Color32(14, 6, 34, 209) };
            _renderer.sortingOrder = Stage.Overlay + 20;
            for (var i = 1; i < 60; i++) _sparks.Add(Stage.NewSprite("Spark", transform, Stage.Overlay + 21, Shapes.Box()));
            Draw(null, 0);
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
            Destroy(_renderer.material);
        }

        private void Shape(float radius)
        {
            _points.Clear();
            for (var i = 0; i < Corners; i++)
            {
                var angle = i * 2 * Mathf.PI / Corners;
                var way = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                _points.Add(way * radius);
                _points.Add(way * Far);
            }
            _mesh.SetVertices(_points);
            _mesh.RecalculateBounds();
        }

        public void Draw(double? radius, float time)
        {
            _renderer.enabled = radius != null;
            if (radius is double r) Shape((float)r);
            for (var i = 0; i < _sparks.Count; i++)
            {
                var spark = _sparks[i];
                spark.enabled = radius != null;
                if (radius == null) continue;
                var angle = i * 2 * Mathf.PI / _sparks.Count + time * .15f;
                var away = (float)radius + Mathf.Sin(time * 5 + i * 1.7f) * 3;
                spark.transform.localPosition = new Vector3(Mathf.Cos(angle) * away, Mathf.Sin(angle) * away);
                spark.transform.localScale = Vector3.one * 4;
                spark.color = i % 3 == 0 ? new Color32(230, 210, 255, 255) : new Color32(154, 108, 240, 255);
            }
        }
    }
}
