using System.Collections.Generic;
using System.Threading.Tasks;
using Suret.Data;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// One song flows into the next. Each comes from a recording if there is one in the folder Music, and is otherwise played from its notes.
    /// The recordings are not in the repository, because their licence is not settled. The game sounds complete without them.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        private const int Rate = 32000;
        private const float RecordingLoud = .42f, NotesLoud = 1.05f, Melts = 4;

        // Moment of the game, recording, and which notes stand in for it.
        private static readonly Dictionary<string, (string File, string Notes)> Songs = new Dictionary<string, (string, string)>
        {
            { "camp", ("pilgrim", "camp") }, { "peak", ("wolves", "peak") }, { "high", ("climb", "peak") }, { "boss", ("siege", "boss") },
            { "guard", ("guard", "boss") }, { "deep", ("deep", "deep") }, { "suret", ("suret", "suret") }, { "tale", ("grief", "camp") },
        };

        private sealed class Track
        {
            public readonly List<AudioSource> Sources = new List<AudioSource>();
            public AudioSource Drums;
            public Task<(float[] Notes, float[] Drums)> Played;
            public string Notes;
            public bool IsRecording, Started;
            public float Loud;
            public int Now;
        }

        private readonly Dictionary<string, Track> _tracks = new Dictionary<string, Track>();
        private readonly Dictionary<string, Track> _byMoment = new Dictionary<string, Track>();
        private SoundBook _book;
        private readonly List<AudioLowPassFilter> _walls = new List<AudioLowPassFilter>();
        private float _cut = 16000;

        public float Volume { get; set; } = 1;
        /// <summary>Null: silence.</summary>
        public string Wanted { get; set; }
        /// <summary>While the game is paused, the music sounds as if it came from the next room.</summary>
        public bool Muffled { get; set; }
        /// <summary>0 to 1. At the foot of the mountain the drums are only a hint.</summary>
        public float Drums { get; set; } = 1;

        public static MusicPlayer Put(SoundBook book)
        {
            var player = new GameObject("Music").AddComponent<MusicPlayer>();
            player._book = book;
            return player;
        }

        private Track Take(string name)
        {
            if (_byMoment.TryGetValue(name, out var known)) return known;
            return _byMoment[name] = Find(name);
        }

        private Track Find(string name)
        {
            var (file, notes) = Songs[name];
            var recording = Resources.Load<AudioClip>("Music/" + file);
            var key = recording != null ? file : notes;
            if (_tracks.TryGetValue(key, out var track)) return track;
            track = new Track { IsRecording = recording != null, Notes = notes };
            for (var i = 0; i < (recording != null ? 2 : 1); i++) track.Sources.Add(NewSource(recording));
            if (recording == null)
            {
                track.Drums = NewSource(null);
                track.Played = Task.Run(() =>   // takes a second or two, so it must not hold up the picture
                {
                    var (wave, beat) = Synth.Play(_book, notes, Rate);
                    return (wave, beat ?? new float[wave.Length]);
                });
            }
            _tracks.Add(key, track);
            return track;
        }

        private AudioSource NewSource(AudioClip clip)
        {
            var holder = new GameObject(clip != null ? clip.name : "Notes");   // a filter works on the source it stands beside
            holder.transform.SetParent(transform, false);
            var source = holder.AddComponent<AudioSource>();
            _walls.Add(holder.AddComponent<AudioLowPassFilter>());
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = 0;
            source.clip = clip;
            return source;
        }

        private void Update()
        {
            var wanted = Wanted == null || Volume <= 0 ? null : Take(Wanted);
            var passed = Time.unscaledDeltaTime;
            _cut = Mathf.Lerp(_cut, Muffled ? 600 : 16000, 1 - Mathf.Exp(-passed / .15f));
            foreach (var wall in _walls) wall.cutoffFrequency = _cut;
            foreach (var track in _tracks.Values)
            {
                if (track == wanted && !track.Started) Begin(track);
                var goal = track == wanted ? 1 : 0;
                track.Loud = Mathf.Lerp(track.Loud, goal, 1 - Mathf.Exp(-passed / (goal > 0 ? .7f : .35f)));
                if (!track.Started) continue;
                if (goal == 0 && track.Loud < .01f) Stop(track);
                else if (track.IsRecording) GoOn(track);
                else
                {
                    track.Sources[0].volume = track.Loud * NotesLoud * Volume * Volume;
                    track.Drums.volume = track.Loud * NotesLoud * Volume * Volume * (track.Notes == "peak" ? Drums : 1);
                }
            }
        }

        private void Begin(Track track)
        {
            if (!track.IsRecording)
            {
                if (!track.Played.IsCompleted) return;
                if (track.Sources[0].clip == null)
                {
                    track.Sources[0].clip = Clip(track.Notes, track.Played.Result.Notes);
                    track.Drums.clip = Clip(track.Notes + " drums", track.Played.Result.Drums);
                }
                var at = AudioSettings.dspTime + .1;
                foreach (var source in new[] { track.Sources[0], track.Drums })
                {
                    source.loop = true;
                    source.PlayScheduled(at);   // both at the same sample
                }
            }
            else track.Sources[track.Now].Play();
            track.Started = true;
        }

        private static AudioClip Clip(string name, float[] wave)
        {
            var clip = AudioClip.Create(name, wave.Length, 1, Rate, false);
            clip.SetData(wave, 0);
            return clip;
        }

        private static void Stop(Track track)
        {
            track.Started = false;
            track.Loud = 0;
            foreach (var source in track.Sources) source.Stop();
            if (track.Drums != null) track.Drums.Stop();
        }

        /// <summary>A recording has an end. Shortly before it, the same song begins again on the other source and melts into it.</summary>
        private void GoOn(Track track)
        {
            var now = track.Sources[track.Now];
            var other = track.Sources[1 - track.Now];
            var left = now.clip.length - now.time;
            if (left < Melts && !other.isPlaying)
            {
                other.time = 0;
                other.Play();
                track.Now = 1 - track.Now;
                (now, other) = (other, now);
            }
            var loud = track.Loud * RecordingLoud * Volume * Volume;
            var melted = other.isPlaying ? Mathf.Clamp01((other.clip.length - other.time) / Melts) : 0;
            now.volume = loud * (1 - melted);
            other.volume = loud * melted;
            if (!now.isPlaying && !other.isPlaying) now.Play();
        }
    }

    /// <summary>Sits at the ears. When too much happens at once it turns everything down for a moment instead of letting it crack.</summary>
    public sealed class Ears : MonoBehaviour
    {
        private const float Most = .8f;
        private float _gain = 1;

        private void OnAudioFilterRead(float[] data, int channels)
        {
            for (var i = 0; i < data.Length; i += channels)
            {
                var peak = 0f;
                for (var k = 0; k < channels; k++) peak = Mathf.Max(peak, Mathf.Abs(data[i + k]));
                var wanted = peak * _gain > Most ? Most / peak : Mathf.Min(1, _gain + .00002f);
                _gain = wanted;
                for (var k = 0; k < channels; k++) data[i + k] *= _gain;
            }
        }
    }
}
