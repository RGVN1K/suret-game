using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>
    /// Keeps foes from standing inside each other. Comparing everyone with everyone would be 230 x 230 checks a step,
    /// so they are first sorted into squares, and each one only looks at its own square and the eight around it.
    /// </summary>
    internal sealed class Crowd
    {
        private const double Square = 22;
        private const int SquaresInRow = 64;
        private readonly Dictionary<int, List<FoeBody>> _squares = new Dictionary<int, List<FoeBody>>();

        public void Fill(List<FoeBody> foes)
        {
            foreach (var square in _squares.Values) square.Clear();   // lists are kept, so a step makes no garbage
            foreach (var foe in foes)
            {
                var key = Key((int)(foe.X / Square), (int)(foe.Y / Square));
                if (!_squares.TryGetValue(key, out var square)) _squares.Add(key, square = new List<FoeBody>());
                square.Add(foe);
            }
        }

        public (double X, double Y) PushApart(FoeBody foe)
        {
            double pushX = 0, pushY = 0;
            var squareX = (int)(foe.X / Square);
            var squareY = (int)(foe.Y / Square);
            for (var j = -1; j < 2; j++)
                for (var i = -1; i < 2; i++)
                {
                    if (!_squares.TryGetValue(Key(squareX + i, squareY + j), out var square)) continue;
                    foreach (var other in square)
                    {
                        if (other == foe) continue;
                        var dx = foe.X - other.X;
                        var dy = foe.Y - other.Y;
                        var distance = Geometry.Length(dx, dy);
                        var room = (foe.Radius + other.Radius) * .85;
                        if (distance >= room || distance <= .01) continue;
                        pushX += dx / distance * (room - distance);
                        pushY += dy / distance * (room - distance);
                    }
                }
            return (pushX, pushY);
        }

        private static int Key(int x, int y) => x + y * SquaresInRow;
    }
}
