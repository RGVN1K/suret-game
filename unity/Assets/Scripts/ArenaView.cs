using System.Collections.Generic;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>The painted village: ground, houses one can walk behind, the dark frame of trees, and embers in the air.</summary>
    public sealed class ArenaView : MonoBehaviour
    {
        private const int EmberCount = 22;

        private readonly List<(PropDef Def, SpriteRenderer Renderer)> _props = new List<(PropDef, SpriteRenderer)>();
        private readonly List<SpriteRenderer> _embers = new List<SpriteRenderer>();

        public void Show(Fight fight)
        {
            var name = "Art/village" + fight.Variant + "_";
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
            for (var i = 0; i < EmberCount; i++)
            {
                var ember = Stage.NewSprite("Ember", transform, Stage.Overlay + 1, box);
                ember.transform.localScale = Vector3.one * (1 + i % 2);
                ember.color = i % 3 == 0 ? new Color32(255, 182, 72, 220) : new Color32(255, 122, 46, 200);
                _embers.Add(ember);
            }
        }

        public void Draw(HeroBody hero, float time)
        {
            // A big house turns half transparent while the hero is behind it, so he is never lost.
            foreach (var (def, renderer) in _props)
            {
                var behind = def.Width * def.Height > 700 && hero.Y < def.Ground - 8 && hero.Y + 6 > def.Y && hero.X > def.X + 3 && hero.X < def.X + def.Width - 3;
                renderer.color = new Color(1, 1, 1, behind ? .42f : 1);
            }
            for (var i = 0; i < _embers.Count; i++)
            {
                var x = Mathf.Repeat(i * 137.5f + Mathf.Sin(time * .9f + i) * 14, Stage.Width);
                var y = Stage.Height - Mathf.Repeat(i * 71.3f + time * (9 + i % 5 * 4), Stage.Height);
                _embers[i].transform.localPosition = Stage.At(x, y);
            }
        }

        private static Sprite Whole(string file)
        {
            var picture = Resources.Load<Texture2D>(file);
            return Sprite.Create(picture, new Rect(0, 0, picture.width, picture.height), new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
        }
    }
}
