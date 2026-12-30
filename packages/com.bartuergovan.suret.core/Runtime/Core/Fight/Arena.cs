using System;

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

        public Arena(ArenaDef def)
        {
            Def = def;
            _path = def.Path == null ? null : Convert.FromBase64String(def.Path);
            _wet = def.Wet == null ? null : Convert.FromBase64String(def.Wet);
        }

        public ArenaDef Def { get; }

        // Feet are ten pixels below the middle of a body, and it is the feet that get wet.
        public bool IsPath(double x, double y) => Reads(_path, (int)x, (int)(y + 10));
        public bool IsWet(double x, double y) => Reads(_wet, (int)x, (int)(y + 10));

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
            foreach (var solid in Def.Solids)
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
            foreach (var solid in Def.Solids)
                if (Geometry.Distance(solid.X, solid.Y, x, y) <= solid.Radius + margin) return false;
            return true;
        }
    }

    public static class Geometry
    {
        public static double Length(double x, double y) => Math.Sqrt(x * x + y * y);
        public static double Distance(double ax, double ay, double bx, double by) => Length(ax - bx, ay - by);
        public static double Clamp(double value, double low, double high) => value < low ? low : value > high ? high : value;
    }
}
