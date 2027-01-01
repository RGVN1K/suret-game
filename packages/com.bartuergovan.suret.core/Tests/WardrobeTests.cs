using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using NUnit.Framework;
using Suret.Core;
using Suret.Data;

namespace Suret.Tests
{
    public class WardrobeTests
    {
        [Test]
        public void Every_outfit_has_the_same_pixels_as_in_the_web_game()
        {
            var rules = Golden.ReadRules();
            var (sheet, width) = ReadPicture(Golden.ReadResource("suret-wardrobe.png.bytes"));
            var wardrobe = new Wardrobe(System.Text.Encoding.UTF8.GetString(Golden.ReadResource("suret-wardrobe.json")), sheet, width);
            var wrong = new List<string>();
            foreach (var expected in Golden.Read<OutfitCase>("outfits.json"))
            {
                var gear = expected.Gear.ToDictionary(piece => piece.Slot, piece => new GearPiece(piece.Id, piece.Rarity, piece.Element, 0));
                var pixels = wardrobe.Dress(rules, expected.Hero, expected.Weapon, gear).Draw(expected.Pose, expected.Frame, expected.Leg);
                var hash = pixels.Aggregate(2166136261, (sum, pixel) => (sum ^ pixel) * 16777619);
                if (hash != expected.Hash || pixels.Count(pixel => pixel != 0) != expected.Pixels)
                    wrong.Add(expected.Hero + " " + expected.Weapon + " " + expected.Pose + expected.Frame + " leg " + expected.Leg + " wears " + string.Join(", ", gear.Values.Select(piece => piece.Id + piece.Rarity)));
            }
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>A PNG as this one is written: eight bits for each of four colors, not interlaced.</summary>
        private static (uint[] Pixels, int Width) ReadPicture(byte[] file)
        {
            int Number(int at) => file[at] << 24 | file[at + 1] << 16 | file[at + 2] << 8 | file[at + 3];
            int width = Number(16), height = Number(20);
            Assert.That(new[] { file[24], file[25], file[28] }, Is.EqualTo(new byte[] { 8, 6, 0 }), "another kind of PNG");
            var packed = new MemoryStream();
            for (var at = 8; at < file.Length; at += Number(at) + 12)
                if (System.Text.Encoding.ASCII.GetString(file, at + 4, 4) == "IDAT") packed.Write(file, at + 8, Number(at));
            packed.Position = 2;
            var raw = new MemoryStream();
            using (var unpack = new DeflateStream(packed, CompressionMode.Decompress)) unpack.CopyTo(raw);
            var lines = raw.ToArray();
            var row = width * 4;
            var bytes = new byte[row * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < row; x++)
                {
                    int left = x < 4 ? 0 : bytes[y * row + x - 4], up = y == 0 ? 0 : bytes[(y - 1) * row + x], corner = x < 4 || y == 0 ? 0 : bytes[(y - 1) * row + x - 4];
                    int toLeft = Math.Abs(up - corner), toUp = Math.Abs(left - corner), toCorner = Math.Abs(left + up - 2 * corner);
                    var guess = lines[y * (row + 1)] switch { 1 => left, 2 => up, 3 => (left + up) / 2, 4 => toLeft <= toUp && toLeft <= toCorner ? left : toUp <= toCorner ? up : corner, _ => 0 };
                    bytes[y * row + x] = (byte)(lines[y * (row + 1) + 1 + x] + guess);
                }
            var pixels = new uint[width * height];
            Buffer.BlockCopy(bytes, 0, pixels, 0, bytes.Length);
            return (pixels, width);
        }
    }
}
