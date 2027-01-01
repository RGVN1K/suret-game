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
        private const float GrowsFor = .28f, FlashFor = .1f, BodyStays = .55f;

        /// <summary>Some frames of a sheet, played in a circle.</summary>
        private struct Clip
        {
            public int First, Count;
            public float Speed;

            public int At(float time) => First + (int)(time * Speed) % Count;
        }

        /// <summary>How a kind of foe is drawn.</summary>
        private sealed class Look
        {
            public Sheet Sheet;
            public Clip Walk, Act, Wait, Open, Bare, Death;
            public float Size = 1;
        }

        private sealed class View
        {
            public SpriteRenderer Body, Mark, Ring, Guard;
            public Look Look;
            public Vector2 Before;
            public float BornAt, HitAt, Clock, StruckAt;
            public bool Lifted;
            public int LastFrame;
        }

        private readonly Dictionary<string, Look> _looks = new Dictionary<string, Look>();
        private readonly Dictionary<FoeBody, View> _alive = new Dictionary<FoeBody, View>();
        private readonly List<(View View, float At)> _falling = new List<(View, float)>();
        private readonly Stack<View> _spare = new Stack<View>();
        private readonly List<FoeBody> _gone = new List<FoeBody>();
        private Sprite _totem, _crown, _plate, _seal, _guard;
        private int _born;
        private float _drawnAt;

        private static Clip Frames(int first, int count, float speed) => new Clip { First = first, Count = count, Speed = speed };

        public void Show(SheetShelf shelf, Fight fight)
        {
            if (fight.Climb.BossAt(fight.Round) is string boss) LoadBoss(shelf, boss);
            _looks.Add("goblin", new Look { Sheet = shelf.Take("goblin", 52, 46, 17, 37, 1), Walk = Frames(0, 6, 10), Act = Frames(6, 5, 16), Death = Frames(11, 3, 10) });
            _looks.Add("wolf", new Look { Sheet = shelf.Take("wolf", 50, 47, 25, 35, 2), Walk = Frames(0, 6, 14), Wait = Frames(6, 2, 8), Act = Frames(8, 2, 10), Death = Frames(10, 2, 10) });
            _looks.Add("orc", new Look { Sheet = shelf.Take("orc", 81, 71, 31, 56, 1), Walk = Frames(0, 6, 10), Act = Frames(6, 6, 18), Death = Frames(12, 3, 10) });
            _looks.Add("bomber", new Look { Sheet = shelf.Take("bomber", 40, 47, 21, 44, 1), Walk = Frames(0, 4, 14), Act = Frames(4, 4, 16), Death = Frames(8, 3, 10) });
            _looks.Add("wraith", new Look { Sheet = shelf.Take("wraith", 49, 55, 18, 54, 1), Walk = Frames(0, 4, 8), Act = Frames(4, 2, 8), Death = Frames(6, 2, 10) });
            _looks.Add("archer", new Look { Sheet = shelf.Take("archer", 40, 35, 18, 29, 1), Walk = Frames(0, 6, 10), Act = Frames(6, 3, 14), Death = Frames(9, 3, 10), Wait = Frames(12, 2, 4) });
            _looks.Add("ghoul", new Look { Sheet = shelf.Take("ghoul", 44, 33, 17, 27, 1), Walk = Frames(0, 4, 10), Act = Frames(4, 3, 10), Wait = Frames(7, 2, 7), Death = Frames(9, 3, 10) });
            _looks.Add("ram", new Look { Sheet = shelf.Take("ram", 50, 43, 25, 31, 1), Walk = Frames(0, 4, 11), Wait = Frames(4, 2, 9), Act = Frames(6, 3, 14), Death = Frames(9, 2, 10) });
            _looks.Add("shield", new Look { Sheet = shelf.Take("shield", 64, 54, 28, 46, 1), Walk = Frames(0, 6, 10), Act = Frames(6, 3, 8), Death = Frames(9, 3, 10) });
            _looks.Add("gargoyle", new Look { Sheet = shelf.Take("gargoyle", 69, 66, 34, 61, 1), Walk = Frames(0, 4, 9), Wait = Frames(4, 1, 2), Act = Frames(5, 2, 9), Death = Frames(7, 3, 8) });
            _looks.Add("digger", new Look { Sheet = shelf.Take("digger", 47, 37, 15, 31, 1), Walk = Frames(0, 6, 10), Act = Frames(6, 4, 12), Death = Frames(10, 3, 10) });
            _looks.Add("shaman", new Look { Sheet = shelf.Take("shaman", 55, 65, 32, 59, 1), Walk = Frames(0, 6, 10), Act = Frames(6, 2, 8), Death = Frames(8, 3, 10) });
            _totem = PropSprite("totem");
            _guard = Shapes.Arc(17, 2, .9f);
            _crown = Shapes.Crown();
            _plate = Shapes.Plate();
            _seal = Shapes.Diamond();
        }

        /// <summary>The pictures of a boss are big, so only the one who stands here is loaded.</summary>
        private void LoadBoss(SheetShelf shelf, string boss)
        {
            switch (boss)
            {
                case "troll":
                    _looks.Add(boss, new Look { Size = 1.4f, Sheet = shelf.Take(boss, 179, 169, 67, 139, 1), Walk = Frames(0, 6, 7), Wait = Frames(6, 3, 7), Act = Frames(9, 5, 11), Open = Frames(13, 1, 1), Death = Frames(14, 3, 6) });
                    break;
                case "weaver":
                    _looks.Add(boss, new Look { Size = 1.3f, Sheet = shelf.Take(boss, 166, 131, 71, 101, 1), Walk = Frames(0, 4, 9), Wait = Frames(4, 2, 9), Act = Frames(6, 2, 9), Open = Frames(8, 2, 6), Death = Frames(10, 3, 6) });
                    _looks.Add("spider", new Look { Sheet = shelf.Take("spider", 34, 25, 16, 24, 1), Walk = Frames(0, 4, 14), Act = Frames(4, 2, 10), Death = Frames(6, 2, 10) });
                    break;
                case "bull":
                    _looks.Add(boss, new Look { Size = 1.2f, Sheet = shelf.Take(boss, 154, 135, 58, 110, 1), Walk = Frames(0, 4, 9), Wait = Frames(4, 2, 10), Act = Frames(6, 4, 16), Open = Frames(10, 2, 6), Death = Frames(12, 3, 5) });
                    break;
                case "lancer":
                    _looks.Add(boss, new Look { Sheet = shelf.Take(boss, 168, 170, 63, 140, 1), Walk = Frames(0, 4, 6), Wait = Frames(4, 2, 7), Act = Frames(6, 2, 9), Open = Frames(8, 2, 5), Death = Frames(10, 3, 5) });
                    break;
                case "bell":
                    _looks.Add(boss, new Look { Sheet = shelf.Take(boss, 114, 180, 45, 150, 1), Walk = Frames(0, 4, 7), Wait = Frames(4, 2, 7), Act = Frames(6, 4, 10), Open = Frames(10, 2, 5), Bare = Frames(12, 2, 7), Death = Frames(14, 3, 5) });
                    break;
                case "sentry":
                    _looks.Add(boss, new Look { Sheet = shelf.Take(boss, 133, 168, 35, 138, 1), Walk = Frames(0, 4, 6), Wait = Frames(4, 2, 7), Act = Frames(6, 2, 9), Open = Frames(8, 2, 5), Death = Frames(10, 3, 5) });
                    break;
            }
        }

        /// <summary>Stones, fires and totems are 56 x 64 pictures that stand on a point near their lower edge.</summary>
        public static Sprite PropSprite(string name)
        {
            var picture = Resources.Load<Texture2D>("Art/prop_" + name);
            return Sprite.Create(picture, new Rect(0, 0, picture.width, picture.height), new Vector2(.5f, 1 - 58f / 64), 1, 0, SpriteMeshType.FullRect);
        }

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
            view.Mark.enabled = view.Ring.enabled = view.Guard.enabled = false;
            _falling.Add((view, time));
        }

        public void Draw(Fight fight, float between, float time)
        {
            var passed = Mathf.Max(0, time - _drawnAt);
            _drawnAt = time;
            foreach (var foe in fight.Foes)
            {
                if (!_alive.TryGetValue(foe, out var view)) _alive.Add(foe, view = Take(foe, time));
                view.Clock += passed * (foe.SlowFor > 0 || fight.Arena.Wades(foe) ? .6f : 1);   // slow legs show that it is slowed
                DrawOne(foe, view, fight.Hero, between, time);
            }
            FallDown(time);
            if (_alive.Count > fight.Foes.Count) SendAwayTheMissing(fight.Foes);
        }

        private void DrawOne(FoeBody foe, View view, HeroBody hero, float between, float time)
        {
            var place = Vector2.Lerp(view.Before, new Vector2((float)foe.X, (float)foe.Y), between);
            var body = view.Body;
            body.enabled = !foe.IsUnder;   // of a digger one only sees the earth move, and that is drawn on the ground
            if (foe.IsUnder)
            {
                view.Mark.enabled = view.Ring.enabled = view.Guard.enabled = false;
                return;
            }
            body.sortingOrder = Stage.Depth(place.y);
            body.color = Tint(foe);
            var white = time - view.HitAt < FlashFor;
            var size = Size(foe);
            DrawMark(foe, view, place, size);
            if (foe.IsTotem)
            {
                view.Ring.enabled = false;
                body.sprite = _totem;
                body.flipX = false;
                body.transform.localPosition = Stage.At(place.x, place.y + 14);
                body.transform.localScale = white ? Vector3.one * 1.08f : Vector3.one;
                return;
            }
            size *= view.Look.Size;
            DrawGuard(foe, view, place);
            view.LastFrame = foe.Kind == "troll" ? PickTroll(foe, view, time) : Pick(foe, view.Look, hero, view.Clock);
            // The second row of the wolf holds nothing but the eyes.
            body.sprite = view.Look.Sheet.Frame(foe.Ghost && !white ? 1 : 0, view.LastFrame, white);
            body.flipX = (foe.RushFor > 0 || foe.IsBoss && foe.Pose != BossPose.Walk) && foe.Kind != "goblin" ? body.flipX : hero.X < foe.X;
            body.transform.localPosition = Stage.At(place.x, place.y + foe.Radius * .9);
            var grown = Mathf.Clamp01((time - view.BornAt) / GrowsFor);   // they rise out of the ground
            body.transform.localScale = new Vector3((1.35f - .35f * grown) * size, (.35f + .65f * grown) * size, 1);
            if (foe.IsBoss) view.Ring.enabled = false;   // nobody overlooks a boss
            else DrawRing(foe, view, time);
        }

        /// <summary>A bright arc where the shield is, so one sees from which side to strike.</summary>
        private void DrawGuard(FoeBody foe, View view, Vector2 place)
        {
            var guard = view.Guard;
            guard.enabled = foe.Kind == "shield";
            if (!guard.enabled) return;
            guard.sprite = _guard;
            guard.color = new Color32(201, 210, 216, 255);
            guard.sortingOrder = Stage.Depth(place.y) + 1;
            guard.transform.localPosition = Stage.At(place.x, place.y);
            guard.transform.localRotation = Stage.Turn(foe.LooksAt);
        }

        /// <summary>The club goes up, comes down, and stays in the ground for as long as its weak spot is open.</summary>
        private static int PickTroll(FoeBody foe, View view, float time)
        {
            var look = view.Look;
            if (foe.StunFor > 0) return look.Walk.First;
            if (foe.WaitFor > 0)
            {
                view.Lifted = true;
                return look.Wait.First + Mathf.Clamp((int)((.9 - foe.WaitFor) * 6), 0, 2);
            }
            if (view.Lifted)
            {
                view.Lifted = false;
                view.StruckAt = time;
            }
            var frame = (int)((time - view.StruckAt) * look.Act.Speed);
            if (frame >= 0 && frame < look.Act.Count) return look.Act.First + frame;
            return foe.OpenFor > 0 ? look.Open.First : look.Walk.At(view.Clock);
        }

        /// <summary>Red and beating: it strikes within a moment. Orange: it hurts from afar or explodes. Gold: worth hunting.</summary>
        private static void DrawRing(FoeBody foe, View view, float time)
        {
            var ring = view.Ring;
            var ready = foe.StunFor <= 0;
            var strikes = ready && (foe.FuseFor > 0 || foe.DrawFor > 0 || foe.WaitFor > 0 || foe.RushFor > 0 || foe.Kind == "wraith" && foe.ShootIn < .45);
            var hunted = foe.Prey || foe.Champion;
            var far = ready && (foe.Kind == "archer" || foe.Kind == "bomber" || foe.Kind == "wraith" || foe.Kind == "shaman" || foe.Kind == "digger" || foe.Kind == "gargoyle" && !foe.IsStone);
            ring.enabled = strikes || hunted || far;
            if (!ring.enabled) return;
            ring.color = strikes ? new Color32(255, 58, 42, 255) : hunted ? new Color32(255, 210, 94, 255) : new Color32(255, 144, 64, 255);
            ring.sprite = view.Look.Sheet.RingOf(view.Body.sprite, strikes && Mathf.Sin(time * 26) > 0);
            ring.flipX = view.Body.flipX;
            ring.transform.localPosition = view.Body.transform.localPosition;
            ring.transform.localScale = view.Body.transform.localScale;
        }

        private static int Pick(FoeBody foe, Look look, HeroBody hero, float clock)
        {
            if (foe.StunFor > 0) return look.Walk.First;
            switch (foe.Pose)
            {
                case BossPose.Open: return look.Open.At(clock);
                case BossPose.Warn: return look.Wait.At(clock);
                case BossPose.Strike: return look.Act.At(clock);
                case BossPose.Bare: return look.Bare.At(clock);
            }
            if (foe.IsBoss) return look.Walk.At(clock);
            switch (foe.Kind)
            {
                case "wolf":
                case "ram": return foe.RushFor > 0 ? look.Act.At(clock) : foe.WaitFor > 0 ? look.Wait.At(clock) : look.Walk.At(clock);
                case "archer": return foe.DrawFor > 0 ? look.Wait.At(clock) : look.Walk.At(clock);
                case "wraith": return foe.ShootIn < .4 ? look.Act.At(clock) : look.Walk.At(clock);
                case "bomber": return foe.FuseFor > 0 ? look.Act.At(clock) : look.Walk.At(clock);
                case "gargoyle" when foe.IsStone: return look.Wait.First;
                case "ghoul" when foe.EatFor > 0: return look.Wait.At(clock);
            }
            var near = !hero.Dead && Geometry.Distance(foe.X, foe.Y, hero.X, hero.Y) < foe.Radius + 26;
            return near ? look.Act.At(clock) : look.Walk.At(clock);
        }

        private static float Size(FoeBody foe) =>
            foe.IsTotem ? 1 : foe.Champion ? 1.4f : foe.Splits ? 1.35f : foe.Small ? .75f : 1 + .13f * foe.Meals;

        /// <summary>What an element did to it shows as a color.</summary>
        private static Color Tint(FoeBody foe)
        {
            if (foe.FrozenFor > 0) return new Color(.55f, .8f, 1);
            if (foe.BurnFor > 0) return new Color(1, .66f, .45f);
            if (foe.VenomFor > 0) return new Color(.7f, 1, .5f);
            if (foe.WetFor > 0) return new Color(.65f, .8f, 1);
            if (foe.BleedFor > 0) return new Color(1, .7f, .7f);
            return foe.StunFor > 0 ? new Color(.8f, .8f, .9f) : Color.white;
        }

        /// <summary>A crown for prey and champions, a plate for steel, a purple stone for magic. They change how one should fight.</summary>
        private void DrawMark(FoeBody foe, View view, Vector2 place, float size)
        {
            var mark = view.Mark;
            var crowned = foe.Prey || foe.Champion;
            mark.enabled = crowned || foe.Steel > 0 || foe.Seal > 0;
            if (!mark.enabled) return;
            mark.sprite = crowned ? _crown : foe.Steel > 0 ? _plate : _seal;
            mark.color = crowned ? foe.Prey ? new Color32(255, 210, 60, 255) : new Color32(255, 120, 80, 255) : foe.Steel > 0 ? new Color32(201, 210, 216, 255) : new Color32(185, 140, 240, 255);
            mark.sortingOrder = Stage.Depth(place.y) + 1;
            mark.transform.localPosition = crowned ? Stage.At(place.x, place.y - 24 * size - (foe.Kind == "orc" ? 10 : 0)) : Stage.At(place.x, place.y + foe.Radius + 8);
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
                var death = view.Look?.Death ?? default;
                if (view.Look != null) view.Body.sprite = view.Look.Sheet.Frame(0, death.First + Mathf.Min(death.Count - 1, (int)(since * death.Speed)), since < .06f);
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
            var view = _spare.Count > 0 ? _spare.Pop() : new View { Body = Stage.NewSprite("Foe", transform, 0), Mark = Stage.NewSprite("Mark", transform, 0), Ring = Stage.NewSprite("Ring", transform, Stage.Overlay + 3), Guard = Stage.NewSprite("Guard", transform, 0) };
            view.Body.gameObject.SetActive(true);
            view.Look = foe.IsTotem ? null : _looks[foe.Kind];
            view.Before = new Vector2((float)foe.X, (float)foe.Y);
            view.BornAt = time;
            view.HitAt = view.StruckAt = -9;
            view.Lifted = false;
            view.Clock = _born++ * .37f % 3;   // so the crowd does not march in step
            return view;
        }

        private void PutAway(View view)
        {
            view.Mark.enabled = view.Ring.enabled = view.Guard.enabled = false;
            view.Body.gameObject.SetActive(false);
            _spare.Push(view);
        }
    }
}
