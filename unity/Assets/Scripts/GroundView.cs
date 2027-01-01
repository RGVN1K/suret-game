using System;
using System.Collections.Generic;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// What lies, falls and flies in the arena: coins, the chest, warnings on the ground, shots, stones and the holy fire.
    /// Everything here is drawn from the lists of the rules in every frame, nothing remembers anything.
    /// </summary>
    public sealed class GroundView : MonoBehaviour
    {
        /// <summary>As many pictures as a list needs in this frame. Those left over are hidden and kept for later.</summary>
        private sealed class Pool
        {
            private readonly List<SpriteRenderer> _all = new List<SpriteRenderer>();
            private readonly Transform _parent;
            private readonly Sprite _sprite;
            private readonly int _order;
            private int _used;

            public Pool(Transform parent, Sprite sprite, int order)
            {
                _parent = parent;
                _sprite = sprite;
                _order = order;
            }

            public void Begin() => _used = 0;

            public SpriteRenderer Next()
            {
                if (_used == _all.Count) _all.Add(Stage.NewSprite("Thing", _parent, _order, _sprite));
                var next = _all[_used++];
                next.enabled = true;
                return next;
            }

            public void End()
            {
                for (var i = _used; i < _all.Count; i++) _all[i].enabled = false;
            }
        }

        private readonly List<Pool> _pools = new List<Pool>();
        private readonly List<(RuneStone Stone, SpriteRenderer Picture, SpriteRenderer Ring)> _stones = new List<(RuneStone, SpriteRenderer, SpriteRenderer)>();
        private Pool _coins, _marks, _strips, _rocks, _mud, _balls, _skulls, _shots, _links, _boxes, _webs, _flames, _lava, _stonePool, _pillars, _rings, _bells;
        private ClosingCircle _closing;
        private SpriteRenderer _chest, _chestLid, _fire, _fireGlow, _fireBack, _fireBar;
        private Sprite _litStone, _deadStone;

        public void Show(Fight fight)
        {
            _coins = NewPool(Shapes.Disc(2), Stage.OnGround + 5);
            _marks = NewPool(Shapes.Ring(9, 2, .6f), Stage.OnGround + 1);
            _strips = NewPool(Shapes.Box(), Stage.OnGround + 2);
            _rocks = NewPool(Shapes.Disc(25, .85f), Stage.OnGround + 2);
            _mud = NewPool(Shapes.Disc(46, .8f), Stage.OnGround);
            _lava = NewPool(Shapes.Disc(30, .8f), Stage.OnGround - 1);
            _webs = NewPool(Shapes.Web(60), Stage.OnGround);
            _flames = NewPool(Shapes.Disc(6), Stage.OnGround + 1);
            _pillars = NewPool(FoesView.PropSprite("stonelit"), 0);
            _stonePool = NewPool(Shapes.Disc(16, .85f), Stage.OnGround + 3);
            _balls = NewPool(Shapes.Disc(12), Stage.Overlay - 1);
            _skulls = NewPool(Shapes.Skull(), Stage.Overlay - 1);
            _rings = NewPool(Shapes.Ring(5, 3), Stage.Overlay - 1);
            _bells = NewPool(FoesView.PropSprite("bell"), 0);
            _closing = ClosingCircle.In(transform);
            _shots = NewPool(Shapes.Disc(4), Stage.Overlay - 1);
            _links = NewPool(Shapes.Box(), Stage.Overlay - 2);
            _boxes = NewPool(Shapes.Box(), Stage.Overlay - 1);

            var box = Shapes.Box();
            _chest = Stage.NewSprite("Chest", transform, 0, box);
            _chest.transform.localScale = new Vector3(18, 11, 1);
            _chest.color = new Color32(122, 74, 36, 255);
            _chestLid = Stage.NewSprite("Chest lid", transform, 0, box);
            _chestLid.transform.localScale = new Vector3(20, 4, 1);
            _chestLid.color = new Color32(255, 201, 72, 255);
            ShowGoal(fight.Goal, box);
        }

        private Pool NewPool(Sprite sprite, int order)
        {
            var pool = new Pool(transform, sprite, order);
            _pools.Add(pool);
            return pool;
        }

        private void ShowGoal(Goal goal, Sprite box)
        {
            if (goal.Stones.Count > 0)
            {
                _deadStone = FoesView.PropSprite("stone");
                _litStone = FoesView.PropSprite("stonelit");
                var circle = Shapes.Ring(32, 1.5f);
                foreach (var stone in goal.Stones)
                {
                    var picture = Stage.NewSprite("Rune stone", transform, Stage.Depth(stone.Y + 10), _deadStone);
                    picture.transform.localPosition = Stage.At(stone.X, stone.Y + 12);
                    var ring = Stage.NewSprite("Circle", transform, Stage.OnGround + 1, circle);
                    ring.transform.localPosition = Stage.At(stone.X, stone.Y);
                    _stones.Add((stone, picture, ring));
                }
            }
            if (goal.Task != "guard") return;
            _fireGlow = Stage.NewSprite("Glow", transform, Stage.OnGround, Shapes.Disc(34));
            _fireGlow.transform.localPosition = Stage.At(goal.X, goal.Y);
            _fireGlow.color = new Color(.5f, .82f, 1, .14f);
            _fire = Stage.NewSprite("Holy fire", transform, Stage.Depth(goal.Y + 10), FoesView.PropSprite("fire"));
            _fire.transform.localPosition = Stage.At(goal.X, goal.Y + 14);
            _fireBack = Stage.NewSprite("Back", transform, Stage.Overlay - 1, box);
            _fireBack.color = new Color32(18, 13, 13, 255);
            _fireBack.transform.localPosition = Stage.At(goal.X, goal.Y + 22.5);
            _fireBack.transform.localScale = new Vector3(44, 5, 1);
            _fireBar = Stage.NewSprite("Bar", transform, Stage.Overlay, box);
            _fireBar.color = new Color32(127, 208, 255, 255);
        }

        public void Draw(Fight fight, float time)
        {
            foreach (var pool in _pools) pool.Begin();
            foreach (var coin in fight.Coins) Put(_coins, coin.X, coin.Y, new Color32(255, 210, 94, 255), coin.Value > 1 ? 1.4f : 1);
            foreach (var arrival in fight.Arrivals) Put(_marks, arrival.X, arrival.Y + 5, new Color(1, .35f, .28f, .55f + .35f * Mathf.Sin(time * 16)), 1);
            foreach (var mud in fight.Muds) Put(_mud, mud.X, mud.Y, new Color(.36f, .27f, .18f, .6f * Mathf.Min(1, (float)mud.TimeLeft)), 1);
            DrawTornGround(fight, time);
            foreach (var line in fight.Lines) DrawLine(line);
            foreach (var rock in fight.Rocks)
            {
                var size = (float)rock.Radius / 25;
                Put(_rocks, rock.X, rock.Y, new Color(1, .3f, .2f, .22f), size);
                Put(_rocks, rock.X, rock.Y, new Color(1, .3f, .2f, .35f), size * (1 - (float)(rock.TimeLeft / rock.Lasts)));   // full circle: now
            }
            DrawOrbs(fight);
            foreach (var shot in fight.FoeShots)
            {
                if (shot.IsSound)
                {
                    Put(_rings, shot.X, shot.Y, new Color32(26, 14, 8, 255), 1.35f);
                    Put(_rings, shot.X, shot.Y, new Color32(216, 154, 74, 255), 1);
                    Put(_shots, shot.X - 2, shot.Y - 4, new Color32(255, 233, 176, 255), .35f);
                    continue;
                }
                // The same dark bed and red rim for everything that flies at the hero.
                Put(_shots, shot.X, shot.Y, new Color32(20, 6, 10, 255), 2);
                Put(_shots, shot.X, shot.Y, new Color32(255, 90, 60, 255), 1.65f);
                Put(_shots, shot.X, shot.Y, new Color32(42, 10, 14, 255), 1.3f);
                Put(_shots, shot.X, shot.Y, new Color32(255, 208, 192, 255), .7f);
            }
            foreach (var shot in fight.Shots)
            {
                var wave = Put(_boxes, shot.X, shot.Y, new Color(.9f, .95f, 1, .85f), 1);
                wave.transform.localScale = new Vector3(4, 22, 1);
                wave.transform.localRotation = Stage.Turn(Math.Atan2(shot.SpeedY, shot.SpeedX));
            }
            foreach (var pool in _pools) pool.End();
            DrawChest(fight.Chest, time);
            DrawGoal(fight.Goal, time);
        }

        /// <summary>What a boss does to the ground: webs, flames, cracks full of fire and stones that were not there before.</summary>
        private void DrawTornGround(Fight fight, float time)
        {
            DrawZones(fight, time);
            DrawMounds(fight, time);
            DrawKeeper(fight, time);
            foreach (var pool in fight.Arena.Lava)
            {
                var size = (float)pool.Radius / 30;
                Put(_lava, pool.X, pool.Y, new Color32(29, 18, 16, 255), size * 1.12f);
                Put(_lava, pool.X, pool.Y, new Color32(138, 36, 18, 255), size);
                Put(_lava, pool.X, pool.Y, new Color32(217, 84, 30, 255), size * .82f);
                Put(_lava, pool.X, pool.Y, new Color32(255, 154, 60, 255), size * (.5f + .06f * Mathf.Sin(time * 2 + (float)pool.X)));
            }
            foreach (var patch in fight.Patches)
            {
                var fades = Mathf.Clamp01((float)patch.TimeLeft * 2);
                if (patch.Kind == PatchKind.Web)
                {
                    Put(_webs, patch.X, patch.Y, new Color(.93f, .92f, 1, .5f * fades), (float)patch.Radius / 60);
                    continue;
                }
                for (var i = 0; i < 4; i++)
                {
                    var angle = i * 1.7f + (float)patch.X;
                    var beat = 1 + .35f * Mathf.Sin(time * 11 + i * 2 + (float)patch.Y);
                    var color = i % 2 == 0 ? new Color(1, .45f, .14f, .85f * fades) : new Color(1, .75f, .3f, .85f * fades);
                    Put(_flames, patch.X + Math.Cos(angle) * patch.Radius * .5, patch.Y + Math.Sin(angle) * patch.Radius * .4, color, beat);
                }
            }
            var painted = fight.Arena.Def.Solids;
            foreach (var stone in fight.Arena.Solids)
            {
                if (painted.Contains(stone) || fight.Goal.Task == "stones") continue;
                var size = (float)stone.Radius / 16;
                Put(_stonePool, stone.X, stone.Y + 2, new Color32(20, 16, 22, 255), size * 1.12f);
                Put(_stonePool, stone.X, stone.Y, new Color32(108, 98, 92, 255), size);
                Put(_stonePool, stone.X - 2, stone.Y - 3, new Color32(150, 138, 126, 255), size * .6f);
            }
        }

        /// <summary>Earth that moves: a digger is below it.</summary>
        private void DrawMounds(Fight fight, float time)
        {
            foreach (var foe in fight.Foes)
            {
                if (!foe.IsUnder) continue;
                void Clod(double x, double y, Color color, float width, float height)
                {
                    var clod = Put(_strips, foe.X + x, foe.Y + y, color, 1);
                    clod.transform.localScale = new Vector3(width, height, 1);
                    clod.transform.localRotation = Quaternion.identity;
                }
                Clod(0, 4.5, new Color32(43, 29, 20, 255), 18, 5);
                for (var i = 0; i < 4; i++) Clod(-6 + i * 4 + Mathf.Sin(time * 20 + i) * 1.5f, 1 - i % 2 * 3, new Color32(107, 74, 47, 255), 4, 4);
            }
        }

        /// <summary>The circle a sentry swore to, a bell that lies where it fell, and the night that closes in at the end.</summary>
        private void DrawKeeper(Fight fight, float time)
        {
            _closing.Draw(fight.CircleRadius, time);
            var boss = fight.Boss;
            if (boss == null || !boss.Alive) return;
            if (boss.BellIsDown && boss.Pose != BossPose.Walk) Put(_bells, boss.BellX, boss.BellY + 14, Color.white, 1).sortingOrder = Stage.Depth(boss.BellY + 12);
            if (!boss.HasPost) return;
            const float reach = 66;
            const int lamps = 48;
            var near = Geometry.Distance(boss.X, boss.Y, boss.PostX, boss.PostY) / 54;
            Put(_lava, boss.PostX, boss.PostY + 16, new Color(.9f, .25f, .35f, .13f), reach / 30);
            for (var i = 0; i < lamps; i++)   // they light up one after the other while his oath grows
            {
                var angle = i * Math.PI * 2 / lamps - Math.PI / 2;
                var on = i / (double)lamps < boss.Oath;
                var color = near > .7 && Mathf.Sin(time * 22) > 0 ? Color.white : on ? new Color32(255, 90, 106, 255) : (Color)new Color32(138, 58, 74, 255);
                Put(_strips, boss.PostX + Math.Cos(angle) * reach, boss.PostY + 16 + Math.Sin(angle) * reach * .8, color, on ? 4.5f : 2).transform.localRotation = Quaternion.identity;
            }
        }

        /// <summary>What the hero left behind: burning ground and a pillar of runes.</summary>
        private void DrawZones(Fight fight, float time)
        {
            foreach (var zone in fight.Zones)
            {
                var fades = Mathf.Clamp01((float)zone.TimeLeft * 2);
                if (zone.Kind == ZoneKind.Pillar)
                {
                    Put(_pillars, zone.X, zone.Y + 4, new Color(1, 1, 1, fades), .8f).sortingOrder = Stage.Depth(zone.Y);
                    continue;
                }
                var size = (float)zone.Radius / 30;
                Put(_lava, zone.X, zone.Y, new Color(1, .47f, .16f, .32f * fades), size);
                for (var i = 0; i < 7; i++)
                {
                    var angle = i * 2.4 + zone.X;
                    var away = zone.Radius * (.2 + i * .1);
                    Put(_strips, zone.X + Math.Cos(angle) * away, zone.Y + Math.Sin(angle) * away * .8 - Mathf.Repeat(time * 9 + i * 3, 7), new Color(1, .71f, .28f, fades), 2).transform.localRotation = Quaternion.identity;
                }
            }
        }

        private static SpriteRenderer Put(Pool pool, double x, double y, Color color, float size)
        {
            var thing = pool.Next();
            thing.transform.localPosition = Stage.At(x, y);
            thing.transform.localScale = Vector3.one * size;
            thing.color = color;
            return thing;
        }

        /// <summary>The ground turns red along the way, and fills up until the arrow flies.</summary>
        private void DrawLine(WarningLine line)
        {
            void Strip(double length, float alpha)
            {
                var strip = Put(_strips, line.X + Math.Cos(line.Angle) * length / 2, line.Y + Math.Sin(line.Angle) * length / 2, new Color(1, .32f, .24f, alpha), 1);
                strip.transform.localScale = new Vector3((float)length, (float)line.Width, 1);
                strip.transform.localRotation = Stage.Turn(line.Angle);
            }
            Strip(line.Length, .2f);
            Strip(line.Length * (1 - line.TimeLeft / line.Lasts), .3f);
        }

        private void DrawOrbs(Fight fight)
        {
            foreach (var orb in fight.Orbs)
            {
                if (orb.Skull)
                {
                    Put(_skulls, orb.X, orb.Y, new Color32(226, 216, 240, 255), 1);
                    continue;
                }
                for (var i = 1; i < 6; i++)   // the links of the chain
                    Put(_links, fight.Hero.X + (orb.X - fight.Hero.X) * i / 6, fight.Hero.Y + (orb.Y - fight.Hero.Y) * i / 6, new Color32(150, 146, 156, 255), 2.4f);
                Put(_balls, orb.X, orb.Y, new Color32(44, 40, 50, 255), (float)orb.Size / 12);
                Put(_balls, orb.X - 2, orb.Y - 2, new Color32(140, 138, 150, 255), (float)orb.Size / 12 * .6f);
            }
        }

        private void DrawChest(Chest chest, float time)
        {
            _chest.enabled = _chestLid.enabled = chest != null && (chest.TimeLeft > 4 || (int)(time * 6) % 2 == 0);   // blinks before it goes
            if (chest == null) return;
            _chest.transform.localPosition = Stage.At(chest.X, chest.Y);
            _chestLid.transform.localPosition = Stage.At(chest.X, chest.Y - 6);
            _chest.sortingOrder = Stage.Depth(chest.Y) - 1;
            _chestLid.sortingOrder = Stage.Depth(chest.Y);
        }

        private void DrawGoal(Goal goal, float time)
        {
            foreach (var (stone, picture, ring) in _stones)
            {
                picture.sprite = stone.Lit ? _litStone : _deadStone;
                var part = (float)(stone.Charge / Goal.StoneTakes);
                ring.color = stone.Lit ? new Color(1, .85f, .4f, .9f) : new Color(.45f, .85f, .8f, .4f + .55f * part);
                ring.transform.localScale = Vector3.one * (stone.Lit || part <= 0 ? 1 : 1 - .35f * part);   // closes in while he waits
            }
            if (_fire == null) return;
            var burns = goal.Hp > 0;
            _fire.enabled = _fireGlow.enabled = _fireBack.enabled = _fireBar.enabled = burns;
            if (!burns) return;
            _fire.color = goal.HurtFor > 0 ? new Color(1, .7f, .6f) : Color.white;
            _fire.transform.localScale = new Vector3(1, 1 + .03f * Mathf.Sin(time * 9), 1);
            var width = 42 * (float)(goal.Hp / goal.MaxHp);
            _fireBar.transform.localScale = new Vector3(width, 3, 1);
            _fireBar.transform.localPosition = Stage.At(goal.X - 21 + width / 2, goal.Y + 22.5);
        }
    }
}
