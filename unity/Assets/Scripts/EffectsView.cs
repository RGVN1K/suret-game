using System;
using System.Collections.Generic;
using System.Linq;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// Everything that shows for a moment: swings, numbers, blasts, bolts. What stays longer is in <see cref="GroundView"/>,
    /// and a skill that has a picture of its own is in <see cref="SkillView"/>.
    /// </summary>
    public sealed class EffectsView : MonoBehaviour
    {
        /// <summary>Something that is drawn for a moment. "Part" goes from 0 to 1 until it is over.</summary>
        private sealed class Flash
        {
            public Action<double> Draw;
            public float At, Lasts;
        }

        private sealed class Number
        {
            public TextMesh Text;
            public Vector3 Start;
            public float At;
        }

        /// <summary>A boss does not simply fall over: he bursts again and again.</summary>
        private sealed class LastShow
        {
            public double X, Y, Wide;
            public float At;
            public int Bursts, Color;
        }

        private const float NumberShows = .55f, LastShowTakes = 1.3f, StopsAtMostEvery = .16f;

        private static readonly HashSet<string> Heavy = new HashSet<string>
        {
            "nodachi", "shadowscythe", "sunhammer", "mace", "censer", "antlerclub", "hammer", "greataxe", "maul", "bomb", "flail", "bonemaul",
        };

        private readonly List<Flash> _flashes = new List<Flash>();
        private readonly List<LastShow> _lastShows = new List<LastShow>();
        private readonly List<Number> _numbers = new List<Number>();
        private readonly Stack<TextMesh> _spareNumbers = new Stack<TextMesh>();
        private Ink _ink;
        private Sparks _sparks;
        private LookBook _book;
        private Font _font;
        private float _shake, _stops, _stoppedAt = -9, _dustAt;
        private double _steppedX, _steppedY;
        private bool _isHeavy;
        private int _step, _way = 1;
        private string _stepLook;

        public float Shake => _shake;

        /// <summary>After a hard blow everything stands still for a blink. That is what makes it feel hard.</summary>
        public bool StandsStill(float seconds)
        {
            if (_stops <= 0) return false;
            _stops -= seconds;
            return true;
        }

        public void Show(Loadout loadout, LookBook book)
        {
            _book = book;
            _stepLook = loadout.Hero.Step.Look;
            _step = Convert.ToInt32(loadout.Hero.Step.Color.TrimStart('#'), 16);
            _isHeavy = Heavy.Contains(loadout.WeaponId);
            _font = Resources.Load<Font>("Art/Jersey20");
            _ink = new Ink(transform, "Flashes", Stage.Effects);
            _sparks = gameObject.AddComponent<Sparks>();
        }

        // ---------------------------------------------------------------- what happened

        /// <param name="isShown">A skill has its own picture of this. Then only the ground shakes.</param>
        public void Tell(Happening what, Fight fight, float time, bool isShown)
        {
            Feel(what, fight, time);
            if (isShown) return;
            var (x, y) = (what.X, what.Y);
            switch (what.Kind)
            {
                case HappeningKind.Swing: Swing(what, fight, time); break;
                case HappeningKind.FoeHit:
                    Write(what, time);
                    if (what.ByHand && !what.Held) Hit(x, y, what.Critical ? 13 : 7, what.Critical, time);
                    break;
                case HappeningKind.Blocked: Ring(x, y, 16, 30, 2, 0xd8f6ff, .35f, time); break;
                case HappeningKind.WatchFull:
                case HappeningKind.SinFull when fight.Climb.Loadout.HeroId != "barbarian":
                    Add(.45f, time, part =>
                    {
                        var reach = 30 * (1 - part) + 6;
                        _ink.Box(x - reach, y - 15, reach * 2, 2, 0xffffff);
                        _ink.Box(x - 1, y - 14 - reach, 2, reach * 2, 0xffffff);
                    });
                    break;
                case HappeningKind.SinFull: Frenzy(x, y, time); break;
                case HappeningKind.WatchLost:
                case HappeningKind.SinLost when fight.Climb.Loadout.HeroId == "samurai": Snap(x, y, time); break;
                case HappeningKind.SinLost:
                case HappeningKind.PleaLost: Torn(x, y, time); break;
                case HappeningKind.SinSpent: Calm(x, y, time); break;
                case HappeningKind.DashStarted when what.Value == 0: Step(x, y + 10, what.Angle, time); break;
                case HappeningKind.ChestGold: Ring(x, y, 8, 36, 2, 0xffd25e, .4f, time); break;
                case HappeningKind.ChestHealing: Ring(x, y, 8, 48, 2, 0x8fd05a, .5f, time); break;
                case HappeningKind.ChestLightning:
                    foreach (var foe in fight.Foes) Bolt(foe.X + 20, -5, foe.X, foe.Y, false, false, time);
                    break;
                case HappeningKind.Blast: Explode(what, time); break;
                case HappeningKind.Bolt: Bolt(x, y, what.ToX, what.ToY, what.Blow == null, what.Blow != null && ElementOf(what.Blow) == "ice", time); break;
                case HappeningKind.LineThrown: Beam(what, time); break;
                case HappeningKind.RockLanded:   // the blow itself is drawn by the warnings
                    if (what.Fall == FallKind.Call) Word(x, y - 72, fight.Climb.Rules.Notes["father"].En, 0xfff0d0, time);
                    if (what.Fall == FallKind.Stamp) Word(x, y, fight.Climb.Rules.Notes["paid"].En, 0xd8404a, time);
                    break;
                case HappeningKind.KeeperBeaten: Ring(x, y, 12, 88, 3, 0xffffff, .5f, time); break;
                case HappeningKind.MirrorHeld: Ring(x, y, 8, 32, 2, 0xc8f0ff, .35f, time); break;
                case HappeningKind.HoleShut:
                case HappeningKind.SealBroken:
                case HappeningKind.KinThawed: Ring(x, y, 8, 44, 2, 0xffd25e, .45f, time); break;
                case HappeningKind.Vanishes: Shade(x, y, time); break;
                case HappeningKind.PartLost: Torn(x, y, time); break;
                case HappeningKind.Disarmed:
                case HappeningKind.Hushed:
                case HappeningKind.Awed: Ring(x, y, 48, 12, 2, 0xff5a4a, .5f, time); break;
                case HappeningKind.Frozen: Ring(x, y, 12, 48, 2, 0x9fe0ff, .5f, time); break;
                case HappeningKind.Executed:
                case HappeningKind.HealedFoes: Ring(x, y, 22, Math.Max(46, what.Value), 2, 0x8fd05a, .5f, time); break;
                case HappeningKind.LightTaken:
                case HappeningKind.SoulSaved:
                case HappeningKind.LampLit: Ring(x, y, 12, 64, 2, 0xffd25e, .5f, time); break;
                case HappeningKind.LampOut: Torn(x, y, time); break;
                case HappeningKind.Tossed: Toss(what, time); break;
                case HappeningKind.BossEnraged: Frenzy(x, y, time); break;
                case HappeningKind.WeakSpotOpen: Ring(x, y - 14, 80, 20, 3, 0xffe58a, .4f, time); break;
                case HappeningKind.WallHit: Ring(x, y, 12, what.Value, 3, 0xd9c7a4, .3f, time); break;
                case HappeningKind.BellRang:
                    Ring(x, y, 20, 110, 5, 0xffe9b0, .5f, time);
                    Ring(x, y, 6, 96, 5, 0xd89a4a, .5f, time);
                    break;
                case HappeningKind.Fed:
                    Add(.5f, time, part =>
                    {
                        _ink.Alpha = 1 - part;
                        for (var i = 0; i < 8; i++) _ink.Dot(x + Math.Cos(i * .8) * (8 + part * 18) - 2, y - 8 + Math.Sin(i * .8) * (6 + part * 14) - part * 8, 4, 4, i % 2 > 0 ? 0xc33a4a : 0xb9c0a6);
                    });
                    break;
                case HappeningKind.CameBack: Ring(x, y, 8, 90, 3, 0xa8e6ff, .7f, time); break;
                case HappeningKind.Dodged: Word(x, y - 26, "dodged", 0xa8e6ff, time); break;
                case HappeningKind.Joined: Union(x, y, time); break;
                case HappeningKind.PreyChosen: CloseIn(what.Foe, 0xff6a8a, time); break;
                case HappeningKind.Judged: CloseIn(what.Foe, 0xffe27a, time); break;
                case HappeningKind.Verdict:
                case HappeningKind.PleaHeard: Verdict(x, y, time); break;
                case HappeningKind.PleaCame:
                    Add(.5f, time, part =>
                    {
                        _ink.Alpha = 1 - part;
                        _ink.Dot(x - 3 * (1 - part), y - 120 * part - 10, Math.Max(1, 6 * (1 - part)), 120 * part + 10, 0xcfeef5);
                    });
                    break;
                case HappeningKind.Bloomed: Bloom(x, y, what.Value, time); break;
                case HappeningKind.Cut: LightSlash(what, time); break;
                case HappeningKind.StoneLit: Ring(x, y, 8, 70, 2, 0x96e6f0, .5f, time); break;
                case HappeningKind.GoalDone: Ring(x, y, 8, 60, 2, 0xffd25e, .6f, time); break;
            }
        }

        /// <summary>What goes through the whole picture: it shakes, it stands still for a blink, and sparks fly.</summary>
        private void Feel(Happening what, Fight fight, float time)
        {
            var (x, y) = (what.X, what.Y);
            switch (what.Kind)
            {
                case HappeningKind.Blocked: ShakeFor(.1f); break;
                case HappeningKind.HeroHurt: ShakeFor(.18f); break;
                case HappeningKind.HeroDied: ShakeFor(.5f); break;
                case HappeningKind.ChestLightning: ShakeFor(.3f); break;
                case HappeningKind.RockLanded: ShakeFor(.2f); break;
                case HappeningKind.KeeperBeaten:
                case HappeningKind.Flooded: ShakeFor(.35f); break;
                case HappeningKind.BossCalled:
                case HappeningKind.BossEnraged:
                case HappeningKind.OathBroken:
                case HappeningKind.CameBack: ShakeFor(.4f); break;
                case HappeningKind.WallHit:
                    ShakeFor(.35f);
                    _sparks.Burst(14, x, y, 0, 7, 110, 3, 0xb09a80, 0x6d5d50);
                    break;
                case HappeningKind.BellRang: ShakeFor(.1f); break;
                case HappeningKind.Joined: ShakeFor(.3f); break;
                case HappeningKind.SinFull when fight.Climb.Loadout.HeroId == "barbarian": ShakeFor(.2f); break;
                case HappeningKind.Howl: ShakeFor(.2f); break;
                case HappeningKind.LineThrown when what.Plan != "beam": ShakeFor(.12f); break;
                case HappeningKind.FoeHit when what.Held: _sparks.Burst(4, x, y, what.Angle + Math.PI, 1.4, 110, 1, 0xe8eef2); break;
                case HappeningKind.FoeHit when what.ByHand:
                    _sparks.Burst(what.Critical ? 9 : _isHeavy ? 6 : 3, x, y, what.Angle, 1.1, _isHeavy ? 170 : 120, what.Critical ? 3 : 2, 0xf6ead0, 0xffb04a);
                    if (what.Critical) StopFor(.05f, time);
                    else if (_isHeavy) StopFor(.035f, time);
                    break;
                case HappeningKind.FoeDied:
                    var blood = _book.BloodOf(what.Foe.Kind);
                    var big = what.Foe.IsBoss || what.Foe.Champion;
                    _sparks.Burst(big ? 40 : 9, x, y, 0, 7, big ? 190 : 95, big ? 4 : 3, blood, 0x120d0d);
                    _sparks.Stain(big ? 26 : 7, x, y, what.Foe.Radius, blood);
                    Pop(x, y, what.Foe.Radius, time);
                    if (big) StopFor(.12f, time);
                    if (big) ShakeFor(.35f);
                    if (what.Foe.IsBoss) _lastShows.Add(new LastShow { X = x, Y = y, Wide = what.Foe.Radius, At = time, Color = blood });
                    break;
                case HappeningKind.Blast:
                    var element = ElementOf(what.Blow ?? "");
                    _sparks.Burst(Math.Min(18, (int)(what.Value / 4)), x, y, 0, 7, what.Value * 2.4, 2, SparksOf(element));
                    if (what.Value > 70) StopFor(.07f, time);
                    if (element == "bomb") ShakeFor(.2f);
                    if (element == "fire" || element == "bomb" || element == "ice") _sparks.Stain((int)(what.Value * .4), x, y, what.Value * .4, element == "ice" ? 0xbfe6ff : 0x0d0807);
                    break;
            }
        }

        private void ShakeFor(float seconds) => _shake = Mathf.Max(_shake, seconds);

        private void StopFor(float seconds, float time)
        {
            if (time - _stoppedAt < StopsAtMostEvery) return;
            (_stops, _stoppedAt) = (seconds, time);
        }

        // ---------------------------------------------------------------- colors

        /// <summary>"spell:fire" is as red as "fire".</summary>
        private static string ElementOf(string blow) => blow.Substring(blow.IndexOf(':') + 1);

        private static int ColorOf(string element)
        {
            switch (element)
            {
                case "fire": return 0xff8a3d;
                case "ice": return 0xa8e6ff;
                case "thunder": return 0xffd23f;
                case "poison": return 0x9bd34a;
                case "bleed": return 0xe5484d;
                case "water": return 0x4aa3e0;
                case "earth": return 0xb58a5a;
                case "dark": return 0xa07ad6;
                case "light": return 0xffe58a;
                default: return 0xf6ead0;
            }
        }

        /// <summary>The three layers of a cloud of this element, from outside in. Null: such a blow has no cloud, only a ring.</summary>
        private static int[] CloudOf(string element)
        {
            switch (element)
            {
                case "fire": case "bomb": return new[] { 0xa3341a, 0xff9a3c, 0xfff0b8 };
                case "ice": return new[] { 0x2f6fa8, 0x7fd0ff, 0xe8fbff };
                case "light": return new[] { 0x8a6a1c, 0xffe58a, 0xfffbe6 };
                case "dark": return new[] { 0x2f2040, 0x7a52a8, 0xd9b8ff };
                case "poison": return new[] { 0x24502a, 0x5fe07a, 0xe6ffe0 };
                case "water": return new[] { 0x1f4d7a, 0x4aa3e0, 0xe0f4ff };
                default: return null;
            }
        }

        private static bool IsStone(string element) => element == "crush" || element == "earth";

        private static int[] SparksOf(string element) =>
            element == "ice" ? new[] { 0xbfefff, 0x7fd6c8 } : IsStone(element) ? new[] { 0xb09a80, 0x6d5d50 } : element == "fire" || element == "bomb" ? new[] { 0xff9a3c, 0xd9541e, 0xffd25e } : CloudOf(element) ?? new[] { 0xff9a3c, 0xd9541e, 0xffd25e };

        /// <summary>A heavy blow on the ground throws earth up. The warnings draw that, as they do for a falling rock.</summary>
        public static bool ThrowsEarth(in Happening what) => what.Kind == HappeningKind.Blast && what.Value > 16 && IsStone(ElementOf(what.Blow ?? ""));

        // ---------------------------------------------------------------- the drawings

        private void Add(float lasts, float time, Action<double> draw) => _flashes.Add(new Flash { Draw = draw, At = time, Lasts = lasts });

        private void Ring(double x, double y, double from, double to, double width, int color, float lasts, float time) => Add(lasts, time, part =>
        {
            _ink.Alpha = Math.Min(1, (1 - part) * 2);
            _ink.Ring(x, y, Math.Max(1, from + (to - from) * part), width * (1 - part * .5), color);
        });

        private void Hit(double x, double y, double size, bool critical, float time) => Add(.11f, time, part =>
        {
            size = (critical ? 13 : 7) * (1 - part);
            _ink.Dot(x - size, y - 1, size * 2, 2, 0xffffff);
            _ink.Dot(x - 1, y - size, 2, size * 2, 0xffffff);
            _ink.Dot(x - size * .45, y - size * .45, size * .9, size * .9, critical ? 0xffd25e : 0xf6ead0);
        });

        /// <summary>A sword leaves a crescent, a spear a needle. The color is the element of the weapon.</summary>
        private void Swing(Happening what, Fight fight, float time)
        {
            var loadout = fight.Climb.Loadout;
            var color = loadout.Elements.Count > 0 ? ColorOf(loadout.Elements.Keys.First()) : fight.Hero.WildFor > 0 ? 0xff5a3c : 0xcfe0ea;
            var (x, y, angle, reach, half) = (what.X, what.Y, what.Angle, what.Value, what.HalfArc);
            var way = _way = -_way;
            Add(.16f, time, part =>
            {
                var fades = Math.Min(1, (1 - part) * 2);
                if (half < .32)
                {
                    double cos = Math.Cos(angle), sin = Math.Sin(angle), length = reach * (.55 + .45 * Math.Min(1, part * 2));
                    for (var layer = 0; layer < 2; layer++)
                    {
                        var wide = (5 * fades + 1) * (layer == 0 ? 1.7 : .8);
                        _ink.Alpha = fades * (layer == 0 ? .7 : 1);
                        _ink.Shape(layer == 0 ? color : 0xffffff, x + cos * 10, y + sin * 10, x + cos * length * .72 - sin * wide, y + sin * length * .72 + cos * wide,
                            x + cos * length, y + sin * length, x + cos * length * .72 + sin * wide, y + sin * length * .72 - cos * wide);
                    }
                    return;
                }
                const int pieces = 14;
                var open = Math.Min(1, .35 + part * 1.4);
                for (var layer = 0; layer < 3; layer++)
                {
                    _ink.Alpha = fades * (layer == 0 ? .55 : layer == 1 ? .9 : 1);
                    _ink.Crescent(x, y, reach, layer == 0 ? .36 : layer == 1 ? .22 : .1, 1.6, angle - way * half, angle + way * (-half + 2 * half * open), pieces, layer == 2 ? 0xffffff : color);
                }
            });
        }

        private void Explode(Happening what, float time)
        {
            var element = ElementOf(what.Blow ?? "");
            var (x, y, reach, cloud, cold) = (what.X, what.Y, what.Value, CloudOf(element), element == "ice");
            var ring = cold ? 0x9fe3ff : IsStone(element) ? 0xd9c7a4 : cloud == null || element == "fire" || element == "bomb" ? 0xff8a3d : cloud[1];
            Add(.28f, time, part =>
            {
                var corners = cold ? 12 : 16;
                for (var layer = 0; cloud != null && layer < 3; layer++)
                {
                    var size = reach * (layer == 0 ? 1 : layer == 1 ? cold ? .7 : .75 : cold ? .35 : .4);
                    var shape = new double[corners * 2];
                    for (var i = 0; i < corners; i++)
                    {
                        double angle = i * Math.PI * 2 / corners, away = size * (cold ? i % 2 > 0 ? .62 : 1.05 : .86 + .16 * Math.Sin(i * 2.6 + x));
                        (shape[i * 2], shape[i * 2 + 1]) = (x + Math.Cos(angle) * away, y + Math.Sin(angle) * away);
                    }
                    _ink.Alpha = (1 - part) * .65;
                    _ink.Shape(cloud[layer], shape);
                }
                _ink.Alpha = 1;
                _ink.Ring(x, y, Math.Max(1, reach * (.55 + .45 * part)), 3, ring);
            });
        }

        /// <summary>A jagged line, so it looks alive.</summary>
        private void Bolt(double x, double y, double toX, double toY, bool metal, bool cold, float time)
        {
            var bends = (int)Math.Abs(toX * 7 + toY * 3) % 13 - 6;
            Add(.16f, time, part =>
            {
                double overX = (x + toX) / 2 + bends, overY = (y + toY) / 2 - bends;
                _ink.Line(metal ? 3 : 4, metal ? 0x4f5a64 : cold ? 0x46699a : 0x6a5fb0, x, y, overX, overY, toX, toY);
                _ink.Line(metal ? 1 : 1.5, metal ? 0xd9d0bd : 0xeef6ff, x, y, overX, overY, toX, toY);
            });
        }

        private void Beam(Happening what, float time)
        {
            var (x, y, half, cold) = (what.X, what.Y, what.HalfArc, ElementOf(what.Blow ?? "") == "ice");
            double toX = x + Math.Cos(what.Angle) * what.Value, toY = y + Math.Sin(what.Angle) * what.Value;
            Add(.2f, time, part =>
            {
                _ink.Alpha = .45;
                _ink.Line(half * 2 * (1 - part), cold ? 0x78c8e6 : 0xffbe5a, x, y, toX, toY);
                _ink.Alpha = 1;
                _ink.Line(half * .6, 0xfff3d0, x, y, toX, toY);
            });
        }

        /// <summary>The one cut of a full sheath.</summary>
        private void LightSlash(Happening what, float time)
        {
            if (what.HalfArc <= .55) return;
            var (x, y, full, reach) = (what.X, what.Y, what.HalfArc, what.Value + 34);
            double cos = Math.Cos(what.Angle), sin = Math.Sin(what.Angle);
            Add(.4f, time, part =>
            {
                for (var layer = 0; layer < 3; layer++)
                {
                    var wide = 17 * full * (1 - part) * (layer == 0 ? 1 : layer == 1 ? .6 : .28);
                    _ink.Shape(layer == 0 ? 0x2f6f8f : layer == 1 ? 0x8fe0ff : 0xffffff, x - cos * 12, y - sin * 12, x + cos * reach * .6 - sin * wide, y + sin * reach * .6 + cos * wide,
                        x + cos * reach, y + sin * reach, x + cos * reach * .6 + sin * wide, y + sin * reach * .6 - cos * wide);
                }
            });
        }

        /// <summary>What a step aside leaves behind: smoke, embers, lines of wind or dust.</summary>
        private void Step(double x, double y, double angle, float time)
        {
            double cos = Math.Cos(angle), sin = Math.Sin(angle);
            Add(.36f, time, part =>
            {
                _ink.Alpha = (1 - part) * .9;
                switch (_stepLook)
                {
                    case "smoke":
                    case "sink":
                        var sinks = _stepLook == "sink";
                        for (var i = 0; i < 11; i++)
                        {
                            double turn = i * 2.4, away = (5 + part * 20) * (.4 + Strokes.Spread(i) % .7);
                            _ink.Ellipse(x + Math.Cos(turn) * away, y - (sinks ? 2 : 12) + Math.Sin(turn) * away * (sinks ? .35 : .8) - part * 6, 6 - part * 4 + i % 3, 5 - part * 3 + i % 2, i % 4 > 0 ? 0x2a2036 : _step);
                        }
                        break;
                    case "blink":
                    case "float":
                        for (var i = 0; i < 14; i++)
                        {
                            double turn = i * 2.4, away = (3 + part * 26) * (.35 + i * .31 % .8);
                            _ink.Dot(x + Math.Cos(turn) * away + cos * part * 16, y - 16 + Math.Sin(turn) * away * .8 - part * 14, i % 3 > 0 ? 2 : 4, i % 3 > 0 ? 2 : 4, i % 2 > 0 ? _step : 0xfff3c0);
                        }
                        break;
                    case "slide":
                        for (var i = -2; i < 3; i++)
                            _ink.Line(2 - Math.Abs(i) * .4, i % 2 != 0 ? _step : 0xffffff, x - cos * 4 - sin * i * 5, y - 12 - sin * 4 + cos * i * 6, x + cos * (26 + 44 * part) - sin * i * 5, y - 12 + sin * (26 + 44 * part) + cos * i * 6);
                        break;
                    default:
                        for (var i = 0; i < 10; i++)
                        {
                            double turn = angle + Math.PI + (i - 4.5) * .22, away = 6 + part * (16 + i % 3 * 8);
                            _ink.Ellipse(x + Math.Cos(turn) * away, y + Math.Sin(turn) * away * .6 - part * 8, 4.5 * (1 - part) + 1, 3.5 * (1 - part) + 1, i % 3 > 0 ? 0x8b7f72 : _step);
                        }
                        break;
                }
            });
        }

        private void Shade(double x, double y, float time) => Add(.35f, time, part =>
        {
            _ink.Alpha = (1 - part) * .8;
            for (var i = 0; i < 9; i++) _ink.Dot(x + Math.Cos(i * .7) * part * 24.5 - 4, y + Math.Sin(i * .7) * part * 24.5 - 8, 8, 8, 0x2f2433);
        });

        private void Bloom(double x, double y, double size, float time) => Add(.45f, time, part =>
        {
            _ink.Alpha = 1 - part;
            for (var i = 0; i < 8 + 8 * size; i++)
            {
                var away = 6 + part * (20 + 34 * size);
                _ink.Dot(x + Math.Cos(i * 2.4) * away - 2, y - 6 + Math.Sin(i * 2.4) * away * .85 - part * 8, 4, 3, i % 3 == 0 ? 0xffd25e : i % 3 == 1 ? 0x8fdc5a : 0xff9ac0);
            }
        });

        /// <summary>Steel and magic meet in the hands of the battlemage.</summary>
        private void Union(double x, double y, float time) => Add(.5f, time, part =>
        {
            _ink.Alpha = 1 - part;
            for (var i = 0; i < 24; i++)
            {
                double angle = i * Math.PI / 12 + part * 2.4, away = 16 + part * 100;
                _ink.Dot(x + Math.Cos(angle) * away - 4, y + Math.Sin(angle) * away * .85 - 4, 8, 8, i % 2 > 0 ? 0xff9a3c : 0x7fb4ff);
                _ink.Dot(x + Math.Cos(angle) * away * .7 - 2, y + Math.Sin(angle) * away * .6 - 2, 4, 4, 0xffffff);
            }
        });

        private void Torn(double x, double y, float time) => Add(.45f, time, part =>
        {
            _ink.Alpha = 1 - part;
            for (var i = 0; i < 14; i++)
            {
                double angle = i * .45, away = 10 + part * 34;
                _ink.Dot(x + Math.Cos(angle) * away - 3, y - 10 + Math.Sin(angle) * away * .8 - 3, 7 - part * 4, 7 - part * 4, i % 3 > 0 ? 0x5a1f80 : 0xe5484d);
            }
        });

        /// <summary>A square closes around somebody.</summary>
        private void CloseIn(FoeBody foe, int color, float time) => Add(.35f, time, part =>
        {
            var away = foe.Radius + 10 + (1 - part) * 26;
            double left = foe.X - away, right = foe.X + away, top = foe.Y - away, bottom = foe.Y + away;
            _ink.Line(2, color, left, top, right, top, right, bottom, left, bottom, left, top);
        });

        private void Verdict(double x, double y, float time) => Add(.35f, time, part =>
        {
            var left = 1 - part;
            for (var layer = 0; layer < 3; layer++)
            {
                var wide = (layer == 0 ? 22 : layer == 1 ? 14 : 6) * left;
                var color = layer == 0 ? 0x8a6a1c : layer == 1 ? 0xffe27a : 0xffffff;
                _ink.Alpha = left;
                _ink.Dot(x - wide / 2, 0, Math.Max(1, wide), y + 6, color);
                _ink.Dot(x - wide, y + 2, wide * 2, 5, color);
            }
        });

        private void Frenzy(double x, double y, float time) => Add(.5f, time, part =>
        {
            _ink.Alpha = 1 - part;
            for (var i = 0; i < 16; i++)
            {
                double angle = i * Math.PI / 8 + .2, away = 20 + part * (i % 2 > 0 ? 120 : 80);
                for (var j = 0; j < 4; j++) _ink.Dot(x + Math.Cos(angle) * (away - j * 7) - 3, y + Math.Sin(angle) * (away - j * 7) * .8 - 3, 7 - j, 7 - j, i % 2 > 0 ? 0xff5a3c : 0xffe9a0);
            }
        });

        private void Snap(double x, double y, float time) => Add(.4f, time, part =>
        {
            _ink.Alpha = 1 - part;
            for (var i = 0; i < 10; i++) _ink.Dot(x + Math.Cos(i * .7) * (18 + part * 20), y + 12 + Math.Sin(i * .7) * (8 + part * 8) - Math.Sin(part * 3.1) * 14, 4, 2, 0x8fe0ff);
        });

        private void Calm(double x, double y, float time) => Add(.4f, time, part =>
        {
            _ink.Alpha = .7 * (1 - part);
            for (var i = 0; i < 9; i++) _ink.Dot(x + Math.Cos(i * .7) * (8 + part * 20), y - 10 + Math.Sin(i * .7) * (8 + part * 14) - part * 14, 4, 4, 0xd9d0bd);
        });

        private void Pop(double x, double y, double radius, float time) => Add(.3f, time, part =>
        {
            for (var i = 0; i < 6; i++) _ink.Dot(x + Math.Cos(i * 1.05) * (part * 18 + radius * .5), y + Math.Sin(i * 1.05) * (part * 18 + radius * .5), 2, 2, 0xf6ead0);
        });

        /// <summary>He throws what he holds: a hatchet, or something rotten.</summary>
        private void Toss(Happening what, float time)
        {
            var (x, y, toX, toY, rotten) = (what.X, what.Y, what.ToX, what.ToY, what.Blow == "rot");
            Add(.28f, time, part =>
            {
                double atX = x + (toX - x) * part, atY = y + (toY - y) * part - Math.Sin(part * Math.PI) * (rotten ? 24 : 16);
                if (rotten)
                {
                    _ink.Ellipse(atX, atY, 7, 6, 0x1a1408);
                    _ink.Ellipse(atX - 1, atY - 1, 5, 4, 0x6a7a2a);
                    _ink.Dot(atX - 2, atY - 2, 2, 2, 0xc8d060);
                    return;
                }
                _ink.Lay(atX, atY, part * 14);
                _ink.Box(-8, -2, 16, 4, 0x2a1810);
                _ink.Box(-7, -1, 14, 2, 0xb98a55);
                _ink.Shape(0xc9d2d8, 3, -7, 9, -5, 9, 3, 3, 2);
                _ink.Lay();
            });
        }

        // ---------------------------------------------------------------- every frame

        public void Draw(Fight fight, bool fights, float time, float seconds)
        {
            _shake = Mathf.Max(0, _shake - seconds);
            if (fights) Dust(fight, time);
            foreach (var show in _lastShows) Burst(show, time);
            _lastShows.RemoveAll(show => time - show.At >= LastShowTakes);
            _ink.Begin();
            _flashes.RemoveAll(flash => time - flash.At >= flash.Lasts);
            foreach (var flash in _flashes)
            {
                _ink.Alpha = 1;
                flash.Draw((time - flash.At) / flash.Lasts);
            }
            _ink.End();
            _sparks.Draw(seconds);
            DrawNumbers(time);
        }

        private void Burst(LastShow show, float time)
        {
            if (time - show.At <= show.Bursts * .13f) return;
            show.Bursts++;
            double x = show.X + (UnityEngine.Random.value - .5) * show.Wide * 3, y = show.Y - 10 + (UnityEngine.Random.value - .5) * show.Wide * 2.4;
            Explode(new Happening { X = x, Y = y, Value = 16 + show.Bursts * 3, Blow = "light" }, time);
            _sparks.Burst(12, x, y, 0, 7, 130, 3, show.Color, 0xfff3c0, 0xff9a3c);
            ShakeFor(.14f);
        }

        /// <summary>Dust under his feet, and what a boss draws in before he strikes.</summary>
        private void Dust(Fight fight, float time)
        {
            var hero = fight.Hero;
            if (hero.Walking && !hero.Dead && hero.Dash == null && time > _dustAt)
            {
                _dustAt = time + .21f;
                _sparks.Burst(2, hero.X - (hero.X > _steppedX ? 4 : -4), hero.Y + 15, Math.Atan2(_steppedY - hero.Y, _steppedX - hero.X), 1.2, 34, 2, 0x9c8a76, 0x7a6a5a);
                (_steppedX, _steppedY) = (hero.X, hero.Y);
            }
            var boss = fight.Boss;
            if (boss != null && boss.Alive && !boss.IsUnder && boss.Pose == BossPose.Warn && UnityEngine.Random.value < Time.deltaTime * 34) _sparks.DrawIn(boss.X, boss.Y - 18, 46 + UnityEngine.Random.value * 24, _book.BloodOf(boss.Kind));
        }

        private void Write(Happening what, float time)
        {
            var text = _spareNumbers.Count > 0 ? _spareNumbers.Pop() : NewNumber();
            text.gameObject.SetActive(true);
            text.text = Mathf.Max(1, Mathf.RoundToInt((float)what.Value)).ToString();
            text.color = Brush.Hex(what.Critical ? 0xffd25e : what.Held ? 0x8b9aa5 : what.Blow != null && what.Blow.StartsWith("spell:") ? ColorOf(ElementOf(what.Blow)) : 0xf6ead0);
            text.characterSize = what.Critical ? 3.4f : 2.6f;
            var start = Stage.At(what.X, what.Y - what.Foe.Radius - 8);
            _numbers.Add(new Number { Text = text, Start = start, At = time });
        }

        private void Word(double x, double y, string word, int color, float time)
        {
            var text = _spareNumbers.Count > 0 ? _spareNumbers.Pop() : NewNumber();
            text.gameObject.SetActive(true);
            text.text = word;
            text.color = Brush.Hex(color);
            text.characterSize = 2.6f;
            _numbers.Add(new Number { Text = text, Start = Stage.At(x, y), At = time });
        }

        private TextMesh NewNumber()
        {
            var holder = new GameObject("Number");
            holder.transform.SetParent(transform, false);
            var text = holder.AddComponent<TextMesh>();
            text.font = _font;
            text.fontSize = 48;
            text.characterSize = 2.6f;
            text.anchor = TextAnchor.MiddleCenter;
            var renderer = holder.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _font.material;
            renderer.sortingOrder = Stage.Numbers;
            return text;
        }

        private void DrawNumbers(float time)
        {
            for (var i = _numbers.Count - 1; i >= 0; i--)
            {
                var number = _numbers[i];
                var done = (time - number.At) / NumberShows;
                if (done >= 1)
                {
                    number.Text.gameObject.SetActive(false);
                    _spareNumbers.Push(number.Text);
                    _numbers.RemoveAt(i);
                    continue;
                }
                number.Text.transform.localPosition = number.Start + Vector3.up * (14 * (1 - (1 - done) * (1 - done)));
                var color = number.Text.color;
                color.a = Mathf.Clamp01((1 - done) * 3);
                number.Text.color = color;
            }
        }
    }
}
