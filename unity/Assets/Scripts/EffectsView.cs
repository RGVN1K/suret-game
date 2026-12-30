using System.Collections.Generic;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>Everything that shows for a moment: swings, numbers, sparks, coins, the marks where goblins will appear.</summary>
    public sealed class EffectsView : MonoBehaviour
    {
        private sealed class Flash
        {
            public SpriteRenderer Renderer;
            public Color Color;
            public float At, Lasts, From, To;
            /// <summary>Fixed height for a bolt of lightning. 0: it grows evenly.</summary>
            public float Tall;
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
        private readonly List<SpriteRenderer> _coins = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _marks = new List<SpriteRenderer>();
        private readonly Dictionary<int, Sprite> _swings = new Dictionary<int, Sprite>();
        private SpriteRenderer _chest, _chestLid;
        private Sprite _ring, _disc, _coin, _mark, _box;
        private Font _font;
        private float _shake;

        public float Shake => _shake;

        public void Show()
        {
            _font = Resources.Load<Font>("Art/Jersey20");
            _ring = Shapes.Ring(40, 3);
            _disc = Shapes.Disc(40);
            _coin = Shapes.Disc(2);
            _mark = Shapes.Ring(9, 2, .6f);
            _box = Shapes.Box();
            _chest = Stage.NewSprite("Chest", transform, 0, _box);
            _chest.transform.localScale = new Vector3(18, 11, 1);
            _chest.color = new Color32(122, 74, 36, 255);
            _chestLid = Stage.NewSprite("Chest lid", transform, 0, _box);
            _chestLid.transform.localScale = new Vector3(20, 4, 1);
            _chestLid.color = new Color32(255, 201, 72, 255);
        }

        public void Tell(Happening what, Fight fight, float time)
        {
            var gold = new Color32(255, 210, 94, 255);
            var blue = new Color32(143, 183, 216, 255);
            var red = new Color32(255, 90, 74, 255);
            switch (what.Kind)
            {
                case HappeningKind.Swing: Swing(what, time); break;
                case HappeningKind.FoeHit: Write(what, time); break;
                case HappeningKind.Blocked:
                    Burst(_ring, what.X, what.Y, blue, .35f, .3f, .9f, time);
                    _shake = Mathf.Max(_shake, .1f);
                    break;
                case HappeningKind.HeroHurt:
                    Burst(_ring, what.X, what.Y, red, .25f, .2f, .6f, time);
                    _shake = Mathf.Max(_shake, .18f);
                    break;
                case HappeningKind.HeroDied: _shake = .5f; break;
                case HappeningKind.WatchFull: Burst(_ring, what.X, what.Y, blue, .45f, .3f, 1.3f, time); break;
                case HappeningKind.WatchLost: Burst(_ring, what.X, what.Y, blue, .4f, 1.2f, .3f, time); break;
                case HappeningKind.DashStarted: Burst(_disc, what.X, what.Y + 12, new Color(.8f, .75f, .65f, .35f), .3f, .1f, .35f, time); break;
                case HappeningKind.ChestGold: Burst(_ring, what.X, what.Y, gold, .4f, .2f, .9f, time); break;
                case HappeningKind.ChestHealing: Burst(_ring, what.X, what.Y, new Color32(120, 220, 130, 255), .5f, .2f, 1.2f, time); break;
                case HappeningKind.ChestLightning:
                    foreach (var foe in fight.Foes) Burst(_box, foe.X, foe.Y - 60, new Color32(200, 230, 255, 255), .25f, 3, 1, time, 120);
                    _shake = .3f;
                    break;
            }
        }

        public void Draw(Fight fight, float time)
        {
            _shake = Mathf.Max(0, _shake - Time.deltaTime);
            DrawFlashes(time);
            DrawNumbers(time);
            DrawCoins(fight);
            DrawMarks(fight, time);
            DrawChest(fight, time);
        }

        private void Swing(Happening what, float time)
        {
            var reach = Mathf.RoundToInt((float)what.Value);
            var key = reach * 1000 + Mathf.RoundToInt((float)what.HalfArc * 100);
            if (!_swings.TryGetValue(key, out var arc)) _swings.Add(key, arc = Shapes.Swing(reach, (float)what.HalfArc));
            var flash = Burst(arc, what.X, what.Y, new Color(.93f, .96f, 1, .8f), .16f, .85f, 1, time);
            flash.Renderer.transform.localRotation = Stage.Turn(what.Angle);
        }

        private Flash Burst(Sprite sprite, double x, double y, Color color, float lasts, float from, float to, float time, float tall = 0)
        {
            var renderer = _spareFlashes.Count > 0 ? _spareFlashes.Pop() : Stage.NewSprite("Flash", transform, Stage.Effects);
            renderer.gameObject.SetActive(true);
            renderer.sprite = sprite;
            renderer.transform.localPosition = Stage.At(x, y);
            renderer.transform.localRotation = Quaternion.identity;
            var flash = new Flash { Renderer = renderer, Color = color, At = time, Lasts = lasts, From = from, To = to, Tall = tall };
            renderer.transform.localScale = new Vector3(from, tall > 0 ? tall : from, 1);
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
                flash.Renderer.transform.localScale = new Vector3(size, flash.Tall > 0 ? flash.Tall : size, 1);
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
            text.color = what.Critical ? new Color32(255, 210, 94, 255) : new Color32(255, 246, 228, 255);
            var start = Stage.At(what.X, what.Y - what.Foe.Radius - 8);
            _numbers.Add(new Number { Text = text, Start = start, At = time });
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

        private void DrawCoins(Fight fight)
        {
            for (var i = 0; i < Mathf.Max(_coins.Count, fight.Coins.Count); i++)
            {
                if (i == _coins.Count)
                {
                    _coins.Add(Stage.NewSprite("Coin", transform, Stage.OnGround + 5, _coin));
                    _coins[i].color = new Color32(255, 210, 94, 255);
                }
                _coins[i].enabled = i < fight.Coins.Count;
                if (i >= fight.Coins.Count) continue;
                _coins[i].transform.localPosition = Stage.At(fight.Coins[i].X, fight.Coins[i].Y);
                _coins[i].transform.localScale = Vector3.one * (fight.Coins[i].Value > 1 ? 1.4f : 1);
            }
        }

        private void DrawMarks(Fight fight, float time)
        {
            for (var i = 0; i < Mathf.Max(_marks.Count, fight.Arrivals.Count); i++)
            {
                if (i == _marks.Count) _marks.Add(Stage.NewSprite("Arrival", transform, Stage.OnGround + 1, _mark));
                _marks[i].enabled = i < fight.Arrivals.Count;
                if (i >= fight.Arrivals.Count) continue;
                var arrival = fight.Arrivals[i];
                _marks[i].transform.localPosition = Stage.At(arrival.X, arrival.Y + 5);
                _marks[i].color = new Color(1, .35f, .28f, .55f + .35f * Mathf.Sin(time * 16));
            }
        }

        private void DrawChest(Fight fight, float time)
        {
            var chest = fight.Chest;
            _chest.enabled = _chestLid.enabled = chest != null && (chest.TimeLeft > 4 || (int)(time * 6) % 2 == 0);   // blinks before it goes
            if (chest == null) return;
            _chest.transform.localPosition = Stage.At(chest.X, chest.Y);
            _chestLid.transform.localPosition = Stage.At(chest.X, chest.Y - 6);
            _chest.sortingOrder = Stage.Depth(chest.Y) - 1;
            _chestLid.sortingOrder = Stage.Depth(chest.Y);
        }
    }
}
