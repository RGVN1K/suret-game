using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// Draws small pixel shapes from scratch in every frame: boxes, discs and rings, each over the one before.
    /// For things that change shape all the time and would need a hundred drawings otherwise.
    /// </summary>
    public sealed class Brush
    {
        private const int Size = 32;

        private readonly Pool _boxes, _discs, _rings;
        private float _nearer;

        public Brush(Transform parent, int order)
        {
            _boxes = new Pool(parent, Shapes.Box(), order);
            _discs = new Pool(parent, Shapes.Disc(Size), order);
            _rings = new Pool(parent, Shapes.Ring(Size, 1.6f), order);
        }

        public void Begin()
        {
            _nearer = 0;
            _boxes.Begin();
            _discs.Begin();
            _rings.Begin();
        }

        public void End()
        {
            _boxes.End();
            _discs.End();
            _rings.End();
        }

        /// <summary>A box by its left top corner, as the web game counts.</summary>
        public void Box(double x, double y, double width, double height, Color color, double turn = 0) =>
            Put(_boxes, x + width / 2, y + height / 2, (float)width, (float)height, color, turn);

        /// <summary>A box by its middle.</summary>
        public void Bar(double x, double y, double width, double height, Color color, double turn = 0) => Put(_boxes, x, y, (float)width, (float)height, color, turn);

        public void Disc(double x, double y, double across, double down, Color color) => Put(_discs, x, y, (float)across / Size, (float)down / Size, color, 0);

        public void Ring(double x, double y, double across, double down, Color color) => Put(_rings, x, y, (float)across / Size, (float)down / Size, color, 0);

        private void Put(Pool pool, double x, double y, float width, float height, Color color, double turn)
        {
            var thing = pool.Next();
            var place = Stage.At(x, y);
            place.z = _nearer -= .001f;   // what comes later lies on top
            thing.transform.localPosition = place;
            thing.transform.localScale = new Vector3(width, height, 1);
            thing.transform.localRotation = Stage.Turn(turn);
            thing.color = color;
        }

        /// <param name="hex">0xRRGGBB, as in the web game.</param>
        public static Color Hex(int hex, float alpha = 1) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f, alpha);
    }
}
