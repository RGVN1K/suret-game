using System;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>Small pixel shapes drawn by code: rings, discs, the arc of a swing. All white, tinted when used.</summary>
    public static class Shapes
    {
        public static Texture2D Picture(int width, int height, Color32[] pixels)
        {
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            picture.SetPixels32(pixels);
            picture.Apply(false, true);
            return picture;
        }

        public static Sprite Box() => Draw(1, 1, (x, y) => 1);

        /// <param name="flat">1 is a circle, less than 1 a circle lying on the ground.</param>
        public static Sprite Disc(int radius, float flat = 1) =>
            Draw(radius * 2 + 1, radius * 2 + 1, (x, y) => Reach(x, y, flat) <= radius ? 1 : 0);

        public static Sprite Ring(int radius, float thickness, float flat = 1) =>
            Draw(radius * 2 + 1, radius * 2 + 1, (x, y) =>
            {
                var reach = Reach(x, y, flat);
                return reach <= radius && reach > radius - thickness ? 1 : 0;
            });

        /// <summary>The trail of a blade, pointing right. Thin at the ends, thick in the middle, bright at the edge.</summary>
        public static Sprite Swing(int reach, float halfArc) =>
            Draw(reach * 2 + 1, reach * 2 + 1, (x, y) =>
            {
                var distance = Mathf.Sqrt(x * x + y * y);
                var turn = Mathf.Abs(Mathf.Atan2(y, x)) / halfArc;
                if (turn > 1 || distance > reach) return 0;
                var thick = reach * .34f * (1 - turn * turn);
                if (distance < reach - thick) return 0;
                return distance > reach - thick * .4f ? 1 : .45f;
            });

        /// <summary>A small picture written as rows of letters: # is drawn, anything else is empty.</summary>
        private static Sprite FromRows(params string[] rows) =>
            Draw(rows[0].Length, rows.Length, (x, y) => rows[rows.Length - 1 - (y + rows.Length / 2)][x + rows[0].Length / 2] == '#' ? 1 : 0);

        public static Sprite Crown() => FromRows("#...#...#", "##.###.##", "#########", "#########");
        public static Sprite Plate() => FromRows("#######", "#######", "#######", ".#####.", "..###..", "...#...");
        public static Sprite Diamond() => FromRows("...#...", "..###..", ".#####.", "#######", ".#####.", "..###..", "...#...");
        public static Sprite Skull() => FromRows(".#######.", "#########", "#..###..#", "#..###..#", "####.####", ".#######.", "..#.#.#..");

        private static float Reach(int x, int y, float flat) => Mathf.Sqrt(x * x + y * y / (flat * flat));

        private static Sprite Draw(int width, int height, Func<int, int, float> alphaAt)
        {
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(255 * alphaAt(x - width / 2, y - height / 2)));
            return Sprite.Create(Picture(width, height, pixels), new Rect(0, 0, width, height), new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
        }
    }
}
