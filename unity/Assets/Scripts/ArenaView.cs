using System.Collections.Generic;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>A painted place: ground, houses and trees one can walk behind, the dark frame around it, and what drifts through the air.</summary>
    public sealed class ArenaView : MonoBehaviour
    {

        private readonly List<(PropDef Def, SpriteRenderer Renderer)> _props = new List<(PropDef, SpriteRenderer)>();
        private readonly List<SpriteRenderer> _leaves = new List<SpriteRenderer>();
        private bool _rises;

        public void Show(Fight fight)
        {
            var road = fight.Climb.Road;
            var name = Stage.PlaceOf(fight.Climb);
            Stage.NewSprite("Ground", transform, Stage.Ground, Whole(name + "ground"));
            Stage.NewSprite("Frame", transform, Stage.Overlay, Whole(name + "frame"));

            var sheet = Resources.Load<Texture2D>(name + "props");
            foreach (var prop in fight.Arena.Def.Props)
            {
                var area = new Rect(prop.SheetX, sheet.height - prop.SheetY - prop.Height, prop.Width, prop.Height);
                var sprite = Sprite.Create(sheet, area, new Vector2(0, 1), 1, 0, SpriteMeshType.FullRect);
                var renderer = Stage.NewSprite("Prop", transform, Stage.Depth(prop.Ground - 8), sprite);
                renderer.transform.localPosition = Stage.At(prop.X, prop.Y);
                _props.Add((prop, renderer));
            }

            var box = Shapes.Box();
            var colors = fight.Arena.Def.LeafColors;
            for (var i = 0; i < fight.Arena.Def.Leaves && colors.Count > 0; i++)
            {
                var leaf = Stage.NewSprite("Leaf", transform, Stage.Overlay + 1, box);
                leaf.transform.localScale = Vector3.one * (1 + i % 2);
                ColorUtility.TryParseHtmlString(colors[i % colors.Count], out var color);
                leaf.color = color;
                _leaves.Add(leaf);
            }
            _rises = road.Place == "village";   // embers go up, leaves come down
            DrawBorder(box);
        }

        /// <summary>Hides whatever hangs over the edge of the arena, and draws a thin golden line around it.</summary>
        private void DrawBorder(Sprite box)
        {
            const float far = 600, line = 1.3f;
            void Bar(float x, float y, float width, float height, Color color, int order)
            {
                var bar = Stage.NewSprite("Border", transform, order, box);
                bar.transform.localPosition = Stage.At(x + width / 2, y + height / 2);
                bar.transform.localScale = new Vector3(width, height, 1);
                bar.color = color;
            }
            Bar(-far, -far, Stage.Width + far * 2, far, Ui.Ink, Stage.Border);
            Bar(-far, Stage.Height, Stage.Width + far * 2, far, Ui.Ink, Stage.Border);
            Bar(-far, -far, far, Stage.Height + far * 2, Ui.Ink, Stage.Border);
            Bar(Stage.Width, -far, far, Stage.Height + far * 2, Ui.Ink, Stage.Border);
            var gold = new Color32(201, 162, 74, 255);
            Bar(-line, -line, Stage.Width + line * 2, line, gold, Stage.Border + 1);
            Bar(-line, Stage.Height, Stage.Width + line * 2, line, gold, Stage.Border + 1);
            Bar(-line, 0, line, Stage.Height, gold, Stage.Border + 1);
            Bar(Stage.Width, 0, line, Stage.Height, gold, Stage.Border + 1);
        }

        public void Draw(Fight fight, float time)
        {
            var hero = fight.Hero;
            if (fight.IsBossRound) HideTheCrushed(fight.Arena);
            // A big house turns half transparent while the hero is behind it, so he is never lost.
            foreach (var (def, renderer) in _props)
            {
                var behind = def.Width * def.Height > 700 && hero.Y < def.Ground - 8 && hero.Y + 6 > def.Y && hero.X > def.X + 3 && hero.X < def.X + def.Width - 3;
                renderer.color = new Color(1, 1, 1, behind ? .42f : 1);
            }
            for (var i = 0; i < _leaves.Count; i++)
            {
                var x = Mathf.Repeat(i * 137.5f + Mathf.Sin(time * .9f + i) * 14, Stage.Width);
                var way = Mathf.Repeat(i * 71.3f + time * (9 + i % 5 * 4), Stage.Height);
                var y = _rises ? Stage.Height - way : way;
                _leaves[i].transform.localPosition = Stage.At(x, y);
            }
        }

        /// <summary>A rock a boss walked through is gone from the picture too.</summary>
        private void HideTheCrushed(Arena arena)
        {
            foreach (var solid in arena.Def.Solids)
            {
                if (arena.Solids.Contains(solid)) continue;
                foreach (var (def, renderer) in _props)
                    if (solid.X > def.X && solid.X < def.X + def.Width && solid.Y > def.Y && solid.Y < def.Y + def.Height) renderer.enabled = false;
            }
        }

        private static Sprite Whole(string file)
        {
            var picture = Resources.Load<Texture2D>(file);
            return Sprite.Create(picture, new Rect(0, 0, picture.width, picture.height), new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
        }
    }
}
