using System;
using System.Collections.Generic;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// Everything that is about to hurt, and the blow itself: circles where something falls, lines along which something strikes, and what flies.
    /// The bright edge is always the true edge of the blow. What is inside of it tells what is coming. Drawn over the bodies: what can hurt is never hidden.
    /// </summary>
    public sealed class WarningView : MonoBehaviour
    {
        private const double LandsFor = .5, StrikesFor = .3, Around = 2 * Math.PI;

        private sealed class Landed
        {
            public double X, Y, Radius;
            public float At;
            public FallKind Kind;
        }

        private sealed class Struck
        {
            public double X, Y, Angle, Length, Width;
            public float At;
            public string What;
        }

        private readonly List<Landed> _landed = new List<Landed>();
        private readonly List<Struck> _struck = new List<Struck>();
        private Ink _ink;
        private float _time;

        private void Awake() => _ink = new Ink(transform, "Warnings", Stage.Overlay - 3);

        public void Show(in Happening what, float time)
        {
            if (what.Kind == HappeningKind.RockLanded) _landed.Add(new Landed { X = what.X, Y = what.Y, Radius = what.Value, Kind = what.Fall, At = time });
            else if (what.Kind == HappeningKind.LineFired) _struck.Add(new Struck { X = what.X, Y = what.Y, Angle = what.Angle, Length = what.Value, Width = what.Width, What = what.Blow, At = time });
        }

        public void Draw(Fight fight, float time)
        {
            _time = time;
            _landed.RemoveAll(blow => time - blow.At >= LandsFor);
            _struck.RemoveAll(blow => time - blow.At >= StrikesFor);
            _ink.Begin();
            foreach (var line in fight.Lines) Announce(line);
            foreach (var rock in fight.Rocks) Announce(rock);
            foreach (var shot in fight.FoeShots) Fly(shot);
            foreach (var blow in _landed) Land(blow, (time - blow.At) / LandsFor);
            foreach (var blow in _struck) Strike(blow, (time - blow.At) / StrikesFor);
            _ink.End();
        }

        // ---------------------------------------------------------------- small pieces that many drawings share

        private void Flame(double x, double y, double high, double wide, double seed)
        {
            var fire = Theme.Of(FallKind.Ember).Colors;
            var bends = Math.Sin(_time * 13 + seed * 2.1) * wide * .35;
            foreach (var (color, size) in new[] { (fire.Deep, 1), (fire.Plain, .74), (fire.Bright, .42) })
                _ink.Shape(color, x - wide * size, y, x - wide * .7 * size + bends * .3, y - high * .5 * size, x + bends, y - high * size, x + wide * .7 * size + bends * .3, y - high * .45 * size, x + wide * size, y);
        }

        private void Boulder(double x, double y, double size)
        {
            foreach (var (part, up, color) in new[] { (1.15, 0, 0x1c1412), (.98, -1, 0x6d5d50), (.7, -3, 0x9c8672), (.34, -5, 0xc9b59a) })
            {
                var corners = new double[16];
                for (var i = 0; i < 8; i++)
                {
                    var angle = i * Math.PI / 4 + .3;
                    var away = size * part * (1 + .14 * Math.Sin(i * 2.7));
                    corners[i * 2] = x + Math.Cos(angle) * away;
                    corners[i * 2 + 1] = y + up + Math.Sin(angle) * away * .9;
                }
                _ink.Shape(color, corners);
            }
        }

        private void Spike(double x, double y, double high, double wide, in Theme colors, double tilt = 0) => Spike(x, y, high, wide, colors.Deep, colors.Plain, colors.Bright, tilt);

        private void Spike(double x, double y, double high, double wide, int deep, int plain, int bright, double tilt)
        {
            _ink.Shape(0x0c1716, x - wide - 1, y + 1, x + tilt, y - high - 2, x + wide + 1, y + 1);
            _ink.Shape(deep, x - wide, y, x + tilt, y - high, x + wide, y);
            _ink.Shape(plain, x - wide, y, x + tilt, y - high, x + wide * .2, y);
            _ink.Shape(bright, x - wide * .5, y, x + tilt, y - high, x - wide * .1, y);
        }

        private void Cracks(double x, double y, double radius, double part, int color, double seed, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = i * 6.283 / count + Ink.Chance(i, seed);
                var (fromX, fromY) = (x + Math.Cos(angle) * 3, y + Math.Sin(angle) * 3 * .85);
                for (var j = 1; j < 5; j++)
                {
                    angle += (Ink.Chance(i * 5 + j, seed) - .5) * .5;
                    var away = radius * part * j / 4;
                    var (toX, toY) = (x + Math.Cos(angle) * away, y + Math.Sin(angle) * away * .9);
                    _ink.Line(2, color, fromX, fromY, toX, toY);
                    (fromX, fromY) = (toX, toY);
                }
            }
        }

        private void DrawBell(double x, double y)
        {
            void Part(int color, params double[] corners)
            {
                for (var i = 0; i < corners.Length; i += 2)
                {
                    corners[i] += x;
                    corners[i + 1] += y;
                }
                _ink.Shape(color, corners);
            }
            Part(0x1a0e08, -36, 3, -31, -8, -28, -30, -24, -50, -15, -64, 15, -64, 24, -50, 28, -30, 31, -8, 36, 3);
            Part(0xa8783a, -33, 0, -28, -9, -25, -30, -21, -48, -13, -61, 13, -61, 21, -48, 25, -30, 28, -9, 33, 0);
            Part(0x744c24, 12, -61, 21, -48, 25, -30, 28, -9, 33, 0, 12, 0, 11, -30);
            Part(0xe0b468, -25, -30, -21, -48, -13, -60, -9, -58, -14, -44, -18, -14, -21, -6, -27, -6);
            _ink.Dot(x - 28, y - 9, 56, 2, 0x3f2716);
            _ink.Dot(x - 33, y - 4, 66, 4, 0xe0b468);
            _ink.Dot(x - 21, y - 48, 42, 2, 0x3f2716);
            _ink.Ring(x, y - 69, 7, 5, 0x744c24);
        }

        // ---------------------------------------------------------------- where something will fall

        private void Announce(FallingRock rock)
        {
            var (colors, drawing) = Theme.Of(rock.Kind);
            var full = Math.Max(0, Math.Min(1, 1 - rock.TimeLeft / rock.Lasts));
            var (x, y, radius) = (rock.X, rock.Y, rock.Radius);
            var late = rock.TimeLeft < .16;
            _ink.Alpha = .18;
            _ink.Disc(x, y, radius, colors.Plain);
            _ink.Alpha = .12 + .24 * full;
            _ink.Disc(x, y, radius * full, colors.Deep);
            if (rock.Hollow > 0)
            {
                _ink.Alpha = .3;
                _ink.Disc(x, y, rock.Hollow, 0x8ff0b0);
                _ink.Alpha = 1;
                _ink.Ring(x, y, rock.Hollow, 2, 0x8ff0b0);
                _ink.Alpha = .5;
                for (var i = 0; i < 3; i++) _ink.Ring(x, y, rock.Hollow + (radius - rock.Hollow) * ((full * 1.4 + i / 3.0) % 1), 3, colors.Plain);
            }
            _ink.Alpha = 1;
            var dots = Math.Max(10, (int)(radius * .62));
            for (var i = 0; i < dots; i++)
            {
                var angle = i * 6.283 / dots + _time * .5;
                _ink.Dot(x + Math.Cos(angle) * radius - 2, y + Math.Sin(angle) * radius - 2, late ? 4 : 3, late ? 4 : 3, late ? 0xffffff : colors.Plain);
            }
            Foretell(drawing, colors, x, y, radius, full, rock.TimeLeft);
        }

        private void Shadow(double x, double y, double across, double down)
        {
            _ink.Alpha = .45;
            _ink.Ellipse(x, y, across, down, 0x000000);
            _ink.Alpha = 1;
        }

        private void Foretell(string drawing, in Theme colors, double x, double y, double radius, double full, double left)
        {
            var seed = x * .37 + y * .11;
            var falls = left < .5;
            var high = Math.Max(0, left - .02) * 430;
            switch (drawing)
            {
                case "stamp":
                    _ink.Alpha = .4;
                    _ink.Box(x - radius * .55 * full, y - radius * .4 * full, radius * 1.1 * full, radius * .8 * full, 0x000000);
                    _ink.Alpha = 1;
                    if (!falls) break;
                    var foot = y - Math.Max(0, left - .02) * 460;
                    _ink.Dot(x - 6, foot - 64, 12, 46, 0x1c1210);
                    _ink.Dot(x - 4, foot - 63, 8, 45, 0x8a5f38);
                    _ink.Ellipse(x, foot - 66, 10, 9, 0xb98a55);
                    _ink.Dot(x - radius * .62 - 2, foot - 22, radius * 1.24 + 4, 26, 0x1c1210);
                    _ink.Dot(x - radius * .62, foot - 20, radius * 1.24, 16, 0x5f3f25);
                    _ink.Dot(x - radius * .62, foot - 20, radius * 1.24, 4, 0x8a5f38);
                    _ink.Dot(x - radius * .62, foot - 4, radius * 1.24, 7, 0xd8404a);
                    break;
                case "gold":
                case "palm":
                    Shadow(x, y, 7, 4);
                    if (!falls) break;
                    var wide = Math.Abs(Math.Cos(_time * 14 + seed)) * 6 + 1;
                    _ink.Ellipse(x, y - high * .8, wide + 2, 8, 0x3a2412);
                    _ink.Ellipse(x, y - high * .8, wide, 6, 0xffc93a);
                    _ink.Dot(x - 1, y - high * .8 - 3, 2, 6, 0xfff0a8);
                    break;
                case "bell":
                    Shadow(x, y, radius * .7 * full, radius * .4 * full);
                    if (left < .6) DrawBell(x, y + 14 - Math.Max(0, left - .02) * 560);
                    break;
                case "quill":
                    Shadow(x, y + 1, 5, 2);
                    if (falls) Quill(x, y - high, 26, 24, 32, 22, true);
                    break;
                case "pikes":
                    foreach (var aside in new[] { -9, 0, 9 })
                    {
                        var up = 2 + 8 * full;
                        _ink.Shape(0x14161e, x + aside - 3, y + 5, x + aside, y + 3 - up, x + aside + 3, y + 5);
                        _ink.Shape(0xc9d2d8, x + aside - 2, y + 4, x + aside, y + 5 - up, x + aside + 2, y + 4);
                    }
                    break;
                case "rockfall":
                    Shadow(x, y, radius * .6 * full, radius * .4 * full);
                    if (falls) Boulder(x, y - high, radius * .5);
                    break;
                case "stone":
                    if (radius < 30)
                    {
                        for (var i = 0; i < 7; i++)
                        {
                            var away = radius * .55 * Ink.Chance(i, seed);
                            _ink.Dot(x + Math.Cos(i * .9) * away - 2, y + Math.Sin(i * .9) * away * .8 - Math.Abs(Math.Sin(_time * 16 + i)) * 6 * full - 2, 5, 5, i % 2 != 0 ? 0x6b4a2f : 0x8a6440);
                        }
                        break;
                    }
                    Cracks(x, y, radius, full, 0xff9a6a, seed, 8);
                    Cracks(x, y, radius * .7, full, 0xffd9b0, seed + 3, 5);
                    break;
                case "horn":
                    Cracks(x, y, radius, full, colors.Bright, seed, 5);
                    for (var i = 0; i < 3; i++) Spike(x + (i - 1) * 8, y + 4, 3 + full * 9, 2, colors, (i - 1) * 3);
                    break;
                case "ice":
                    Shadow(x, y, radius * .4 * full, radius * .25 * full);
                    if (!falls) break;
                    _ink.Shape(0x0c1716, x - 7, y - high - 31, x + 7, y - high - 31, x, y - high + 2);
                    _ink.Shape(colors.Deep, x - 6, y - high - 30, x + 6, y - high - 30, x, y - high);
                    _ink.Shape(colors.Plain, x - 6, y - high - 30, x + 2, y - high - 30, x, y - high);
                    _ink.Shape(colors.Bright, x - 4, y - high - 30, x - 1, y - high - 30, x, y - high - 4);
                    break;
                case "crystal":
                    Cracks(x, y, radius, full, colors.Plain, seed, 6);
                    for (var i = 0; i < 5; i++) Spike(x + (Ink.Chance(i, seed) - .5) * radius * 1.1, y + (Ink.Chance(i + 9, seed) - .5) * radius * .9, 2 + full * 7, 2, colors);
                    break;
                case "fire":
                    Cracks(x, y, radius, full, colors.Plain, seed, 7);
                    for (var i = 0; i < 6; i++)
                    {
                        var away = radius * (1 - (full * 1.3 + i * .13) % 1);
                        _ink.Dot(x + Math.Cos(i * 1.05 + seed) * away - 1, y + Math.Sin(i * 1.05 + seed) * away * .9 - 1, 3, 3, colors.Bright);
                    }
                    if (full > .45) Flame(x, y + 4, (full - .4) * 26, 5, seed);
                    break;
                case "oath":
                    Cracks(x, y, radius, full, colors.Plain, seed, 9);
                    _ink.Ring(x, y, radius * (1 - full * .85), 2, colors.Bright);
                    break;
                case "night":
                    var moon = y - 14 - left * 70;
                    _ink.Alpha = .35 + .65 * full;
                    _ink.Disc(x, moon, 11, 0x120a24);
                    _ink.Disc(x, moon, 10, colors.Bright);
                    _ink.Disc(x + 4, moon - 2, 8, 0x120a24);
                    _ink.Alpha = .25;
                    _ink.Dot(x - 1, moon + 10, 2, y - moon - 10, colors.Bright);
                    _ink.Alpha = 1;
                    break;
                case "root":
                    for (var i = 0; i < 7; i++)
                    {
                        var (atX, atY) = (x + Math.Cos(i * .9 + seed) * radius * .62, y + Math.Sin(i * .9 + seed) * radius * .62 * .85);
                        var bends = Math.Sin(_time * 8 + i * 2) * 4;
                        _ink.Shape(0x1a120a, atX - 3, atY + 1, atX + bends, atY - 5 - full * 12, atX + 3, atY + 1);
                        _ink.Shape(colors.Plain, atX - 2, atY, atX + bends, atY - 3 - full * 12, atX + 2, atY);
                    }
                    break;
                case "web":
                    if (!falls) break;
                    _ink.Dot(x - 6, y - high * .7 - 6, 12, 12, 0x1c1720);
                    _ink.Dot(x - 5, y - high * .7 - 5, 10, 10, colors.Plain);
                    _ink.Dot(x - 3, y - high * .7 - 4, 5, 3, colors.Bright);
                    _ink.Dot(x - 1, y - high * .7 - 16, 1, 10, colors.Plain);
                    break;
                case "maw":
                    _ink.Alpha = .75 * full;
                    _ink.Ellipse(x, y, radius * .85 * full, radius * .72 * full, 0x0a0608);
                    _ink.Alpha = 1;
                    Cracks(x, y, radius, 1, colors.Plain, seed, 8);
                    for (var i = 0; i < 14; i++) Tooth(x, y, i * .4488, radius * (1.02 - .2 * full), 10 + 8 * full);
                    break;
            }
        }

        private void Quill(double x, double y, double stickAt, double stick, double featherAt, double featherTo, bool point)
        {
            _ink.Dot(x - 1, y - stickAt, 3, stick, 0x8a5f38);
            _ink.Shape(0xb3303f, x - 4, y - featherAt, x + 5, y - featherAt, x + 3, y - featherTo, x - 2, y - featherTo);
            if (point) _ink.Shape(0xdbe4ea, x - 3, y - 4, x + 4, y - 4, x, y + 3);
        }

        private void Tooth(double x, double y, double angle, double away, double length)
        {
            var (cos, sin) = (Math.Cos(angle), Math.Sin(angle));
            var (atX, atY) = (x + cos * away, y + sin * away * .9);
            _ink.Shape(0x1c1412, atX - sin * 6, atY + cos * 6, atX + sin * 6, atY - cos * 6, atX - cos * (length + 2), atY - sin * (length + 2));
            _ink.Shape(0xe6dfcf, atX - sin * 4, atY + cos * 4, atX + sin * 4, atY - cos * 4, atX - cos * length, atY - sin * length);
        }

        // ---------------------------------------------------------------- the blow itself, for half a second

        private void Land(Landed blow, double part)
        {
            var (colors, drawing) = Theme.Of(blow.Kind);
            var (x, y, radius) = (blow.X, blow.Y, blow.Radius);
            var seed = x * .37 + y * .11;
            var up = Math.Sin(Math.Min(1, part * 1.6) * Math.PI);

            void Dots(int color, double away, double size)
            {
                var count = Math.Max(8, (int)(radius * .4));
                for (var i = 0; i < count; i++)
                {
                    var angle = i * 6.283 / count + seed;
                    _ink.Dot(x + Math.Cos(angle) * away - size / 2, y + Math.Sin(angle) * away * .85 - size / 2, size, size, color);
                }
            }

            void Scatter(int count, double high, params int[] color)
            {
                for (var i = 0; i < count; i++)
                {
                    var angle = i * 6.283 / count + Ink.Chance(i, seed);
                    var away = radius * (.25 + part * (.7 + .6 * Ink.Chance(i + 3, seed)));
                    var size = (3 + 3 * Ink.Chance(i + 7, seed)) * (1 - part * .6);
                    _ink.Dot(x + Math.Cos(angle) * away - size / 2, y + Math.Sin(angle) * away * .8 - Math.Sin(part * 3.14) * high * (.5 + Ink.Chance(i, seed + 2)) - size / 2, size, size, color[i % color.Length]);
                }
            }

            _ink.Alpha = 1 - part;
            switch (drawing)
            {
                case "call":
                    _ink.Alpha = (1 - part) * .8;
                    for (var i = 0; i < 4; i++) _ink.Ring(x, y, 56 + (radius - 56) * Math.Min(1, part * 1.4 + i * .12), 4, i % 2 == 0 ? colors.Plain : colors.Bright);
                    break;
                case "stamp":
                    var half = radius * .62;
                    _ink.Alpha = .85 * (1 - part);
                    _ink.Line(4, colors.Plain, x - half, y - half * .7, x + half, y - half * .7, x + half, y + half * .7, x - half, y + half * .7, x - half, y - half * .7);
                    Dots(colors.Bright, radius * (.6 + part * .6), 4);
                    break;
                case "gold":
                    _ink.Alpha = 1;
                    Scatter(9, 24, 0xffc93a, 0xfff0a8, 0xb8791c);
                    break;
                case "palm":
                    _ink.Alpha = .8 * (1 - part);
                    _ink.Ellipse(x, y, radius * .42, radius * .36, colors.Plain);
                    for (var i = 0; i < 4; i++) _ink.Ellipse(x - radius * .36 + i * radius * .24, y - radius * .52 + Math.Abs(i - 1.5) * 3, radius * .1, radius * .26, colors.Plain);
                    _ink.Ellipse(x + radius * .52, y - 2, radius * .22, radius * .1, colors.Plain);
                    Dots(colors.Bright, radius * (.6 + part * .6), 4);
                    break;
                case "quill":
                    _ink.Alpha = 1 - part * part;
                    Quill(x, y, 20, 22, 22, 14, false);
                    _ink.Alpha = 1;
                    Scatter(5, 10, 0x8c7764);
                    break;
                case "pikes":
                    _ink.Alpha = 1;
                    foreach (var aside in new[] { -11, 0, 11 })
                    {
                        var high = 46 * up + 1;
                        var (atX, atY) = (x + aside, y + 6 - Math.Abs(aside) * .3);
                        _ink.Dot(atX - 3, atY - high, 6, high, 0x14110e);
                        _ink.Dot(atX - 2, atY - high, 4, high, 0x8a5f38);
                        _ink.Shape(0x14161e, atX - 7, atY - high + 2, atX, atY - high - 19, atX + 7, atY - high + 2);
                        _ink.Shape(0xc9d2d8, atX - 5, atY - high, atX, atY - high - 16, atX + 5, atY - high);
                    }
                    Scatter(6, 14, 0x8c7764, 0x6d5d50);
                    break;
                case "bell":
                    Dots(colors.Bright, radius * (.4 + part * 1.2), 5);
                    Dots(colors.Plain, radius * (.2 + part), 7);
                    _ink.Alpha = 1;
                    Scatter(16, radius * .5, 0x8c7764, 0xc9b59a, colors.Plain);
                    break;
                case "stone":
                case "rockfall":
                    Cracks(x, y, radius, 1, 0x1c1412, seed, 8);
                    _ink.Alpha = .8 * (1 - part);
                    Dots(0xb9a58c, radius * (.5 + part * .7), 7 * (1 - part) + 2);
                    _ink.Alpha = 1;
                    Scatter(radius > 50 ? 16 : 9, radius * .5, 0x8c7764, 0x6d5d50, 0xc9b59a);
                    break;
                case "maw":
                    var opens = Math.Max(0, 1 - part * 4);
                    _ink.Alpha = Math.Min(1, (1 - part) * 3);
                    foreach (var side in new[] { -1, 1 })
                        for (var i = -4; i < 5; i++)
                        {
                            var high = radius * .8 * (1 - Math.Abs(i) * .13);
                            var (atX, atY) = (x + i * radius * .21 + (side > 0 ? radius * .1 : 0), y + side * (high * .72 + opens * radius * .7));
                            _ink.Shape(0x1c1412, atX - radius * .14, atY + side * 3, atX + radius * .14, atY + side * 3, atX, atY - side * (high + 3));
                            _ink.Shape(0xf0e8d4, atX - radius * .1, atY, atX + radius * .1, atY, atX, atY - side * high);
                            _ink.Shape(0xb9a58c, atX + radius * .02, atY, atX + radius * .1, atY, atX, atY - side * high);
                        }
                    _ink.Alpha = 1;
                    Scatter(16, radius * .6, 0x8c7764, 0xb06a1a, 0x6d5d50);
                    break;
                case "ice":
                case "horn":
                case "crystal":
                    _ink.Alpha = 1;
                    var spikes = drawing == "crystal" ? 7 : 5;
                    for (var i = 0; i < spikes; i++)
                    {
                        var aside = (i / (spikes - 1.0) - .5) * 2;
                        Spike(x + aside * radius * .72, y + (Ink.Chance(i, seed) - .4) * radius * .5, (drawing == "crystal" ? radius * 1.15 : radius * .6) * (1 - Math.Abs(aside) * .5) * up + 1, 4 + radius * .05, colors, aside * radius * .22);
                    }
                    Scatter(10, radius * .5, colors.Bright, colors.Plain);
                    break;
                case "fire":
                    _ink.Alpha = 1;
                    var flames = radius > 36 ? 7 : 5;
                    for (var i = 0; i < flames; i++)
                    {
                        var aside = (i / (flames - 1.0) - .5) * 2;
                        Flame(x + aside * radius * .72, y + radius * (.25 - .2 * Math.Abs(aside)), radius * (1.7 - Math.Abs(aside) * .8) * up * (.8 + .3 * Ink.Chance(i, seed)) + 2, radius * .24, i);
                    }
                    Scatter(8, radius * .9, colors.Bright, colors.Plain);
                    break;
                case "oath":
                    Cracks(x, y, radius, 1, colors.Plain, seed, 11);
                    Dots(colors.Bright, radius * (.3 + part * .8), 6);
                    _ink.Alpha = 1;
                    for (var i = 0; i < 9; i++)
                    {
                        var angle = i * .698 + seed;
                        Spike(x + Math.Cos(angle) * radius * .62, y + Math.Sin(angle) * radius * .62 * .85, radius * .75 * up + 1, 5, 0x15141d, 0x66657e, 0xff5a6a, Math.Cos(angle) * 10);
                    }
                    break;
                case "night":
                    var (wide, tall) = (radius * .8 * (1 - part), 96 * (1 - part * .4));
                    foreach (var (size, color) in new[] { (1, colors.Deep), (.7, colors.Plain), (.32, 0xffffff) })
                        _ink.Shape(color, x - wide * size, y, x - wide * size * .25, y - tall * size, x + wide * size * .25, y - tall * size, x + wide * size, y, x + wide * size * .5, y + radius * .35 * size, x - wide * size * .5, y + radius * .35 * size);
                    Dots(colors.Bright, radius * (.3 + part * .8), 4);
                    break;
                case "root":
                    _ink.Alpha = 1;
                    for (var i = 0; i < 7; i++)
                    {
                        var (atX, atY) = (x + Math.Cos(i * .9 + seed) * radius * .55, y + Math.Sin(i * .9 + seed) * radius * .55 * .85);
                        var (topX, topY) = (x + (atX - x) * .3, atY - radius * 1.1 * up);
                        _ink.Shape(0x1a120a, atX - 5, atY + 2, topX, topY - 3, atX + 5, atY + 2);
                        _ink.Shape(colors.Plain, atX - 4, atY, topX, topY, atX + 3, atY);
                        _ink.Shape(colors.Bright, atX - 3, atY, topX, topY, atX - 1, atY);
                    }
                    break;
                case "web":
                    for (var i = 0; i < 9; i++)
                    {
                        var away = radius * Math.Min(1, part * 4);
                        _ink.Line(2, 0xffffff, x, y, x + Math.Cos(i * .698 + seed) * away, y + Math.Sin(i * .698 + seed) * away * .85);
                    }
                    _ink.Alpha = 1;
                    Scatter(8, 16, 0xffffff, 0xcfc6b4);
                    break;
                default:
                    Dots(colors.Bright, radius * (.5 + part * .7), 5);
                    Dots(colors.Plain, radius * (.3 + part * .7), 4);
                    break;
            }
            _ink.Alpha = 1;
        }

        // ---------------------------------------------------------------- lines

        /// <summary>Arrowheads run along the line towards where the blow will go.</summary>
        private void Announce(WarningLine line)
        {
            var colors = Theme.Of(line.What);
            var full = Math.Max(0, Math.Min(1, 1 - line.TimeLeft / line.Lasts));
            var (length, width) = (line.Length, line.Width);
            var late = line.TimeLeft < .13;
            _ink.Lay(line.X, line.Y, line.Angle);
            if (width < 16)
            {
                _ink.Alpha = .35 + .5 * full;
                for (var at = 8 + _time * 40 % 12; at < length; at += 12) _ink.Box(at, -1, 7, 2, late ? 0xffffff : 0xff6b4a);
                _ink.Box(length - 2, -width / 2, 3, width, late ? 0xffffff : 0xff6b4a);
                _ink.Alpha = .16;
                _ink.Box(0, -width / 2, length, width, 0xff6b4a);
                _ink.Lay();
                _ink.Alpha = 1;
                return;
            }
            var soft = width > 60 ? .7 : line.What == "shield" || line.What == "ledger" ? .5 : 1;
            _ink.Alpha = (.13 + .12 * full) * soft;
            _ink.Box(0, -width / 2, length, width, colors.Plain);
            _ink.Alpha = .3 * soft;
            _ink.Box(0, -width / 2, length * full, width, colors.Plain);
            _ink.Alpha = late ? 1 : .55 + .35 * full;
            for (var at = 0; at < length; at += 9)
            {
                _ink.Box(at, -width / 2 - 1, 5, 2, late ? 0xffffff : colors.Plain);
                _ink.Box(at, width / 2 - 1, 5, 2, late ? 0xffffff : colors.Plain);
            }
            var high = width * .26;
            var apart = Math.Max(26, width * .7);
            _ink.Alpha = .55;
            for (var at = _time * (60 + 90 * full) % apart; at < length - 4; at += apart) _ink.Line(3, colors.Bright, at - high * .7, -high, at, 0, at - high * .7, high);
            _ink.Alpha = 1;
            if (line.What == "shield") Shield(12 - 8 * full + Math.Sin(_time * 50) * full * 1.5, width * .9, 1);
            else if (line.What == "arrow" || line.What == "spear") _ink.Box(4 - 6 * full, -1, 16, 3, colors.Bright);
            else if (line.Damage > 0 && width <= 60)
            {
                var size = (3 + width * .22 * full) * (1 + .15 * Math.Sin(_time * 40));
                _ink.Disc(6, 0, size + 3, colors.Plain);
                _ink.Disc(6, 0, size, colors.Bright);
            }
            _ink.Lay();
        }

        private void Shield(double at, double high, double alpha)
        {
            var wide = high * .5;
            _ink.Alpha = alpha;
            _ink.Shape(0x14161e, at - wide * .5 - 2, -high / 2 - 2, at + wide * .4, -high / 2 - 2, at + wide * .75 + 2, 0, at + wide * .4, high / 2 + 2, at - wide * .5 - 2, high / 2 + 2);
            _ink.Shape(0x5d6379, at - wide * .5, -high / 2, at + wide * .35, -high / 2, at + wide * .75, 0, at + wide * .35, high / 2, at - wide * .5, high / 2);
            _ink.Shape(0xa3a9bf, at + wide * .05, -high / 2, at + wide * .35, -high / 2, at + wide * .75, 0, at + wide * .35, high / 2, at + wide * .05, high / 2, at + wide * .42, 0);
            _ink.Box(at - wide * .3, -3, wide * .4, 6, 0xffcf4a);
            _ink.Box(at - wide * .4, -high * .36, 3, 3, 0xe8edff);
            _ink.Box(at - wide * .4, high * .36 - 3, 3, 3, 0xe8edff);
            _ink.Alpha = 1;
        }

        private void Strike(Struck blow, double part)
        {
            var colors = Theme.Of(blow.What);
            var (length, width) = (blow.Length, blow.Width);
            _ink.Lay(blow.X, blow.Y, blow.Angle);
            switch (blow.What)
            {
                case "shield":
                    var at = length * Math.Min(1, part * 1.25);
                    for (var i = 4; i > 0; i--) Shield(Math.Max(0, at - i * 17), width * .92, .16 * (5 - i) * (1 - part));
                    Shield(at, width * .95, Math.Min(1, (1 - part) * 3));
                    break;
                case "arrow":
                case "spear":
                    Arrow(length * Math.Min(1, part * 2.2), width < 12 ? 1 : 1.7, width < 12 ? 0xb3303f : 0xffcf4a, colors.Plain, part);
                    break;
                case "pike": Pike(length, width, part); break;
                case "page" when width > 60: FoldOver(length, width, part, colors.Plain, 0xd8404a); break;
                case "snow":
                case "tide" when width > 60: FoldOver(length, width, part, colors.Plain, 0xffffff); break;
                case "vow": case "claw": case "blade": case "stab": case "page": case "ribbon": case "rage": case "verdict":
                    foreach (var (size, color, alpha) in new[] { (1.1, colors.Deep, .7), (.7, colors.Plain, .9), (.26, 0xffffff, 1) })
                    {
                        var high = width * .5 * size * (1 - part);
                        _ink.Alpha = alpha;
                        _ink.Shape(color, 0, 0, length * .35, -high, length, 0, length * .65, high);
                    }
                    break;
                case "gale":
                    _ink.Alpha = 1 - part;
                    for (var i = 0; i < 9; i++)
                    {
                        var (u, v) = ((Ink.Chance(i, 1) * .5 + part * 1.1) * length, (Ink.Chance(i, 4) - .5) * width * .8);
                        if (u > length) continue;
                        _ink.Line(2, i % 2 != 0 ? colors.Plain : colors.Bright, u - 34, v, u, v);
                        _ink.Arc(u, v - 5, 5, 5, 2, i % 2 != 0 ? colors.Plain : colors.Bright, -2.2, 1.57);
                    }
                    break;
                case "bell":
                    _ink.Alpha = (1 - part) * .9;
                    for (var i = 0; i < 4; i++)
                        if (length * (part * 1.1 + i * .2) <= length)
                            _ink.Arc(length * (part * 1.1 + i * .2) - width * .5, 0, width * .62, width * .62, 5, i % 2 != 0 ? colors.Plain : colors.Bright, -.8, .8);
                    break;
                default:
                    if (colors.Name == "ice") Freeze(length, width, part, colors);
                    else if (colors.Name == "fire") Burn(length, width, part);
                    else Flash(length, width, part, colors);
                    break;
            }
            _ink.Lay();
            _ink.Alpha = 1;
        }

        private void Arrow(double at, double size, int feather, int trail, double part)
        {
            _ink.Alpha = .7 * (1 - part);
            _ink.Box(0, -1.5 * size, at, 3 * size, trail);
            _ink.Box(0, -.5 * size, at, size, 0xffffff);
            _ink.Alpha = Math.Min(1, (1 - part) * 2.5);
            _ink.Shape(0x14110e, at - 24 * size, -3 * size, at - 8 * size, -3 * size, at - 8 * size, -5 * size, at + 8 * size, 0, at - 8 * size, 5 * size, at - 8 * size, 3 * size, at - 24 * size, 3 * size);
            _ink.Box(at - 23 * size, -size, 17 * size, 2 * size, 0x8a6440);
            _ink.Shape(0xdbe4ea, at - 7 * size, -3.5 * size, at + 6 * size, 0, at - 7 * size, 3.5 * size);
            _ink.Shape(feather, at - 24 * size, -3.5 * size, at - 18 * size, -size, at - 18 * size, size, at - 24 * size, 3.5 * size);
        }

        private void Pike(double length, double width, double part)
        {
            var at = length * (part < .3 ? part / .3 : 1 - (part - .3) * .5);
            var half = width * .16;
            _ink.Alpha = Math.Min(1, (1 - part) * 3);
            _ink.Box(0, -half - 1, at - 14, half * 2 + 2, 0x14110e);
            _ink.Box(0, -half, at - 14, half * 2, 0x8a5f38);
            _ink.Box(0, -half, at - 14, half * .7, 0xb98a55);
            _ink.Shape(0x14161e, at - 20, -width * .46, at + 4, 0, at - 20, width * .46);
            _ink.Shape(0xc9d2d8, at - 18, -width * .36, at, 0, at - 18, width * .36);
            _ink.Shape(0x7f8a94, at - 18, 0, at, 0, at - 18, width * .36);
        }

        private void FoldOver(double length, double width, double part, int color, int edge)
        {
            _ink.Alpha = .75 * (1 - part);
            _ink.Box(0, -width / 2, length, width * (1 - part * .3), color);
            _ink.Alpha = 1 - part;
            for (var i = 0; i * 26 < length; i++) _ink.Line(5, edge, i * 26, i % 2 != 0 ? -8 : 8, (i + 1) * 26, i % 2 != 0 ? 8 : -8);
        }

        private void Freeze(double length, double width, double part, in Theme colors)
        {
            for (var i = 0; i < 22; i++)
            {
                var at = length * (Ink.Chance(i, 1) * .7 + part * 1.1);
                if (at > length) continue;
                var aside = (Ink.Chance(i, 5) - .5) * width * (.4 + .6 * at / length);
                var size = 3 + Ink.Chance(i, 9) * 6;
                _ink.Alpha = (1 - part) * .9;
                _ink.Shape(i % 3 != 0 ? colors.Plain : colors.Bright, at - size * 1.6, aside, at, aside - size * .5, at + size * 1.6, aside, at, aside + size * .5);
            }
            _ink.Alpha = .3 * (1 - part);
            _ink.Box(0, -width / 2, length, width, 0xe8fbff);
        }

        private void Burn(double length, double width, double part)
        {
            _ink.Alpha = 1 - part * .8;
            var size = width * .5 * (1 - part * .6);
            var fire = Theme.Of(FallKind.Ember).Colors;
            for (var i = 0; 8 + i * 15 < length; i++)   // each tongue points along the line
            {
                var (at, aside) = (8 + i * 15, Math.Sin((8 + i * 15) * .05 + part * 9) * 5);
                foreach (var (color, s) in new[] { (fire.Deep, 1), (fire.Plain, .74), (fire.Bright, .42) })
                    _ink.Shape(color, at, aside - size * .75 * s, at + size * .85 * s, aside - size * .5 * s, at + size * 1.7 * s, aside, at + size * .8 * s, aside + size * .5 * s, at, aside + size * .75 * s);
            }
        }

        private void Flash(double length, double width, double part, in Theme colors)
        {
            var wide = width * (1 - part);
            foreach (var (size, color, alpha) in new[] { (1, colors.Deep, .6), (.72, colors.Plain, .8), (.36, colors.Bright, 1) })
            {
                _ink.Alpha = alpha;
                _ink.Box(0, -wide * size / 2, length, wide * size, color);
            }
            _ink.Alpha = 1;
            for (var i = 0; i < 10; i++) _ink.Box(Ink.Chance(i, length) * length, (Ink.Chance(i, 3) - .5) * (width + part * 30), 4, 2, colors.Bright);
        }

        // ---------------------------------------------------------------- what flies at the hero

        private void Fly(Shot shot)
        {
            var (x, y) = (shot.X, shot.Y);
            var way = Math.Atan2(shot.SpeedY, shot.SpeedX);
            var (cos, sin) = (Math.Cos(way), Math.Sin(way));
            var colors = Theme.Of(shot.Look);
            if (shot.Look == ShotLook.Plain)   // the same dark bed and red rim for everything the crowd throws
            {
                _ink.Disc(x, y, 8, 0x14060a);
                _ink.Disc(x, y, 6.8, 0xff5a3c);
                _ink.Disc(x, y, 5.4, 0x2a0a0e);
            }
            for (var i = 2; i > 0; i--)
            {
                _ink.Alpha = .5 - i * .15;
                _ink.Dot(x - cos * i * 6 - 2, y - sin * i * 6 - 2, 5 - i, 5 - i, colors.Plain);
            }
            _ink.Alpha = 1;
            switch (shot.Look)
            {
                case ShotLook.Coin:
                    var wide = Math.Abs(Math.Cos(_time * 10 + x * .05)) * 4 + 1.5;
                    _ink.Ellipse(x, y, wide + 2, 7, 0x3a2412);
                    _ink.Ellipse(x, y, wide, 5.2, 0xffc93a);
                    _ink.Dot(x - 1, y - 3, 1.5, 5, 0xfff0a8);
                    break;
                case ShotLook.Petal:
                    _ink.Lay(x, y, _time * 5 + x * .05);
                    _ink.Shape(0x5a1c38, -7, 0, 0, -5.5, 7, 0, 0, 5.5);
                    _ink.Shape(0xffb8d0, -5, 0, 0, -3.6, 5, 0, 0, 3.6);
                    _ink.Box(-2, -1, 3, 2, 0xfff0f6);
                    break;
                case ShotLook.Hatchet:
                    _ink.Lay(x, y, _time * 16);
                    _ink.Box(-9, -2, 18, 4, 0x2a1810);
                    _ink.Box(-8, -1, 16, 2, 0x8a5f38);
                    _ink.Shape(0x1a1014, 3, -9, 11, -7, 11, 5, 3, 3);
                    _ink.Shape(0xc9d2d8, 4, -7, 9.5, -5.5, 9.5, 3.5, 4, 2);
                    break;
                case ShotLook.Cotton:
                    _ink.Ellipse(x, y, 8, 7, 0x5a4434);
                    _ink.Ellipse(x - 2, y - 1, 5, 4.5, 0xf4ece0);
                    _ink.Ellipse(x + 3, y + 1, 4, 4, 0xe0d4c4);
                    break;
                case ShotLook.Knife:
                case ShotLook.Sword:
                    var sword = shot.Look == ShotLook.Sword;
                    _ink.Lay(x, y, way, sword ? 1.5 : 1, sword ? 1.5 : 1);
                    _ink.Shape(0x1a1014, -9, -3, 3, -3.5, 12, 0, 3, 3.5, -9, 3);
                    _ink.Shape(sword ? 0xcfdbe4 : 0xe6ecf0, -3, -2, 3, -2.2, 10, 0, 3, 2.2, -3, 2);
                    _ink.Box(-2, -1, 9, 1, 0xffffff);
                    _ink.Box(-8, -1.5, 5, 3, sword ? 0xc98a2a : 0xb3303f);
                    break;
                case ShotLook.Scrap:
                    _ink.Lay(x, y, _time * 7 + x * .03);
                    _ink.Shape(0x2a1614, -8, -5, 8, -1, -3, 8);
                    _ink.Shape(0xfffaf0, -6, -3.6, 6, -.6, -2.4, 5.8);
                    _ink.Shape(0xd8404a, -6, -3.6, 0, -2, -3.6, 2);
                    break;
                case ShotLook.Pin:
                    _ink.Lay(x, y, way);
                    _ink.Box(-9, -2, 18, 4, 0x2a0c1c);
                    _ink.Box(-8, -1, 16, 2, 0xffe0f0);
                    _ink.Box(-9, -2, 4, 4, 0xff6ab8);
                    break;
                case ShotLook.Quill:
                    _ink.Lay(x, y, way);
                    _ink.Box(-9, -2, 15, 5, 0x1c1412);
                    _ink.Box(-8, -1, 13, 2, 0x8a5f38);
                    _ink.Shape(0x1c1412, 3, -5, 11, 0, 3, 5);
                    _ink.Shape(0xffe9d0, 4, -3, 9, 0, 4, 3);
                    _ink.Shape(0xe5484d, -11, -4, -5, -1, -5, 2, -11, 5);
                    break;
                case ShotLook.Grit:
                    _ink.Dot(x - 5, y - 5, 10, 10, 0x0c1716);
                    _ink.Dot(x - 4, y - 4, 8, 8, 0x4f6f74);
                    _ink.Dot(x - 4, y - 4, 5, 4, 0xa8d8cc);
                    _ink.Alpha = .6;
                    _ink.Dot(x - cos * 9 - 1, y - sin * 9 - 1, 3, 3, 0x7fe6d6);
                    break;
                case ShotLook.Sound:
                    _ink.Ring(x, y, 4.5, 5, 0x1a0e08);
                    _ink.Ring(x, y, 4.5, 3, 0xd89a4a);
                    _ink.Dot(x - 3, y - 5, 3, 2, 0xffe9b0);
                    break;
                case ShotLook.Cold:
                case ShotLook.Violet:
                    _ink.Shape(0x0c1716, x + cos * 8, y + sin * 8, x - sin * 4, y + cos * 4, x - cos * 7, y - sin * 7, x + sin * 4, y - cos * 4);
                    _ink.Shape(colors.Plain, x + cos * 6, y + sin * 6, x - sin * 3, y + cos * 3, x - cos * 5, y - sin * 5, x + sin * 3, y - cos * 3);
                    _ink.Dot(x - 1, y - 1, 2, 2, 0xffffff);
                    break;
                case ShotLook.Night:
                    _ink.Disc(x, y, 6, 0x120a24);
                    _ink.Disc(x, y, 5, colors.Plain);
                    _ink.Disc(x - 1, y - 1, 2.6, colors.Bright);
                    break;
                default:
                    _ink.Dot(x - 4, y - 4, 9, 9, 0x1a0a0c);
                    _ink.Dot(x - 3, y - 3, 7, 7, colors.Deep);
                    _ink.Dot(x - 3, y - 3, 5, 5, colors.Plain);
                    _ink.Dot(x - 1, y - 1, 3, 3, colors.Bright);
                    break;
            }
            _ink.Lay();
            _ink.Alpha = 1;
        }
    }
}
