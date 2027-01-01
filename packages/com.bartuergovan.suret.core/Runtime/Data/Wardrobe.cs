using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Suret.Core;

namespace Suret.Data
{
    /// <summary>The cut-outs and the poses, as suret-wardrobe.json holds them. Written by tools/export_wardrobe.js, not by hand.</summary>
    public sealed class WardrobeTables
    {
        /// <summary>Where a cut-out lies on the sheet: left, top, width, height, and for some the point everything else hangs on.</summary>
        public Dictionary<string, int[]> Parts { get; set; } = new Dictionary<string, int[]>();
        public Dictionary<string, double[]> Grips { get; set; } = new Dictionary<string, double[]>();
        public Dictionary<string, HeroShape> Heroes { get; set; } = new Dictionary<string, HeroShape>();
    }

    public sealed class HeroShape
    {
        public Dictionary<string, double[]> Pivots { get; set; } = new Dictionary<string, double[]>();
        /// <summary>How each weapon is swung: the name of its poses.</summary>
        public Dictionary<string, string> Styles { get; set; } = new Dictionary<string, string>();
        /// <summary>How long the legs are, and how far apart they stand.</summary>
        public double Hip { get; set; }
        public double Stance { get; set; }
        /// <summary>The first skill is done in three ways, one after the other. Empty: the usual blow.</summary>
        public List<string> FirstSkill { get; set; } = new List<string>();
        /// <summary>One pose for each road of the tree.</summary>
        public List<string> SecondSkill { get; set; } = new List<string>();
        /// <summary>Pose, frame, then one line for each cut-out: which, x, y, angle.</summary>
        public Dictionary<string, List<double[][]>> Poses { get; set; } = new Dictionary<string, List<double[][]>>();
    }

    /// <summary>
    /// Dresses a hero. Every frame is put together from cut-outs, so whatever he wears is seen on him in every pose.
    /// Knows nothing of Unity: it turns numbers into pixels, and the tests compare those with the web game's, one by one.
    /// </summary>
    public sealed class Wardrobe
    {
        public const int Width = 136, Height = 112, FeetX = 56, FeetY = 86;
        public const int StepsOfAWalk = 12;

        // A pixel is red, green, blue and alpha in one number, red in the lowest byte.
        private const uint Edge = 0xff0f1014, Violet = 0xff0f1015, Gilt = 0xff0f1016;
        private const uint VioletShown = 0xffb8548a, GiltShown = 0xff38a4e8;

        private readonly WardrobeTables _tables;
        private readonly uint[] _sheet;
        private readonly int _sheetWidth;
        private readonly Dictionary<string, Cutout?> _parts = new Dictionary<string, Cutout?>();

        /// <param name="sheet">The picture with all cut-outs, line after line from the top.</param>
        public Wardrobe(string json, uint[] sheet, int sheetWidth)
        {
            _tables = JsonConvert.DeserializeObject<WardrobeTables>(json, new JsonSerializerSettings { ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy { ProcessDictionaryKeys = false } } })!;
            _sheet = sheet;
            _sheetWidth = sheetWidth;
        }

        public HeroShape ShapeOf(string heroId) => _tables.Heroes[heroId];

        internal sealed class Cutout
        {
            public int Width, Height, X, Y;
            public uint[] Pixels = Array.Empty<uint>();

            public Cutout Copy() => new Cutout { Width = Width, Height = Height, X = X, Y = Y, Pixels = (uint[])Pixels.Clone() };
        }

        /// <summary>A hero with his clothes on, ready to be drawn in any pose.</summary>
        public sealed class Outfit
        {
            internal readonly (Cutout? Part, double PivotX, double PivotY)[] Layers;
            public HeroShape Shape { get; }
            public string Style { get; }

            internal Outfit(HeroShape shape, string style, (object? Part, double[] Pivot)[] layers)
            {
                Shape = shape;
                Style = style;
                Layers = Array.ConvertAll(layers, layer => ((Cutout?)layer.Part, layer.Pivot[0], layer.Pivot[1]));
            }

            /// <param name="step">Where the legs are in their walk, 0 to 11. Below zero: they stand as the pose says.</param>
            public uint[] Draw(string pose, int frame, int step = -1)
            {
                var lines = Shape.Poses[pose][frame];
                if (step >= 0) lines = PutOnFeet(lines, step);
                var pixels = new uint[Wardrobe.Width * Wardrobe.Height];
                foreach (var line in lines)
                {
                    var which = (int)line[0];
                    if (which == Layers.Length)   // turns everything that is there so far, for a body that falls over
                    {
                        var all = new Cutout { Width = Wardrobe.Width, Height = Wardrobe.Height, Pixels = pixels };
                        pixels = new uint[pixels.Length];
                        Place(pixels, all, line[1], line[2], line[1], line[2] + (line.Length > 4 ? line[4] : 0), line[3]);
                        continue;
                    }
                    var (part, pivotX, pivotY) = Layers[which];
                    if (part != null) Place(pixels, part, pivotX + part.X, pivotY + part.Y, line[1], line[2], line[3]);
                }
                ShowTheEdges(pixels);
                return pixels;
            }

            /// <summary>The legs swing from the hip under whatever the upper body does, and the foot that comes forward is off the ground.</summary>
            private double[][] PutOnFeet(double[][] lines, int step)
            {
                const int leg = 2, body = 3;
                var phase = step / (double)StepsOfAWalk * 6.2832;
                var hip = Shape.Hip;
                var swing = hip > 8 ? .52 : .4;
                var bob = Math.Abs(Math.Sin(phase)) > .7 ? 1 : 0;
                var middle = Array.Find(lines, line => line[0] == body)?[1] ?? FeetX;
                var side = 0;
                return Array.ConvertAll(lines, line =>
                {
                    var moved = (double[])line.Clone();
                    if (line[0] != leg)
                    {
                        moved[2] += bob;
                        return moved;
                    }
                    var at = phase + side * Math.PI;
                    var angle = -Math.Sin(at) * swing;
                    var lifted = Math.Max(0, Math.Cos(at)) * (hip > 8 ? 3.2 : 1.8);
                    moved[1] = Even(middle + (side++ == 0 ? -Shape.Stance : Shape.Stance) - Math.Sin(angle) * hip);
                    moved[2] = Even(FeetY - hip + Math.Cos(angle) * hip - lifted + bob * .5);
                    moved[3] = angle * 180 / Math.PI;
                    return moved;
                });
            }
        }

        public Outfit Dress(Rules rules, string heroId, string weaponId, IReadOnlyDictionary<string, GearPiece> gear)
        {
            var shape = _tables.Heroes[heroId];
            GearPiece? Worn(string slot) => gear.TryGetValue(slot, out var piece) ? piece : null;
            Cutout? OnHim(string slot, string bare, string tail = "") =>
                (Worn(slot) is GearPiece piece ? WithEdge(Part(heroId + "." + piece.Id + tail), piece.Rarity) : null) ?? Part(heroId + "." + bare);
            Cutout? ByItself(string slot, string tail = "") => Worn(slot) is GearPiece piece ? WithEdge(Part(piece.Id + tail), piece.Rarity) : null;

            var leg = OnHim("legs", "leg");
            if (Worn("feet") is GearPiece shoes && leg != null) leg = Lay(leg, WithEdge(Part(heroId + "." + shoes.Id), shoes.Rarity), 0, 0);
            var body = OnHim("chest", "torso");
            var head = OnHim("head", "head");
            if (Worn("neck") is GearPiece necklace)
            {
                var chain = Part(necklace.Id);
                // Those who wear long hoods and beards carry it on top of them.
                var beard = heroId == "dwarf" ? (7, 13) : heroId == "mage" ? (6, 22) : heroId == "priest" ? (5, 15) : ((int X, int Y)?)null;
                if (beard is (int x, int y)) head = head == null ? null : Lay(head, chain, x + head.X, y + head.Y);
                else if (body != null) body = Lay(body, chain, Even(shape.Pivots["t"][0]) - 3, 1);
            }
            var arm = OnHim("chest", "arm", ".arm");
            var cape = ByItself("shoulder", ".cape");
            var grip = _tables.Grips[weaponId];
            var bright = Part("w." + weaponId + "+");
            var layers = new (object?, double[])[]
            {
                (cape ?? Part(heroId + ".cape"), cape != null ? new[] { 16.0, 2 } : shape.Pivots["c"]),
                (arm, shape.Pivots["a"]),
                (leg, shape.Pivots["l"]),
                (body, shape.Pivots["t"]),
                (OnHim("shoulder", "shoulder"), shape.Pivots["s"]),
                (ByItself("off"), new[] { 8.0, 8 }),
                (head, shape.Pivots["h"]),
                (Part("w." + weaponId), grip),
                (bright ?? Part("w." + weaponId), _tables.Grips.TryGetValue(weaponId + "+", out var brightGrip) ? brightGrip : grip),
                (arm, shape.Pivots["a"]),
                (Gem(rules, Worn("ring1")) ?? Gem(rules, Worn("ring2")), new[] { 1.0, 1 }),
            };
            return new Outfit(shape, shape.Styles[weaponId], layers);
        }

        private Cutout? Part(string name)
        {
            if (_parts.TryGetValue(name, out var known)) return known;
            Cutout? part = null;
            if (_tables.Parts.TryGetValue(name, out var at))
            {
                part = new Cutout { Width = at[2], Height = at[3], X = at.Length > 4 ? at[4] : 0, Y = at.Length > 5 ? at[5] : 0, Pixels = new uint[at[2] * at[3]] };
                for (var y = 0; y < part.Height; y++) Array.Copy(_sheet, (at[1] + y) * _sheetWidth + at[0], part.Pixels, y * part.Width, part.Width);
            }
            _parts.Add(name, part);
            return part;
        }

        /// <summary>A ring is two by two pixels in the color of its element, with a spark in it.</summary>
        private static Cutout? Gem(Rules rules, GearPiece? ring)
        {
            if (ring == null) return null;
            var color = Convert.ToUInt32(rules.Element(ring.Element ?? rules.Item(ring.Id).Element).Color.Substring(1), 16);
            var pixel = 0xff000000 | (color & 255) << 16 | color & 0xff00 | color >> 16;
            return new Cutout { Width = 2, Height = 2, Pixels = new[] { pixel, 0xffffffff, pixel, pixel } };
        }

        /// <summary>Epic things get a violet edge, legendary ones a golden one. Here it is only noted; whether it shows is seen when the frame is done.</summary>
        private static Cutout? WithEdge(Cutout? part, int rarity)
        {
            if (part == null || rarity < 2) return part;
            var copy = part.Copy();
            for (var i = 0; i < copy.Pixels.Length; i++)
                if (copy.Pixels[i] == Edge) copy.Pixels[i] = rarity == 3 ? Gilt : Violet;
            return copy;
        }

        /// <summary>Only where the figure ends. Inside of it a colored line would look like a crack.</summary>
        private static void ShowTheEdges(uint[] pixels)
        {
            for (var i = 0; i < pixels.Length; i++)
            {
                var color = pixels[i];
                if (color != Violet && color != Gilt) continue;
                var x = i % Width;
                var free = x > 0 && pixels[i - 1] == 0 || x < Width - 1 && pixels[i + 1] == 0 || i >= Width && pixels[i - Width] == 0 || i < pixels.Length - Width && pixels[i + Width] == 0;
                pixels[i] = !free ? Edge : color == Gilt ? GiltShown : VioletShown;
            }
        }

        private static Cutout Lay(Cutout below, Cutout? above, int moveX, int moveY)
        {
            if (above == null) return below;
            var result = below.Copy();
            for (var y = 0; y < above.Height; y++)
                for (var x = 0; x < above.Width; x++)
                {
                    var color = above.Pixels[y * above.Width + x];
                    int toX = x + moveX, toY = y + moveY;
                    if (color >> 24 == 0 || toX < 0 || toY < 0 || toX >= result.Width || toY >= result.Height) continue;
                    // Shoes are drawn in the place of the legs. What is only put on, like a necklace, must not hang in the air.
                    if ((moveX != 0 || moveY != 0) && below.Pixels[toY * below.Width + toX] >> 24 == 0) continue;
                    result.Pixels[toY * result.Width + toX] = color;
                }
            return result;
        }

        private static int Even(double value) => (int)Math.Round(value, MidpointRounding.ToEven);

        /// <summary>Puts a cut-out into the frame so that its pivot lies on a point, turned by an angle.</summary>
        private static void Place(uint[] frame, Cutout part, double pivotX, double pivotY, double atX, double atY, double angle)
        {
            if (angle == 0)
            {
                int left = (int)(atX - Even(pivotX)), top = (int)(atY - Even(pivotY));
                for (var y = Math.Max(0, -top); y < part.Height && top + y < Height; y++)
                    for (var x = Math.Max(0, -left); x < part.Width && left + x < Width; x++)
                    {
                        var color = part.Pixels[y * part.Width + x];
                        if (color >> 24 != 0) frame[(top + y) * Width + left + x] = color;
                    }
                return;
            }
            var turn = angle * Math.PI / 180;
            double cos = Math.Cos(turn), sin = Math.Sin(turn);
            double middleX = Math.Truncate(pivotX * 6) / 6, middleY = Math.Truncate(pivotY * 6) / 6;
            var reach = (int)Math.Ceiling(Geometry.Length(Math.Max(middleX, part.Width - middleX), Math.Max(middleY, part.Height - middleY))) + 1;
            for (var j = -reach; j < reach; j++)
            {
                var y = (int)atY + j;
                if (y < 0 || y >= Height) continue;
                for (var i = -reach; i < reach; i++)
                {
                    var x = (int)atX + i;
                    if (x < 0 || x >= Width) continue;
                    // From the frame back to the cut-out, so no pixel of the frame is left empty.
                    double fromX = i + .5, fromY = j + .5;
                    var partX = (int)Math.Floor(fromX * cos + fromY * sin + middleX);
                    var partY = (int)Math.Floor(-fromX * sin + fromY * cos + middleY);
                    if (partX < 0 || partY < 0 || partX >= part.Width || partY >= part.Height) continue;
                    var color = part.Pixels[partY * part.Width + partX];
                    if (color >> 24 != 0) frame[y * Width + x] = color;
                }
            }
        }
    }
}
