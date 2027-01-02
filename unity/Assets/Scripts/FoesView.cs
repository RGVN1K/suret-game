using System.Collections.Generic;
using System.Linq;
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
            /// <summary>All clips by name. Only for a boss and those who belong to it: some have a set for every shape they take.</summary>
            public Dictionary<string, Clip> Clips;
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
        private LookBook _book;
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

        /// <summary>The pictures of a boss are big, so only the one who stands here is loaded, and those who belong to it.</summary>
        private void LoadBoss(SheetShelf shelf, string boss)
        {
            _book ??= LookBook.Read();
            foreach (var kind in new[] { boss }.Concat(HelpersOf(boss)))
            {
                var page = _book.Of(kind);
                var clips = page.clips.ToDictionary(clip => clip.name, clip => Frames(clip.first, clip.count, clip.speed));
                Clip Find(string name) => clips.TryGetValue(name, out var clip) ? clip : clips["walk"];
                _looks.Add(kind, new Look
                {
                    Size = boss == "troll" ? 1.4f : boss == "weaver" && kind == boss ? 1.3f : boss == "bull" ? 1.2f : 1,
                    Sheet = shelf.Take(kind, page.width, page.height, page.feetX, page.feetY, 1),
                    Clips = clips,
                    Walk = Find("walk"),
                    Wait = Find("wait"),
                    Act = boss == "troll" ? Frames(Find("act").First, Find("act").Count, 11) : Find("act"),
                    Open = boss == "troll" ? Frames(Find("act").First + Find("act").Count - 1, 1, 1) : Find("open"),
                    Bare = Find("bare"),
                    Death = Find("death"),
                });
            }
            if (boss == "mask") _looks.Add("guest", _looks[boss]);   // that is the whole trick: everybody wears the same face
            if (boss == "masters") _looks.Add("elder", _looks[boss]);
        }

        private static string[] HelpersOf(string boss)
        {
            switch (boss)
            {
                case "weaver": return new[] { "spider" };
                case "lone": return new[] { "crumb" };
                case "daughter": return new[] { "teddy" };
                case "jars": return new[] { "jar", "recall" };
                case "sewn": return new[] { "scrap" };
                case "evergreen": return new[] { "peg" };
                default: return new string[0];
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
            var white = time - view.HitAt < FlashFor;
            body.color = Tint(foe, white, time);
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
            if (foe.Kind == "unpaid") size *= .92f + .5f * (float)foe.Fat;
            if (foe.IsBoss) white = false;   // so big a white flash would blind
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
            if (OwnClip(foe, look, hero, clock) is int own) return own;
            switch (foe.Pose)
            {
                case BossPose.Open: return look.Open.At(clock);
                case BossPose.Warn: return look.Wait.At(clock);
                case BossPose.Strike: return look.Act.At(clock);
                case BossPose.Bare: return look.Bare.At(clock);
            }
            if (foe.IsBoss) return look.Walk.At(clock);
            if (look.Clips != null && foe.Kind != "spider") return foe.Kind == "crumb" && foe.IsGoingHome ? look.Act.At(clock) : look.Walk.At(clock);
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

        /// <summary>Some bosses have a whole set of pictures for every shape they take. Null: the usual ones will do.</summary>
        private static int? OwnClip(FoeBody foe, Look look, HeroBody hero, float clock)
        {
            int? Play(string name) => look.Clips.TryGetValue(name, out var clip) ? clip.At(clock) : (int?)null;
            var pose = foe.Pose == BossPose.Warn ? "wait" : foe.Pose == BossPose.Strike ? "act" : foe.Pose == BossPose.Open ? "open" : "walk";
            var open = foe.OpenFor > 0;
            switch (foe.Kind)
            {
                case "daughter": return Play((foe.Phase == 0 ? "" : foe.Phase == 1 ? "b_" : "i_") + pose);
                case "masters":
                case "elder": return Play((foe.IsSage ? "m_" : "") + pose);
                case "paper" when !open: return Play(foe.Shape == 0 ? "walk" : foe.Shape == 1 ? "act" : "wait");
                case "arms" when !open && foe.Arms < 7:
                    var arms = look.Clips["n" + Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(2, foe.Arms) / 2f) * 2, 2, 6)];
                    return arms.First + (foe.Pose == BossPose.Warn ? 4 : foe.Pose == BossPose.Strike ? 5 : (int)(clock * 7) % 4);
                case "sewn" when !open && foe.Parts < 7:
                    return look.Clips["p" + foe.Parts].First + (foe.Pose == BossPose.Warn ? 2 : foe.Pose == BossPose.Strike ? 3 : (int)(clock * 5) % 2);
                case "scrap": return Play(foe.Part == 2 ? "b_walk" : foe.Part == 4 ? "o_walk" : "walk");
                case "guest": return Play(foe.ShowsFor > 0 ? "act" : "walk");
                case "mirror" when !open && foe.Pose != BossPose.Strike && System.Math.Cos(Geometry.Angle(foe.X, foe.Y, hero.X, hero.Y) - foe.LooksAt) < .3: return Play("back");
                default: return null;
            }
        }

        private static float Size(FoeBody foe) =>
            foe.IsTotem ? 1 : foe.Champion ? 1.4f : foe.Splits ? 1.35f : foe.Small ? .75f : 1 + .13f * foe.Meals;

        /// <summary>What an element did to it shows as a color.</summary>
        private static Color Tint(FoeBody foe, bool hit, float time)
        {
            if (foe.IsVeiled) return new Color(1, 1, 1, hit ? .42f : .07f);
            if (foe.RagesFor > 0) return Color.Lerp(Color.white, new Color(1, .35f, .24f), .45f + .2f * Mathf.Sin(time * 18));
            if (foe.IsBoss && hit) return new Color(1, .8f, .76f);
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
