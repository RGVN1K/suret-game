using UnityEngine;

namespace Suret.Game
{
    /// <summary>A picture cut into equal frames. The pivot of each frame is where the feet are.</summary>
    public sealed class Sheet
    {
        private readonly Sprite[,] _frames;
        private readonly Sprite[,] _white;

        /// <param name="feetX">Feet inside a frame, in pixels from the left.</param>
        /// <param name="feetY">Feet inside a frame, in pixels from the top.</param>
        /// <param name="rows">How many rows to cut; the goblin sheet has a second row this game does not need yet.</param>
        public Sheet(string file, int frameWidth, int frameHeight, int feetX, int feetY, int rows)
        {
            var picture = Resources.Load<Texture2D>("Art/" + file);
            var columns = picture.width / frameWidth;
            _frames = Cut(picture, frameWidth, frameHeight, feetX, feetY, rows, columns);
            _white = Cut(Whiten(picture), frameWidth, frameHeight, feetX, feetY, rows, columns);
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

        private static Texture2D Whiten(Texture2D picture)
        {
            var pixels = picture.GetPixels32();
            for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, pixels[i].a);
            return Shapes.Picture(picture.width, picture.height, pixels);
        }
    }
}
