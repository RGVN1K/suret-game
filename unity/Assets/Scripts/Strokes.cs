using System;

namespace Suret.Game
{
    /// <summary>Small drawings that many skills share: tongues of fire, rings on the ground, rays, crystals, runes, leaves.</summary>
    public static class Strokes
    {
        public static readonly Theme Azure = new Theme("azure", 0x1a4ab8, 0x58c8ff, 0xf0fcff);
        public static readonly Theme Golden = new Theme("golden", 0x9a5a1c, 0xffc65a, 0xfffbe6);
        public static readonly Theme Pale = new Theme("pale", 0x3a5aa8, 0xa8dcff, 0xffffff);
        public static readonly Theme Blood = new Theme("blood", 0x5a0f1c, 0xe5384d, 0xffd0c8);
        public static readonly Theme Violet = new Theme("violet", 0x3a1a62, 0xa060e0, 0xf0d8ff);
        public static readonly Theme Leaves = new Theme("leaves", 0x2a5a24, 0x8fdc5a, 0xf0ffc8);
        public static readonly Theme Ice = new Theme("ice", 0x2f6fa8, 0x8fdcff, 0xf4feff);
        public static readonly Theme Fire = new Theme("fire", 0xa3341a, 0xff8a2c, 0xfff0b8);
        public static readonly Theme Rock = new Theme("rock", 0x3a302a, 0x8a7868, 0xd8c8a8);
        public static readonly Theme Steel = new Theme("steel", 0x4c5661, 0xb8c4ce, 0xffffff);

        public static readonly int[] Glass = { 0xe8483a, 0xffb52e, 0x58c8ff, 0x5fc46a, 0xb45aff, 0xff7ab0 };

        private static readonly double[][] Runes =
        {
            new double[] { -3, -5, 2, -1, -2, 3, 3, 5 }, new double[] { -3, 5, -3, -5, 3, -1, -3, 1 }, new double[] { 0, -6, 0, 6, 0, 0, 4, -4 },
            new double[] { -4, -3, 0, 5, 4, -3, -4, -3 }, new double[] { -3, -5, 3, -5, -3, 5, 3, 5 }, new double[] { 0, -6, 3, 0, 0, 6, -3, 0, 0, -6 },
        };

        /// <summary>Fast at first, then slower and slower.</summary>
        public static double Ease(double part) => 1 - Math.Pow(1 - part, 3);

        /// <summary>A number between 0 and 1 for the i-th of many things, spread so that no pattern is seen.</summary>
        public static double Spread(int i, double step = .37) => i * step % 1;

        public static int Of(this in Theme colors, int i) => i == 0 ? colors.Deep : i == 1 ? colors.Plain : colors.Bright;

        public static void Glow(this Ink ink, double alpha, double x, double y, double across, double down, int color)
        {
            ink.Alpha = alpha;
            ink.Ellipse(x, y, across, down, color);
        }

        public static void Spark(this Ink ink, double alpha, double x, double y, double size, int color)
        {
            ink.Alpha = alpha;
            ink.Dot(x, y, size, size, color);
        }

        /// <summary>A fire of some tongues side by side, in three colors.</summary>
        public static void Tongues(this Ink ink, double x, double y, double wide, double high, int count, in Theme colors, double time, double alpha = 1)
        {
            for (var layer = 0; layer < 3; layer++)
            {
                var size = layer == 0 ? 1 : layer == 1 ? .68 : .34;
                ink.Alpha = alpha * (.8 + layer * .1);
                for (var i = 0; i < count; i++)
                {
                    var aside = count > 1 ? (i - (count - 1) / 2.0) / (count - 1) * 2 : 0;
                    var at = x + aside * wide;
                    var tall = high * size * (1 - .45 * aside * aside) * (.76 + .24 * Math.Sin(time * 26 + i * 2.1 + x));
                    var foot = wide / count * 2.1 * (.5 + .5 * size) + 1;
                    ink.Shape(colors.Of(layer), at - foot, y, at - foot * .5, y - tall * .5, at + Math.Sin(time * 20 + i) * 3, y - tall, at + foot * .6, y - tall * .45, at + foot, y);
                }
            }
        }

        /// <summary>A ring that lies on the ground, in three colors.</summary>
        public static void Hoop(this Ink ink, double x, double y, double reach, in Theme colors, double width = 5, double alpha = 1, double flat = .6)
        {
            ink.Alpha = alpha;
            void One(double inside, double part, int color) =>
                ink.Arc(x, y, Math.Max(1, reach - inside), Math.Max(1, (reach - inside) * flat), Math.Max(.5, width * part), color);
            One(0, 1, colors.Deep);
            One(width * .7, .5, colors.Plain);
            One(width * 1.1, .22, colors.Bright);
        }

        /// <summary>A ray that is thick in the middle and sharp at both ends.</summary>
        public static void Ray(this Ink ink, double x, double y, double angle, double from, double to, double width, in Theme colors, double alpha = 1)
        {
            double cos = Math.Cos(angle), sin = Math.Sin(angle), middle = (from + to) / 2;
            for (var layer = 0; layer < 3; layer++)
            {
                var half = width * (layer == 0 ? 1.7 : layer == 1 ? 1 : .4);
                ink.Alpha = alpha * (layer == 0 ? .7 : 1);
                ink.Shape(colors.Of(layer), x + cos * from, y + sin * from, x + cos * middle - sin * half, y + sin * middle + cos * half,
                    x + cos * to, y + sin * to, x + cos * middle + sin * half, y + sin * middle - cos * half);
            }
        }

        public static void Crystal(this Ink ink, double x, double y, double high, double wide, double leans, in Theme colors, double alpha = 1)
        {
            ink.Alpha = alpha;
            var top = x + leans * high;
            ink.Shape(colors.Deep, x - wide - 1, y + 1, top - wide * .5, y - high * .7, top, y - high - 2, top + wide * .7, y - high * .6, x + wide + 1, y + 1);
            ink.Shape(colors.Plain, x - wide, y, top - wide * .4, y - high * .68, top, y - high, x + wide * .2, y);
            ink.Shape(colors.Bright, x - wide * .5, y - 2, top - wide * .2, y - high * .62, top, y - high, x - wide * .1, y - 2);
        }

        /// <summary>One of six signs that only the mages can read.</summary>
        public static void Rune(this Ink ink, double x, double y, double size, int which, int color, double width = 2)
        {
            var sign = Runes[Math.Abs(which) % Runes.Length];
            var alpha = ink.Alpha;
            void Write(double wide, int ofColor)
            {
                for (var i = 0; i + 3 < sign.Length; i += 2) ink.Line(wide, ofColor, x + sign[i] * size, y + sign[i + 1] * size, x + sign[i + 2] * size, y + sign[i + 3] * size);
            }
            ink.Alpha = Math.Min(1, alpha) * .53;
            Write(width + 2.5, 0);
            ink.Alpha = alpha;
            Write(width, color);
        }

        public static void Leaf(this Ink ink, double x, double y, double angle, double size, int color)
        {
            double cos = Math.Cos(angle) * size, sin = Math.Sin(angle) * size;
            ink.Shape(color, x - cos, y - sin, x - sin * .5, y + cos * .5, x + cos, y + sin, x + sin * .5, y - cos * .5);
        }

        /// <summary>A tower shield made of light.</summary>
        public static void Tower(this Ink ink, double x, double y, double size, double alpha, in Theme colors)
        {
            ink.Alpha = alpha;
            void Part(int color, params double[] corners)
            {
                for (var i = 0; i < corners.Length; i += 2) (corners[i], corners[i + 1]) = (x + corners[i] * size, y + corners[i + 1] * size);
                ink.Shape(color, corners);
            }
            Part(colors.Deep, -10, -15, 0, -19, 10, -15, 9, 5, 0, 16, -9, 5);
            Part(colors.Plain, -7.5, -13, 0, -16, 7.5, -13, 7, 4, 0, 13, -7, 4);
            Part(colors.Bright, -1.6, -13, 1.6, -13, 1.6, 9, -1.6, 9);
            Part(colors.Bright, -6, -5, 6, -5, 6, -2, -6, -2);
        }

        /// <summary>A round church window that lies on the ground.</summary>
        public static void RoseWindow(this Ink ink, double x, double y, double reach, double turn, double alpha, double flat = .62)
        {
            double X(double angle, double away) => x + Math.Cos(angle) * reach * away;
            double Y(double angle, double away) => y + Math.Sin(angle) * reach * away * flat;
            for (var i = 0; i < 12; i++)
            {
                double one = turn + i * Math.PI / 6, two = one + Math.PI / 6, middle = (one + two) / 2;
                ink.Alpha = alpha * .5;
                ink.Shape(Glass[i % 6], X(one, .42), Y(one, .42), X(one, .86), Y(one, .86), X(middle, 1.02), Y(middle, 1.02), X(two, .86), Y(two, .86), X(two, .42), Y(two, .42));
                ink.Alpha = alpha * .55;
                ink.Shape(i % 2 > 0 ? 0xfff0b0 : 0xffd66a, X(one, .16), Y(one, .16), X(middle, .4), Y(middle, .4), X(two, .16), Y(two, .16));
            }
            ink.Alpha = alpha * .95;
            for (var i = 0; i < 12; i++)   // the lead between the panes
            {
                double one = turn + i * Math.PI / 6, two = one + Math.PI / 6, middle = (one + two) / 2;
                ink.Line(2.4, 0x2a1c0c, X(one, .16), Y(one, .16), X(one, .86), Y(one, .86), X(middle, 1.02), Y(middle, 1.02), X(two, .86), Y(two, .86));
            }
            ink.Arc(x, y, reach * .16, reach * .16 * flat, 2.4, 0x2a1c0c);
            ink.Arc(x, y, reach * .42, reach * .42 * flat, 2.4, 0x2a1c0c);
            ink.Arc(x, y, reach * 1.05, reach * 1.05 * flat, 2, 0xffd66a);
        }

        /// <summary>A bent line from one point to another, pulled towards one or two others on its way.</summary>
        public static void Bow(this Ink ink, double width, int color, double fromX, double fromY, double oneX, double oneY, double twoX, double twoY, double toX, double toY)
        {
            const int pieces = 10;
            var (beforeX, beforeY) = (fromX, fromY);
            for (var i = 1; i <= pieces; i++)
            {
                double t = i / (double)pieces, s = 1 - t;
                var x = s * s * s * fromX + 3 * s * s * t * oneX + 3 * s * t * t * twoX + t * t * t * toX;
                var y = s * s * s * fromY + 3 * s * s * t * oneY + 3 * s * t * t * twoY + t * t * t * toY;
                ink.Line(width, color, beforeX, beforeY, x, y);
                (beforeX, beforeY) = (x, y);
            }
        }

        public static void Bow(this Ink ink, double width, int color, double fromX, double fromY, double overX, double overY, double toX, double toY) =>
            Bow(ink, width, color, fromX, fromY, fromX + (overX - fromX) * 2 / 3, fromY + (overY - fromY) * 2 / 3, toX + (overX - toX) * 2 / 3, toY + (overY - toY) * 2 / 3, toX, toY);

        /// <summary>The trace of a blade: sharp at both ends, thickest near the point where it is now.</summary>
        public static void Crescent(this Ink ink, double x, double y, double reach, double thick, double bends, double from, double to, int pieces, int color)
        {
            for (var i = 0; i < pieces; i++)
            {
                double one = from + (to - from) * i / pieces, two = from + (to - from) * (i + 1) / pieces;
                double oneIn = reach * (1 - thick * Math.Sin(Math.PI * Math.Pow(i / (double)pieces, bends))), twoIn = reach * (1 - thick * Math.Sin(Math.PI * Math.Pow((i + 1) / (double)pieces, bends)));
                ink.Shape(color, x + Math.Cos(one) * reach, y + Math.Sin(one) * reach, x + Math.Cos(two) * reach, y + Math.Sin(two) * reach,
                    x + Math.Cos(two) * twoIn, y + Math.Sin(two) * twoIn, x + Math.Cos(one) * oneIn, y + Math.Sin(one) * oneIn);
            }
        }

        /// <summary>The ground breaks open around a point.</summary>
        public static void Split(this Ink ink, double x, double y, double reach, double turn, in Theme colors, double part)
        {
            var fades = Math.Max(0, 1 - part * 1.15);
            var away = reach * Math.Min(1.25, .25 + part * 2.4);
            ink.Alpha = fades;
            for (var i = 0; i < 3; i++)
            {
                var inside = i == 0 ? 0 : i == 1 ? 4 : 7;
                ink.Arc(x, y + 8, Math.Max(1, away - inside), Math.Max(1, (away - inside) * .62), (i == 0 ? 7 : i == 1 ? 3.5 : 1.4) * fades + .5, colors.Of(i));
            }
            for (var i = 0; i < 9; i++)
            {
                var angle = turn + i * .698 + Math.Sin(i * 5) * .2;
                var length = reach * (.55 + .4 * Math.Abs(Math.Sin(i * 3.1))) * Math.Min(1, part * 5);
                double cos = Math.Cos(angle), sin = Math.Sin(angle) * .62, bends = Math.Sin(i * 7) * 6;
                void Crack(double width, int color) => ink.Line(width * fades + .3, color, x, y + 8,
                    x + cos * length * .5 - sin * bends, y + 8 + sin * length * .5 + cos * bends * .6, x + cos * length, y + 8 + sin * length);
                Crack(4, 0x120b10);
                Crack(1.8, colors.Plain);
                var flies = Math.Max(0, Math.Sin(Math.Min(1, part * 1.7) * Math.PI)) * (16 + 9 * (i % 3));
                ink.Dot(x + cos * length * (.7 + part * .5) - 2, y + 8 + sin * length * (.7 + part * .5) - flies, 4, 4, i % 2 > 0 ? 0x8a7a6c : 0x5a4d46);
            }
        }
    }
}
