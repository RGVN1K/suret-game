using System;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// The sin of each hero, seen on his body: flames, a sheath that fills, a sack that grows. One layer lies behind him
    /// and one in front, so the player reads it without looking at a bar.
    /// </summary>
    public sealed class SinView : MonoBehaviour
    {
        private Brush _behind, _before;

        public void Show()
        {
            _behind = new Brush(transform, Stage.OnGround + 4);
            _before = new Brush(transform, Stage.Overlay - 3);
        }

        /// <summary>The color of a sin, for its bar.</summary>
        public static Color ColorOf(string hero)
        {
            switch (hero)
            {
                case "barbarian": return Brush.Hex(0xff5a3c);
                case "warlock": return Brush.Hex(0xa06bff);
                case "samurai": return Brush.Hex(0x8fe0ff);
                case "ranger": return Brush.Hex(0xff6a8a);
                case "assassin": return Brush.Hex(0xd05aff);
                case "paladin": return Brush.Hex(0xffe27a);
                case "mage": return Brush.Hex(0x7fd0ff);
                case "battlemage": return Brush.Hex(0xff9a3c);
                case "priest": return Brush.Hex(0xfff0b8);
                case "druid": return Brush.Hex(0x8fdc5a);
                case "dwarf": return Brush.Hex(0xffc23c);
                default: return Brush.Hex(0x6ea8fa);
            }
        }

        /// <summary>What the bar says. "Hot" means: now it matters.</summary>
        public static string Say(Fight fight, out bool hot)
        {
            var hero = fight.Hero;
            var sin = fight.SinNow;
            var name = fight.Climb.Loadout.Hero.Sin.Name.En;
            hot = sin >= 1;
            switch (fight.Climb.Loadout.HeroId)
            {
                case "knight": return !hero.HasPost ? "No watch" : hot ? "Watch full" : name;
                case "mage": return hot ? "LET GO!" : hero.Brew > 0 ? "Growing" : name;
                case "ranger": return hot ? "Hunt locked" : name;
                case "dwarf": return hot ? "Burden full" : name;
                case "samurai": return hot ? "Sheath full" : name;
                case "assassin":
                    hot = hero.Chain > 2 && hero.ChainFor < 1;
                    return hero.Chain > 0 ? name + " " + hero.Chain : name;
                case "battlemage":
                    hot = false;
                    return "Sword " + Mathf.RoundToInt((float)hero.Steel * 100) + " · Spell " + Mathf.RoundToInt((float)hero.Rune * 100);
                case "warlock":
                    hot = hero.Debt >= hero.Hp;
                    return name + " " + Mathf.CeilToInt((float)hero.Debt);
                case "barbarian":
                    hot = hero.WildFor > 0;
                    return hot ? "Frenzy" : name;
                case "paladin": return name + " " + hero.Guilty;
                case "priest": return name + " " + hero.Faith;
                default:
                    hot = fight.Rotting;
                    return hot ? "Rotting!" : name;
            }
        }

        public void Draw(Fight fight, HeroView body, float time)
        {
            _behind.Begin();
            _before.Begin();
            if (!fight.Hero.Dead)
            {
                var x = body.Place.x;
                var y = body.Place.y;
                var sin = (float)fight.SinNow;
                Say(fight, out var hot);
                switch (fight.Climb.Loadout.HeroId)
                {
                    case "mage" when fight.Hero.Brew > 0: DrawSpell(fight, x, y, sin, hot, time); break;
                    case "battlemage": DrawHands(fight.Hero, x, y, time); break;
                    case "priest": DrawFaith(fight.Hero.Faith, x, y, time); break;
                    case "assassin": DrawChain(fight.Hero.Chain, x, y, hot && Mathf.Sin(time * 22) > 0); break;
                    case "barbarian" when sin > .03f: DrawFlames(x, y, hot ? 1 : sin, hot, time); break;
                    case "samurai" when sin > .03f: DrawSheath(x, y, sin, hot, time); break;
                    case "dwarf" when sin > .03f: DrawSack(x, y, fight.Hero.Face, sin, time); break;
                    case "warlock" when sin > .03f: DrawDebt(x, y, sin, hot, time); break;
                }
                if (fight.Hero.Petals > 0) DrawPetals(fight.Hero, x, y, time);
                DrawAct(fight.Hero, x, y, time);
            }
            _behind.End();
            _before.End();
        }

        private void DrawSpell(Fight fight, float x, float y, float sin, bool hot, float time)
        {
            var reach = 52 * fight.Now.Area * (1 + .85 * sin);
            for (var i = 0; i < 28; i++)   // how far it would burst now
            {
                var angle = i * Math.PI / 14 + time * 1.5;
                _behind.Bar(x + Math.Cos(angle) * reach, y + 8 + Math.Sin(angle) * reach * .85, 3, 3, Brush.Hex(hot ? 0xff6a4a : 0x7fd0ff, .6f));
            }
            var size = 3 + 9 * sin + (hot ? Mathf.Sin(time * 40) * 2 : 0);
            var handX = x + fight.Hero.Face * (18 + size) + (hot ? Mathf.Sin(time * 55) * 2 : 0);
            var handY = y - 4;
            _before.Disc(handX, handY, size * 1.35, size * 1.35, Brush.Hex(0x0d1830));
            _before.Disc(handX, handY, size * 1.1, size * 1.1, Brush.Hex(hot ? 0xc8321e : 0x2f6fc0));
            _before.Disc(handX, handY, size * .75, size * .75, Brush.Hex(hot ? 0xffb648 : 0x7fd0ff));
            _before.Disc(handX, handY, size * .4, size * .4, Color.white);
            for (var i = 0; i < 4 + 8 * sin; i++)
            {
                var away = size + 22 * (1 - Mathf.Repeat(time * 1.7f + i * .27f, 1));
                _before.Box(handX + Math.Cos(i * 2.4) * away, handY + Math.Sin(i * 2.4) * away, 2, 2, Brush.Hex(hot ? 0xffe9a0 : 0xc8f0ff));
            }
        }

        /// <summary>A diamond of steel and a ball of magic circle him, each as big as it is full.</summary>
        private void DrawHands(HeroBody hero, float x, float y, float time)
        {
            void Hand(double full, double angle, int color, bool steel)
            {
                if (full < .05) return;
                var brush = Math.Sin(angle) > 0 ? _before : _behind;
                double handX = x + Math.Cos(angle) * 20, handY = y - 6 + Math.Sin(angle) * 8, size = 2 + Math.Round(full * 4);
                var shine = full >= .6 && Mathf.Sin(time * 14) > 0 ? Color.white : Brush.Hex(color);
                if (steel)
                {
                    brush.Bar(handX, handY, size * 1.4 + 2, size * 1.4 + 2, Brush.Hex(0x140e18), Math.PI / 4);
                    brush.Bar(handX, handY, size * 1.4, size * 1.4, shine, Math.PI / 4);
                }
                else
                {
                    brush.Disc(handX, handY, size + 1, size + 1, Brush.Hex(0x140e18));
                    brush.Disc(handX, handY, size, size, shine);
                }
                brush.Bar(handX, handY, Math.Max(1, size - 3), Math.Max(1, size - 3), Brush.Hex(0xfff6e0));
            }
            Hand(hero.Steel, time * 2.2, 0xff9a3c, true);
            Hand(hero.Rune, time * 2.2 + Math.PI, 0x7fb4ff, false);
        }

        private void DrawFaith(int faith, float x, float y, float time)
        {
            for (var i = 0; i < faith; i++)
            {
                var angle = -Math.PI / 2 + (i - (faith - 1) / 2.0) * .42;
                double lightX = x + Math.Cos(angle) * 24, lightY = y - 22 + Math.Sin(angle) * 18;
                _before.Box(lightX - 2, lightY - 2, 5, 5, Brush.Hex(0x5a4316));
                _before.Box(lightX - 1, lightY - 1 + Mathf.Sin(time * 4 + i), 3, 3, Brush.Hex(0xfff0b8));
            }
        }

        private void DrawChain(int links, float x, float y, bool blinks)
        {
            for (var i = 0; i < links; i++)
            {
                var angle = -Math.PI / 2 + (i - (links - 1) / 2.0) * .42;
                double linkX = x + Math.Cos(angle) * 26, linkY = y - 14 + Math.Sin(angle) * 26;
                _before.Box(linkX - 2, linkY - 2, 6, 6, Brush.Hex(0x1c0f24));
                _before.Box(linkX - 1, linkY - 1, 4, 4, blinks ? Color.white : Brush.Hex(0xd05aff));
            }
        }

        private void DrawFlames(float x, float y, float rage, bool hot, float time)
        {
            const int tongues = 9;
            void Layer(float size, int color)
            {
                for (var i = 0; i < tongues; i++)
                {
                    var aside = i - (tongues - 1) / 2f;
                    var tall = (10 + (hot ? 52 : 34) * rage) * size * (1 - Mathf.Abs(aside) / tongues) * (.7f + .3f * Mathf.Sin(time * 11 + i * 2.1f));
                    _behind.Box(x + aside * (hot ? 6 : 5) - 3, y + 14 - tall, hot ? 7 : 6, tall, Brush.Hex(color));
                }
            }
            if (hot)
            {
                Layer(1, 0x8a1c12);
                Layer(.72f, 0xe0431f);
                Layer(.42f, 0xffb648);
            }
            else
            {
                Layer(1, 0x6e1a12);
                Layer(.6f, 0xc8451f);
            }
            for (var i = 0; i < 3 + 9 * rage; i++)
            {
                var rises = Mathf.Repeat(time * (1 + i % 3 * .35f) + i * .37f, 1);
                var size = rises < .5f ? 3 : 2;
                _before.Box(x + Mathf.Sin(i * 2.4f + time) * 15, y + 8 - rises * 46, size, size, Brush.Hex(rises < .3f ? 0xffe9a0 : rises < .65f ? 0xff9a3c : 0xc8321e, 1 - rises));
            }
        }

        private void DrawSheath(float x, float y, float full, bool hot, float time)
        {
            const int parts = 40;
            var light = hot ? Mathf.Sin(time * 12) > 0 ? Color.white : Brush.Hex(0x8fe0ff) : Brush.Hex(0x5f9fbd);
            for (var i = 0; i < parts; i++)
            {
                var angle = -Math.PI / 2 + i * 2 * Math.PI / parts;
                _behind.Bar(x + Math.Cos(angle) * 20, y + 14 + Math.Sin(angle) * 9, 4, 3, i < full * parts ? light : Brush.Hex(0x22303a));
            }
            for (var i = 0; hot && i < 3; i++)
            {
                var rises = Mathf.Repeat(time * .8f + i / 3f, 1);
                _before.Box(x + Math.Cos(i * 2.1 + time) * 18, y + 6 - rises * 34, 1, 5, Brush.Hex(0xe8fbff, 1 - rises));
            }
        }

        private void DrawSack(float x, float y, int face, float full, float time)
        {
            var size = 4 + 7 * full;
            float sackX = x - face * 14, sackY = y - 2 - size * .4f;
            _behind.Disc(sackX, sackY, size + 2, size + 3, Brush.Hex(0x120d0d));
            _behind.Disc(sackX, sackY, size, size + 1, Brush.Hex(0x7a5a34));
            _behind.Disc(sackX - size * .25, sackY - size * .2, size * .55, size * .6, Brush.Hex(0xa37d4c));
            _behind.Box(sackX - 3, sackY - size - 3, 6, 3, Brush.Hex(0x5a4128));
            for (var i = 0; full > .35f && i < 3 + 4 * full; i++) _behind.Box(sackX - size * .6 + i * size * .22, sackY - size - 3 - i % 2 * 2, 3, 3, Brush.Hex(i % 2 > 0 ? 0xffd25e : 0xe0a030));
            for (var i = 0; i < full * 6; i++)
            {
                var falls = Mathf.Repeat(time * 1.3f + i * .31f, 1);
                if (falls < .5f) _before.Box(sackX + Math.Sin(i * 3.1) * size, sackY - size + i % 3 * 3 + falls * 8, 2, 2, Brush.Hex(falls < .2f ? 0xfff3c0 : 0xffd25e));
            }
        }

        /// <summary>Links of a chain that grows with what he owes, and turns red when it is more than his life.</summary>
        private void DrawDebt(float x, float y, float debt, bool hot, float time)
        {
            var links = Mathf.CeilToInt(debt * 14);
            var color = hot && Mathf.Sin(time * 14) > 0 ? 0xff5a5a : 0xa06bff;
            for (var i = 0; i < links; i++)
            {
                var angle = i * Math.PI * 2 / Math.Max(6, links) + time * (hot ? 1.8 : .7);
                var depth = Math.Sin(angle);
                var brush = depth > 0 ? _before : _behind;
                double linkX = x + Math.Cos(angle) * 21, linkY = y - 6 + depth * 8;
                brush.Box(linkX - 2, linkY - 3, 5, 6, Brush.Hex(0x1a0f26));
                brush.Box(linkX - 1, linkY - 2, 3, 4, Brush.Hex(color));
                if (i % 2 > 0) brush.Box(linkX, linkY - 1, 1, 2, Brush.Hex(0xefe0ff));
            }
            for (var i = 0; i < debt * 5; i++)
            {
                var falls = Mathf.Repeat(time * .9f + i * .23f, 1);
                _before.Box(x + Mathf.Sin(i * 2.7f) * 10, y - 20 + falls * 34, 2, 3, Brush.Hex(color, 1 - falls));
            }
        }

        private void DrawPetals(HeroBody hero, float x, float y, float time)
        {
            var ends = hero.PetalsFor < 1.5 && Mathf.Sin(time * 18) > 0;
            _before.Ring(x, y - 8, 34, 27, ends ? new Color(1, 1, 1, .3f) : Brush.Hex(0x8fdc5a, .3f));
            for (var i = 0; i < hero.Petals; i++)
            {
                var angle = time * 2.6 + i * 2 * Math.PI / hero.Petals;
                double petalX = Math.Round(x + Math.Cos(angle) * 34), petalY = Math.Round(y - 8 + Math.Sin(angle) * 27);
                var color = new[] { 0xff9ac0, 0xffd25e, 0xfff0f4 }[i % 3];
                _before.Box(petalX - 4, petalY - 3, 9, 7, Brush.Hex(0x1c1420));
                _before.Box(petalX - 3, petalY - 4, 7, 9, Brush.Hex(0x1c1420));
                _before.Box(petalX - 3, petalY - 1, 7, 3, Brush.Hex(color));
                _before.Box(petalX - 1, petalY - 3, 3, 7, Brush.Hex(color));
                _before.Box(petalX, petalY, 1, 1, Brush.Hex(color == 0xffd25e ? 0xff9ac0 : 0xffd25e));
            }
        }

        /// <summary>A second skill that lasts a while.</summary>
        private void DrawAct(HeroBody hero, float x, float y, float time)
        {
            switch (hero.Act)
            {
                case Act.Wall: _before.Ring(x, y, 30, 30, Brush.Hex(0xc9d2d8, .6f + .3f * Mathf.Sin(time * 12))); break;
                case Act.Parry:
                    _before.Ring(x, y - 4, 24, 24, Color.white);
                    _behind.Ring(x, y, 82, 82, Brush.Hex(0x8fe0ff, .35f));
                    break;
                case Act.Dome:
                    _behind.Disc(x, y, 62, 62, Brush.Hex(0x5aa0ff, .13f));
                    _before.Ring(x, y, 62, 62, Brush.Hex(0x9fd0ff, .8f));
                    for (var i = 0; i < 6; i++) _before.Bar(x + Math.Cos(time + i * Math.PI / 3) * 62, y + Math.Sin(time + i * Math.PI / 3) * 62, 6, 6, Brush.Hex(0xe0f0ff), time * 2 + i);
                    break;
                case Act.Drain: _behind.Ring(x, y, 92, 92, Brush.Hex(0xe5484d, .4f)); break;
                case Act.Sleep:
                    _before.Ring(x, y, 28, 28, Brush.Hex(0x8fdc5a, .7f));
                    for (var i = 0; i < 3; i++)
                    {
                        var rises = Mathf.Repeat(time * .7f + i / 3f, 1);
                        _before.Bar(x + 12 + rises * 8, y - 24 - rises * 16, 5, 5, Brush.Hex(0xe6ffe0, 1 - rises), Math.PI / 4);
                    }
                    break;
                case Act.Gust:
                    for (var i = 0; i < 5; i++)
                    {
                        var blows = Mathf.Repeat(time * 2.4f + i * .2f, 1);
                        _before.Box(x - 26 + blows * 52, y - 18 + i * 8, 12, 1.5, Brush.Hex(0xd8f6e0, Mathf.Sin(blows * Mathf.PI)));
                    }
                    break;
                case Act.Draw: _before.Bar(x, y - 6, 40 * (1 - hero.ActFor / .45) + 2, 2, Color.white); break;
            }
        }
    }
}
