using System.Collections.Generic;
using Suret.Core;
using Suret.Data;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// Everything that is heard once: blows, steps, bells, coins. A sound is rendered from its recipe the first time it is needed
    /// and kept. It is played a little higher or lower each time, because the same sound ten times a second would be a machine.
    /// </summary>
    public sealed class Speakers : MonoBehaviour
    {
        private const int Rate = 44100, Voices = 20;
        private const float Loudness = .3f;
        private const float StrideOfABoss = 26;

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> _lastAt = new Dictionary<string, float>();
        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private SoundBook _book;
        private int _next;
        private float _bossWalked;
        private Vector2 _bossWas;
        private float _burstsLeft, _burstAt;
        private AudioSource _wind, _hum;
        private AudioLowPassFilter _windFilter;
        private float _smallAt;

        /// <summary>0 to 1, as the player set it.</summary>
        public float Volume { get; set; } = 1;

        public static Speakers Put(SoundBook book)
        {
            var speakers = new GameObject("Speakers").AddComponent<Speakers>();
            speakers._book = book;
            for (var i = 0; i < Voices; i++) speakers._voices[i] = speakers.NewSource(speakers.gameObject);
            var air = new GameObject("Air");
            air.transform.SetParent(speakers.transform, false);
            speakers._wind = speakers.NewSource(air);
            speakers._windFilter = air.AddComponent<AudioLowPassFilter>();
            speakers._wind.clip = Noise();
            speakers._hum = speakers.NewSource(speakers.gameObject);
            speakers._hum.clip = Hum();
            foreach (var source in new[] { speakers._wind, speakers._hum })
            {
                source.loop = true;
                source.volume = 0;
                source.Play();
            }
            return speakers;
        }

        private AudioSource NewSource(GameObject at)
        {
            var source = at.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }

        /// <param name="higher">1 is as written.</param>
        public void Play(string effect, float higher = 1)
        {
            if (_book.Effects.TryGetValue(effect, out var recipe)) Play(effect, recipe.Layers, (float)recipe.Gap, higher);
        }

        private void Play(string name, List<SoundLayer> layers, float gap, float higher = 1)
        {
            if (layers == null || Volume <= 0) return;
            var now = Time.unscaledTime;
            if (_lastAt.TryGetValue(name, out var last) && now - last < gap) return;
            _lastAt[name] = now;
            if (!_clips.TryGetValue(name, out var clip))
            {
                var wave = Synth.Render(layers, Rate);
                clip = AudioClip.Create(name, wave.Length, 1, Rate, false);
                clip.SetData(wave, 0);
                _clips.Add(name, clip);
            }
            var voice = _voices[_next++ % Voices];
            voice.pitch = higher * Random.Range(.95f, 1.05f);
            voice.volume = 1;
            voice.PlayOneShot(clip, Loudness * Volume * Volume);
        }

        private string _hero = "";

        /// <summary>The hero swings, throws or casts.</summary>
        public void Swing(string weapon) => Play("cast " + weapon, _book.Weapons[weapon].Cast, .04f);

        public void Hear(Happening what, string hero, string weapon)
        {
            _hero = hero;
            switch (what.Kind)
            {
                case HappeningKind.FoeHit: HearHit(what, weapon); break;
                case HappeningKind.FoeDied:
                    Play("die");
                    if (what.Foe.IsBoss || what.Foe.Champion) Play("big");
                    if (!what.Foe.IsBoss) break;
                    _burstsLeft = 10;
                    _burstAt = Time.unscaledTime;
                    break;
                case HappeningKind.Blocked: Play("block"); break;
                case HappeningKind.HeroHurt: Play("hurt"); break;
                case HappeningKind.HeroDied: Play("fall"); break;
                case HappeningKind.DashStarted: Play("aside"); break;
                case HappeningKind.LineThrown when what.Plan != "beam": Play("thrown"); break;
                case HappeningKind.CoinTaken: Play("coin"); break;
                case HappeningKind.SinFull: Play(_hero == "barbarian" ? "wild" : "full"); break;
                case HappeningKind.WatchFull: Play("full"); break;
                case HappeningKind.Dodged: Play("miss"); break;
                case HappeningKind.Cut: Play(what.HalfArc > .55 ? "iai" : "cut"); break;
                case HappeningKind.Howl: Play("howl"); break;
                case HappeningKind.PreyChosen: Play("lock"); break;
                case HappeningKind.Judged: Play("seal"); break;
                case HappeningKind.Verdict: Play("verdict"); break;
                case HappeningKind.PleaCame: Play("plea"); break;
                case HappeningKind.PleaHeard: Play("verdict"); break;
                case HappeningKind.Bloomed: Play("bloom"); break;
                case HappeningKind.Joined: Play("union"); break;
                case HappeningKind.Vanished: Play("shade"); break;
                case HappeningKind.SkillUsed when _hero == "warlock": Play("pact"); break;
                case HappeningKind.SinLost:
                case HappeningKind.PleaLost: Play("torn"); break;
                case HappeningKind.WatchLost:
                case HappeningKind.OathBroken: Play("snap"); break;
                case HappeningKind.Enraged:
                case HappeningKind.BossEnraged: Play("howl"); break;
                case HappeningKind.Fed: Play("fed"); break;
                case HappeningKind.HealedFoes:
                case HappeningKind.ChestHealing: Play("heal"); break;
                case HappeningKind.ChestGold:
                case HappeningKind.GoalDone: Play("deed"); break;
                case HappeningKind.ChestLightning: Play("thunder", _book.Weapons["storm"].Cast, .1f); break;
                case HappeningKind.Bolt when what.Y < 0: Play("thunder", _book.Weapons["storm"].Cast, .1f); break;
                case HappeningKind.Blast: HearBlast(what.Blow ?? ""); break;
                case HappeningKind.CameBack: HearBlast("ice"); break;
                case HappeningKind.WallHit:
                case HappeningKind.StoneLit:
                case HappeningKind.CircleCloses: Play("boom"); break;
                case HappeningKind.BellRang: Play("toll"); break;
                case HappeningKind.RockLanded: Play(SoundOf(what.Fall)); break;
                case HappeningKind.LineFired: HearLine(what.Blow); break;
                case HappeningKind.Vanishes: Play("shade"); break;
                case HappeningKind.KeeperBeaten:
                case HappeningKind.LightTaken:
                case HappeningKind.SoulSaved:
                case HappeningKind.LampLit: Play("verdict"); break;
                case HappeningKind.MirrorHeld: Play("block"); break;
                case HappeningKind.HoleShut:
                case HappeningKind.KinThawed:
                case HappeningKind.SealBroken: Play("split"); break;
                case HappeningKind.PartLost: Play("cut"); break;
                case HappeningKind.Hushed: Play("lstitch"); break;
                case HappeningKind.Disarmed:
                case HappeningKind.LampOut: Play("torn"); break;
                case HappeningKind.Frozen: HearBlast("ice"); break;
                case HappeningKind.Executed: Play("heal"); break;
                case HappeningKind.Tossed: Play("thrown"); break;
            }
        }

        private static string SoundOf(FallKind fall)
        {
            switch (fall)
            {
                case FallKind.Bell: return "belldrop";
                case FallKind.Call: return "lcall";
                case FallKind.Stamp: return "lstamp";
                case FallKind.Gold: case FallKind.Sky: return "lgold";
                case FallKind.Smoke: return "lnight";
                case FallKind.Glass: case FallKind.IceShard: return "lglass";
                default: return "boom";
            }
        }

        private void HearLine(string what)
        {
            switch (what)
            {
                case "pike": case "vow": case "bell": case "gale": case "stitch": case "ledger": case "claw": Play("l" + what); break;
                case "shield": Play("lwall"); break;
                case "gaze": Play("lbeam"); break;
                case "blade": case "stab": case "verdict": Play("lblade"); break;
                case "wood": case "flesh": case "fist": case "rage": Play("lwood"); break;
                case "page": case "ribbon": case "snow": case "hedge": case "tide": Play("lpage"); break;
                case "mirror": case "prism": case "breath": Play("lglass"); break;
                case "shade": case "names": Play("lnight"); break;
                case "fire": Play("lfire", _book.Weapons["fire"].Cast, .12f); break;
                default: Play("lbow", _book.Weapons["bow"].Cast, .06f); break;
            }
        }

        private void HearHit(Happening what, string weapon)
        {
            if (what.Held)
            {
                Play("clang");
                return;
            }
            var touch = _book.TouchOf(weapon);
            Play("touch " + touch, _book.Touch[touch], .055f);
            if (what.Critical) Play("crit");
        }

        private void HearBlast(string blow)
        {
            var element = blow.Substring(blow.IndexOf(':') + 1);
            if (_book.Weapons.TryGetValue(element, out var own) && own.Boom != null) Play("boom " + element, own.Boom, .07f);
            else Play("boom");
        }

        /// <summary>The heavy steps of a boss, the explosions after his death, and the air of the place.</summary>
        /// <param name="place">Null: nobody is in an arena now.</param>
        public void Listen(Fight fight, string place)
        {
            var boss = fight?.Boss;
            if (boss != null && boss.Alive)
            {
                var at = new Vector2((float)boss.X, (float)boss.Y);
                _bossWalked += Mathf.Min(10, (at - _bossWas).magnitude);
                _bossWas = at;
                if (_bossWalked > StrideOfABoss)
                {
                    _bossWalked = 0;
                    Play("step");
                }
            }
            if (_burstsLeft > 0 && Time.unscaledTime > _burstAt)
            {
                _burstsLeft--;
                _burstAt = Time.unscaledTime + .13f;
                Play("burst");
            }
            Breathe(place);
        }

        private void Breathe(string place)
        {
            var on = place != null && Volume > 0;
            var air = place != null && _book.Air.TryGetValue(place, out var found) ? found : _book.Air["pass"];
            var time = Time.unscaledTime;
            var loud = on ? Loudness * Volume * Volume : 0;
            var slowly = 1 - Mathf.Exp(-Time.unscaledDeltaTime / .6f);
            _windFilter.cutoffFrequency = Mathf.Lerp(_windFilter.cutoffFrequency, (float)air.Cut * (1 + .35f * Mathf.Sin(time * .4f)), slowly);
            _wind.volume = Mathf.Lerp(_wind.volume, loud * (float)air.Loud * (.75f + .25f * Mathf.Sin(time * .23f)), slowly);
            _hum.volume = Mathf.Lerp(_hum.volume, air.Hum > 0 ? loud * .035f : 0, slowly);
            if (air.Hum > 0) _hum.pitch = Mathf.Lerp(_hum.pitch, (float)air.Hum / HumPitch, slowly);
            if (!on || time < _smallAt) return;
            if (_smallAt > 0) Play("air " + air.Now, _book.Now[air.Now], .3f);
            _smallAt = time + (air.Now == "heart" ? 1.3f : Random.Range(1.2f, 5.2f));
        }

        private const int HumPitch = 50;

        private static AudioClip Hum()
        {
            var wave = new float[Rate];
            for (var i = 0; i < Rate; i++) wave[i] = Mathf.Sin(i * 2 * Mathf.PI * HumPitch / Rate);
            var clip = AudioClip.Create("Hum", Rate, 1, Rate, false);
            clip.SetData(wave, 0);
            return clip;
        }

        /// <summary>Five seconds of noise whose end flows into its beginning.</summary>
        private static AudioClip Noise()
        {
            const int length = Rate * 5, melt = Rate / 4;
            var wave = new float[length];
            for (var i = 0; i < length; i++) wave[i] = Random.Range(-1f, 1f);
            for (var i = 0; i < melt; i++) wave[length - melt + i] = wave[length - melt + i] * (1 - i / (float)melt) + wave[i] * (i / (float)melt);
            var clip = AudioClip.Create("Wind", length, 1, Rate, false);
            clip.SetData(wave, 0);
            return clip;
        }
    }
}
