using System;
using System.Collections.Generic;
using static Suret.Game.Strokes;

namespace Suret.Game
{
    /// <summary>One picture of a skill, from the moment it is used until it fades.</summary>
    public sealed class SkillPicture
    {
        /// <summary>The drawing. "Part" goes from 0 to 1 while the picture lasts.</summary>
        public Action<Ink, SkillPicture, double> Draw;
        public double X, Y;
        /// <summary>Where the hero stood when he used it.</summary>
        public double FromX, FromY;
        public double Angle, Reach;
        public double At, Lasts;
        /// <summary>How long the mage held his spell, 0 to 1.</summary>
        public double Brewed;
        /// <summary>The how manieth of some equal ones.</summary>
        public int Index;
        /// <summary>After this many seconds it hits the ground.</summary>
        public double HitsAfter;
        public Theme Colors = Azure;
        public bool LiesOnTheGround;

        // Kept up to date by the view, because many pictures go with the hero.
        public double Time, HeroX, HeroY;
        public int Face;
        public bool Rushes;
        public string Hero;
    }

    /// <summary>
    /// How every skill looks. Each drawing is a handful of strokes on a sheet of <see cref="Ink"/>,
    /// taken over one by one from the web version, so both games show the same.
    /// </summary>
    public static class SkillPictures
    {
        private static readonly Theme Cry = new Theme("cry", 0x7a1c14, 0xff5a3c, 0xffe9a0);
        private static readonly Theme GhostBlade = new Theme("ghost", 0x1a5a7a, 0x8fe0ff, 0xffffff);
        private static readonly Theme BearBreath = new Theme("bear", 0x5a2a10, 0xff9a4a, 0xffe9c0);
        private static readonly Theme AxeLight = new Theme("axe", 0x5a1c14, 0xff8a5a, 0xffe9d0);
        private static readonly Theme ClawLight = new Theme("claw", 0x1c3a18, 0xb8f07a, 0xffffff);
        private static readonly Theme CutInk = new Theme("cut", 0x120810, 0xe5384d, 0xffffff);

        /// <summary>The picture a skill begins with and how long it lasts. The first skills go by the name of the hero.</summary>
        public static readonly Dictionary<string, (Action<Ink, SkillPicture, double> Draw, double Lasts)[]> Of = new Dictionary<string, (Action<Ink, SkillPicture, double>, double)[]>
        {
            ["knight"] = One(Ram, .34), ["mage"] = One(Star, .55), ["ranger"] = One(Feathers, .6), ["samurai"] = One(InkLine, .42), ["assassin"] = One(Crossed, .45),
            ["battlemage"] = One(RuneCircle, .6), ["warlock"] = One(Sigil, 1.1), ["barbarian"] = One(WarCry, .7), ["paladin"] = One(Flash, .4), ["priest"] = One(Halo, .75), ["druid"] = One(LeafStorm, .8),
            ["wall"] = One(Panes, .5), ["spear"] = One(Lance, .42), ["freeze"] = One(FrostField, 1.1), ["sharpshot"] = One(Lance, .38), ["gust"] = One(Feathers, .6),
            ["bloodfrenzy"] = One(WarCry, .6), ["dome"] = One(RuneCircle, .6), ["beamcut"] = new (Action<Ink, SkillPicture, double>, double)[] { (InkLine, .4), (Star, .5) },
            ["bloodspear"] = One(Lance, .45), ["handover"] = One(BurningPapers, .9), ["drain"] = One(Sigil, 1), ["leap"] = One(Crater, .8), ["roar"] = One(Bear, .95),
            ["oath"] = One(Wings, 1.5), ["holyshield"] = One(Panes, 1.1), ["judgment"] = One(SkyBlade, .7), ["lightring"] = One(Halo, .75), ["hunt"] = One(Claws, .5), ["roots"] = One(RootPrison, 1.7),
        };

        /// <summary>What comes down a little later, and where.</summary>
        public static readonly Dictionary<string, (Action<Ink, SkillPicture, double> Draw, double Lasts)> Landing = new Dictionary<string, (Action<Ink, SkillPicture, double>, double)>
        {
            ["boulder"] = (Boulder, .22), ["arrowrain"] = (FallingArrow, .7), ["axes"] = (FallingAxe, .6), ["sunhammer"] = (Hammer, .5), ["column"] = (Column, .9),
            ["quake"] = (TornGround, .75), ["keg"] = (FireBall, .8),
        };

        private static (Action<Ink, SkillPicture, double>, double)[] One(Action<Ink, SkillPicture, double> draw, double lasts) => new[] { (draw, lasts) };

        // ---------------------------------------------------------------- the first skills

        private static void Ram(Ink ink, SkillPicture of, double part)
        {
            var on = of.Rushes ? 1 : 1 - part;
            double cos = Math.Cos(of.Angle), sin = Math.Sin(of.Angle), x = of.HeroX + cos * 22, y = of.HeroY - 4 + sin * 22;
            for (var layer = 0; layer < 3; layer++)
            {
                var size = layer == 0 ? 1.35 : layer == 1 ? 1 : .55;
                double half = 27 * size, deep = 9 * size;
                ink.Alpha = on * (.45 + layer * .2);
                ink.Shape(Azure.Of(layer), x - sin * half - cos * 12, y + cos * half - sin * 12, x - sin * half * .6 + cos * deep * .8, y + cos * half * .6 + sin * deep * .8,
                    x + cos * deep * 1.5, y + sin * deep * 1.5, x + sin * half * .6 + cos * deep * .8, y - cos * half * .6 + sin * deep * .8,
                    x + sin * half - cos * 12, y - cos * half - sin * 12, x + cos * 2, y + sin * 2);
            }
            for (var i = -3; i < 4; i++) ink.Ray(of.HeroX - sin * i * 7, of.HeroY - 4 + cos * i * 7, of.Angle + Math.PI, 14, 46 + 14 * Math.Abs(Math.Sin(i * 3 + of.Time * 30)), 1.6, Azure, on * .8);
        }

        private static void Star(Ink ink, SkillPicture of, double part)
        {
            var big = of.Brewed > .6;
            var colors = big ? Ice : Violet;
            var reach = of.Reach * (.5 + .62 * Ease(part));
            ink.Glow((1 - part) * .55, of.X, of.Y + 6, reach, reach * .62, colors.Deep);
            ink.Hoop(of.X, of.Y + 6, reach, colors, 5 * (1 - part) + 1, 1 - part);
            for (var i = 0; i < 16; i++) ink.Ray(of.X, of.Y, i * Math.PI / 8 + part * .7, 8 + Ease(part) * 16, (i % 2 > 0 ? .62 : 1.08) * reach, i % 2 > 0 ? 3 : 5.5 * (1 - part * .6), colors, 1 - part);
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Math.PI / 4 - of.Time * .8;
                ink.Alpha = 1 - part;
                ink.Rune(of.X + Math.Cos(angle) * reach * .8, of.Y + 6 + Math.Sin(angle) * reach * .5, 1, i, 0xf0d8ff);
            }
            for (var i = 0; big && i < 14; i++)
            {
                double angle = i * .449, away = reach * (.5 + .42 * (i % 3) / 2);
                ink.Crystal(of.X + Math.Cos(angle) * away, of.Y + 8 + Math.Sin(angle) * away * .62, (16 + i % 4 * 7) * Grows(part, 6, .7), 4, Math.Cos(angle) * .35, Ice);
            }
        }

        /// <summary>Comes up fast, stays, and goes at the end.</summary>
        private static double Grows(double part, double fast, double goesAt) => Math.Min(1, part * fast) * (part > goesAt ? (1 - part) / (1 - goesAt) : 1);

        private static void Feathers(Ink ink, SkillPicture of, double part)
        {
            for (var i = 0; i < 20; i++)
            {
                double angle = i * .314 + part * 2.4 + i % 3 * .3, away = (14 + i % 5 * 9) * (.6 + Ease(part) * 1.5);
                ink.Alpha = (1 - part) * 1.2;
                ink.Leaf(of.HeroX + Math.Cos(angle) * away, of.HeroY - 6 + Math.Sin(angle) * away * .7 - part * 10, angle + of.Time * 6 + i, 5 + i % 3, i % 3 > 0 ? Leaves.Plain : Leaves.Bright);
            }
            for (var k = 0; k < 2; k++)   // two curls of wind
            {
                ink.Alpha = (1 - part) * .8;
                var curl = new double[42];
                for (var i = 0; i <= 20; i++)
                {
                    double angle = i * .21 + part * 5 + k * 3.1, away = 18 + i * 2.1 + part * 26;
                    (curl[i * 2], curl[i * 2 + 1]) = (of.HeroX + Math.Cos(angle) * away, of.HeroY - 4 + Math.Sin(angle) * away * .62);
                }
                ink.Line(2.5 - k, Leaves.Of(2 - k), curl);
            }
        }

        private static void InkLine(Ink ink, SkillPicture of, double part) => InkLine(ink, of, part, false);
        /// <summary>The line of the one draw: longer, and it stays where he aimed.</summary>
        public static void LongInkLine(Ink ink, SkillPicture of, double part) => InkLine(ink, of, part, true);

        private static void InkLine(Ink ink, SkillPicture of, double part, bool big)
        {
            double goneX = of.HeroX - of.FromX, goneY = of.HeroY - of.FromY, gone = Math.Sqrt(goneX * goneX + goneY * goneY);
            var length = big ? of.Reach + 30 : Math.Max(60, gone + 46);
            var angle = !big && gone > 8 ? Math.Atan2(goneY, goneX) : of.Angle;
            var half = (big ? 17 : 11) * Math.Pow(1 - part, .7);
            double cos = Math.Cos(angle), sin = Math.Sin(angle), x = of.FromX - cos * 18, y = of.FromY - 4 - sin * 18;
            var colors = of.Hero == "battlemage" ? Azure : CutInk;
            for (var layer = 0; layer < 3; layer++)
            {
                var wide = half * (layer == 0 ? 1.8 : layer == 1 ? .95 : .42);
                ink.Alpha = 1 - part * part;
                ink.Shape(colors.Of(layer), x, y, x + cos * length * .35 - sin * wide, y + sin * length * .35 + cos * wide, x + cos * length * 1.06, y + sin * length * 1.06,
                    x + cos * length * .55 + sin * wide * .7, y + sin * length * .55 - cos * wide * .7);
            }
            for (var i = 0; i < 12; i++)
            {
                double along = length * i / 12, aside = (i % 2 > 0 ? 1 : -1) * (6 + part * 34);
                ink.Spark(1 - part, x + cos * along - sin * aside, y + sin * along + cos * aside, 4 * (1 - part) + 1, i % 3 > 0 ? colors.Plain : colors.Bright);
            }
        }

        private static void Crossed(Ink ink, SkillPicture of, double part)
        {
            for (var k = 0; k < 2; k++)   // smoke where he was and where he is
            {
                double x = k == 0 ? of.FromX : of.HeroX, y = k == 0 ? of.FromY : of.HeroY;
                for (var i = 0; i < 9; i++)
                {
                    double angle = i * .7 + k, away = 4 + part * 26;
                    ink.Glow((1 - part) * .8, x + Math.Cos(angle) * away, y - 6 + Math.Sin(angle) * away * .8 - part * 10, 7 * (1 - part) + 1, 6 * (1 - part) + 1, i % 3 > 0 ? 0x241a30 : 0x5a3a86);
                }
            }
            var middle = of.HeroX + (of.Face < 0 ? -20 : 20);
            foreach (var side in new[] { -1, 1 }) ink.Ray(middle - 34 * side, of.HeroY - 40, Math.PI / 2 - side * .78, 0, 96 * Math.Min(1, part * 4), 6 * (1 - part), Violet, 1 - part);
        }

        private static void RuneCircle(Ink ink, SkillPicture of, double part)
        {
            var reach = of.Reach * (.4 + .75 * Ease(part));
            ink.Glow((1 - part) * .35, of.X, of.Y + 4, reach, reach * .62, Azure.Deep);
            ink.Alpha = 1 - part;
            foreach (var turned in new[] { 0, Math.PI / 8 })
            {
                var square = new double[10];
                for (var i = 0; i <= 4; i++)
                {
                    var angle = turned + i * Math.PI / 2 + part * 1.2;
                    (square[i * 2], square[i * 2 + 1]) = (of.X + Math.Cos(angle) * reach, of.Y + 4 + Math.Sin(angle) * reach * .62);
                }
                ink.Line(2.5 * (1 - part) + .5, Azure.Plain, square);
            }
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Math.PI / 4 + part * 1.2;
                ink.Alpha = (1 - part) * 1.3;
                ink.Rune(of.X + Math.Cos(angle) * reach * 1.12, of.Y + Math.Sin(angle) * reach * .7, 1.5 + Ease(part) * .5, i, i % 2 > 0 ? 0xffb066 : Azure.Bright, 2.4);
                ink.Ray(of.X, of.Y, angle + .2, 10, reach * .9, 3 * (1 - part), i % 2 > 0 ? Fire : Azure, (1 - part) * .8);
            }
        }

        private static void Sigil(Ink ink, SkillPicture of, double part)
        {
            double x = of.HeroX, y = of.HeroY + 10, reach = 48 * Math.Min(1, part * 5), alpha = part < .7 ? 1 : (1 - part) / .3;
            ink.Glow(.4 * alpha, x, y, reach * 1.1, reach * .66, Blood.Deep);
            ink.Hoop(x, y, reach * 1.1, Blood, 4, alpha);
            ink.Alpha = alpha;
            var star = new double[12];
            for (var i = 0; i <= 5; i++)
            {
                var angle = i * 2.5133 - 1.57 + of.Time * .7;
                (star[i * 2], star[i * 2 + 1]) = (x + Math.Cos(angle) * reach, y + Math.Sin(angle) * reach * .6);
            }
            ink.Line(2, Blood.Plain, star);
            for (var i = 0; i < 5; i++)   // chains that come out of its points
            {
                var angle = i * 1.2566 - 1.57 + of.Time * .7;
                double fromX = x + Math.Cos(angle) * reach, fromY = y + Math.Sin(angle) * reach * .6;
                for (var j = 0; j < 6; j++)
                {
                    var up = (part * 2.4 + j * .16) % 1;
                    ink.Alpha = alpha * (1 - up);
                    ink.Arc(fromX + (x - fromX) * up * .5, fromY - up * 56, 2.6, 4, 2, j % 2 > 0 ? 0xd8ccd8 : 0x8a7a90);
                }
            }
            for (var i = 0; i < 10; i++)
            {
                var up = (part * 2 + i * .1) % 1;
                ink.Alpha = alpha * (1 - up);
                ink.Dot(x + Math.Sin(i * 2.7) * 34, y - up * 52, 3, 5, Blood.Plain);
            }
        }

        /// <summary>The warlock calls in his debt.</summary>
        public static void Nova(Ink ink, SkillPicture of, double part)
        {
            var grown = Ease(part);
            ink.Glow((1 - part) * .6, of.X, of.Y + 4, of.Reach * grown, of.Reach * grown * .66, Blood.Deep);
            for (var i = 0; i < 22; i++) ink.Ray(of.X, of.Y, i * .2856, of.Reach * .2 * grown, of.Reach * (i % 2 > 0 ? .78 : 1.12) * grown, 7 * (1 - part) + 1, i % 3 > 0 ? Blood : Violet, 1 - part);
            ink.Hoop(of.X, of.Y + 4, of.Reach * 1.05 * grown, Blood, 8 * (1 - part) + 1, 1 - part);
        }

        private static void WarCry(Ink ink, SkillPicture of, double part)
        {
            var colors = of.Hero == "dwarf" ? Fire : Cry;
            double x = of.HeroX, y = of.HeroY;
            for (var k = 0; k < 3; k++)
            {
                var goes = part * 1.25 - k * .14;
                if (goes <= 0 || goes >= 1) continue;
                var reach = 24 + Ease(goes) * Math.Max(118, of.Reach);
                var wave = new double[58];
                for (var i = 0; i <= 28; i++)
                {
                    double angle = i / 28.0 * 6.2832, away = reach * (i % 2 > 0 ? 1 : .86 + .05 * Math.Sin(i * 5 + of.Time * 30));
                    (wave[i * 2], wave[i * 2 + 1]) = (x + Math.Cos(angle) * away, y - 4 + Math.Sin(angle) * away * .7);
                }
                ink.Alpha = 1 - goes;
                ink.Line((7 - 2 * k) * (1 - goes) + 1, colors.Of(k), wave);
            }
            for (var i = 0; i < 9; i++) ink.Ray(x, y - 10, -1.57 + (i - 4) * .34, 18 + part * 30, 38 + part * 88, 4 * (1 - part), colors, 1 - part);
            for (var i = 0; i < 3; i++)
                foreach (var side in new[] { -1, 1 }) ink.Ray(x + side * (34 + i * 9) - 10, y - 34 + i * 3, 1.2, 0, 50 * Math.Min(1, part * 4), 3.4 * (1 - part), colors, (1 - part) * .9);
        }

        private static void Flash(Ink ink, SkillPicture of, double part)
        {
            ink.Hoop(of.X, of.Y + 6, of.Reach * (.3 + .8 * Ease(part)), Golden, 8 * (1 - part) + 1, 1 - part);
            for (var i = 0; i < 12; i++) ink.Ray(of.X, of.Y + 6, i * .5236, of.Reach * .3, of.Reach * (.6 + .5 * Ease(part)), 4 * (1 - part), Golden, 1 - part);
        }

        private static void Halo(Ink ink, SkillPicture of, double part)
        {
            var reach = of.Reach * (.35 + .7 * Ease(part));
            ink.Glow((1 - part) * .32, of.X, of.Y, reach, reach * .68, 0xffe9a0);
            for (var i = 0; i < 24; i++) ink.Ray(of.X, of.Y - 4, i * .2618 + part * .35, reach * .25, reach * (i % 3 > 0 ? .82 : 1.14), i % 3 > 0 ? 2.4 : 4.6 * (1 - part * .6), Golden, (1 - part) * .9);
            ink.Hoop(of.X, of.Y - 4, reach, Golden, 6 * (1 - part) + 1, 1 - part, .68);
            ink.Hoop(of.X, of.Y - 4, reach * .62, Pale, 3, 1 - part, .68);
            for (var i = 0; i < 10; i++)
            {
                var angle = i * .6283 - of.Time;
                ink.Alpha = 1 - part;
                ink.Leaf(of.X + Math.Cos(angle) * reach * .82, of.Y - 10 - part * 26 + Math.Sin(angle) * reach * .82 * .62, angle + 1.2, 6, i % 2 > 0 ? 0xffffff : 0xffe9a0);
            }
        }

        private static readonly int[] Petals = { 0xff9ac0, 0x8fdc5a, 0xffd25e, 0x5aa84a };

        private static void LeafStorm(Ink ink, SkillPicture of, double part)
        {
            for (var i = 0; i < 34; i++)
            {
                double angle = i * .37 + part * 5.2, away = (10 + i * 2.9) * (.5 + Ease(part) * .9);
                ink.Alpha = (1 - part) * 1.3;
                ink.Leaf(of.HeroX + Math.Cos(angle) * away, of.HeroY - 4 + Math.Sin(angle) * away * .66 - Math.Sin(part * Math.PI) * 12, angle * 1.7 + i, 5 + i % 4, Petals[i % 4]);
            }
            ink.Hoop(of.HeroX, of.HeroY + 6, 20 + Ease(part) * 88, Leaves, 5 * (1 - part) + 1, 1 - part);
        }

        // ---------------------------------------------------------------- the second skills

        private static void Panes(Ink ink, SkillPicture of, double part)
        {
            var knight = of.Hero == "knight";
            for (var i = 0; i < 6; i++)
            {
                double angle = i * 1.0472 + of.Time * 2.4, x = of.HeroX + Math.Cos(angle) * 32, y = of.HeroY - 10 + Math.Sin(angle) * 15, size = Grows(part, 7, .75);
                if (knight)
                {
                    ink.Tower(x, y, .8 * size, .85, Azure);
                    continue;
                }
                double left = x - 7 * size, right = x + 7 * size, top = y - 13 * size, foot = y + 10 * size;
                ink.Alpha = .75;
                ink.Shape(Glass[i], left, top, x, y - 18 * size, right, top, right, foot, left, foot);
                ink.Alpha = .95;
                ink.Line(1.6, 0xffe9a0, left, top, right, top, right, foot, left, foot, left, top);
                ink.Line(1.6, 0xffe9a0, x, y - 18 * size, x, foot);
            }
            ink.Hoop(of.HeroX, of.HeroY + 8, 34 + part * 14, knight ? Azure : Golden, 4 * (1 - part) + .5, 1 - part);
        }

        private static void Lance(Ink ink, SkillPicture of, double part)
        {
            var colors = of.Colors;
            double head = Math.Min(1, part * 3.4), cos = Math.Cos(of.Angle), sin = Math.Sin(of.Angle);
            ink.Ray(of.X, of.Y - 4, of.Angle, 6, of.Reach * head, 9 * Math.Pow(1 - part, .6), colors, 1 - part * part);
            double x = of.X + cos * of.Reach * head, y = of.Y - 4 + sin * of.Reach * head;
            for (var layer = 0; part < .4 && layer < 3; layer++)
            {
                var size = layer == 0 ? 1.5 : layer == 1 ? 1 : .5;
                ink.Alpha = 1 - part;
                ink.Shape(colors.Of(layer), x + cos * 22 * size, y + sin * 22 * size, x - sin * 9 * size, y + cos * 9 * size, x - cos * 8 * size, y - sin * 8 * size, x + sin * 9 * size, y - cos * 9 * size);
            }
            for (var i = 0; i < 16 * head; i++)
            {
                double along = of.Reach * i / 16, aside = Math.Sin(i * 2.1 + of.Time * 12) * (6 + part * 22);
                double atX = of.X + cos * along - sin * aside, atY = of.Y - 4 + sin * along + cos * aside;
                ink.Alpha = 1 - part;
                if (colors.Name == "leaves") ink.Leaf(atX, atY, i + of.Time * 5, 4, colors.Of(1 + i % 2));
                else if (colors.Name == "blood") ink.Dot(atX, atY + part * 16, 3, 5, colors.Of(1 + i % 2));
                else ink.Dot(atX, atY, 3, 3, colors.Of(1 + i % 2));
            }
            for (var i = 1; colors.Name == "azure" && i < 5; i++)
            {
                ink.Alpha = 1 - part;
                ink.Rune(of.X + cos * of.Reach * i * .2, of.Y - 4 + sin * of.Reach * i * .2 - 14 - part * 8, 1.1, i, colors.Bright, 1.8);
            }
        }

        private static void FrostField(Ink ink, SkillPicture of, double part)
        {
            double up = Math.Min(1, part * 7), end = part > .72 ? (1 - part) / .28 : 1, x = of.X, y = of.Y + 8, reach = of.Reach;
            ink.Glow(.34 * end, x, y, reach * up, reach * .62 * up, Ice.Deep);
            ink.Alpha = .8 * end;
            for (var i = 0; i < 9; i++)
            {
                var crack = new double[10];
                (crack[0], crack[1]) = (x, y);
                for (var j = 1; j < 5; j++)
                {
                    var angle = i * .698 + Math.Sin(i * 3 + j) * .16;
                    (crack[j * 2], crack[j * 2 + 1]) = (x + Math.Cos(angle) * reach * up * j / 4.2, y + Math.Sin(angle) * reach * .62 * up * j / 4.2);
                }
                ink.Line(1.6, Ice.Bright, crack);
            }
            for (var i = 0; i < 26; i++)
            {
                double angle = i * 2.4, away = reach * (.3 + .68 * Spread(i));
                var high = (15 + i % 5 * 7) * Math.Min(1, Math.Max(0, part * 9 - away / reach * 2.2));
                if (high > 1) ink.Crystal(x + Math.Cos(angle) * away, y + 2 + Math.Sin(angle) * away * .62, high, 3.6 + i % 3, Math.Cos(angle) * .42, Ice, end);
            }
        }

        private static void BurningPapers(Ink ink, SkillPicture of, double part)
        {
            for (var i = 0; i < 22; i++)
            {
                double angle = i * .2856, away = 18 + Ease(part) * (70 + i % 4 * 18), turn = of.Time * 7 + i;
                double x = of.HeroX + Math.Cos(angle) * away, y = of.HeroY - 8 + Math.Sin(angle) * away * .68 - Math.Sin(part * Math.PI) * 22, cos = Math.Cos(turn) * 6, sin = Math.Sin(turn) * 6;
                ink.Alpha = (1 - part) * 1.5;
                ink.Shape(0x2a1a14, x - cos - sin * 1.3 - 1, y - sin + cos * 1.3, x + cos - sin * 1.3 + 1, y + sin + cos * 1.3, x + cos + sin * 1.3 + 1, y + sin - cos * 1.3, x - cos + sin * 1.3 - 1, y - sin - cos * 1.3);
                ink.Shape(0xefe2c4, x - cos - sin, y - sin + cos, x + cos - sin, y + sin + cos, x + cos + sin, y + sin - cos, x - cos + sin, y - sin - cos);
                if (part > .25) ink.Tongues(x, y, 4, 12, 2, Blood, of.Time + i, (1 - part) * 1.2);
            }
            ink.Hoop(of.HeroX, of.HeroY + 6, 30 + Ease(part) * 96, Blood, 6 * (1 - part) + 1, 1 - part);
        }

        private static void Crater(Ink ink, SkillPicture of, double part)
        {
            ink.Split(of.X, of.Y, of.Reach, 0, Golden, part);
            for (var i = 0; i < 13; i++)
            {
                double angle = i * .483, away = of.Reach * (.55 + .38 * (i % 3) / 2);
                ink.Crystal(of.X + Math.Cos(angle) * away, of.Y + 10 + Math.Sin(angle) * away * .6, (16 + i % 4 * 8) * Grows(part, 8, .7), 6, Math.Cos(angle) * .5, Rock);
            }
            for (var i = 0; i < 8; i++)   // the way he flew
            {
                var way = i / 8.0;
                ink.Glow((1 - part * 2.2) * .7 * way, of.FromX + (of.X - of.FromX) * way, of.FromY + (of.Y - of.FromY) * way - Math.Sin(way * Math.PI) * 46 - 8, 9 * way + 3, 11 * way + 3, 0xff7a4a);
            }
        }

        private static void Bear(Ink ink, SkillPicture of, double part)
        {
            const int dark = 0x2a1408, fur = 0xa8582a, light = 0xffd9a0;
            double size = .7 + Ease(part) * .75, x = of.HeroX, y = of.HeroY - 50 * size;
            ink.Alpha = (part < .12 ? part / .12 : (1 - part) / .88) * .92;
            void Round(double left, double top, double wide, double high, int color) => ink.Ellipse(x + left * size, y + top * size, wide * size, high * size, color);
            void Part(int color, params double[] corners)
            {
                for (var i = 0; i < corners.Length; i += 2) (corners[i], corners[i + 1]) = (x + corners[i] * size, y + corners[i + 1] * size);
                ink.Shape(color, corners);
            }
            foreach (var side in new[] { -1, 1 })
            {
                Round(side * 27, -25, 12, 12, dark);
                Round(side * 27, -24, 8, 8, fur);
            }
            Round(0, 0, 38, 33, dark);
            Round(0, -1, 34, 29, fur);
            Round(0, 14, 19, 15, light);
            foreach (var side in new[] { -1, 1 })
            {
                Round(side * 14, -6, 6, 4.5, dark);
                Round(side * 14, -6, 3.4, 2.6, 0xfff6c0);
                Part(dark, side * 22, -17, side * 6, -10, side * 8, -13, side * 22, -21);
            }
            Round(0, 6, 6, 4, dark);
            var opens = Math.Min(1, part * 4) * 13;
            Round(0, 20, 12, 4 + opens * .8, 0x4a0f10);
            foreach (var side in new[] { -1, 1 })
            {
                Part(0xffffff, side * 10, 17 - opens * .2, side * 5, 17 - opens * .2, side * 7.5, 25 + opens * .1);
                Part(0xffffff, side * 8, 24 + opens * .75, side * 4, 24 + opens * .75, side * 6, 17 + opens * .6);
            }
            for (var k = 0; k < 3; k++)
            {
                var goes = part * 1.3 - k * .16;
                if (goes > 0 && goes < 1) ink.Hoop(of.HeroX, of.HeroY + 4, 30 + goes * of.Reach + 40 * goes, BearBreath, 6 * (1 - goes) + 1, 1 - goes);
            }
        }

        private static void Wings(Ink ink, SkillPicture of, double part)
        {
            double x = of.HeroX, y = of.HeroY - 14, opens = Math.Min(1, part * 4), alpha = part > .75 ? (1 - part) * 4 : 1, spread = .35 + .65 * opens + .06 * Math.Sin(of.Time * 5);
            foreach (var side in new[] { -1, 1 })
                for (var i = 0; i < 7; i++)
                {
                    double angle = -1.25 + i * .3 * spread, length = (56 - i * 4.4) * opens, cos = Math.Cos(angle) * side, sin = Math.Sin(angle), root = x + side * 7;
                    for (var layer = 0; layer < 3; layer++)
                    {
                        var size = layer == 0 ? 1.4 : layer == 1 ? 1 : .5;
                        ink.Alpha = alpha * .9;
                        ink.Shape(Golden.Of(layer), root, y, root + cos * length * .6 - sin * 5 * size * side, y + sin * length * .6 + Math.Abs(cos) * 5 * size,
                            root + cos * length, y + sin * length + 6, root + cos * length * .5 + sin * 3 * size * side, y + sin * length * .5 - 3 * size);
                    }
                }
            ink.Hoop(x, y - 30, 13, Golden, 3, alpha, .32);
            ink.Glow(alpha * .28, x, y + 4, 26, 34, 0xffe9a0);
        }

        private static void SkyBlade(Ink ink, SkillPicture of, double part)
        {
            double down = Math.Min(1, part * 6), x = of.X, y = of.Y + 4 - (1 - down) * 170, alpha = part > .6 ? (1 - part) / .4 : 1;
            for (var layer = 0; layer < 3; layer++)
            {
                var size = layer == 0 ? 1.5 : layer == 1 ? 1 : .5;
                ink.Alpha = alpha * (layer == 0 ? .6 : 1);
                ink.Shape(layer == 2 ? 0xffffff : Golden.Of(layer), x - 9 * size, y - 92, x + 9 * size, y - 92, x + 7 * size, y - 18, x, y, x - 7 * size, y - 18);
            }
            ink.Alpha = alpha;
            ink.Shape(Golden.Plain, x - 26, y - 97, x + 26, y - 97, x + 22, y - 90, x - 22, y - 90);
            ink.Dot(x - 3, y - 120, 6, 24, 0xfff0b0);
            ink.Ellipse(x, y - 93, 5, 5, 0x58c8ff);
            if (down < 1) return;
            var after = (part - .17) / .83;
            ink.Hoop(x, of.Y + 8, 14 + after * 70, Golden, 8 * (1 - after) + 1, 1 - after);
            ink.Alpha = (1 - after) * .5;
            ink.Shape(0xfff6d0, x - 10 * (1 - after), 0, x + 10 * (1 - after), 0, x + 18 * (1 - after), of.Y, x - 18 * (1 - after), of.Y);
            for (var i = 0; i < 10; i++) ink.Ray(x, of.Y + 4, i * .6283, 12, 34 + after * 54, 4 * (1 - after), Golden, 1 - after);
        }

        private static void Claws(Ink ink, SkillPicture of, double part)
        {
            for (var i = -1; i < 2; i++) ink.Ray(of.X + i * 21 + 16, of.Y - 50, 1.9, 0, 92 * Math.Min(1, part * 5), 7 * (1 - part), ClawLight, 1 - part);
            for (var i = 0; i < 14; i++)
            {
                double angle = i * .449, away = 16 + Ease(part) * of.Reach;
                ink.Alpha = 1 - part;
                ink.Leaf(of.X + Math.Cos(angle) * away, of.Y + Math.Sin(angle) * away * .66, angle + of.Time * 4, 6, i % 3 > 0 ? Leaves.Plain : 0xff9a6a);
            }
            ink.Hoop(of.X, of.Y + 8, 16 + Ease(part) * of.Reach, Leaves, 5 * (1 - part) + .5, 1 - part);
        }

        private static void RootPrison(Ink ink, SkillPicture of, double part)
        {
            double up = Math.Min(1, part * 5), end = part > .8 ? (1 - part) / .2 : 1;
            ink.Glow(.4 * end, of.X, of.Y + 8, of.Reach * up, of.Reach * .6 * up, 0x1c2a14);
            for (var i = 0; i < 15; i++)
            {
                double angle = i * .419, away = of.Reach * (.42 + .5 * Spread(i)), x = of.X + Math.Cos(angle) * away, y = of.Y + 10 + Math.Sin(angle) * away * .6, high = (30 + i % 4 * 11) * up * end;
                var side = Math.Cos(angle) > 0 ? -1 : 1;
                ink.Alpha = end;
                void Root(double wide, int color) => ink.Bow(wide, color, x, y, x - side * 8, y - high * .5, x + side * 4, y - high * 1.05, x + side * (18 + 3 * Math.Sin(of.Time * 4 + i)), y - high * .8);
                Root(8.4, 0x120c08);
                Root(5.4, 0x5a3a24);
                Root(2.2, 0xa8784a);
                ink.Leaf(x + side * 17, y - high * .84, i, 5, Leaves.Plain);
                if (i % 3 == 0) ink.Leaf(x - side * 5, y - high * .45, i * 2, 4, Leaves.Bright);
            }
        }

        // ---------------------------------------------------------------- what comes down a little later

        /// <summary>One of the six ghosts of the samurai.</summary>
        public static void GhostSword(Ink ink, SkillPicture of, double part)
        {
            var down = Math.Min(1, Math.Max(0, part * 4 - of.Index * .12));
            if (down <= 0) return;
            double y = of.Y - (1 - down) * 90 - 4, alpha = part > .6 ? (1 - part) / .4 : .95;
            for (var layer = 0; layer < 3; layer++)
            {
                var size = layer == 0 ? 1.5 : layer == 1 ? 1 : .45;
                ink.Alpha = alpha * (layer == 0 ? .6 : 1);
                ink.Shape(GhostBlade.Of(layer), of.X - 3.4 * size, y - 44, of.X + 3.4 * size, y - 44, of.X + 2.6 * size, y - 6, of.X, y + 6, of.X - 2.6 * size, y - 6);
            }
            ink.Alpha = alpha;
            ink.Dot(of.X - 9, y - 47, 18, 3, 0xffe08a);
            ink.Dot(of.X - 2, y - 58, 4, 11, 0xc33a4a);
            if (down >= 1 && part < .6) ink.Hoop(of.X, of.Y + 6, 8 + part * 34, GhostBlade, 3, 1 - part * 1.6);
        }

        /// <summary>A rune of fire that falls from the sky of the battlemage.</summary>
        public static void Meteor(Ink ink, SkillPicture of, double part)
        {
            var since = part * of.Lasts;
            if (since >= of.HitsAfter)
            {
                var after = (since - of.HitsAfter) / (of.Lasts - of.HitsAfter);
                ink.Tongues(of.X, of.Y + 8, of.Reach * .8, 52 * (1 - after) + 8, 7, Fire, of.Time, 1 - after);
                ink.Hoop(of.X, of.Y + 6, of.Reach * (.5 + after * .8), Fire, 6 * (1 - after) + 1, 1 - after);
                return;
            }
            var near = since / of.HitsAfter;
            if (near < .25)
            {
                ink.Hoop(of.X, of.Y + 4, of.Reach * .8 * near * 4, Fire, 2, .6);
                return;
            }
            var high = 1 - (near - .25) / .75;
            double x = of.X + 70 * high, y = of.Y - 150 * high;
            for (var i = 0; i < 9; i++) ink.Glow(1 - i * .1, x + i * 5.4, y - i * 11.5, 8 - i * .7, 8 - i * .7, Fire.Of(i < 2 ? 2 : i < 5 ? 1 : 0));
            ink.Alpha = 1;
            ink.Rune(x, y, 1.3, (int)Math.Round(of.X), 0x7a1c0c);
        }

        private static void Boulder(Ink ink, SkillPicture of, double part)
        {
            const double size = 17;
            double x = of.X, y = of.Y - 10;
            ink.Glow(.5, x, of.Y - 2, size * 1.1, 6, 0x0a0708);
            ink.Alpha = 1;
            ink.Lay(x, y, of.Time * 14);
            ink.Shape(Rock.Deep, -size, -3, -size * .6, -size * .8, size * .2, -size, size * .9, -size * .4, size, size * .4, size * .3, size, -size * .6, size * .85);
            ink.Shape(Rock.Plain, -size * .8, -3, -size * .5, -size * .65, size * .15, -size * .82, size * .4, -size * .1, -size * .2, size * .3);
            ink.Shape(Rock.Bright, -size * .5, -size * .4, -size * .1, -size * .62, 0, -size * .3);
            ink.Lay();
            for (var i = 0; i < 7; i++) ink.Glow(1 - part, x + (i - 3) * 7, of.Y + 8 - part * 12 * (i % 3), 5 * (1 - part) + 1, 4 * (1 - part) + 1, 0x8a7868);
        }

        private static void FallingArrow(Ink ink, SkillPicture of, double part)
        {
            double down = Math.Min(1, part * 7), x = of.X, y = of.Y - (1 - down) * 110;
            ink.Alpha = part > .75 ? (1 - part) * 4 : 1;
            ink.Line(4, 0x1a1210, x - 5, y - 26, x, y);
            ink.Line(2, 0xc89a5e, x - 5, y - 26, x, y);
            ink.Shape(Leaves.Plain, x - 9, y - 34, x - 3, y - 30, x - 4, y - 22, x - 8, y - 25);
            if (down < 1) ink.Ray(x - 10, y - 60, 1.42, 0, 54, 1.6, Leaves, .6);
            else if (part < .4) ink.Hoop(x, of.Y + 2, 6 + part * 36, Leaves, 2.4, 1 - part * 2.4);
        }

        private static void FallingAxe(Ink ink, SkillPicture of, double part)
        {
            var down = Math.Min(1, part * 5);
            ink.Lay(of.X, of.Y - (1 - down) * 100 - 6, (1 - down) * -3 + .3);
            ink.Alpha = part > .6 ? (1 - part) / .4 : .95;
            ink.Box(-2.5, -44, 5, 46, 0x3a2014);
            ink.Box(-1.5, -43, 3, 44, 0xd08a4a);
            for (var layer = 0; layer < 3; layer++)
            {
                var size = layer == 0 ? 1.18 : layer == 1 ? 1 : .6;
                ink.Shape(AxeLight.Of(layer), 2, -8 * size - 4, 20 * size, -16 * size, 24 * size, 0, 20 * size, 14 * size, 2, 7 * size);
            }
            ink.Lay();
            if (down < 1) return;
            var after = (part - .2) / .8;
            ink.Hoop(of.X, of.Y + 8, 10 + after * 44, AxeLight, 5 * (1 - after) + .5, 1 - after);
        }

        private static void Hammer(Ink ink, SkillPicture of, double part)
        {
            var down = Math.Min(1, part * 4.5);
            ink.Lay(of.X - 20, of.Y + 4, -1.5 * (1 - down * down), .72, .72);
            ink.Alpha = (part > .55 ? (1 - part) / .45 : 1) * .92;
            for (var layer = 0; layer < 3; layer++)
            {
                var size = layer == 0 ? 1.15 : layer == 1 ? 1 : .62;
                ink.Shape(Golden.Of(layer), -2, -4 * size, 26, -4 * size, 26, 4 * size, -2, 4 * size);
                ink.Shape(Golden.Of(layer), 26 - 15 * (size - .1), -23 * size, 26 + 15 * size, -23 * size, 26 + 15 * size, 21 * size, 26 - 15 * (size - .1), 21 * size);
            }
            ink.Lay();
            if (down < 1) return;
            var after = (part - .22) / .78;
            ink.Hoop(of.X, of.Y + 8, of.Reach * (.5 + after * .9), Golden, 8 * (1 - after) + 1, 1 - after);
            for (var i = 0; i < 9; i++) ink.Ray(of.X, of.Y + 8, i * .698, of.Reach * .4, of.Reach * (.7 + after * .7), 3.4 * (1 - after), Golden, 1 - after);
        }

        private static void Column(Ink ink, SkillPicture of, double part)
        {
            double wide = of.Reach * .62 * Grows(part, 10, .6), x = of.X, y = of.Y + 8;
            void Light(double size, int color, double alpha)
            {
                ink.Alpha = alpha;
                ink.Shape(color, x - wide * size * .8, 0, x + wide * size * .8, 0, x + wide * size, y, x - wide * size, y);
                ink.Ellipse(x, y, Math.Max(.1, wide * size), Math.Max(.1, wide * size * .42), color);
            }
            Light(1.5, 0xe8b84a, .25);
            Light(1.05, 0xffe08a, .45);
            Light(.68, 0xfff6d0, .7);
            Light(.32, 0xffffff, .95);
            ink.Hoop(x, y, of.Reach * (.6 + part * .8), Golden, 8 * (1 - part) + 1, 1 - part);
            for (var i = 0; i < 14; i++) ink.Ray(x, y, i * .449, of.Reach * .5, of.Reach * (.8 + part * .6), 4 * (1 - part), Golden, 1 - part);
        }

        private static void FireBall(Ink ink, SkillPicture of, double part)
        {
            var grown = Ease(part);
            for (var i = 0; i < 16; i++)
            {
                double angle = i * 2.4, away = of.Reach * grown * (.25 + .7 * Spread(i)), size = (20 - part * 14) * (.6 + .5 * Spread(i, .61));
                ink.Glow((1 - part) * .95, of.X + Math.Cos(angle) * away, of.Y - part * 30 + Math.Sin(angle) * away * .72, size + 3, size + 2, part > .45 ? 0x2a2022 : Fire.Deep);
                if (part < .6) ink.Ellipse(of.X + Math.Cos(angle) * away * .8, of.Y - part * 24 + Math.Sin(angle) * away * .58, size * .75, size * .7, i % 3 == 0 ? Fire.Bright : Fire.Plain);
            }
            ink.Hoop(of.X, of.Y + 8, of.Reach * (.3 + grown * .9), Fire, 10 * (1 - part) + 1, 1 - part);
            for (var i = 0; i < 12; i++) ink.Ray(of.X, of.Y, i * .5236 + .2, of.Reach * .3 * grown, of.Reach * 1.15 * grown, 5 * (1 - part), Fire, 1 - part);
        }

        private static void TornGround(Ink ink, SkillPicture of, double part)
        {
            double grown = Ease(part), up = Math.Min(1, part * 6), x = of.X, y = of.Y + 10, reach = of.Reach;
            ink.Glow(.45 * (1 - part), x, y, reach * up, reach * .62 * up, 0x1c1410);
            for (var i = 0; i < 14; i++)
            {
                var angle = i * .449;
                ink.Glow((1 - part) * .55, x + Math.Cos(angle) * reach * grown, y - 2 + Math.Sin(angle) * reach * .62 * grown - part * 10, (9 + i % 3 * 3) * (1 - part) + 1, (6 + i % 3 * 2) * (1 - part) + 1, i % 2 > 0 ? 0xa08c74 : 0x7a6856);
            }
            ink.Hoop(x, y, reach * (.3 + .8 * grown), Rock, 6 * (1 - part) + .5, 1 - part, .62);
            for (var i = 0; i < 20; i++)
            {
                double angle = i * 2.4, away = reach * (.28 + .68 * Spread(i));
                var high = (14 + i % 5 * 7) * Math.Min(1, Math.Max(0, part * 8 - away / reach * 3)) * (part > .7 ? (1 - part) / .3 : 1);
                if (high > 1) ink.Crystal(x + Math.Cos(angle) * away, y + Math.Sin(angle) * away * .62, high, 6, Math.Cos(angle) * .45, Rock);
            }
        }
    }
}
