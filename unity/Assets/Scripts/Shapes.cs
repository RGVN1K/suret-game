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

        /// <summary>A piece of a thin ring, pointing right.</summary>
        public static Sprite Arc(int radius, float thickness, float half) =>
            Draw(radius * 2 + 1, radius * 2 + 1, (x, y) =>
            {
                var reach = Reach(x, y, 1);
                return reach <= radius && reach > radius - thickness && Mathf.Abs(Mathf.Atan2(y, x)) <= half ? 1 : 0;
            });

        /// <summary>A spider's web lying on the ground: eight threads and three rounds that hang between them.</summary>
        public static Sprite Web(int radius) =>
            Draw(radius * 2 + 1, radius * 2 + 1, (x, y) =>
            {
                var reach = Reach(x, y, .85f);
                var between = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(y, x) / (Mathf.PI / 4) + .5f, 1) - .5f);   // 0 on a thread, half between two
                if (reach > radius * (.8f + .4f * Mathf.Abs(between - .5f))) return 0;
                if (between * Mathf.PI / 4 * reach < .9f) return 1;
                var hangs = reach / radius * (1 + .3f * between);
                foreach (var round in new[] { .3f, .58f, .86f }) if (Mathf.Abs(hangs - round) * radius < .9f) return .85f;
                return .16f;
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

        /// <summary>An arrowhead pointing right, with a dark edge so it can be seen on any ground.</summary>
        public static Sprite Arrowhead()
        {
            const int size = 15;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var off = Mathf.Abs(x + Mathf.Abs(y - size / 2) - 10);
                    if (Mathf.Abs(y - size / 2) < 7 && off < 4) pixels[y * size + x] = off < 2 && Mathf.Abs(y - size / 2) < 6 ? new Color32(255, 255, 255, 255) : new Color32(16, 8, 16, 255);
                }
            return Sprite.Create(Picture(size, size, pixels), new Rect(0, 0, size, size), new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
        }

        /// <summary>The mouse cursor of a fight: a white ring with four ticks, a dark edge around all of it and a bright dot in the middle.</summary>
        public static Texture2D Cursor()
        {
            const int size = 48;
            const float middle = (size - 1) / 2f;
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, alphaIsTransparency = true };
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    float across = Mathf.Abs(x - middle), up = Mathf.Abs(y - middle), reach = Mathf.Sqrt(across * across + up * up);
                    var tick = Mathf.Min(Mathf.Max(across, 12 - up, up - 21), Mathf.Max(up, 12 - across, across - 21));
                    var line = Mathf.Min(Mathf.Abs(reach - 13), Mathf.Max(0, tick));
                    var color = new Color(1, 1, 1, 0);
                    if (reach < 3) color = new Color(0, .94f, 1);
                    else if (line < 1.8f) color = Color.white;
                    else if (line < 4 || reach < 5) color = new Color(.06f, .03f, .06f);
                    picture.SetPixel(x, y, color);
                }
            picture.Apply();
            return picture;
        }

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
