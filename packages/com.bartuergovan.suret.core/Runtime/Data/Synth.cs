using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Suret.Data
{
    /// <summary>One part of a sound: a tone if it has a wave, noise if it has none.</summary>
    public sealed class SoundLayer
    {
        /// <summary>sine, triangle, square or sawtooth. Null: noise.</summary>
        public string? W { get; set; }
        /// <summary>The pitch in hertz, and where it glides to.</summary>
        public double F { get; set; }
        public double? To { get; set; }
        /// <summary>Seconds it lasts, seconds until it is loudest, and how late it begins.</summary>
        public double Len { get; set; }
        public double Atk { get; set; }
        public double At { get; set; }
        /// <summary>How loud.</summary>
        public double V { get; set; }
        /// <summary>The filter: lowpass, highpass or bandpass, where it cuts, where that glides to, and how sharp it is.</summary>
        public string? Ft { get; set; }
        public double Cut { get; set; }
        public double? CutTo { get; set; }
        public double Q { get; set; }

        internal double Ends => At + Math.Max(Len, Atk + .02) + .05;
    }

    public sealed class WeaponSounds
    {
        public List<SoundLayer>? Cast { get; set; }
        public List<SoundLayer>? Boom { get; set; }
    }

    public sealed class Effect
    {
        /// <summary>It is not heard again before so many seconds, or a crowd would turn into a buzz.</summary>
        public double Gap { get; set; }
        public List<SoundLayer> Layers { get; set; } = new List<SoundLayer>();
    }

    /// <summary>The air of a place: a wind, a hum, and now and then a small sound.</summary>
    public sealed class AirDef
    {
        public double Cut { get; set; }
        public double Loud { get; set; }
        /// <summary>The note of the hum in hertz. 0: none.</summary>
        public double Hum { get; set; }
        public string Now { get; set; } = "";
    }

    /// <summary>A piece of music on paper. A bar has eight steps.</summary>
    public sealed class Song
    {
        public double Bpm { get; set; }
        public int Root { get; set; }
        public List<string> Chords { get; set; } = new List<string>();
        public double Pad { get; set; }
        /// <summary>Which note of the chord is struck at each step. Null: none.</summary>
        public List<int?> Broken { get; set; } = new List<int?>();
        public double BrokenLoud { get; set; }
        public List<int?> Bass { get; set; } = new List<int?>();
        public double BassLoud { get; set; }
        public double TuneLoud { get; set; }
        /// <summary>Kick, snare and hat, one letter for each step.</summary>
        public List<string>? Drums { get; set; }
        public List<List<int?>> Tune { get; set; } = new List<List<int?>>();
    }

    /// <summary>All recipes, as suret-sounds.json holds them. Written by tools/export_sounds.js, not by hand.</summary>
    public sealed class SoundBook
    {
        public Dictionary<string, WeaponSounds> Weapons { get; set; } = new Dictionary<string, WeaponSounds>();
        public Dictionary<string, Effect> Effects { get; set; } = new Dictionary<string, Effect>();
        /// <summary>What it sounds like when a weapon meets a body: blade, blunt, arrow or magic.</summary>
        public Dictionary<string, List<SoundLayer>> Touch { get; set; } = new Dictionary<string, List<SoundLayer>>();
        public List<string> Magic { get; set; } = new List<string>();
        public List<string> Blades { get; set; } = new List<string>();
        public List<string> Heavy { get; set; } = new List<string>();
        public Dictionary<string, AirDef> Air { get; set; } = new Dictionary<string, AirDef>();
        public Dictionary<string, List<SoundLayer>> Now { get; set; } = new Dictionary<string, List<SoundLayer>>();
        public Dictionary<string, List<int>> Chords { get; set; } = new Dictionary<string, List<int>>();
        public Dictionary<string, Song> Songs { get; set; } = new Dictionary<string, Song>();

        public static SoundBook Read(string json) => JsonConvert.DeserializeObject<SoundBook>(json, new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy { ProcessDictionaryKeys = false } },
            MissingMemberHandling = MissingMemberHandling.Error,
        })!;

        public string TouchOf(string weapon) =>
            Magic.Contains(weapon) ? "magic" : Heavy.Contains(weapon) && weapon != "greataxe" ? "blunt" : Blades.Contains(weapon) ? "blade" : "arrow";
    }

    /// <summary>
    /// Turns a recipe into a wave. It does by hand what a browser does with its oscillators, filters and gains,
    /// so the game needs no sound files at all.
    /// </summary>
    public static class Synth
    {
        private const double Silence = .0001, Faded = .0006;
        /// <summary>A browser builds a square and a saw out of sines. They overshoot at the jumps, so it makes the whole wave smaller.</summary>
        private const double Quieter = .85;

        public static float[] Render(IReadOnlyList<SoundLayer> layers, int rate)
        {
            var ends = 0.0;
            foreach (var layer in layers) ends = Math.Max(ends, layer.Ends);
            var wave = new float[(int)Math.Ceiling(ends * rate)];
            var noise = new Random(layers.Count);
            foreach (var layer in layers) Add(wave, rate, layer, 0, noise, false);
            return wave;
        }

        /// <param name="round">What runs over the end is laid over the beginning, so a song can go on without a seam.</param>
        private static void Add(float[] wave, int rate, SoundLayer layer, double at, Random noise, bool round)
        {
            var first = (int)((at + layer.At) * rate);
            var length = Math.Max(layer.Len, layer.Atk + .02);
            var count = (int)((layer.Len + .05) * rate);
            var attack = layer.Atk > 0 ? layer.Atk : .003;
            var toPitch = Math.Max(20, layer.To ?? layer.F);
            var glide = layer.F > 0 ? Math.Pow(toPitch / layer.F, 1 / (layer.Len * rate)) : 1;
            var fade = Math.Pow(Faded / layer.V, 1 / ((length - attack) * rate));
            var filter = new Filter(layer, rate);
            double pitch = layer.F, phase = 0, loud = layer.V;
            for (var i = 0; i < count; i++)
            {
                var time = i / (double)rate;
                double sample;
                if (layer.W == null) sample = noise.NextDouble() * 2 - 1;
                else
                {
                    sample = Wave(layer.W, phase, pitch / rate);
                    phase += pitch / rate;
                    phase -= Math.Floor(phase);
                    if (time < layer.Len) pitch *= glide;
                }
                sample = filter.Pass(sample, time);
                double gain;
                if (time < attack) gain = Silence + (layer.V - Silence) * time / attack;
                else
                {
                    gain = loud;
                    if (time < length) loud *= fade;
                }
                var place = first + i;
                if (place >= wave.Length)
                {
                    if (!round) break;
                    place %= wave.Length;
                }
                wave[place] += (float)(sample * gain);
            }
        }

        /// <summary>Square and saw have jumps in them. Those are rounded off a little, or high notes would whistle.</summary>
        private static double Wave(string kind, double phase, double step)
        {
            switch (kind)
            {
                case "sine": return Math.Sin(phase * 2 * Math.PI);
                case "triangle": return phase < .25 ? phase * 4 : phase < .75 ? 2 - phase * 4 : phase * 4 - 4;
                case "square": return ((phase < .5 ? 1 : -1) + Round(phase, step) - Round((phase + .5) % 1, step)) * Quieter;
                case "sawtooth":
                    var half = (phase + .5) % 1;   // begins at zero, like the browser's
                    return (2 * half - 1 - Round(half, step)) * Quieter;
                default: throw new ArgumentException(kind);
            }
        }

        private static double Round(double phase, double step)
        {
            if (phase < step)
            {
                var t = phase / step;
                return t + t - t * t - 1;
            }
            if (phase <= 1 - step) return 0;
            var back = (phase - 1) / step;
            return back * back + back + back + 1;
        }

        /// <summary>The usual filter with two poles. Where it cuts may glide, so it is set anew every few samples.</summary>
        private sealed class Filter
        {
            private readonly SoundLayer _layer;
            private readonly int _rate;
            private double _b0, _b1, _b2, _a1, _a2, _in1, _in2, _out1, _out2;
            private int _count;

            public Filter(SoundLayer layer, int rate)
            {
                _layer = layer;
                _rate = rate;
            }

            public double Pass(double sample, double time)
            {
                if (_layer.Cut <= 0) return sample;
                if (_count++ % 16 == 0 && (_count == 1 || _layer.CutTo != null)) Set(time);
                var result = _b0 * sample + _b1 * _in1 + _b2 * _in2 - _a1 * _out1 - _a2 * _out2;
                _in2 = _in1;
                _in1 = sample;
                _out2 = _out1;
                _out1 = result;
                return result;
            }

            private void Set(double time)
            {
                var cut = _layer.CutTo is double to ? _layer.Cut * Math.Pow(to / _layer.Cut, Math.Min(1, time / _layer.Len)) : _layer.Cut;
                var turn = 2 * Math.PI * Math.Min(cut, _rate * .499) / _rate;
                double cos = Math.Cos(turn), sin = Math.Sin(turn);
                var sharp = _layer.Q > 0 ? _layer.Q : .7;
                var kind = _layer.Ft ?? "lowpass";
                // A browser reads the sharpness of a band as it is, and that of the other two in decibels.
                var alpha = sin / (2 * (kind == "bandpass" ? sharp : Math.Pow(10, sharp / 20)));
                switch (kind)
                {
                    case "lowpass": (_b0, _b1, _b2) = ((1 - cos) / 2, 1 - cos, (1 - cos) / 2); break;
                    case "highpass": (_b0, _b1, _b2) = ((1 + cos) / 2, -1 - cos, (1 + cos) / 2); break;
                    case "bandpass": (_b0, _b1, _b2) = (alpha, 0, -alpha); break;
                    default: throw new ArgumentException(kind);
                }
                var a0 = 1 + alpha;
                (_b0, _b1, _b2, _a1, _a2) = (_b0 / a0, _b1 / a0, _b2 / a0, -2 * cos / a0, (1 - alpha) / a0);
            }
        }

        // ---- music

        /// <summary>A whole song that can be played round and round: once without the tune and once with it. The drums are a track of their own, because they grow with the climb.</summary>
        public static (float[] Notes, float[]? Drums) Play(SoundBook book, string name, int rate)
        {
            var song = book.Songs[name];
            var step = 30 / song.Bpm;
            var steps = song.Chords.Count * 8 * 2;
            var notes = new float[(int)Math.Round(steps * step * rate)];
            var drums = song.Drums == null ? null : new float[notes.Length];
            var noise = new Random(song.Root);
            var always = name == "boss" || name == "suret";   // here the tune never rests

            void Note(string wave, double note, double at, double lasts, double loud, double attack = 0, double cut = 0, double bend = 1) =>
                Add(notes, rate, new SoundLayer { W = wave, F = 440 * Math.Pow(2, (note - 69) / 12) * bend, Len = lasts, V = loud, Atk = attack, Cut = cut }, at, noise, true);

            for (var n = 0; n < steps; n++)
            {
                var at = n * step;
                var beat = n % 8;
                var bar = n / 8 % song.Chords.Count;
                var chord = book.Chords[song.Chords[bar]];
                if (beat == 0)
                    foreach (var tone in chord)
                    {
                        Note("sawtooth", song.Root + 12 + tone, at, step * 8.6, song.Pad, step * 2, 700);
                        Note("sawtooth", song.Root + 12 + tone, at, step * 8.6, song.Pad * .7, step * 2.6, 600, 1.006);
                    }
                if (song.Bass[beat] != null) Note("triangle", song.Root - 12 + chord[0] + (beat == 7 ? 7 : 0), at, step * 1.7, song.BassLoud, .008);
                if (song.Broken[beat] is int which) Note("square", song.Root + 24 + (which == 3 ? chord[0] + 12 : chord[which]), at, step * 1.5, song.BrokenLoud, 0, 1900);
                if ((n >= steps / 2 || always) && song.Tune[bar % song.Tune.Count][beat] is int sung)
                {
                    Note("triangle", song.Root + 24 + sung, at, step * 3, song.TuneLoud, .02);
                    Note("sine", song.Root + 36 + sung, at + step * 1.5, step * 2, song.TuneLoud * .25, .02);
                }
                if (drums == null) continue;
                void Hit(SoundLayer layer) => Add(drums, rate, layer, at, noise, true);
                if (song.Drums![0][beat] == 'x') Hit(new SoundLayer { W = "sine", F = 120, To = 42, Len = .16, V = .34 });
                if (song.Drums[1][beat] == 'o') Hit(new SoundLayer { Len = .13, V = .13, Ft = "bandpass", Cut = 1700, Q = .8 });
                if (song.Drums[2][beat] == 'h') Hit(new SoundLayer { Len = .035, V = beat % 2 == 1 ? .025 : .045, Ft = "highpass", Cut = 7000 });
            }
            return (notes, drums);
        }
    }
}
