using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>The ground of a round: how big it is, what blocks the way, where the path and the water are.</summary>
    public sealed class Arena
    {
        public const double Width = 640;
        public const double Height = 360;
        private const int CellSize = 4;
        private const int CellsInRow = 160;

        private readonly byte[]? _path;
        private readonly byte[]? _wet;
        private readonly byte[]? _hot;

        public Arena(ArenaDef def)
        {
            Def = def;
            Solids = new List<Solid>(def.Solids);
            _path = def.Path == null ? null : Convert.FromBase64String(def.Path);
            _wet = def.Wet == null ? null : Convert.FromBase64String(def.Wet);
            _hot = def.Hot == null ? null : Convert.FromBase64String(def.Hot);
        }

        public ArenaDef Def { get; }
        /// <summary>Houses and trees, and the rune stones a task may add.</summary>
        public List<Solid> Solids { get; }
        /// <summary>Cracks a boss tore into the ground.</summary>
        public List<LavaPool> Lava { get; } = new List<LavaPool>();
        public bool IsLava(double x, double y) => Reads(_hot, (int)x, (int)(y + 8)) || Lava.Exists(pool => Geometry.Length(x - pool.X, (y - pool.Y) * 1.25) < pool.Radius);

        // Feet are ten pixels below the middle of a body, and it is the feet that get wet.
        public bool IsPath(double x, double y) => Reads(_path, (int)x, (int)(y + 10));
        public bool IsWet(double x, double y) => Reads(_wet, (int)x, (int)(y + 10));
        /// <summary>Is this foe slowed by water? Those that fly are not.</summary>
        public bool Wades(FoeBody foe) => foe.Kind != "wraith" && foe.Kind != "gargoyle" && foe.Kind != "shaman" && !foe.IsBoss && IsWet(foe.X, foe.Y);
        public bool IsWaterAt(double x, double y) => Reads(_wet, (int)x, (int)y);
        public bool IsHotAt(double x, double y) => Reads(_hot, (int)x, (int)y);

        private static bool Reads(byte[]? mask, int x, int y)
        {
            if (mask == null || x < 0 || y < 0 || x >= Width || y >= Height) return false;
            var cell = y / CellSize * CellsInRow + x / CellSize;
            return ((mask[cell >> 3] >> (7 - (cell & 7))) & 1) == 1;
        }

        public double KeepX(double x) => Geometry.Clamp(x, Def.Pad[0], Width - Def.Pad[2]);
        public double KeepY(double y) => Geometry.Clamp(y, Def.Pad[1], Height - Def.Pad[3]);

        /// <summary>
        /// If a round body stands inside something solid, push it out to the edge.
        /// Returns the direction it was pushed, so a foe can slide along the wall instead of leaning on it.
        /// </summary>
        public bool PushOut(ref double x, ref double y, double radius, out double normalX, out double normalY)
        {
            foreach (var solid in Solids)
            {
                var dx = x - solid.X;
                var dy = y - solid.Y;
                var distance = Geometry.Length(dx, dy);
                if (distance == 0) distance = .01;
                var reach = solid.Radius + radius;
                if (distance >= reach) continue;
                normalX = dx / distance;
                normalY = dy / distance;
                x = solid.X + normalX * reach;
                y = solid.Y + normalY * reach;
                return true;
            }
            normalX = normalY = 0;
            return false;
        }

        public bool IsFree(double x, double y, double margin)
        {
            foreach (var solid in Solids)
                if (Geometry.Distance(solid.X, solid.Y, x, y) <= solid.Radius + margin) return false;
            return true;
        }

        /// <summary>Looks in a growing spiral for a free spot near the wanted one. Stays where it is if there is none.</summary>
        public void MoveToFree(ref double x, ref double y, double margin)
        {
            for (var i = 0; i < 240 && !(IsFree(x, y, margin) && !IsHotAt(x, y)); i++)
            {
                var angle = i * 2.4;
                var way = 6 + i * .8;
                var newX = Geometry.Clamp(x + Math.Cos(angle) * way, 40, Width - 40);
                var newY = Geometry.Clamp(y + Math.Sin(angle) * way * .7, 70, Height - 50);
                if (!IsFree(newX, newY, margin) || IsHotAt(newX, newY)) continue;
                x = newX;
                y = newY;
                return;
            }
        }

        /// <summary>How far something flies in this direction before a solid stops it.</summary>
        public double Reach(double x, double y, double angle, double length)
        {
            var cos = Math.Cos(angle);
            var sin = Math.Sin(angle);
            foreach (var solid in Solids)
            {
                var ahead = (solid.X - x) * cos + (solid.Y - y) * sin;
                var aside = Math.Abs(-(solid.X - x) * sin + (solid.Y - y) * cos);
                if (ahead > 0 && aside < solid.Radius) length = Math.Min(length, Math.Max(12, ahead - solid.Radius * .5));
            }
            return length;
        }
    }

    public static class Geometry
    {
        public static double Angle(double fromX, double fromY, double toX, double toY) => Math.Atan2(toY - fromY, toX - fromX);
        /// <summary>The smaller way around between two angles, never below zero.</summary>
        public static double Turn(double a, double b) => Math.Abs(Math.Atan2(Math.Sin(a - b), Math.Cos(a - b)));
        public static double Length(double x, double y) => Math.Sqrt(x * x + y * y);
        public static double Distance(double ax, double ay, double bx, double by) => Length(ax - bx, ay - by);
        public static double Clamp(double value, double low, double high) => value < low ? low : value > high ? high : value;
    }
}
