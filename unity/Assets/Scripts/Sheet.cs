using System.Collections.Generic;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>A picture cut into equal frames. The pivot of each frame is where the feet are.</summary>
    public sealed class Sheet
    {
        private readonly Sprite[,] _frames;
        private readonly Sprite[,] _white;
        private System.Action _drawRings;
        private readonly Dictionary<Sprite, (Sprite Thin, Sprite Thick)> _rings = new Dictionary<Sprite, (Sprite, Sprite)>();

        /// <param name="feetX">Feet inside a frame, in pixels from the left.</param>
        /// <param name="feetY">Feet inside a frame, in pixels from the top.</param>
        /// <param name="rows">How many rows to cut; the second row of foes holds only their eyes.</param>
        public Sheet(string file, int frameWidth, int frameHeight, int feetX, int feetY, int rows)
        {
            var picture = Resources.Load<Texture2D>("Art/" + file);
            var columns = picture.width / frameWidth;
            _frames = Cut(picture, frameWidth, frameHeight, feetX, feetY, rows, columns);
            _white = Cut(Whiten(picture), frameWidth, frameHeight, feetX, feetY, rows, columns);
            _drawRings = () =>
            {
                var thin = Cut(Ring(picture, 1), frameWidth, frameHeight, feetX, feetY, rows, columns);
                var thick = Cut(Ring(picture, 2), frameWidth, frameHeight, feetX, feetY, rows, columns);
                for (var row = 0; row < rows; row++)
                    for (var column = 0; column < columns; column++) _rings[_frames[row, column]] = _rings[_white[row, column]] = (thin[row, column], thick[row, column]);
            };
        }

        /// <summary>A white line around the body of a frame, to be tinted. Null: this frame is not from here.</summary>
        public Sprite RingOf(Sprite frame, bool thick)
        {
            _drawRings?.Invoke();   // only when somebody asks: a boss never does, and its sheets are big
            _drawRings = null;
            return _rings.TryGetValue(frame, out var ring) ? thick ? ring.Thick : ring.Thin : null;
        }

        public Sprite Frame(int row, int column, bool white = false) => (white ? _white : _frames)[row, column];

        private static Sprite[,] Cut(Texture2D picture, int width, int height, int feetX, int feetY, int rows, int columns)
        {
            var frames = new Sprite[rows, columns];
            var pivot = new Vector2((float)feetX / width, 1 - (float)feetY / height);
            for (var row = 0; row < rows; row++)
                for (var column = 0; column < columns; column++)
                {
                    var area = new Rect(column * width, picture.height - (row + 1) * height, width, height);
                    frames[row, column] = Sprite.Create(picture, area, pivot, 1, 0, SpriteMeshType.FullRect);
                }
            return frames;
        }

        /// <summary>Lets the body grow by some pixels, first sideways, then up and down, and cuts the body itself out again.</summary>
        private static Texture2D Ring(Texture2D picture, int width) => Shapes.Picture(picture.width, picture.height, Outline(picture.GetPixels32(), picture.width, picture.height, width));

        public static Color32[] Outline(Color32[] pixels, int w, int h, int width)
        {
            var wide = new bool[pixels.Length];
            var grown = new Color32[pixels.Length];
            for (var i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a < 128) continue;
                var x = i % w;
                for (var side = Mathf.Max(-width, -x); side <= width && x + side < w; side++) wide[i + side] = true;
            }
            for (var i = 0; i < pixels.Length; i++)
            {
                if (!wide[i]) continue;
                var y = i / w;
                for (var up = Mathf.Max(-width, -y); up <= width && y + up < h; up++)
                    if (pixels[i + up * w].a < 128) grown[i + up * w] = new Color32(255, 255, 255, 255);
            }
            return grown;
        }

        private static Texture2D Whiten(Texture2D picture)
        {
            var pixels = picture.GetPixels32();
            for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, pixels[i].a);
            return Shapes.Picture(picture.width, picture.height, pixels);
        }
    }

    /// <summary>Sheets that were cut once stay on the shelf, so a new round starts without a hitch.</summary>
    public sealed class SheetShelf
    {
        private readonly Dictionary<string, Sheet> _sheets = new Dictionary<string, Sheet>();
        private LookBook _book;

        public LookBook Book => _book ??= LookBook.Read();

        public Sheet Take(string file, int frameWidth, int frameHeight, int feetX, int feetY, int rows)
        {
            if (!_sheets.TryGetValue(file, out var sheet)) _sheets.Add(file, sheet = new Sheet(file, frameWidth, frameHeight, feetX, feetY, rows));
            return sheet;
        }
    }
}
