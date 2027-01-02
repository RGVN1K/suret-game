using System;
using System.Collections.Generic;
using Suret.Core;
using UnityEngine;
using static Suret.Game.Strokes;

namespace Suret.Game
{
    /// <summary>
    /// The big drawings of the skills: what bursts when one is used, what stays on the ground, and what is around him while one lasts.
    /// A blow that has a picture here is not drawn a second time by <see cref="EffectsView"/>.
    /// </summary>
    public sealed class SkillView : MonoBehaviour
    {
        private static readonly Theme PetalLight = new Theme("petal", 0x7a1c2c, 0xff9ac0, 0xffffff);
        private static readonly Theme ParryBlade = new Theme("parry", 0x7a1c2c, 0xffd0d8, 0xffffff);
        private static readonly Theme DomeLight = new Theme("dome", 0x4a2a90, 0xb98cf0, 0xffffff);
        private static readonly Theme FrenzyFire = new Theme("frenzy", 0x7a1410, 0xff4a2c, 0xffd08a);
        private static readonly int[] DryLeaves = { 0x5a8a3c, 0x8fb85a, 0xc89a4a, 0xdff4ff };

        private readonly List<SkillPicture> _pictures = new List<SkillPicture>();
        private Ink _ground, _air;
        private int _spirits;

        private void Awake()
        {
            _ground = new Ink(transform, "Under his feet", Stage.OnGround + 3);
            _air = new Ink(transform, "Skills", Stage.Overlay - 4);
        }

        /// <summary>Whether this zone is drawn here. Every other one belongs to <see cref="HeroThings"/>.</summary>
        public static bool Draws(Zone zone)
        {
            switch (zone.Skill)
            {
                case "paladin": case "lightring": return zone.Kind == ZoneKind.Holy;
                case "firewall": case "arrowrain": case "smoke": case "toxin": case "column": return true;
                default: return false;
            }
        }

        /// <summary>The runes that burst out of the battlemage.</summary>
        public static bool Draws(Shot shot) => shot.Skill == "battlemage";

        /// <summary>Starts the picture that belongs to this, if there is one.</summary>
        /// <returns>True: it is shown here, and nobody else has to.</returns>
        public bool Tell(in Happening what, Fight fight, double time)
        {
            switch (what.Kind)
            {
                case HappeningKind.SkillUsed:
                case HappeningKind.SecondUsed:
                    _spirits = 0;
                    Begin(what, fight, time);
                    return true;
                case HappeningKind.FallsSoon:
                    if (what.Skill == "runerain") Add(SkillPictures.Meteor, what, what.Width + .4, time).HitsAfter = what.Width;
                    return true;
                case HappeningKind.Joined when what.Value > 0: Add(SkillPictures.Nova, what, .6, time).Reach = what.Value; return true;
                case HappeningKind.LineThrown when what.Skill == "draw":
                    Add(SkillPictures.LongInkLine, what, .5, time).Reach = 250;
                    return true;
                case HappeningKind.Cut when what.Skill == "spirits":
                    var spirit = Add(SkillPictures.GhostSword, what, .5 + _spirits * .05, time);
                    spirit.X += 60 * Math.Cos(what.Angle);
                    spirit.Y += 60 * Math.Sin(what.Angle);
                    spirit.Index = _spirits++;
                    return true;
            }
            if (what.Skill == null) return false;
            switch (what.Kind)
            {
                case HappeningKind.Blast:
                case HappeningKind.LandsHere:
                    if (SkillPictures.Landing.TryGetValue(what.Skill, out var lands)) Add(lands.Draw, what, lands.Lasts, time).Reach = what.Skill == "keg" ? 95 : what.Value;
                    return what.Skill != "keg";
                case HappeningKind.LineThrown:
                case HappeningKind.Bolt:
                case HappeningKind.Howl:
                case HappeningKind.Vanished:
                case HappeningKind.Blocked: return true;
                default: return false;
            }
        }

        /// <summary>A picture is as big as the widest blow of its skill, so what it shows is what it hits.</summary>
        private void Begin(in Happening used, Fight fight, double time)
        {
            if (!SkillPictures.Of.TryGetValue(used.Skill, out var all)) return;
            var hero = fight.Hero;
            var (x, y, angle, reach) = (hero.X, hero.Y, used.Angle, 0.0);
            foreach (var part in fight.Happenings)
            {
                if (part.Skill != used.Skill) continue;
                if (part.Kind == HappeningKind.Blast || part.Kind == HappeningKind.LineThrown) reach = Math.Max(reach, part.Value);
                if (part.Kind == HappeningKind.LineThrown) angle = part.Angle;
                if (part.Kind == HappeningKind.Bolt && used.Skill == "judgment") (x, y) = (part.ToX, part.ToY);
                if (part.Kind == HappeningKind.Blast && used.Skill == "roots") (x, y) = (part.X, part.Y);
            }
            if (used.Skill == "judgment" && x == hero.X && y == hero.Y) return;   // there was nobody to judge
            foreach (var (draw, lasts) in all)
            {
                var picture = Add(draw, used, lasts, time);
                (picture.X, picture.Y, picture.Angle, picture.Reach) = (x, y, angle, all.Length > 1 ? 62 : reach > 0 ? reach : 90);
                picture.Brewed = all.Length > 1 ? 0 : used.Value;
                picture.LiesOnTheGround = used.Skill == "warlock" || used.Skill == "drain";
                picture.Colors = used.Skill == "sharpshot" ? Leaves : used.Skill == "bloodspear" ? Blood : Azure;
            }
        }

        private SkillPicture Add(Action<Ink, SkillPicture, double> draw, in Happening what, double lasts, double time)
        {
            var picture = new SkillPicture { Draw = draw, X = what.X, Y = what.Y, FromX = what.X, FromY = what.Y, Angle = what.Angle, At = time, Lasts = lasts };
            _pictures.Add(picture);
            return picture;
        }

        public void Draw(Fight fight, Vector2 place, double time)
        {
            _pictures.RemoveAll(picture => time - picture.At >= picture.Lasts);
            _ground.Begin();
            _air.Begin();
            foreach (var zone in fight.Zones)
                if (Draws(zone)) DrawZone(zone, time);
            if (!fight.Hero.Dead) DrawWhatHeDoes(fight, place.x, place.y, time);
            foreach (var picture in _pictures)
            {
                (picture.Time, picture.HeroX, picture.HeroY, picture.Face) = (time, place.x, place.y, fight.Hero.Face);
                picture.Rushes = fight.Hero.Dash != null;
                picture.Hero = fight.Climb.Loadout.HeroId;
                picture.Draw(picture.LiesOnTheGround ? _ground : _air, picture, (time - picture.At) / picture.Lasts);
            }
            foreach (var shot in fight.Shots)
                if (Draws(shot)) DrawRune(shot, fight.Climb.Loadout.WeaponId);
            _ground.End();
            _air.End();
        }

        private void DrawRune(Shot shot, string weapon)
        {
            var colors = shot.Slows ? Ice : weapon == "shadowscythe" ? Violet : weapon == "stormaxe" || weapon == "sunlance" ? Golden : Fire;
            var angle = Math.Atan2(shot.SpeedY, shot.SpeedX);
            for (var i = 6; i > 0; i--) _air.Glow(.8 - i * .11, shot.X - Math.Cos(angle) * i * 6, shot.Y - Math.Sin(angle) * i * 6, 7 - i * .8, 7 - i * .8, i > 3 ? colors.Deep : colors.Plain);
            _air.Glow(1, shot.X, shot.Y, 8, 8, colors.Deep);
            _air.Ellipse(shot.X, shot.Y, 6, 6, colors.Plain);
            _air.Rune(shot.X, shot.Y, .9, (int)Math.Round(shot.SpeedX), 0xffffff, 1.6);
        }

        // ---------------------------------------------------------------- what stays on the ground for a while

        private void DrawZone(Zone zone, double time)
        {
            var comes = Math.Min(1, (zone.Lasts - zone.TimeLeft) * 4);
            var goes = Math.Min(1, zone.TimeLeft * 2);
            switch (zone.Skill)
            {
                case "firewall": FireWall(zone, comes, goes, time); break;
                case "arrowrain":
                    _ground.Hoop(zone.X, zone.Y + 4, zone.Radius, Leaves, 3, goes * .9);
                    for (var i = 0; i < 4; i++) _ground.Ray(zone.X, zone.Y + 4, i * Math.PI / 2 + time, zone.Radius * .72, zone.Radius * 1.12, 3, Leaves, goes);
                    break;
                case "smoke": Smoke(zone, comes, goes, time); break;
                case "toxin": Toxin(zone, comes, goes, time); break;
                case "column":
                    _ground.RoseWindow(zone.X, zone.Y + 6, zone.Radius * .95, time * 1.4, .55 * goes);
                    _ground.Hoop(zone.X, zone.Y + 6, zone.Radius * (1.05 - .7 * (1 - zone.TimeLeft / zone.Lasts)), Golden, 3, goes);
                    break;
                default:
                    _ground.RoseWindow(zone.X, zone.Y + 6, zone.Radius * (.4 + .6 * comes), time * .18, Math.Min(comes, goes));
                    for (var i = 0; i < 12; i++)
                    {
                        var up = (time * .5 + i * .083) % 1;
                        _ground.Spark((1 - up) * goes, zone.X + Math.Cos(i * 2.4) * zone.Radius * .8, zone.Y + 6 + Math.Sin(i * 2.4) * zone.Radius * .5 - up * 54, 3, i % 2 > 0 ? 0xffffff : 0xffe08a);
                    }
                    break;
            }
        }

        private void FireWall(Zone zone, double comes, double goes, double time)
        {
            _air.Glow(.45 * goes, zone.X, zone.Y + 8, zone.Radius * 1.1, zone.Radius * .6, 0x3a0f08);
            for (var i = 0; i < 3; i++)
                _air.Tongues(zone.X + Math.Sin(zone.Y * 1.7 + i * 2.6) * zone.Radius * .42, zone.Y - zone.Radius * .35 + i * zone.Radius * .4, zone.Radius * .5,
                    (30 + (i * 37 + zone.Y) % 19 + 5 * Math.Sin(time * 7 + i * 2 + zone.Y)) * comes * goes, 3, Fire, time + i + zone.Y, goes);
            for (var i = 0; i < 4; i++)
            {
                var up = (time * 1.3 + i * .25 + zone.X * .01) % 1;
                _air.Spark((1 - up) * goes, zone.X + Math.Sin(i * 4 + zone.X) * zone.Radius * .7, zone.Y - up * 66, 3, 0xffd25e);
            }
        }

        private void Smoke(Zone zone, double comes, double goes, double time)
        {
            for (var i = 0; i < 26; i++)
            {
                double turn = time * .35 + i * 2.4, away = zone.Radius * (.12 + .86 * Spread(i)) * (.5 + .5 * comes), size = 14 + i % 4 * 4;
                double x = zone.X + Math.Cos(turn) * away, y = zone.Y + Math.Sin(turn) * away * .68 - Math.Sin(time + i) * 3;
                _air.Glow(.42 * goes, x, y + 3, size + 2, size * .8 + 2, 0x17101f);
                _air.Glow(.5 * goes, x, y, size, size * .8, i % 3 > 0 ? 0x4a3e5c : 0x64547e);
                if (i % 4 == 0) _air.Glow(.35 * goes, x - 4, y - 5, size * .5, size * .35, 0xa898c4);
            }
            for (var i = 0; i < 4; i++)   // somebody looks out of it
            {
                var looks = Math.Sin(time * 1.7 + i * 1.9);
                if (looks <= .55) continue;
                double x = zone.X + Math.Cos(i * 1.7) * zone.Radius * .5, y = zone.Y + Math.Sin(i * 2.3) * zone.Radius * .3;
                _air.Alpha = (looks - .55) * 2 * goes;
                _air.Dot(x - 4, y, 3, 2, 0xff5a7a);
                _air.Dot(x + 2, y, 3, 2, 0xff5a7a);
            }
        }

        private void Toxin(Zone zone, double comes, double goes, double time)
        {
            var reach = zone.Radius;
            _ground.Glow(.5 * goes, zone.X, zone.Y + 6, reach * comes, reach * .62 * comes, 0x1c3a14);
            _ground.Glow(.6 * goes, zone.X, zone.Y + 6, reach * .84 * comes, reach * .5 * comes, 0x4a8a24);
            for (var i = 0; i < 16; i++)
            {
                var up = (time * .7 + i * .0625) % 1;
                double x = zone.X + Math.Cos(i * 2.4) * reach * .78 * (Spread(i) + .15), y = zone.Y + 6 + Math.Sin(i * 2.4) * reach * .46 * (Spread(i) + .15) - up * 30;
                var size = (3 + i % 3 * 2) * (up < .8 ? up / .8 + .3 : 1.5);
                _ground.Glow((up < .8 ? .9 : (1 - up) * 4) * goes, x, y, size + 1, size + 1, 0x16280e);
                _ground.Ellipse(x, y, size, size, i % 3 > 0 ? 0x9adf3c : 0xd8ff8a);
                _ground.Dot(x - size * .4, y - size * .5, 2, 2, 0xffffff);
            }
            for (var i = 0; i < 8; i++) _ground.Glow(.22 * goes, zone.X + Math.Cos(time * .5 + i * .8) * reach * .7, zone.Y - 14 + Math.Sin(time * .4 + i) * 8, 20, 11, 0x8fcf4a);
        }

        // ---------------------------------------------------------------- what he is doing right now

        private void DrawWhatHeDoes(Fight fight, double x, double y, double time)
        {
            var hero = fight.Hero;
            if (hero.FrenzyFor > 0 && fight.Climb.Loadout.HeroId == "dwarf") _air.Tongues(x, y + 13, 17, 34, 6, FrenzyFire, time, .6);
            switch (hero.Act)
            {
                case Act.Wall:
                    for (var i = 0; i < 4; i++)
                    {
                        var turn = time * 1.8 + i * Math.PI / 2;
                        _air.Tower(x + Math.Cos(turn) * 33, y - 6 + Math.Sin(turn) * 15, .92, Math.Sin(turn) > 0 ? .95 : .55, Azure);
                    }
                    _air.Hoop(x, y + 9, 36, Azure, 3, .6);
                    break;
                case Act.Whirl: Whirl(x, y, time); break;
                case Act.Gust: Gust(x, y, time); break;
                case Act.Drain: Drain(fight, x, y, time); break;
                case Act.Dome: Dome(hero.ActFor, x, y, time); break;
                case Act.Parry:
                    for (var i = 0; i < 14; i++)
                    {
                        double turn = time * 1.5 + i * .449, away = 30 + Math.Sin(time * 2 + i) * 4;
                        _air.Alpha = .95;
                        _air.Leaf(x + Math.Cos(turn) * away, y - 4 + Math.Sin(turn) * away * .6, turn * 2 + i, 4.4, i % 3 > 0 ? 0xff9ac0 : 0xffe0ec);
                    }
                    _air.Ray(x - 26, y - 26, .8, 0, 70 * (.9 + .1 * Math.Sin(time * 18)), 2.6, ParryBlade, .9);
                    _air.Hoop(x, y + 9, 30, PetalLight, 2.4, .8);
                    break;
                case Act.Draw:
                    double part = 1 - hero.ActFor / .45, aim = fight.Aim ?? hero.ActAngle;
                    _air.Alpha = .25 + .5 * part;
                    _air.DashedLine(1 + 2 * part, 0xe5384d, x, y - 4, x + Math.Cos(aim) * 250, y - 4 + Math.Sin(aim) * 250, 10, 7);
                    for (var i = 0; i < 10; i++)
                    {
                        var near = (part * 2 + i * .1) % 1;
                        _air.Spark(near, x + Math.Cos(i * 2.4) * (1 - near) * 46, y - 6 + Math.Sin(i * 2.4) * (1 - near) * 34, 3, 0xffffff);
                    }
                    break;
                case Act.Sleep: Sleep(hero.ActFor, x, y, time); break;
            }
        }

        private void Whirl(double x, double y, double time)
        {
            const double reach = 64;
            for (var k = 0; k < 3; k++)
                for (var i = 0; i < 9; i++)
                {
                    var angle = -time * 17 + k * 2.0944 + i * .17;
                    double cos = Math.Cos(angle) * reach, sin = Math.Sin(angle) * reach;
                    _air.Alpha = (1 - i / 9.0) * .85;
                    _air.Line(10 - i, i < 2 ? Steel.Bright : i < 5 ? Steel.Plain : Azure.Deep, x + cos * .62, y - 2 + sin * .48, x + cos, y - 2 + sin * .78);
                }
            _air.Hoop(x, y + 8, 62, Steel, 2, .5);
        }

        private void Gust(double x, double y, double time)
        {
            for (var k = 0; k < 4; k++)
            {
                var curl = new double[34];
                for (var i = 0; i <= 16; i++)
                {
                    double angle = i * .24 + time * 9 + k * 1.57, away = 20 + k * 5 + Math.Sin(i * .6 + time * 5) * 3;
                    (curl[i * 2], curl[i * 2 + 1]) = (x + Math.Cos(angle) * away, y + 6 - i * 2.6 + k * 3 + Math.Sin(angle) * away * .34);
                }
                _air.Alpha = .75;
                _air.Line(2.4 - k * .3, k % 2 > 0 ? 0xffffff : 0xa8e6ff, curl);
            }
            for (var i = 0; i < 6; i++)
            {
                var turn = time * 7 + i;
                _air.Alpha = .9;
                _air.Leaf(x + Math.Cos(turn) * 28, y - 6 - i * 5 + Math.Sin(turn) * 9, turn * 2, 4, Leaves.Plain);
            }
        }

        /// <summary>A vein from every foe he drinks from.</summary>
        private void Drain(Fight fight, double x, double y, double time)
        {
            var reach = 92 * fight.Now.Area;
            foreach (var foe in fight.Foes)
            {
                if (!foe.Alive || foe.IsUnder || Geometry.Distance(foe.X, foe.Y, x, y) >= reach + foe.Radius) continue;
                double overX = (foe.X + x) / 2 + Math.Sin(time * 5 + foe.X) * 16, overY = (foe.Y + y) / 2 - 26;
                _air.Alpha = .8;
                _air.Bow(5, Blood.Deep, foe.X, foe.Y, overX, overY, x, y - 6);
                _air.Bow(2.4, Blood.Plain, foe.X, foe.Y, overX, overY, x, y - 6);
                for (var i = 0; i < 4; i++)
                {
                    double t = (time * 1.6 + i * .25) % 1, s = 1 - t;
                    _air.Glow(1, s * s * foe.X + 2 * s * t * overX + t * t * x, s * s * foe.Y + 2 * s * t * overY + t * t * (y - 6), 3, 3, Blood.Bright);
                }
            }
            _air.Hoop(x, y + 8, reach * (.96 + .04 * Math.Sin(time * 6)), Blood, 3, .55);
        }

        private void Dome(double left, double x, double y, double time)
        {
            const double reach = 62;
            var alpha = Math.Min(1, left * 2);
            y += 4;
            var shell = new double[64];
            for (var i = 0; i < 32; i++)   // half a ball above, half a plate below
            {
                var angle = Math.PI + i * Math.PI / 16;
                (shell[i * 2], shell[i * 2 + 1]) = (x + Math.Cos(angle) * reach, y + Math.Sin(angle) * reach * (i < 16 ? .98 : .5));
            }
            _air.Alpha = .16 * alpha;
            _air.Shape(0x8a6af0, shell);
            for (var i = 0; i < 6; i++)
            {
                double turn = (time * .4 + i / 6.0) % 1 * Math.PI, aside = Math.Cos(turn) * reach;
                _air.Alpha = .6 * alpha;
                _air.Bow(1.8, 0xd8c0ff, x + aside, y + Math.Sin(turn) * reach * .5, x + aside * .9, y - 4 - reach * .75, x, y - 4 - reach * .94);
            }
            foreach (var high in new[] { .35, .7 })
            {
                var wide = Math.Sqrt(1 - high * high);
                _air.Alpha = .5 * alpha;
                _air.Arc(x, y - reach * high * .9, reach * wide, reach * .42 * wide, 1.8, 0xd8c0ff);
            }
            _air.Hoop(x, y, reach, DomeLight, 3.4, .85 * alpha, .5);
            for (var i = 0; i < 8; i++)
            {
                var turn = time * .9 + i * .785;
                if (Math.Sin(turn) < -.1) continue;
                _air.Alpha = alpha;
                _air.Rune(x + Math.Cos(turn) * reach, y - 2 + Math.Sin(turn) * reach * .5, 1.3, i, 0xf0e0ff);
            }
        }

        /// <summary>He sleeps in an egg of leaves.</summary>
        private void Sleep(double left, double x, double y, double time)
        {
            var alpha = Math.Min(1, Math.Min(left * 3, (2 - left) * 4 + .2));
            _air.Glow(.35 * alpha, x, y - 6, 27, 33, 0xdff4ff);
            for (var i = 0; i < 30; i++)
            {
                double high = (i / 30.0 - .5) * 56, wide = 25 * Math.Sqrt(Math.Max(0, 1 - high / 30 * (high / 30)));
                _air.Alpha = .95 * alpha;
                _air.Leaf(x + Math.Cos(i * 2.4 + time * .3) * wide, y - 6 + high, i * 2.4, 6, DryLeaves[i % 4]);
            }
            for (var i = 0; i < 8; i++)
            {
                var falls = (time * .5 + i * .125) % 1;
                _air.Spark((1 - falls) * alpha, x + Math.Sin(i * 3 + time) * 30, y - 40 + falls * 56, 3, 0xffffff);
            }
            _air.Hoop(x, y + 10, 34, Ice, 3, .7 * alpha);
        }
    }
}
