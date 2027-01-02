using System.Collections.Generic;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>Everything that shows for a moment: swings, numbers, blasts, bolts. What stays longer is in <see cref="GroundView"/>.</summary>
    public sealed class EffectsView : MonoBehaviour
    {
        private sealed class Flash
        {
            public SpriteRenderer Renderer;
            public Color Color;
            public float At, Lasts, From, To;
            /// <summary>Length of a strip of lightning. 0: it is no strip and grows evenly.</summary>
            public float Long, Thick;
        }

        private sealed class Number
        {
            public TextMesh Text;
            public Vector3 Start;
            public float At;
        }

        private const float NumberShows = .55f;

        private readonly List<Flash> _flashes = new List<Flash>();
        private readonly Stack<SpriteRenderer> _spareFlashes = new Stack<SpriteRenderer>();
        private readonly List<Number> _numbers = new List<Number>();
        private readonly Stack<TextMesh> _spareNumbers = new Stack<TextMesh>();
        private readonly Dictionary<int, Sprite> _swings = new Dictionary<int, Sprite>();
        private Sprite _ring, _disc, _box;
        private Font _font;
        private float _shake;
        private Color _sin, _step;
        private string _hero;

        public float Shake => _shake;

        public void Show(Loadout loadout)
        {
            _hero = loadout.HeroId;
            _sin = SinView.ColorOf(_hero);
            ColorUtility.TryParseHtmlString(loadout.Hero.Step.Color, out _step);
            _font = Resources.Load<Font>("Art/Jersey20");
            _ring = Shapes.Ring(40, 3);
            _disc = Shapes.Disc(40);
            _box = Shapes.Box();
        }

        public void Tell(Happening what, Fight fight, float time)
        {
            var gold = new Color32(255, 210, 94, 255);
            var blue = new Color32(143, 183, 216, 255);
            var red = new Color32(255, 90, 74, 255);
            var green = new Color32(120, 220, 130, 255);
            switch (what.Kind)
            {
                case HappeningKind.Swing: Swing(what, time); break;
                case HappeningKind.FoeHit: Write(what, time); break;
                case HappeningKind.Blocked:
                    Burst(_ring, what.X, what.Y, blue, .35f, .3f, .9f, time);
                    ShakeFor(.1f);
                    break;
                case HappeningKind.HeroHurt:
                    Burst(_ring, what.X, what.Y, red, .25f, .2f, .6f, time);
                    ShakeFor(.18f);
                    break;
                case HappeningKind.HeroDied: ShakeFor(.5f); break;
                case HappeningKind.WatchFull: Burst(_ring, what.X, what.Y, blue, .45f, .3f, 1.3f, time); break;
                case HappeningKind.WatchLost: Burst(_ring, what.X, what.Y, blue, .4f, 1.2f, .3f, time); break;
                case HappeningKind.DashStarted: Burst(_disc, what.X, what.Y + 12, new Color(_step.r, _step.g, _step.b, .4f), .3f, .1f, .35f, time); break;
                case HappeningKind.ChestGold: Burst(_ring, what.X, what.Y, gold, .4f, .2f, .9f, time); break;
                case HappeningKind.ChestHealing: Burst(_ring, what.X, what.Y, green, .5f, .2f, 1.2f, time); break;
                case HappeningKind.ChestLightning:
                    foreach (var foe in fight.Foes) Bolt(foe.X + 20, -5, foe.X, foe.Y, ColorOf("thunder"), time);
                    ShakeFor(.3f);
                    break;
                case HappeningKind.Blast: Explode(what, time); break;
                case HappeningKind.Bolt: Bolt(what.X, what.Y, what.ToX, what.ToY, what.Blow == null ? new Color32(214, 224, 232, 255) : ColorOf(what.Blow), time); break;
                case HappeningKind.RockLanded:   // the blow itself is drawn by the warnings
                    ShakeFor(.2f);
                    if (what.Fall == FallKind.Call) Word(what.X, what.Y - 72, fight.Climb.Rules.Notes["father"].En, new Color32(255, 240, 208, 255), time);
                    if (what.Fall == FallKind.Stamp) Word(what.X, what.Y, fight.Climb.Rules.Notes["paid"].En, new Color32(216, 64, 74, 255), time);
                    break;
                case HappeningKind.KeeperBeaten:
                    Burst(_ring, what.X, what.Y, Color.white, .5f, .3f, 2.2f, time);
                    ShakeFor(.35f);
                    break;
                case HappeningKind.MirrorHeld: Burst(_ring, what.X, what.Y, new Color32(200, 240, 255, 255), .35f, .2f, .8f, time); break;
                case HappeningKind.HoleShut:
                case HappeningKind.SealBroken:
                case HappeningKind.KinThawed: Burst(_ring, what.X, what.Y, gold, .45f, .2f, 1.1f, time); break;
                case HappeningKind.Vanishes: Burst(_disc, what.X, what.Y, new Color(.12f, .09f, .18f, .7f), .35f, .4f, 1, time); break;
                case HappeningKind.PartLost: Burst(_ring, what.X, what.Y, red, .4f, .3f, 1.2f, time); break;
                case HappeningKind.Disarmed:
                case HappeningKind.Hushed:
                case HappeningKind.Awed: Burst(_ring, what.X, what.Y, red, .5f, 1.2f, .3f, time); break;
                case HappeningKind.Frozen: Burst(_ring, what.X, what.Y, new Color32(159, 224, 255, 255), .5f, .3f, 1.2f, time); break;
                case HappeningKind.Executed: Burst(_ring, what.X, what.Y, red, .5f, .3f, 1.6f, time); break;
                case HappeningKind.LightTaken:
                case HappeningKind.SoulSaved:
                case HappeningKind.LampLit: Burst(_ring, what.X, what.Y, gold, .5f, .3f, 1.6f, time); break;
                case HappeningKind.LampOut: Burst(_ring, what.X, what.Y, new Color32(154, 108, 240, 255), .45f, .6f, .1f, time); break;
                case HappeningKind.Flooded: ShakeFor(.35f); break;
                case HappeningKind.Tossed:
                    Strip(new Vector2((float)what.X, (float)what.Y), new Vector2((float)what.ToX, (float)what.ToY), what.Blow == "rot" ? new Color32(138, 154, 52, 255) : new Color32(201, 210, 216, 255), time);
                    break;
                case HappeningKind.BossCalled:
                case HappeningKind.BossEnraged:
                    Burst(_ring, what.X, what.Y, red, .6f, .3f, 2.6f, time);
                    ShakeFor(.4f);
                    break;
                case HappeningKind.WeakSpotOpen: Burst(_ring, what.X, what.Y, gold, .4f, .3f, 1.4f, time); break;
                case HappeningKind.WallHit:
                    Burst(_disc, what.X, what.Y, new Color32(150, 134, 116, 230), .3f, .3f, (float)what.Value / 40, time);
                    ShakeFor(.35f);
                    break;
                case HappeningKind.LineThrown:
                    var hand = new Vector2((float)what.X, (float)what.Y);
                    var way = new Vector2(Mathf.Cos((float)what.Angle), Mathf.Sin((float)what.Angle)) * (float)what.Value;
                    var beam = ColorOf(what.Blow);
                    var thick = (float)what.HalfArc * 2;
                    var weapon = what.Plan == "beam";   // a staff that shines does it every second: it must not shake the picture
                    Strip(hand, hand + way, new Color(beam.r, beam.g, beam.b, .4f), time, thick, weapon ? .2f : .3f);
                    Strip(hand, hand + way, Color.Lerp(beam, Color.white, .6f), time, thick * .35f, weapon ? .17f : .26f);
                    if (!weapon) ShakeFor(.12f);
                    break;
                case HappeningKind.BellRang:
                    Burst(_ring, what.X, what.Y, new Color32(255, 233, 176, 255), .5f, .4f, 2.75f, time);
                    Burst(_ring, what.X, what.Y, new Color32(216, 154, 74, 255), .5f, .2f, 2.4f, time);
                    ShakeFor(.15f);
                    break;
                case HappeningKind.OathBroken: ShakeFor(.4f); break;
                case HappeningKind.HealedFoes: Burst(_ring, what.X, what.Y, new Color32(143, 208, 90, 255), .5f, .6f, 2.1f, time); break;
                case HappeningKind.SecondUsed: Burst(_ring, what.X, what.Y, new Color32(201, 210, 216, 255), .35f, .3f, 1, time); break;
                case HappeningKind.CameBack:
                    Burst(_ring, what.X, what.Y, new Color32(168, 230, 255, 255), .7f, .2f, 2.25f, time);
                    ShakeFor(.4f);
                    break;
                case HappeningKind.SkillUsed: Burst(_ring, what.X, what.Y, _sin, .4f, .2f, .8f + (float)what.Value, time); break;
                case HappeningKind.Dodged: Word(what.X, what.Y - 26, "dodged", new Color32(168, 230, 255, 255), time); break;
                case HappeningKind.SinFull: Burst(_ring, what.X, what.Y, _sin, .45f, .3f, 1.3f, time); break;
                case HappeningKind.SinLost:
                    Burst(_ring, what.X, what.Y, red, .45f, 1, .2f, time);
                    ShakeFor(.15f);
                    break;
                case HappeningKind.SinSpent: Burst(_ring, what.X, what.Y, _sin, .4f, 1.2f, .3f, time); break;
                case HappeningKind.Joined:
                    Burst(_ring, what.X, what.Y, _sin, .5f, .3f, 2.8f, time);
                    Burst(_ring, what.X, what.Y, blue, .5f, 2.8f, .3f, time);
                    ShakeFor(.25f);
                    break;
                case HappeningKind.PreyChosen: Burst(_ring, what.X, what.Y, _sin, .3f, 1, .3f, time); break;
                case HappeningKind.Judged: Burst(_ring, what.X, what.Y - 10, _sin, .35f, .5f, .15f, time); break;
                case HappeningKind.Verdict:
                    var struck = new Vector2((float)what.X, (float)what.Y);
                    Strip(struck + Vector2.down * 120, struck, _sin, time, 9, .35f);
                    break;
                case HappeningKind.PleaCame: Burst(_ring, what.X, what.Y, _sin, .5f, 1.4f, .5f, time); break;
                case HappeningKind.PleaHeard: Burst(_ring, what.X, what.Y, gold, .5f, .3f, 2, time); break;
                case HappeningKind.PleaLost: Burst(_ring, what.X, what.Y, red, .45f, .6f, .1f, time); break;
                case HappeningKind.Bloomed: Burst(_ring, what.X, what.Y, new Color32(255, 154, 192, 255), .45f, .2f, .4f + (float)what.Value * .6f, time); break;
                case HappeningKind.Vanished: Burst(_disc, what.X, what.Y, new Color(_step.r * .6f, _step.g * .6f, _step.b * .6f, .7f), .35f, .35f, .7f, time); break;
                case HappeningKind.Howl:
                    Burst(_ring, what.X, what.Y, red, .5f, .2f, (float)what.Value / 40, time);
                    Burst(_ring, what.X, what.Y, gold, .6f, .1f, (float)what.Value / 46, time);
                    ShakeFor(.2f);
                    break;
                case HappeningKind.Cut:
                    var blade = new Vector2((float)what.X, (float)what.Y);
                    var end = blade + new Vector2(Mathf.Cos((float)what.Angle), Mathf.Sin((float)what.Angle)) * (float)what.Value;
                    Strip(blade, end, new Color32(143, 224, 255, 255), time, 6 + 10 * (float)what.HalfArc, .32f);
                    Strip(blade, end, Color.white, time, 2 + 3 * (float)what.HalfArc, .28f);
                    break;
                case HappeningKind.LandsHere:
                    var lands = new Vector2((float)what.X, (float)what.Y);
                    Strip(lands + new Vector2(-9, -64), lands, new Color32(246, 234, 208, 255), time, what.Blow == "stab" ? 6 : 2.5f, .2f);
                    break;
                case HappeningKind.Fed: Burst(_ring, what.X, what.Y, green, .5f, .1f, .5f, time); break;
                case HappeningKind.StoneLit: Burst(_ring, what.X, what.Y, new Color32(150, 230, 240, 255), .5f, .2f, 1.75f, time); break;
                case HappeningKind.GoalDone: Burst(_ring, what.X, what.Y, gold, .6f, .2f, 1.5f, time); break;
            }
        }

        private void ShakeFor(float seconds) => _shake = Mathf.Max(_shake, seconds);

        /// <summary>The color of an element, or of a way to strike. "spell:fire" is as red as "fire".</summary>
        private static Color ColorOf(string blow)
        {
            switch (blow.Substring(blow.IndexOf(':') + 1))
            {
                case "fire":
                case "bomb": return new Color32(255, 138, 61, 255);
                case "ice": return new Color32(168, 230, 255, 255);
                case "thunder": return new Color32(255, 226, 110, 255);
                case "poison": return new Color32(155, 211, 74, 255);
                case "bleed": return new Color32(229, 72, 77, 255);
                case "water": return new Color32(74, 163, 224, 255);
                case "earth":
                case "crush": return new Color32(196, 160, 116, 255);
                case "dark": return new Color32(160, 122, 214, 255);
                case "light": return new Color32(255, 229, 138, 255);
                default: return new Color32(236, 240, 246, 255);
            }
        }

        private void Explode(Happening what, float time)
        {
            var color = ColorOf(what.Blow ?? "");
            var size = (float)what.Value / 40;
            Burst(_ring, what.X, what.Y, color, .3f, size * .4f, size, time);
            color.a = .45f;
            Burst(_disc, what.X, what.Y, color, .22f, size * .5f, size * .95f, time);
            if (what.Blow == "bomb") ShakeFor(.2f);
        }

        /// <summary>A jagged line of three pieces, so it looks alive.</summary>
        private void Bolt(double x, double y, double toX, double toY, Color color, float time)
        {
            var from = new Vector2((float)x, (float)y);
            var to = new Vector2((float)toX, (float)toY);
            var aside = Vector2.Perpendicular(to - from) * .07f;
            var one = Vector2.Lerp(from, to, .35f) + aside;
            var two = Vector2.Lerp(from, to, .7f) - aside;
            Strip(from, one, color, time);
            Strip(one, two, color, time);
            Strip(two, to, color, time);
        }

        private void Strip(Vector2 from, Vector2 to, Color color, float time, float thick = 2.4f, float lasts = .18f)
        {
            var middle = (from + to) / 2;
            var flash = Burst(_box, middle.x, middle.y, color, lasts, 0, 0, time);
            flash.Thick = thick;
            flash.Long = (to - from).magnitude;
            flash.Renderer.transform.localRotation = Stage.Turn(Mathf.Atan2(to.y - from.y, to.x - from.x));
            flash.Renderer.transform.localScale = new Vector3(flash.Long, thick, 1);
        }

        public void Draw(float time)
        {
            _shake = Mathf.Max(0, _shake - Time.deltaTime);
            DrawFlashes(time);
            DrawNumbers(time);
        }

        private void Swing(Happening what, float time)
        {
            var reach = Mathf.RoundToInt((float)what.Value);
            var key = reach * 1000 + Mathf.RoundToInt((float)what.HalfArc * 100);
            if (!_swings.TryGetValue(key, out var arc)) _swings.Add(key, arc = Shapes.Swing(reach, (float)what.HalfArc));
            var flash = Burst(arc, what.X, what.Y, new Color(.93f, .96f, 1, .8f), .16f, .85f, 1, time);
            flash.Renderer.transform.localRotation = Stage.Turn(what.Angle);
        }

        private Flash Burst(Sprite sprite, double x, double y, Color color, float lasts, float from, float to, float time)
        {
            var renderer = _spareFlashes.Count > 0 ? _spareFlashes.Pop() : Stage.NewSprite("Flash", transform, Stage.Effects);
            renderer.gameObject.SetActive(true);
            renderer.sprite = sprite;
            renderer.transform.localPosition = Stage.At(x, y);
            renderer.transform.localRotation = Quaternion.identity;
            var flash = new Flash { Renderer = renderer, Color = color, At = time, Lasts = lasts, From = from, To = to };
            renderer.transform.localScale = new Vector3(from, from, 1);
            _flashes.Add(flash);
            return flash;
        }

        private void DrawFlashes(float time)
        {
            for (var i = _flashes.Count - 1; i >= 0; i--)
            {
                var flash = _flashes[i];
                var done = (time - flash.At) / flash.Lasts;
                if (done >= 1)
                {
                    flash.Renderer.gameObject.SetActive(false);
                    _spareFlashes.Push(flash.Renderer);
                    _flashes.RemoveAt(i);
                    continue;
                }
                var size = Mathf.Lerp(flash.From, flash.To, done);
                flash.Renderer.transform.localScale = flash.Long > 0 ? new Vector3(flash.Long, flash.Thick * (1 - done * .6f), 1) : new Vector3(size, size, 1);
                var color = flash.Color;
                color.a *= 1 - done;
                flash.Renderer.color = color;
            }
        }

        private void Write(Happening what, float time)
        {
            var text = _spareNumbers.Count > 0 ? _spareNumbers.Pop() : NewNumber();
            text.gameObject.SetActive(true);
            text.text = Mathf.Max(1, Mathf.RoundToInt((float)what.Value)).ToString();
            var element = what.Blow != null && what.Blow.StartsWith("spell:") ? ColorOf(what.Blow) : (Color)new Color32(255, 246, 228, 255);
            text.color = what.Critical ? new Color32(255, 210, 94, 255) : element;
            text.characterSize = what.Critical ? 3.4f : 2.6f;
            var start = Stage.At(what.X, what.Y - what.Foe.Radius - 8);
            _numbers.Add(new Number { Text = text, Start = start, At = time });
        }

        private void Word(double x, double y, string word, Color color, float time)
        {
            var text = _spareNumbers.Count > 0 ? _spareNumbers.Pop() : NewNumber();
            text.gameObject.SetActive(true);
            text.text = word;
            text.color = color;
            text.characterSize = 2.6f;
            _numbers.Add(new Number { Text = text, Start = Stage.At(x, y), At = time });
        }

        private TextMesh NewNumber()
        {
            var holder = new GameObject("Number");
            holder.transform.SetParent(transform, false);
            var text = holder.AddComponent<TextMesh>();
            text.font = _font;
            text.fontSize = 48;
            text.characterSize = 2.6f;
            text.anchor = TextAnchor.MiddleCenter;
            var renderer = holder.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _font.material;
            renderer.sortingOrder = Stage.Numbers;
            return text;
        }

        private void DrawNumbers(float time)
        {
            for (var i = _numbers.Count - 1; i >= 0; i--)
            {
                var number = _numbers[i];
                var done = (time - number.At) / NumberShows;
                if (done >= 1)
                {
                    number.Text.gameObject.SetActive(false);
                    _spareNumbers.Push(number.Text);
                    _numbers.RemoveAt(i);
                    continue;
                }
                number.Text.transform.localPosition = number.Start + Vector3.up * (14 * (1 - (1 - done) * (1 - done)));
                var color = number.Text.color;
                color.a = Mathf.Clamp01((1 - done) * 3);
                number.Text.color = color;
            }
        }
    }
}
