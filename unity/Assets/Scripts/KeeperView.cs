using System;
using System.Collections.Generic;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// What a keeper brings with it besides its body: holes and boats, black ground, chains, lamps. And the small signs below it that tell
    /// how far the hero is with the one thing it cannot bear. Without those nobody could find out how to beat it.
    /// </summary>
    public sealed class KeeperView : MonoBehaviour
    {
        private const double Around = 2 * Math.PI;
        private const int Dark = 0x140e12;

        private Ink _floor, _signs;
        private Pool _lamps, _litLamps, _kin;
        private Sheet _kinSheet;
        private Fight _fight;
        private float _time;

        private double HeroX => _fight.Hero.X;
        private double HeroY => _fight.Hero.Y;

        public void Show(SheetShelf shelf, Fight fight)
        {
            _floor = new Ink(transform, "Keeper floor", Stage.OnGround + 4);
            _signs = new Ink(transform, "Keeper signs", Stage.Overlay - 4);
            var boss = fight.Climb.BossAt(fight.Round);
            if (boss == "lampless")
            {
                _lamps = new Pool(transform, FoesView.PropSprite("lamp"), 0);
                _litLamps = new Pool(transform, FoesView.PropSprite("lamplit"), 0);
            }
            if (boss != "tribe") return;
            _kinSheet = shelf.Take("kin", 51, 60, 22, 58, 1);
            _kin = new Pool(transform, null, 0);
        }

        public void Draw(Fight fight, float time)
        {
            (_fight, _time) = (fight, time);
            _floor.Begin();
            _signs.Begin();
            _lamps?.Begin();
            _litLamps?.Begin();
            _kin?.Begin();
            if (fight.LeavesFallFor > 0) DropLeaves(fight.LeavesFallFor);
            if (fight.Boss != null && fight.Boss.Alive)
            {
                DrawPlaces(fight.Boss);
                DrawSigns(fight.Boss);
            }
            foreach (var foe in fight.Foes)
            {
                if (foe.IsDoomed && foe.Judged && foe.StunFor > 0) _signs.Ring(foe.X, foe.Y, foe.Radius + 9 + Math.Sin(time * 12) * 2, 2, 0xff5a6a);
                if (foe.Kind == "elder" && fight.Boss?.OpenFor <= 0) DrawReach(foe);
            }
            _floor.End();
            _signs.End();
            _lamps?.End();
            _litLamps?.End();
            _kin?.End();
        }

        // ---------------------------------------------------------------- what lies in the arena

        private void DrawPlaces(FoeBody boss)
        {
            switch (boss.Kind)
            {
                case "stag": DrawTracks(); break;
                case "mirror" when boss.OpenFor <= 0: DrawMirror(boss); break;
                case "mole": DrawHoles(boss); break;
                case "mask": DrawShadows(boss); break;
                case "tribe": DrawKin(boss); break;
                case "winter": DrawCold(); break;
                case "oathless": DrawBlackGround(); break;
                case "waiter" when _fight.Grace != null: DrawLight(_fight.Grace); break;
                case "flood": DrawFlood(boss); break;
                case "lampless": DrawLamps(); break;
                case "cleaner": DrawRot(); break;
                case "evergreen" when boss.OpenFor <= 0: DrawChains(boss); break;
            }
            if (!boss.IsPulling) return;
            for (var i = 0; i < 14; i++)   // the air runs into it
            {
                var near = 1 - (_time * .9 + i * .071) % 1;
                var angle = i * 2.4 + near * 2.2;
                _floor.Alpha = .55 * (1 - near);
                _floor.Arc(boss.X, boss.Y, 30 + near * 170, 30 + near * 170, 2, 0x7fe6d6, angle, angle + .3);
            }
            _floor.Alpha = 1;
        }

        private void DrawTracks()
        {
            foreach (var print in _fight.Footprints)
            {
                _floor.Lay(Math.Floor(print.X), Math.Floor(print.Y), print.Angle);
                _floor.Alpha = Math.Min(1, print.TimeLeft) * .95;
                foreach (var aside in new[] { -5, 5 })
                    foreach (var ahead in new[] { -3, 1 })
                    {
                        _floor.Box(ahead * 1.5 + aside * .6 - 3, aside + ahead * .8 - 1, 7, 4, 0x0c1a22);
                        _floor.Box(ahead * 1.5 + aside * .6 - 2, aside + ahead * .8 - .5, 5, 2, print.TimeLeft > 1.9 ? 0xffffff : 0xa8dff0);
                    }
            }
            _floor.Lay();
            _floor.Alpha = 1;
        }

        /// <summary>The side its mirror covers. Whoever strikes from there strikes himself.</summary>
        private void DrawMirror(FoeBody boss)
        {
            const double reach = 78, half = 1.26;
            _floor.Alpha = .16 + .05 * Math.Sin(_time * 5);
            _floor.Arc(boss.X, boss.Y, reach / 2, reach / 2, reach, 0xc8f0ff, boss.LooksAt - half, boss.LooksAt + half);
            _floor.Alpha = .9;
            _floor.Arc(boss.X, boss.Y, reach, reach, 2, 0xc8f0ff, boss.LooksAt - half, boss.LooksAt + half);
            _floor.Alpha = 1;
        }

        private void DrawHoles(FoeBody boss)
        {
            foreach (var hole in _fight.Holes)
            {
                var (x, y) = (Math.Floor(hole.X), Math.Floor(hole.Y));
                if (hole.IsShut)
                {
                    for (var i = 0; i < 6; i++) _floor.Dot(x + Math.Cos(i * 1.05) * 10 - 4, y + Math.Sin(i * 1.05) * 6 - 3, 9, 7, i % 2 != 0 ? 0x7a604a : 0x5b4636);
                    _floor.Dot(x - 6, y - 6, 12, 8, 0x8c7258);
                    continue;
                }
                _floor.Ellipse(x, y, 24, 16, 0x7a604a);
                _floor.Ellipse(x, y - 1, 21, 13, 0x4a3828);
                _floor.Ellipse(x, y, 17, 10, 0x0a0608);
                if (hole.Pressed > 0) _floor.Clock(x, y, 26, 18, 3, 0xffd25e, hole.Pressed / .55);
                else
                {
                    var rises = (_time * .8 + x) % 1;
                    _floor.Alpha = 1 - rises;
                    _floor.Dot(x - 1, y - 4 - rises * 10, 2, 2, 0xffb02e);
                    _floor.Alpha = 1;
                }
            }
            if (!boss.IsUnder) return;
            for (var i = 0; i < 9; i++) _floor.Dot(boss.X - 24 + i * 6 + Math.Sin(_time * 24 + i) * 2, boss.Y + 4 - Math.Sin(i / 8.0 * 3.14) * 13 - i % 2 * 3, 9, 9, i % 2 != 0 ? 0x7a604a : 0x5b4636);
        }

        /// <summary>Everybody stands in the light of the ball. Only the host casts no shadow.</summary>
        private void DrawShadows(FoeBody boss)
        {
            if (!boss.IsHidden) return;
            foreach (var dancer in _fight.Foes)
            {
                if (dancer != boss && dancer.Kind != "guest") continue;
                var y = dancer.Y + dancer.Radius * .9;
                _floor.Alpha = .3;
                _floor.Ellipse(dancer.X, y, 38, 15, 0xffd9a0);
                _floor.Alpha = .25;
                _floor.Ellipse(dancer.X, y, 30, 11, 0xffe9c8);
                if (dancer == boss) continue;
                _floor.Alpha = .92;
                _floor.Ellipse(dancer.X + 5, y + 1, 25, 8, 0x0a0508);
            }
            _floor.Alpha = 1;
        }

        private void DrawKin(FoeBody boss)
        {
            foreach (var kin in _fight.Kins)
            {
                var body = _kin.Next();
                var time = _time + (float)kin.Sway;
                var frame = kin.FreeFor <= 0 ? 0 : kin.SwingsFor > 0 ? 5 + (int)(time * 6) % 2 : 1 + (int)(time * 7) % 4;
                body.sprite = _kinSheet.Frame(0, frame);
                body.flipX = boss.X < kin.X;
                body.sortingOrder = Stage.Depth(kin.Y);
                body.transform.localPosition = Stage.At(Math.Round(kin.X), Math.Round(kin.Y + 3));
                if (kin.FreeFor <= 0 && kin.Warm > 0) _signs.Clock(kin.X, kin.Y + 2, 22, 10, 3, 0xffb02e, kin.Warm);
            }
        }

        private void DrawCold()
        {
            var chill = _fight.Hero.Chill;
            if (chill <= 0) return;
            _signs.Alpha = .25 + .5 * chill;
            _signs.Clock(HeroX, HeroY + 4, 22, 22, 3, 0x9fe0ff, chill);
            _signs.Alpha = 1;
        }

        private void DrawBlackGround()
        {
            foreach (var ground in _fight.BlackGrounds)
            {
                var (x, y, radius) = (ground.X, ground.Y, BlackGround.Radius * ground.Awake);
                _floor.Alpha = .8;
                _floor.Disc(x, y, radius, 0x0c060a);
                _floor.Alpha = .18;
                _floor.Disc(x, y, radius, 0xe5405a);
                _floor.Alpha = 1;
                _floor.Ring(x, y, Math.Max(1, radius - 2), 2, 0xe5405a);
                _floor.Arc(x, y, radius * .62, radius * .62, 2, 0xe5405a, 0, Around, 6, 8, _time * 16);
                _floor.Disc(x, y, 13, 0x1a0a10);
                for (var i = 0; i < 8; i++) _floor.Line(2, 0xffd0d0, x + Math.Cos(i * .785) * 4, y + Math.Sin(i * .785) * 4, x + Math.Cos(i * .785) * 10, y + Math.Sin(i * .785) * 10);
                _floor.Line(2, 0xffd0d0, x + 6, y - 11, x - 2, y, x + 4, y + 11);
                if (ground.Pressed > 0) _floor.Clock(x, y, 17, 17, 4, 0xffe27a, ground.Pressed);
            }
        }

        private void DrawLight(FallingLight light)
        {
            var near = 1 - light.TimeLeft / light.Lasts;
            _floor.Alpha = .2 + .25 * near;
            _floor.Shape(0xffe9a8, light.X - 14, -4, light.X + 14, -4, light.X + 27, light.Y, light.X - 27, light.Y);
            _floor.Alpha = .5;
            _floor.Ellipse(light.X, light.Y, 27, 20, 0xffd25e);
            _floor.Alpha = .8;
            _floor.Ellipse(light.X, light.Y, 16, 11, 0xfff6d0);
            _floor.Alpha = 1;
            _floor.Clock(light.X, light.Y, 31, 23, 3, 0xfff6d0, light.Had / FallingLight.Needs);
            _floor.Clock(light.X, light.Y, 36, 27, 2, 0xc98a2a, light.TimeLeft / light.Lasts);
        }

        private void DrawFlood(FoeBody boss)
        {
            var water = boss.Water;
            _floor.Alpha = .12 + .3 * water;
            _floor.Box(0, 0, Stage.Width, Stage.Height, 0x1c6a80);
            _floor.Alpha = .25 + .4 * water;
            for (var i = 0; i < 30 + 50 * water; i++)
                _floor.Box(Math.Floor((Ink.Chance(i, 3) * Stage.Width + _time * (9 + i % 5 * 3)) % Stage.Width), Math.Floor(Ink.Chance(i, 7) * Stage.Height + Math.Sin(_time * 2 + i) * 2), 9 + i % 4 * 3, 2, 0x8fe0f0);
            _floor.Alpha = 1;
            if (_fight.Boat is (double, double) boat) DrawBoat(boat.Item1, boat.Item2, boss.Saved);
            foreach (var soul in _fight.LostSouls)
            {
                var (x, y) = (soul.X, soul.Y + Math.Sin(_time * 3 + soul.Sway) * 2);
                _floor.Ellipse(x, soul.Y + 9, 10, 4, 0x0a2a34);
                _floor.Shape(0x8a7a4a, x - 7, y + 8, x - 5, y - 5, x + 5, y - 5, x + 7, y + 8);
                _floor.Ellipse(x, y - 9, 5.5, 6, 0xfff0b8);
                if (soul.Follows) continue;
                var waves = Math.Sin(_time * 9) * 4;
                _floor.Line(2, 0xfff0b8, x - 5, y - 3, x - 9, y - 13 + waves);
                _floor.Line(2, 0xfff0b8, x + 5, y - 3, x + 9, y - 13 - waves);
                _signs.Clock(x, soul.Y, 17, 17, 2, soul.TimeLeft < 5 ? 0xff6a5a : 0xffe27a, soul.TimeLeft / 15);
            }
        }

        private void DrawBoat(double x, double boatY, int saved)
        {
            var y = boatY + Math.Sin(_time * 2.4) * 2;
            _floor.Ellipse(x, y + 8, 36, 8, 0x0a2a34);
            _floor.Shape(0x3a2418, x - 34, y - 6, x + 34, y - 6, x + 24, y + 9, x - 24, y + 9);
            _floor.Shape(0x8a5f38, x - 31, y - 4, x + 31, y - 4, x + 22, y + 6, x - 22, y + 6);
            _floor.Dot(x - 28, y - 1, 56, 2, 0x6e4a30);
            _floor.Dot(x - 2, y - 32, 4, 28, 0x5a3a24);
            _floor.Ellipse(x, y - 34, 5, 6, 0xffb02e);
            _floor.Ellipse(x, y - 35, 2.5, 3, 0xfff0a8);
            for (var i = 0; i < saved; i++)
            {
                _floor.Ellipse(x - 14 + i * 14, y - 10, 4, 4, 0xfff0b8);
                _floor.Dot(x - 18 + i * 14, y - 7, 8, 6, 0xe0c878);
            }
            _floor.Alpha = .4 + .2 * Math.Sin(_time * 4);
            _floor.Arc(x, boatY, 36, 36, 1, 0xffe9a8, 0, Around, 5, 6);
            _floor.Alpha = 1;
        }

        private void DrawLamps()
        {
            foreach (var lamp in _fight.Lamps)
            {
                var picture = (lamp.IsLit ? _litLamps : _lamps).Next();
                picture.sortingOrder = Stage.Depth(lamp.Y + 6);
                picture.transform.localPosition = Stage.At(lamp.X, lamp.Y + 8);
                picture.transform.localScale = Vector3.one * .7f;
                if (lamp.IsLit)
                {
                    _floor.Alpha = .12;
                    _floor.Disc(lamp.X, lamp.Y - 10, 86, 0xffbe5a);
                    _floor.Alpha = 1;
                }
                else if (lamp.Flame > 0) _signs.Clock(lamp.X, lamp.Y + 4, 24, 17, 3, 0xffd25e, lamp.Flame);
                else
                {
                    _signs.Alpha = .3 + .25 * Math.Sin(_time * 4 + lamp.X);
                    _signs.Dot(lamp.X - 2, lamp.Y - 26, 4, 4, 0xffcf4a);
                    _signs.Alpha = 1;
                }
            }
        }

        private void DrawRot()
        {
            foreach (var rot in _fight.Rots)
            {
                var (x, y, part, bad) = (rot.X, rot.Y, Math.Min(1, rot.Age / Rot.Ripe), rot.IsRipe);
                var high = 6 + part * 9;
                _floor.Line(3, bad ? 0x5a5a24 : 0x5fa04a, x, y + 5, x + (bad ? 4 : .5), y - high * .4, x + (bad ? 9 : 0), y - high + (bad ? 7 : 0));
                _floor.Ellipse(x + (bad ? 9 : 0), y - high + (bad ? 8 : 0), bad ? 6 : 4 + part * 2, bad ? 5 : 4 + part * 2, bad ? 0x6a7a2a : 0xffb8d0);
                if (!bad) continue;
                for (var i = 0; i < 4; i++) _floor.Dot(x + Math.Sin(_time * 3 + i * 2) * 9, y - 10 - (_time * 14 + i * 9) % 22, 2, 2, 0xc8d060);
                _floor.Alpha = .5 + .3 * Math.Sin(_time * 5);
                _floor.Ring(x, y, 19, 1, 0xc8d060);
                _floor.Alpha = 1;
            }
        }

        private void DrawChains(FoeBody boss)
        {
            foreach (var peg in _fight.Foes)
            {
                if (peg.Kind != "peg") continue;
                var links = (int)(Geometry.Distance(peg.X, peg.Y, boss.X, boss.Y) / 11);
                for (var i = 0; i <= links; i++)
                {
                    var part = i / (double)Math.Max(1, links);
                    var x = peg.X + (boss.X - peg.X) * part;
                    var y = peg.Y - 14 + (boss.Y - 8 - peg.Y + 14) * part + Math.Sin(part * 3.14) * 9;
                    var flat = i % 2 != 0;
                    _signs.Ellipse(x, y, flat ? 5 : 4, flat ? 3 : 4, 0x1a1614);
                    _signs.Ellipse(x, y, flat ? 3.4 : 2.4, flat ? 1.6 : 2.6, flat ? 0xa8a098 : 0x7e766e);
                }
            }
        }

        private void DropLeaves(double left)
        {
            _signs.Alpha = Math.Min(1, left);
            for (var i = 0; i < 34; i++)
            {
                _signs.Lay(Ink.Chance(i, 2) * Stage.Width + Math.Sin(_time * 2 + i) * 26, (Ink.Chance(i, 5) * Stage.Height + _time * (50 + i % 4 * 18)) % Stage.Height, _time * 3 + i);
                _signs.Shape(i % 3 == 0 ? 0xe8a030 : i % 3 == 1 ? 0xd85a1c : 0xffd25e, -5, 0, 0, -3.4, 5, 0, 0, 3.4);
            }
            _signs.Lay();
            _signs.Alpha = 1;
        }

        // ---------------------------------------------------------------- signs at the boss itself

        private void DrawSigns(FoeBody boss)
        {
            if (boss.Kind == "tax") DrawBag(boss);
            if (boss.OpenFor > 0)
            {
                var reach = boss.Radius + 16 + Math.Sin(_time * 10) * 2;
                for (var i = 0; i < 4; i++) _signs.Arc(boss.X, boss.Y - 14, reach, reach, 3, 0xffe58a, _time * 3 + i * Math.PI / 2, _time * 3 + i * Math.PI / 2 + .75);
                return;
            }
            switch (boss.Kind)
            {
                case "quiver" when boss.Pose != BossPose.Strike: DrawStuck(boss); break;
                case "glass": DrawCracks(boss); break;
                case "paper": DrawFold(boss); break;
                case "puppet": DrawLesson(boss); break;
                case "lone": Pips(boss, 6, 8, i => i < boss.Lost ? 0xffb02e : 0x5a4038); break;
                case "masters": DrawReach(boss); break;
                case "fists": DrawPalms(boss); break;
                case "client":
                    Bar(boss, -25, 23, boss.SteelSide, boss.SteelSide >= .6 ? 0xffffff : 0xff9a3c);
                    Bar(boss, 2, 23, boss.RuneSide, boss.RuneSide >= .6 ? 0xffffff : 0x7fb4ff);
                    break;
                case "unpaid": Bar(boss, -23, 46, boss.Fat, boss.Fat > .6 ? 0xff6a5a : 0x7cf07a); break;
                case "tribe": Pips(boss, 3, 9, i => i < boss.Woken ? 0xffb02e : 0x4a4038); break;
                case "winter": Bar(boss, -22, 44, boss.Melted, 0xff9a3c); break;
                case "redself":
                    if (boss.RagesFor > 0) Bar(boss, -22, 44, boss.RagesFor / 5, Math.Sin(_time * 20) > 0 ? 0xfff0c0 : 0xff5a3c);
                    else Bar(boss, -22, 44, boss.Wrath, 0xc8322a);
                    break;
                case "hangman": Pips(boss, 5, 8, i => i < Math.Round(boss.Due * 5) ? 0xe5405a : 0x4a3438); break;
                case "blind":
                    Bar(boss, -30, 28, boss.Ear, boss.Ear > .75 ? 0xff5a5a : 0xc25060);
                    Bar(boss, 2, 28, boss.Scale, boss.Scale > .75 ? 0xfff0a8 : 0xe0b458);
                    break;
                case "waiter":
                    Pips(boss, 3, 9, i => i < boss.Taken ? 0xffd25e : 0x4a4038);
                    if (!boss.IsWarded) break;
                    _signs.Alpha = .1;
                    _signs.Ellipse(boss.X, boss.Y - 24, 58, 66, 0xffe9a8);
                    _signs.Alpha = .35 + .12 * Math.Sin(_time * 4);
                    _signs.Arc(boss.X, boss.Y - 24, 58, 66, 4, 0xffe9a8);
                    _signs.Alpha = 1;
                    break;
                case "flood": Bar(boss, -23, 46, boss.Water, boss.Water > .75 ? 0xff8a6a : 0x5fc4d6); break;
                case "lampless":
                    var lit = 0;
                    foreach (var lamp in _fight.Lamps) lit += lamp.IsLit ? 1 : 0;
                    Pips(boss, 4, 9, i => i < lit ? 0xffb02e : 0x4a4038);
                    break;
                case "sewn": Bar(boss, -23, 46, boss.Torn, 0xd8404a); break;
                case "cleaner": Bar(boss, -23, 46, boss.Taint, 0x8a9a34); break;
                case "evergreen" when boss.IsChained:
                    var pegs = 0;
                    foreach (var foe in _fight.Foes) pegs += foe.Kind == "peg" ? 1 : 0;
                    Pips(boss, 4, 9, i => i >= pegs ? 0xe8a030 : 0x4a4038);
                    break;
            }
        }

        private void Bar(FoeBody boss, double left, double wide, double part, int color)
        {
            var (x, y) = (Math.Round(boss.X) + left, Math.Round(boss.Y + boss.Radius + 11));
            _signs.Dot(x, y, wide, 7, Dark);
            _signs.Dot(x + 1, y + 1, (wide - 2) * Math.Max(0, Math.Min(1, part)), 5, color);
        }

        private void Pips(FoeBody boss, int count, double size, Func<int, int> color)
        {
            var (x, y) = (Math.Round(boss.X) - count * (size + 1) / 2, Math.Round(boss.Y + boss.Radius + 11));
            for (var i = 0; i < count; i++)
            {
                _signs.Dot(x + i * (size + 1), y, size, 8, Dark);
                _signs.Dot(x + 1 + i * (size + 1), y + 1, size - 2, 6, color(i));
            }
        }

        /// <summary>Gold that turns around the Taxman. As long as it does, he is hard to hurt.</summary>
        private void DrawBag(FoeBody boss)
        {
            var shown = Math.Min(12, boss.Bag.Count);
            for (var i = 0; i < shown; i++)
            {
                var angle = _time * 1.6 + i * 6.283 / shown;
                _signs.Ellipse(boss.X + Math.Cos(angle) * (boss.Radius + 22), boss.Y + 4 + Math.Sin(angle) * (boss.Radius + 4) * .7, 3, 4, 0xffc93a);
            }
        }

        /// <summary>The shafts in its back. They shake before they fly.</summary>
        private void DrawStuck(FoeBody boss)
        {
            var side = HeroX < boss.X ? -1 : 1;
            for (var i = 0; i < Math.Min(26, boss.Stuck); i++)
            {
                var angle = -2.95 + i * .618 % 1 * 2.3;
                var shakes = boss.Pose == BossPose.Warn ? Math.Sin(_time * 60 + i) : 0;
                var (x, y, length) = (boss.X - 6 * side + Math.Cos(angle) * 40 + shakes, boss.Y - 8 + Math.Sin(angle) * 32, 13 + i % 4 * 3);
                var (endX, endY) = (x + Math.Cos(angle) * length, y + Math.Sin(angle) * length);
                _signs.Line(4, 0x1c1412, x, y, endX, endY);
                _signs.Line(2, 0xd9b27a, x, y, endX, endY);
                _signs.Dot(endX - 2, endY - 2, 5, 5, i % 2 != 0 ? 0xffd25e : 0xe5484d);
            }
        }

        private void DrawCracks(FoeBody boss)
        {
            _signs.Alpha = .9;
            for (var i = 0; i < Math.Ceiling(boss.Crack * 7); i++)
            {
                var angle = i * 2.4 + 1;
                var (x, y) = (boss.X + (Ink.Chance(i, 3) - .5) * 20, boss.Y - 22 + (Ink.Chance(i, 6) - .5) * 30);
                for (var j = 0; j < 3; j++)
                {
                    angle += (Ink.Chance(i * 3 + j, 8) - .5) * 1.6;
                    var (toX, toY) = (x + Math.Cos(angle) * 10, y + Math.Sin(angle) * 10);
                    _signs.Line(2, 0xffffff, x, y, toX, toY);
                    (x, y) = (toX, toY);
                }
            }
            _signs.Alpha = 1;
        }

        /// <summary>The red line shows along which way the page gives.</summary>
        private void DrawFold(FoeBody boss)
        {
            var fold = Fight.FoldOf(boss);
            var (cos, sin, y) = (Math.Cos(fold), Math.Sin(fold), boss.Y - 8);
            _signs.Alpha = .8;
            _signs.DashedLine(6, 0x2a0c10, boss.X - cos * 74, y - sin * 62, boss.X + cos * 74, y + sin * 62, 8, 6);
            _signs.Alpha = .65 + .35 * Math.Sin(_time * 7);
            _signs.DashedLine(3, 0xff5058, boss.X - cos * 74, y - sin * 62, boss.X + cos * 74, y + sin * 62, 8, 6);
            _signs.Alpha = 1;
            foreach (var side in new[] { -1, 1 })
            {
                _signs.Disc(boss.X + side * cos * 80, y + side * sin * 68, 5, 0x2a0c10);
                _signs.Disc(boss.X + side * cos * 80, y + side * sin * 68, 3, 0xff5058);
            }
            if (boss.Crease > 0) Bar(boss, -21, 42, boss.Crease, 0xff5058);
        }

        /// <summary>The five moves of the puppet in their order. The next one blinks, the one it makes now is red.</summary>
        private void DrawLesson(FoeBody boss)
        {
            var now = (boss.IsBusy ? boss.Turn - 1 : boss.Turn) % 5;
            var y = Math.Round(boss.Y + boss.Radius + 16);
            for (var i = 0; i < 5; i++)
            {
                var x = Math.Round(boss.X - 32 + i * 16);
                _signs.Dot(x - 5, y - 5, 11, 11, 0x1a1014);
                var color = i != now ? 0x5a4430 : boss.IsBusy ? 0xff6b4a : Math.Sin(_time * 12) > 0 ? 0xffe9b0 : 0x8a6a3e;
                switch (i)
                {
                    case 0: _signs.Box(x - 1, y - 4, 3, 9, color); break;
                    case 1: _signs.Box(x - 4, y - 1, 9, 3, color); break;
                    case 2:
                        _signs.Box(x - 4, y - 1, 6, 3, color);
                        _signs.Box(x + 1, y - 3, 2, 7, color);
                        _signs.Box(x + 3, y - 1, 2, 3, color);
                        break;
                    case 3: _signs.Disc(x + .5, y + .5, 4, color); break;
                    default:
                        _signs.Box(x - 4, y + 1, 9, 3, color);
                        _signs.Box(x - 1, y - 3, 3, 4, color);
                        break;
                }
            }
        }

        /// <summary>Where near ends. Green: from here the blow counts in full.</summary>
        private void DrawReach(FoeBody master)
        {
            const double near = 82;
            var good = Geometry.Distance(master.X, master.Y, HeroX, HeroY) < near == master.IsSage;
            _signs.Alpha = good ? .8 : .45;
            _signs.Arc(master.X, master.Y, near, near, 2, good ? 0x8ff0b0 : 0xe5605a, 0, Around, 5, 7, _time * 14);
            _signs.Alpha = 1;
        }

        /// <summary>Two hands that fill: orange against blows from near, blue against blows from far. A full one wants to be answered with the other way.</summary>
        private void DrawPalms(FoeBody boss)
        {
            var near = Geometry.Distance(boss.X, boss.Y, HeroX, HeroY) < 82;
            foreach (var (raised, side, color, now) in new[] { (boss.PalmNear, -17, 0xff9a3c, near), (boss.PalmFar, 17, 0x7fb4ff, !near) })
            {
                var (x, y, full) = (Math.Round(boss.X + side), Math.Round(boss.Y + boss.Radius + 17), raised >= .85);
                _signs.Alpha = now ? 1 : .75;
                Hand(x, y, side, 0x1a1014, 1.5, 1);
                Hand(x, y, side, 0x4a3c38, 0, 1);
                Hand(x, y, side, full && Math.Sin(_time * 14) > 0 ? 0xffffff : color, 0, raised);
                if (full) _signs.Box(Math.Round(boss.X - side) - 1, y + 11, 3, 3, 0x8ff0b0);   // strike here now
            }
            _signs.Alpha = 1;
        }

        /// <param name="part">Only this much of it, from below.</param>
        private void Hand(double x, double y, int side, int color, double grown, double part)
        {
            var top = y + 8 - 18 * part;
            void Piece(double atX, double atY, double wide, double high)
            {
                var from = part >= 1 ? atY : Math.Max(atY, top);
                if (atY + high > from) _signs.Box(atX, from, wide, atY + high - from, color);
            }
            Piece(x - 6 - grown, y - 3 - grown, 12 + grown * 2, 10 + grown * 2);
            for (var i = 0; i < 4; i++) Piece(x - 6 + i * 3 - grown, y - 10 + (i == 0 || i == 3 ? 2 : 0) - grown, 2 + grown * 2, 8 + grown);
            Piece(x + (side < 0 ? 6 : -9) - grown, y - 1 - grown, 3 + grown * 2, 5 + grown * 2);
        }
    }
}
