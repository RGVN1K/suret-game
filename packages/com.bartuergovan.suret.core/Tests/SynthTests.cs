using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Suret.Data;

namespace Suret.Tests
{
    public class SynthTests
    {
        private const int Rate = 44100, Window = Rate / 50;

        private static SoundBook Book => SoundBook.Read(System.Text.Encoding.UTF8.GetString(Golden.ReadResource("suret-sounds.json")));

        private static List<double> Loudness(float[] wave)
        {
            var loud = new List<double>();
            for (var i = 0; i + Window <= wave.Length; i += Window)
            {
                double sum = 0;
                for (var k = 0; k < Window; k++) sum += wave[i + k] * (double)wave[i + k];
                loud.Add(Math.Sqrt(sum / Window));
            }
            return loud;
        }

        [Test]
        public void Every_sound_rises_and_fades_as_in_a_browser()
        {
            var wrong = new List<string>();
            foreach (var expected in Golden.Read<SoundCase>("sounds.json"))
            {
                var mine = Loudness(Synth.Render(expected.Layers, Rate));
                var peak = expected.Loud.Max();
                // Noise is never the same twice, so one window may differ a lot, and all together only a little. Tones may not differ.
                var noisy = expected.Layers.Any(layer => layer.W == null);
                var margin = noisy ? .5 : .05;
                double Energy(IEnumerable<double> loud) => loud.Sum(l => l * l);
                Assert.That(Math.Sqrt(Energy(mine) / Energy(expected.Loud)), Is.EqualTo(1).Within(noisy ? .3 : .03), expected.Name);
                for (var i = 0; i < expected.Loud.Count; i++)
                {
                    var loud = i < mine.Count ? mine[i] : 0;
                    if (Math.Abs(loud - expected.Loud[i]) <= peak * margin) continue;
                    wrong.Add(expected.Name + " at " + i * 20 + " ms: " + loud.ToString("F4") + ", not " + expected.Loud[i].ToString("F4"));
                    break;
                }
            }
            Assert.That(wrong, Is.Empty);
        }

        [Test]
        public void Every_song_sounds_as_loud_as_in_a_browser_all_the_way()
        {
            foreach (var expected in Golden.Read<SoundCase>("songs.json"))
            {
                var (notes, drums) = Synth.Play(Book, expected.Name, Rate);
                // Two strings that are almost in tune beat against each other, and when they do hangs on a thousandth of a second. So whole seconds are compared.
                for (var second = 5; second < expected.Loud.Count / 5 && (second + 1) * Rate < notes.Length; second++)   // before that the end of the last turn still rings
                {
                    double sum = 0;
                    for (var k = second * Rate; k < (second + 1) * Rate; k++) sum += Math.Pow(notes[k] + (drums == null ? 0 : drums[k]), 2);
                    var web = Math.Sqrt(expected.Loud.Skip(second * 5).Take(5).Sum(loud => loud * loud) / 5);
                    Assert.That(Math.Sqrt(sum / Rate) / web, Is.EqualTo(1).Within(.15), expected.Name + " at " + second + " s");
                }
            }
        }

        [Test]
        public void Every_recipe_can_be_played()
        {
            var book = Book;
            var all = book.Weapons.Values.SelectMany(weapon => new[] { weapon.Cast, weapon.Boom }).Where(layers => layers != null)
                .Concat(book.Effects.Values.Select(effect => effect.Layers)).Concat(book.Touch.Values).Concat(book.Now.Values);
            foreach (var layers in all)
            {
                var wave = Synth.Render(layers!, 32000);
                Assert.That(wave.All(sample => !float.IsNaN(sample) && Math.Abs(sample) < 4));
                Assert.That(wave.Max(), Is.GreaterThan(.001f));
            }
        }

        [Test]
        public void A_song_goes_round_without_a_seam()
        {
            var book = Book;
            foreach (var name in book.Songs.Keys)
            {
                var (notes, drums) = Synth.Play(book, name, 16000);
                var jump = Math.Abs(notes[0] - notes[notes.Length - 1]);
                var usual = notes.Zip(notes.Skip(1), (a, b) => Math.Abs(a - b)).Max();
                Assert.That(jump, Is.LessThanOrEqualTo(usual), name);
                Assert.That(notes.Max(), Is.InRange(.1f, 1f), name);
                Assert.That(drums == null, Is.EqualTo(name == "camp"), name);
            }
        }
    }
}
