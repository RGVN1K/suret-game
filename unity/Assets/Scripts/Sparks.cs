using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Suret.Game
{
    /// <summary>The small squares that fly off every blow, and the stains that stay where somebody fell.</summary>
    public sealed class Sparks : MonoBehaviour
    {
        private const int Most = 260, MostStains = 4000;

        private struct Spark
        {
            public float X, Y, SpeedX, SpeedY, Left, Size;
            public int Color;
        }

        private readonly List<Spark> _sparks = new List<Spark>();
        private Ink _air, _stains;
        private int _stained;
        private bool _stainsChanged;

        private void Awake()
        {
            _air = new Ink(transform, "Sparks", Stage.Effects + 2);
            _stains = new Ink(transform, "Stains", Stage.Ground + 1);
            _stains.Begin();
        }

        /// <param name="angle">Where most of them fly.</param>
        /// <param name="wide">How far apart they fly, in radians. 7: everywhere.</param>
        public void Burst(int count, double x, double y, double angle, double wide, double speed, float size, params int[] colors)
        {
            for (var i = 0; i < count && _sparks.Count < Most; i++)
            {
                var way = (float)(angle + (Random.value - .5) * wide);
                var fast = (float)speed * (.4f + Random.value);
                _sparks.Add(new Spark { X = (float)x, Y = (float)y, SpeedX = Mathf.Cos(way) * fast, SpeedY = Mathf.Sin(way) * fast, Left = .2f + Random.value * .25f, Size = size, Color = colors[i % colors.Length] });
            }
        }

        /// <summary>They are drawn in from all around, as if somebody took a breath.</summary>
        public void DrawIn(double x, double y, double from, int color)
        {
            if (_sparks.Count >= Most) return;
            var angle = Random.value * 6.283f;
            _sparks.Add(new Spark { X = (float)(x + Math.Cos(angle) * from), Y = (float)(y + Math.Sin(angle) * from), SpeedX = -Mathf.Cos(angle) * 170, SpeedY = -Mathf.Sin(angle) * 170, Left = .3f, Size = 3, Color = color });
        }

        public void Stain(int count, double x, double y, double wide, int color)
        {
            _stains.Alpha = .42;
            for (var i = 0; i < count && _stained < MostStains; i++, _stained++)
                _stains.Dot(x + (Random.value - .5) * wide * 3.4, y + 4 + (Random.value - .5) * wide * 2, 2 + Random.value * 3, 2 + Random.value * 2, color);
            _stainsChanged = true;
        }

        public void Draw(float seconds)
        {
            _air.Begin();
            for (var i = _sparks.Count - 1; i >= 0; i--)
            {
                var spark = _sparks[i];
                spark.Left -= seconds;
                if (spark.Left <= 0)
                {
                    _sparks.RemoveAt(i);
                    continue;
                }
                spark.X += spark.SpeedX * seconds;
                spark.Y += spark.SpeedY * seconds;
                spark.SpeedX *= Mathf.Max(0, 1 - 4 * seconds);
                spark.SpeedY *= Mathf.Max(0, 1 - 4 * seconds);
                _sparks[i] = spark;
                _air.Box(Mathf.Floor(spark.X), Mathf.Floor(spark.Y), spark.Size, spark.Size, spark.Color);
            }
            _air.End();
            if (!_stainsChanged) return;
            _stains.End();
            _stainsChanged = false;
        }
    }
}
