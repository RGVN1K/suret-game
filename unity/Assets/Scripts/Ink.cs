using System;
using System.Collections.Generic;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// A sheet of glass over the arena to draw on with boxes, shapes, arcs and lines. It is wiped and drawn again in every frame.
    /// The web game draws its warnings this way, and with the same few strokes its drawings can be taken over one by one.
    /// Everything on a sheet becomes one mesh, so a hundred strokes cost no more than one picture.
    /// </summary>
    public sealed class Ink
    {
        private const double Around = 2 * Math.PI;

        private readonly Mesh _mesh;
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Color32> _colors = new List<Color32>();
        private readonly List<int> _corners = new List<int>();
        private readonly List<int> _left = new List<int>();
        private readonly List<Vector2> _outline = new List<Vector2>();

        // Where the paper lies now: moved, turned and stretched.
        private double _x, _y, _cos = 1, _sin, _wide = 1, _high = 1;

        /// <summary>How strongly the next strokes cover what is below, 0 to 1.</summary>
        public double Alpha = 1;

        public Ink(Transform parent, string name, int order)
        {
            var holder = Stage.NewSprite(name, parent, order, Shapes.Box());
            var material = new Material(holder.sharedMaterial) { mainTexture = Texture2D.whiteTexture };
            UnityEngine.Object.DestroyImmediate(holder);
            var sheet = parent.Find(name).gameObject;
            _mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            _mesh.MarkDynamic();
            sheet.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = sheet.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            sheet.AddComponent<InkIsGone>().Mine = (_mesh, material);
        }

        public void Begin()
        {
            _points.Clear();
            _colors.Clear();
            _corners.Clear();
            Alpha = 1;
            Lay();
        }

        public void End()
        {
            _mesh.Clear();
            _mesh.SetVertices(_points);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_corners, 0, false);
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(4000, 4000, 10));
        }

        /// <summary>Lays the paper straight again.</summary>
        public void Lay() => Lay(0, 0);

        /// <summary>From here on everything is drawn around this point, turned and stretched.</summary>
        public void Lay(double x, double y, double turn = 0, double wide = 1, double high = 1)
        {
            (_x, _y, _cos, _sin, _wide, _high) = (x, y, Math.Cos(turn), Math.Sin(turn), wide, high);
        }

        /// <summary>A box on whole pixels, by its left top corner.</summary>
        public void Dot(double x, double y, double wide, double high, int color) =>
            Box(Math.Floor(x + .5), Math.Floor(y + .5), Math.Floor(wide + .5), Math.Floor(high + .5), color);

        public void Box(double x, double y, double wide, double high, int color)
        {
            var first = _points.Count;
            Put(x, y, color);
            Put(x + wide, y, color);
            Put(x + wide, y + high, color);
            Put(x, y + high, color);
            Join(first, first + 1, first + 2);
            Join(first, first + 2, first + 3);
        }

        /// <summary>Any outline, filled. Two numbers for each corner.</summary>
        public void Shape(int color, params double[] corners)
        {
            var first = _points.Count;
            _outline.Clear();
            for (var i = 0; i < corners.Length; i += 2)
            {
                Put(corners[i], corners[i + 1], color);
                _outline.Add(new Vector2((float)corners[i], (float)corners[i + 1]));
            }
            CutIntoTriangles(first);
        }

        public void Ellipse(double x, double y, double across, double down, int color)
        {
            if (across <= 0 || down <= 0) return;
            var pieces = Pieces(Math.Max(across, down));
            var first = _points.Count;
            Put(x, y, color);
            for (var i = 0; i < pieces; i++) Put(x + Math.Cos(i * Around / pieces) * across, y + Math.Sin(i * Around / pieces) * down, color);
            for (var i = 0; i < pieces; i++) Join(first, first + 1 + i, first + 1 + (i + 1) % pieces);
        }

        public void Disc(double x, double y, double radius, int color) => Ellipse(x, y, radius, radius, color);

        /// <summary>A part of a ring. Angles run clockwise from the right, as on a canvas.</summary>
        /// <param name="dash">How much of every step is drawn, in pixels along the ring. 0: all of it.</param>
        public void Arc(double x, double y, double across, double down, double width, int color, double from = 0, double to = Around, double dash = 0, double gap = 0, double runs = 0)
        {
            if (across <= 0 || down <= 0 || to <= from) return;
            if (dash <= 0)
            {
                Bend(x, y, across, down, width, color, from, to);
                return;
            }
            var step = (dash + gap) / Math.Max(across, down);
            var at = from - runs / Math.Max(across, down) % step;
            for (; at < to; at += step)
            {
                var start = Math.Max(from, at);
                var end = Math.Min(to, at + step * dash / (dash + gap));
                if (end > start) Bend(x, y, across, down, width, color, start, end);
            }
        }

        public void Ring(double x, double y, double radius, double width, int color) => Arc(x, y, radius, radius, width, color);

        /// <summary>A ring that fills from the top, like a clock.</summary>
        public void Clock(double x, double y, double across, double down, double width, int color, double part) =>
            Arc(x, y, across, down, width, color, -Math.PI / 2, -Math.PI / 2 + Math.Min(1, part) * Around);

        /// <summary>A line through some points.</summary>
        public void Line(double width, int color, params double[] points)
        {
            for (var i = 0; i + 3 < points.Length; i += 2) Stroke(points[i], points[i + 1], points[i + 2], points[i + 3], width, color);
        }

        public void DashedLine(double width, int color, double fromX, double fromY, double toX, double toY, double dash, double gap)
        {
            var length = Math.Sqrt((toX - fromX) * (toX - fromX) + (toY - fromY) * (toY - fromY));
            var (x, y) = ((toX - fromX) / length, (toY - fromY) / length);
            for (var at = 0.0; at < length; at += dash + gap)
            {
                var end = Math.Min(length, at + dash);
                Stroke(fromX + x * at, fromY + y * at, fromX + x * end, fromY + y * end, width, color);
            }
        }

        private void Stroke(double fromX, double fromY, double toX, double toY, double width, int color)
        {
            var length = Math.Sqrt((toX - fromX) * (toX - fromX) + (toY - fromY) * (toY - fromY));
            if (length <= 0) return;
            var asideX = -(toY - fromY) / length * width / 2;
            var asideY = (toX - fromX) / length * width / 2;
            var first = _points.Count;
            Put(fromX + asideX, fromY + asideY, color);
            Put(toX + asideX, toY + asideY, color);
            Put(toX - asideX, toY - asideY, color);
            Put(fromX - asideX, fromY - asideY, color);
            Join(first, first + 1, first + 2);
            Join(first, first + 2, first + 3);
        }

        private void Bend(double x, double y, double across, double down, double width, int color, double from, double to)
        {
            var pieces = Math.Max(1, (int)Math.Ceiling(Pieces(Math.Max(across, down)) * (to - from) / Around));
            var first = _points.Count;
            var half = width / 2;
            for (var i = 0; i <= pieces; i++)
            {
                var angle = from + (to - from) * i / pieces;
                var (cos, sin) = (Math.Cos(angle), Math.Sin(angle));
                Put(x + cos * (across + half), y + sin * (down + half), color);
                Put(x + cos * Math.Max(0, across - half), y + sin * Math.Max(0, down - half), color);
                if (i == 0) continue;
                var at = first + i * 2;
                Join(at - 2, at - 1, at);
                Join(at, at - 1, at + 1);
            }
        }

        private static int Pieces(double radius) => Math.Max(8, Math.Min(64, (int)(radius * 1.2) + 6));

        private void Put(double x, double y, int color)
        {
            x *= _wide;
            y *= _high;
            _points.Add(Stage.At(_x + x * _cos - y * _sin, _y + x * _sin + y * _cos));
            _colors.Add(new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, (byte)(255 * Math.Max(0, Math.Min(1, Alpha)))));
        }

        private void Join(int a, int b, int c)
        {
            _corners.Add(a);
            _corners.Add(b);
            _corners.Add(c);
        }

        /// <summary>Cuts one ear after the other off the outline, until nothing but a triangle is left.</summary>
        private void CutIntoTriangles(int first)
        {
            _left.Clear();
            for (var i = 0; i < _outline.Count; i++) _left.Add(i);
            var area = 0f;
            for (var i = 0; i < _outline.Count; i++) area += Cross(_outline[i], _outline[(i + 1) % _outline.Count], Vector2.zero);
            var way = area < 0 ? -1 : 1;
            for (var tries = 0; _left.Count > 3 && tries < 200; tries++)
            {
                var cut = false;
                for (var i = 0; i < _left.Count && !cut; i++)
                {
                    var (before, here, after) = (_left[(i + _left.Count - 1) % _left.Count], _left[i], _left[(i + 1) % _left.Count]);
                    if (Cross(_outline[before], _outline[here], _outline[after]) * way < 0 || HoldsAnother(before, here, after, way)) continue;
                    Join(first + before, first + here, first + after);
                    _left.RemoveAt(i);
                    cut = true;
                }
                if (!cut) break;   // an outline that crosses itself: what is left becomes a fan
            }
            for (var i = 2; i < _left.Count; i++) Join(first + _left[0], first + _left[i - 1], first + _left[i]);
        }

        private bool HoldsAnother(int a, int b, int c, int way)
        {
            foreach (var other in _left)
            {
                if (other == a || other == b || other == c) continue;
                var point = _outline[other];
                if (Cross(_outline[a], _outline[b], point) * way > 0 && Cross(_outline[b], _outline[c], point) * way > 0 && Cross(_outline[c], _outline[a], point) * way > 0) return true;
            }
            return false;
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        /// <summary>A number between 0 and 1 that is always the same for the same pair.</summary>
        public static double Chance(double i, double seed)
        {
            var value = Math.Sin(i * 12.9898 + seed * 78.233) * 43758.5453;
            return value - Math.Floor(value);
        }
    }

    /// <summary>Meshes and materials made by code are not cleaned up by Unity. This one does it when the sheet goes.</summary>
    internal sealed class InkIsGone : MonoBehaviour
    {
        public (Mesh Mesh, Material Material) Mine;

        private void OnDestroy()
        {
            Destroy(Mine.Mesh);
            Destroy(Mine.Material);
        }
    }
}
