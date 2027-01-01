using System.Collections.Generic;
using System.Linq;
using Suret.Data;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>The sheet with all cut-outs, read once when the game starts.</summary>
    public static class WardrobeFile
    {
        public static Wardrobe Read()
        {
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            picture.LoadImage(Resources.Load<TextAsset>("suret-wardrobe.png").bytes);
            int width = picture.width, height = picture.height;
            var colors = picture.GetPixels32();
            Object.Destroy(picture);
            var pixels = new uint[colors.Length];
            for (var i = 0; i < colors.Length; i++)   // Unity counts lines from the bottom, the tables from the top
            {
                var color = colors[(height - 1 - i / width) * width + i % width];
                pixels[i] = (uint)(color.r | color.g << 8 | color.b << 16 | color.a << 24);
            }
            return new Wardrobe(Resources.Load<TextAsset>("suret-wardrobe").text, pixels, width);
        }
    }

    /// <summary>
    /// The frames of one hero in the clothes he wears in this fight. Each is drawn when it is needed for the first time,
    /// because most of the hundreds that are possible never show up.
    /// </summary>
    public sealed class HeroDrawings
    {
        private const int Most = 160, ThrownAway = 60;

        public sealed class Drawing
        {
            public Sprite Body, Thin, Thick;
            internal int UsedAt;
        }

        private readonly Wardrobe.Outfit _outfit;
        private readonly Dictionary<(string, int, int), Drawing> _drawings = new Dictionary<(string, int, int), Drawing>();
        private int _uses;

        public HeroDrawings(Wardrobe.Outfit outfit) => _outfit = outfit;

        public HeroShape Shape => _outfit.Shape;
        public string Style => _outfit.Style;

        /// <param name="step">Where the legs are in their walk. Below zero: he stands.</param>
        public Drawing Take(string pose, int frame, int step)
        {
            var key = (pose, frame, step);
            if (!_drawings.TryGetValue(key, out var drawing))
            {
                if (_drawings.Count >= Most) ThrowSomeAway();
                _drawings.Add(key, drawing = Make(_outfit.Draw(pose, frame, step)));
            }
            drawing.UsedAt = ++_uses;
            return drawing;
        }

        public void Destroy()
        {
            foreach (var drawing in _drawings.Values) Forget(drawing);
            _drawings.Clear();
        }

        private static Drawing Make(uint[] pixels)
        {
            const int width = Wardrobe.Width, height = Wardrobe.Height;
            var colors = new Color32[pixels.Length];
            for (var i = 0; i < pixels.Length; i++)
            {
                var pixel = pixels[i];
                colors[(height - 1 - i / width) * width + i % width] = new Color32((byte)pixel, (byte)(pixel >> 8), (byte)(pixel >> 16), (byte)(pixel >> 24));
            }
            return new Drawing { Body = Cut(colors), Thin = Cut(Sheet.Outline(colors, width, height, 1)), Thick = Cut(Sheet.Outline(colors, width, height, 2)) };
        }

        private static Sprite Cut(Color32[] colors)
        {
            var picture = Shapes.Picture(Wardrobe.Width, Wardrobe.Height, colors);
            var feet = new Vector2((float)Wardrobe.FeetX / Wardrobe.Width, 1 - (float)Wardrobe.FeetY / Wardrobe.Height);
            return Sprite.Create(picture, new Rect(0, 0, picture.width, picture.height), feet, 1, 0, SpriteMeshType.FullRect);
        }

        private void ThrowSomeAway()
        {
            foreach (var old in _drawings.OrderBy(drawing => drawing.Value.UsedAt).Take(ThrownAway).ToList())
            {
                Forget(old.Value);
                _drawings.Remove(old.Key);
            }
        }

        private static void Forget(Drawing drawing)
        {
            foreach (var sprite in new[] { drawing.Body, drawing.Thin, drawing.Thick })
            {
                Object.Destroy(sprite.texture);
                Object.Destroy(sprite);
            }
        }
    }
}
