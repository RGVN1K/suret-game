using System.Collections.Generic;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// Draws the crowd. Up to 230 foes come and go in a round, so their objects are kept and used again
    /// instead of being made and thrown away each time.
    /// </summary>
    public sealed class FoesView : MonoBehaviour
    {
        private const int WalkFirst = 0, WalkFrames = 6, ActFirst = 6, ActFrames = 5, DeathFirst = 11, DeathFrames = 3;
        private const float GrowsFor = .28f, FlashFor = .1f, BodyStays = .55f;

        private sealed class View
        {
            public SpriteRenderer Body;
            public Vector2 Before;
            public float BornAt, HitAt, Offset;
        }

        private readonly Dictionary<FoeBody, View> _alive = new Dictionary<FoeBody, View>();
        private readonly List<(View View, float At)> _falling = new List<(View, float)>();
        private readonly Stack<View> _spare = new Stack<View>();
        private readonly List<FoeBody> _gone = new List<FoeBody>();
        private Sheet _sheet;
        private int _born;

        public void Show() => _sheet = new Sheet("goblin", 52, 46, 17, 37, 1);

        public void Remember(IReadOnlyList<FoeBody> foes)
        {
            foreach (var foe in foes)
                if (_alive.TryGetValue(foe, out var view)) view.Before = new Vector2((float)foe.X, (float)foe.Y);
        }

        public void Flash(FoeBody foe, float time)
        {
            if (_alive.TryGetValue(foe, out var view)) view.HitAt = time;
        }

        /// <summary>The foe is gone from the rules, but its body still has to fall over.</summary>
        public void Fall(FoeBody foe, float time)
        {
            if (!_alive.TryGetValue(foe, out var view)) return;
            _alive.Remove(foe);
            _falling.Add((view, time));
        }

        public void Draw(Fight fight, float between, float time)
        {
            foreach (var foe in fight.Foes)
            {
                if (!_alive.TryGetValue(foe, out var view)) _alive.Add(foe, view = Take(foe, time));
                DrawOne(foe, view, fight.Hero, between, time);
            }
            FallDown(time);
            if (_alive.Count > fight.Foes.Count) SendAwayTheMissing(fight.Foes);
        }

        private void DrawOne(FoeBody foe, View view, HeroBody hero, float between, float time)
        {
            var place = Vector2.Lerp(view.Before, new Vector2((float)foe.X, (float)foe.Y), between);
            var near = !hero.Dead && Geometry.Distance(foe.X, foe.Y, hero.X, hero.Y) < foe.Radius + 26;
            var clock = time + view.Offset;
            var frame = near ? ActFirst + (int)(clock * 16) % ActFrames : WalkFirst + (int)(clock * 10) % WalkFrames;
            view.Body.sprite = _sheet.Frame(0, frame, time - view.HitAt < FlashFor);
            view.Body.flipX = hero.X < foe.X;
            view.Body.sortingOrder = Stage.Depth(place.y);
            view.Body.transform.localPosition = Stage.At(place.x, place.y + foe.Radius * .9);
            var grown = Mathf.Clamp01((time - view.BornAt) / GrowsFor);   // they rise out of the ground
            view.Body.transform.localScale = new Vector3(1.35f - .35f * grown, .35f + .65f * grown, 1);
        }

        private void FallDown(float time)
        {
            for (var i = _falling.Count - 1; i >= 0; i--)
            {
                var (view, at) = _falling[i];
                var since = time - at;
                if (since > BodyStays)
                {
                    PutAway(view);
                    _falling.RemoveAt(i);
                    continue;
                }
                view.Body.sprite = _sheet.Frame(0, DeathFirst + Mathf.Min(DeathFrames - 1, (int)(since * 10)), since < .06f);
                view.Body.transform.localScale = Vector3.one;
                view.Body.color = new Color(1, 1, 1, Mathf.Clamp01((BodyStays - since) / .25f));
            }
        }

        private void SendAwayTheMissing(IReadOnlyList<FoeBody> foes)
        {
            _gone.Clear();
            var here = new HashSet<FoeBody>(foes);
            foreach (var foe in _alive.Keys) if (!here.Contains(foe)) _gone.Add(foe);
            foreach (var foe in _gone)
            {
                PutAway(_alive[foe]);
                _alive.Remove(foe);
            }
        }

        private View Take(FoeBody foe, float time)
        {
            var view = _spare.Count > 0 ? _spare.Pop() : new View { Body = Stage.NewSprite("Goblin", transform, 0) };
            view.Body.gameObject.SetActive(true);
            view.Body.color = Color.white;
            view.Before = new Vector2((float)foe.X, (float)foe.Y);
            view.BornAt = time;
            view.HitAt = -9;
            view.Offset = _born++ * .37f % 3;   // so the crowd does not march in step
            return view;
        }

        private void PutAway(View view)
        {
            view.Body.gameObject.SetActive(false);
            _spare.Push(view);
        }
    }
}
