using System;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>Everything that belongs to the hero but is not on him: what he throws, what he lays on the ground, whom he marked.</summary>
    public sealed class HeroThings : MonoBehaviour
    {
        private Brush _ground, _air;
        private Pool _pillars, _icons, _bait;
        private Sprite _weapon, _keg;
        private string _weaponId;

        public void Show(Fight fight)
        {
            _weaponId = fight.Climb.Loadout.WeaponId;
            _ground = new Brush(transform, Stage.OnGround + 1);
            _air = new Brush(transform, Stage.Overlay - 1);
            _pillars = new Pool(transform, FoesView.PropSprite("stonelit"), 0);
            _weapon = Resources.Load<Sprite>("Art/Icons/w_" + _weaponId);
            _keg = Resources.Load<Sprite>("Art/Icons/w_bomb");
            _icons = new Pool(transform, _weapon, Stage.Overlay);
            _bait = new Pool(transform, _keg, 0);
        }

        public void Draw(Fight fight, float time)
        {
            _ground.Begin();
            _air.Begin();
            _pillars.Begin();
            _icons.Begin();
            _bait.Begin();
            foreach (var zone in fight.Zones)
                if (!SkillView.Draws(zone)) DrawZone(zone, time);
            foreach (var shot in fight.Shots)
                if (!SkillView.Draws(shot)) DrawShot(shot, time);
            foreach (var plea in fight.Pleas) DrawPlea(plea, time);
            foreach (var bud in fight.Hero.Buds) DrawBud(bud, time);
            foreach (var foe in fight.Foes)
                if (foe.Judged && foe.Alive && !foe.IsUnder) DrawSeal(foe, time);
            if (fight.Hero.Prey != null && fight.Hero.Prey.Alive) DrawPrey(fight.Hero.Prey, fight.Hero.Focus, time);
            _ground.End();
            _air.End();
            _pillars.End();
            _icons.End();
            _bait.End();
        }

        // ---------------------------------------------------------------- on the ground

        private void DrawZone(Zone zone, float time)
        {
            var fades = Mathf.Clamp01((float)zone.TimeLeft * 2);
            switch (zone.Kind)
            {
                case ZoneKind.Pillar:
                    var pillar = _pillars.Next();
                    pillar.transform.localPosition = Stage.At(zone.X, zone.Y + 4);
                    pillar.transform.localScale = Vector3.one * .8f;
                    pillar.color = new Color(1, 1, 1, fades);
                    pillar.sortingOrder = Stage.Depth(zone.Y);
                    break;
                case ZoneKind.Mud: _ground.Disc(zone.X, zone.Y, zone.Radius, zone.Radius * .75, new Color(.36f, .26f, .16f, .55f * fades)); break;
                case ZoneKind.Smoke:
                    for (var i = 0; i < 16; i++)
                    {
                        var angle = i * 2.4 + time * .3;
                        var away = zone.Radius * (.15 + .85 * (i * .37 % 1));
                        var size = 15 + i % 4 * 3;
                        _air.Disc(zone.X + Math.Cos(angle) * away, zone.Y + Math.Sin(angle) * away * .75, size, size, Brush.Hex(i % 3 > 0 ? 0x4a4252 : 0x2f2838, Mathf.Min(.5f, (float)zone.TimeLeft * .5f)));
                    }
                    break;
                case ZoneKind.Omen:
                    _ground.Disc(zone.X, zone.Y, zone.Radius, zone.Radius, Brush.Hex(0xffe58a, .12f));
                    _ground.Ring(zone.X, zone.Y, zone.Radius, zone.Radius, Brush.Hex(0xffe58a));
                    var closes = zone.Radius * (1 - zone.TimeLeft / zone.Lasts);
                    if (closes > 1) _ground.Ring(zone.X, zone.Y, closes, closes, Brush.Hex(0xffe58a));
                    break;
                case ZoneKind.Keg: DrawKeg(zone, time); break;
                case ZoneKind.Decoy:   // his shadow
                    _ground.Disc(zone.X, zone.Y + 14, 11, 5, Brush.Hex(0x2f2040, .5f));
                    _air.Disc(zone.X, zone.Y - 2, 9, 15, Brush.Hex(0x8a6ad0, .45f + .2f * Mathf.Sin(time * 9)));
                    _air.Disc(zone.X, zone.Y - 17, 6, 6, Brush.Hex(0x8a6ad0, .45f + .2f * Mathf.Sin(time * 9)));
                    _air.Box(zone.X - 3, zone.Y - 18, 2, 2, Color.white);
                    _air.Box(zone.X + 2, zone.Y - 18, 2, 2, Color.white);
                    break;
                case ZoneKind.Trap:
                    _ground.Box(zone.X - 6, zone.Y - 3, 12, 6, Brush.Hex(0x1a1210));
                    for (var i = -5; i < 6; i += 3) _ground.Box(zone.X + i, zone.Y - 5, 1, 3, Brush.Hex(0x9aa5ad));
                    _ground.Box(zone.X - 1, zone.Y - 2, 3, 3, zone.Lasts - zone.TimeLeft < .35 ? Brush.Hex(0x8b867a) : Brush.Hex(Mathf.Sin(time * 9) > 0 ? 0xff9a3c : 0xc0392b));
                    break;
                default: DrawPool(zone, fades, time); break;
            }
        }

        private void DrawPool(Zone pool, float fades, float time)
        {
            int ground, spark;
            switch (pool.Kind)
            {
                case ZoneKind.Fire: ground = 0xff7828; spark = 0xffb648; break;
                case ZoneKind.FelFire: ground = 0x5fe07a; spark = 0x9affa8; break;
                case ZoneKind.Holy: ground = 0xffe282; spark = 0xfff3c0; break;
                case ZoneKind.Frost: ground = 0x78c8e6; spark = 0xbfefff; break;
                default: ground = 0x78be3c; spark = 0xb6e34c; break;
            }
            _ground.Disc(pool.X, pool.Y, pool.Radius, pool.Radius * .8, Brush.Hex(ground, .31f * fades));
            if (pool.Radius > 50) _ground.Ring(pool.X, pool.Y, pool.Radius, pool.Radius * .8, Brush.Hex(spark, .6f * fades));
            for (var i = 0; i < 7; i++)
            {
                var angle = i * 2.4 + pool.X;
                var away = pool.Radius * (.2 + i * .1);
                _ground.Box(pool.X + Math.Cos(angle) * away, pool.Y + Math.Sin(angle) * away * .8 - Mathf.Repeat(time * 9 + i * 3, 7), 2, 2, Brush.Hex(spark, fades));
            }
        }

        private void DrawKeg(Zone keg, float time)
        {
            var thing = _bait.Next();
            thing.transform.localPosition = Stage.At(keg.X + (keg.TimeLeft < .6 ? Mathf.Sin(time * 60) * 1.5f : 0), keg.Y - 4);
            thing.transform.localScale = Vector3.one * .8f;
            thing.sortingOrder = Stage.Depth(keg.Y);
            _ground.Ring(keg.X, keg.Y, keg.Radius, keg.Radius, Brush.Hex(0xff9a3c, .35f));
        }

        private void DrawBud(Bud bud, float time)
        {
            var ripe = bud.Ripeness;
            var rots = bud.Age > Bud.Turns;
            var x = Math.Floor(bud.X) + (rots ? Mathf.Round(Mathf.Sin(time * 40)) : 0);
            var y = Math.Floor(bud.Y);
            void Part(double left, double top, double width, double height, int color, float alpha = 1) => _ground.Box(x + left, y + top, width, height, Brush.Hex(color, alpha));
            var tall = 3 + Math.Round(9 * ripe);
            int stem = rots ? 0x5a3a5a : 0x4d8a34, leaf = rots ? 0x8a5a8a : 0x8fdc5a;
            Part(-5, 1, 11, 3, 0, .5f);
            Part(-1, -tall, 3, tall + 2, 0x1c2a14);
            Part(0, -tall, 1, tall + 1, stem);
            Part(-4, Math.Floor(-tall / 2), 4, 2, leaf);
            Part(1, Math.Floor(-tall / 2) - 2, 4, 2, leaf);
            if (ripe > .45)
            {
                var wide = ripe >= 1 ? 4 : 2;
                Part(-wide, -tall - wide * 2 + 1, wide * 2 + 1, wide * 2 + 1, 0x1c1420);
                Part(-wide + 1, -tall - wide * 2 + 2, wide * 2 - 1, wide * 2 - 1, rots ? 0x7a4a7a : ripe >= 1 ? 0xffd25e : 0xff9ac0);
                Part(0, -tall - wide, 1, 1, 0xffffff);
            }
            for (var i = 0; rots && i < 3; i++)
            {
                var rises = Mathf.Repeat(time * 1.6f + i * .33f, 1);
                Part(Math.Sin(i * 2.2 + time) * 6, -tall - 6 - rises * 14, 2, 2, 0xb07ac0, 1 - rises);
            }
        }

        /// <summary>A small ghost with a clock around its feet.</summary>
        private void DrawPlea(Plea plea, float time)
        {
            var left = plea.TimeLeft / plea.Lasts;
            var heard = plea.Heard / Plea.Takes;
            var hurries = left < .35 && Mathf.Sin(time * 16) > 0;
            _ground.Ring(plea.X, plea.Y + 10, 26, 15, Brush.Hex(0xfff0b8, .4f));
            const int lamps = 32;
            for (var i = 0; i < lamps * (plea.Heard > 0 ? heard : left); i++)
            {
                var angle = -Math.PI / 2 + i * 2 * Math.PI / lamps;
                _ground.Bar(plea.X + Math.Cos(angle) * 26, plea.Y + 10 + Math.Sin(angle) * 15, 3, 2, plea.Heard > 0 ? Color.white : Brush.Hex(hurries ? 0xff5a5a : 0xffd25e));
            }
            var y = plea.Y + Mathf.Round(Mathf.Sin(time * 4) * 2);
            _air.Disc(plea.X, y - 6, 8, 11, Brush.Hex(0x5a4316, .9f));
            _air.Disc(plea.X, y - 6, 7, 10, Brush.Hex(0xfff0b8, .9f));
            _air.Box(plea.X - 7, y - 4, 14, 8, Brush.Hex(0xfff0b8, .9f));
            for (var i = -7; i < 7; i += 4) _air.Box(plea.X + i, y + 4, 2, 2, Brush.Hex(0xfff0b8, .9f));
            _air.Box(plea.X - 4, y - 8, 2, 3, Brush.Hex(0x3a2a10));
            _air.Box(plea.X + 2, y - 8, 2, 3, Brush.Hex(0x3a2a10));
            _air.Box(plea.X - 1, y - 24, 3, 5, Brush.Hex(hurries ? 0xff5a5a : 0xffd25e));
            _air.Box(plea.X - 1, y - 17, 3, 2, Brush.Hex(hurries ? 0xff5a5a : 0xffd25e));
        }

        // ---------------------------------------------------------------- on a foe

        private void DrawSeal(FoeBody foe, float time)
        {
            var y = foe.Y - foe.Radius - 20 - Mathf.Round(Mathf.Sin(time * 5) * 1.5f);
            _air.Box(foe.X - 4, y - 5, 9, 11, Brush.Hex(0x3a2a08));
            _air.Box(foe.X - 1, y - 4, 3, 9, Brush.Hex(0xffe27a));
            _air.Box(foe.X - 3, y - 2, 7, 3, Brush.Hex(0xffe27a));
        }

        /// <summary>Four corners that close around the prey while the lust grows.</summary>
        private void DrawPrey(FoeBody prey, double focus, float time)
        {
            var reach = prey.Radius + 12 - 6 * focus + Mathf.Sin(time * 6);
            var color = focus >= 1 && Mathf.Sin(time * 16) > 0 ? Color.white : Brush.Hex(0xff6a8a);
            foreach (var x in new[] { -1, 1 })
                foreach (var y in new[] { -1, 1 })
                {
                    _air.Bar(prey.X + x * reach, prey.Y - 6 + y * reach - y * 2.5, 2, 7, color);
                    _air.Bar(prey.X + x * reach - x * 2.5, prey.Y - 6 + y * reach, 7, 2, color);
                }
        }

        // ---------------------------------------------------------------- in the air

        private void DrawShot(Shot shot, float time)
        {
            var angle = Math.Atan2(shot.SpeedY, shot.SpeedX);
            switch (shot.Kind)
            {
                case ShotKind.Wave:
                    for (var i = -3; i <= 3; i++)
                    {
                        var turn = angle + i * .3;
                        _air.Bar(shot.X + Math.Cos(turn) * 15 - Math.Cos(angle) * 12, shot.Y + Math.Sin(turn) * 15 - Math.Sin(angle) * 12, 3 - Math.Abs(i) * .5, 5.5, i % 2 == 0 ? Brush.Hex(0xfffbe6) : Brush.Hex(0x9fd8f0), turn);
                    }
                    break;
                case ShotKind.Axe: Toss(_weapon, shot, time * 20, (float)shot.Radius / 11); break;
                case ShotKind.Ball when shot.IsSkull: DrawSkull(shot); break;
                case ShotKind.Ball when _weaponId == "bomb": Toss(_keg, shot, time * 8, .7f); break;
                case ShotKind.Ball: DrawBall(shot, time); break;
                default: DrawArrow(shot, angle, time); break;
            }
        }

        private void Toss(Sprite icon, Shot shot, double turn, float size)
        {
            var thing = _icons.Next();
            thing.sprite = icon;
            thing.transform.localPosition = Stage.At(shot.X, shot.Y);
            thing.transform.localRotation = Stage.Turn(turn);
            thing.transform.localScale = Vector3.one * size * .8f;
        }

        private void DrawArrow(Shot shot, double angle, float time)
        {
            double cos = Math.Cos(angle), sin = Math.Sin(angle);
            void Along(double from, double length, double thick, int color) => _air.Bar(shot.X + cos * (from + length / 2), shot.Y + sin * (from + length / 2), length, thick, Brush.Hex(color), angle);
            if (shot.Blow == "stab" || _weaponId == "knives" || _weaponId == "kunai")
            {
                Along(-6, 12, 4, 0x3a434d);
                Along(-1, 7, 2, 0xdbe4ea);
                Along(-7, 4, 2, 0xb3303f);
                return;
            }
            if (_weaponId == "shuriken")
            {
                _air.Bar(shot.X, shot.Y, 11, 3, Brush.Hex(0x3a434d), time * 18);
                _air.Bar(shot.X, shot.Y, 3, 11, Brush.Hex(0x3a434d), time * 18);
                _air.Bar(shot.X, shot.Y, 3, 3, Brush.Hex(0xdbe4ea));
                return;
            }
            Along(-12, 13, 3.5, 0x2a1c12);
            Along(-11, 9, 1.5, 0xf6ead0);
            Along(-3, 4, 2.5, 0xdbe4ea);
        }

        private void DrawBall(Shot shot, float time)
        {
            int dark, color, light;
            switch (shot.Slows ? "ice" : shot.Blow.Substring(shot.Blow.IndexOf(':') + 1))
            {
                case "ice": dark = 0x2a4f86; color = 0x7fd0ff; light = 0xe8fbff; break;
                case "light": dark = 0x8a6a1c; color = 0xffe58a; light = 0xfffbe6; break;
                case "dark": dark = 0x2f2040; color = 0x7a52a8; light = 0xd9b8ff; break;
                case "poison": dark = 0x24502a; color = 0x5fe07a; light = 0xe6ffe0; break;
                case "water": dark = 0x1f4d7a; color = 0x4aa3e0; light = 0xe0f4ff; break;
                case "earth": dark = 0x4a3420; color = 0xb58a5a; light = 0xf0dcb8; break;
                case "thunder": dark = 0x6a5a1c; color = 0xffe26e; light = 0xffffff; break;
                default: dark = 0xa8321c; color = 0xff9a3c; light = 0xffe9a0; break;
            }
            for (var i = 3; i > 0; i--)   // its tail
                _air.Disc(shot.X - shot.SpeedX * .022 * i, shot.Y - shot.SpeedY * .022 * i + Mathf.Sin(time * 30 + i * 2), 5 - i, 5 - i, Brush.Hex(color, .7f - i * .17f));
            _air.Disc(shot.X, shot.Y, 7, 7, Brush.Hex(dark));
            _air.Disc(shot.X, shot.Y, 5, 5, Brush.Hex(color));
            _air.Disc(shot.X - 1, shot.Y - 1, 2.2, 2.2, Brush.Hex(light));
        }

        private void DrawSkull(Shot shot)
        {
            var x = Math.Floor(shot.X);
            var y = Math.Floor(shot.Y);
            void Part(double left, double top, double width, double height, int color, float alpha = 1) => _air.Box(x + left, y + top, width, height, Brush.Hex(color, alpha));
            var back = -Math.Sign(shot.SpeedX);
            Part(back * 8 - 3, -3, 6, 6, 0x5fe07a, .4f);
            Part(back * 13 - 2, -1, 4, 3, 0x3aa05a, .4f);
            Part(-6, -6, 12, 9, 0x12200f);
            Part(-3, 2, 6, 4, 0x12200f);
            Part(-5, -5, 10, 7, 0xd6f7cf);
            Part(-2, 2, 4, 3, 0xd6f7cf);
            Part(-4, -3, 3, 3, 0x1c5a2e);
            Part(1, -3, 3, 3, 0x1c5a2e);
        }
    }
}
