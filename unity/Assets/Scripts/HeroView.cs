using Suret.Core;
using Suret.Data;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>Chooses which drawing of the hero fits the moment. The rules do not know that drawings exist.</summary>
    public sealed class HeroView : MonoBehaviour
    {
        private const int FeetBelowMiddle = 15;
        private const float PixelsPerStride = 34;
        private const float SwingShows = .34f, SkillShows = .44f;
        private const int GhostCount = 5;

        private HeroDrawings _drawings;
        private HeroDrawings.Drawing _now;
        private SpriteRenderer _body, _ring, _ringBed;
        private SpriteRenderer _shadow;
        private SpriteRenderer _watch;
        private SpriteRenderer _post;
        private Color _stepColor;
        private bool _isKnight;
        private readonly SpriteRenderer[] _ghosts = new SpriteRenderer[GhostCount];
        private SpriteRenderer _barBack, _bar, _shellBar, _shield;
        private readonly SpriteRenderer[] _arrows = new SpriteRenderer[2];
        private float? _aim;
        private Vector2 _before;
        private Vector2 _drawnAt;
        private float _stride;
        private float _swungAt = -9, _diedAt = -1, _ghostAt;
        private int _swing;
        private string _skillPose = "";
        private float _skilledAt = -9;
        private int _skills;
        private bool _backwards;
        private int _nextGhost;

        /// <summary>Where he is drawn, between two steps of the rules.</summary>
        public Vector2 Place => _drawnAt;

        public void Show(Fight fight, HeroDrawings drawings)
        {
            var hero = fight.Hero;
            _isKnight = fight.Climb.Loadout.HeroId == "knight";
            ColorUtility.TryParseHtmlString(fight.Climb.Loadout.Hero.Step.Color, out _stepColor);
            _drawings = drawings;
            _post = Stage.NewSprite("Watch circle", transform, Stage.OnGround, Shapes.Ring(48, 1.5f));
            _watch = Stage.NewSprite("Watch", transform, Stage.OnGround - 1, Shapes.Disc(48));
            _shadow = Stage.NewSprite("Shadow", transform, Stage.OnGround + 2, Shapes.Disc(10, .4f));
            _shadow.color = new Color(0, 0, 0, .35f);
            for (var i = 0; i < GhostCount; i++) _ghosts[i] = Stage.NewSprite("Ghost", transform, 0);
            _body = Stage.NewSprite("Body", transform, 0);
            _ringBed = Stage.NewSprite("Ring bed", transform, Stage.Overlay + 4);
            _ringBed.color = new Color32(10, 20, 32, 255);
            _ring = Stage.NewSprite("Ring", transform, Stage.Overlay + 5);
            _ring.color = new Color32(200, 244, 255, 255);
            var box = Shapes.Box();
            _barBack = NewBar(box, new Color32(18, 13, 13, 255));
            _barBack.sortingOrder--;
            var arrowhead = Shapes.Arrowhead();
            for (var i = 0; i < _arrows.Length; i++) _arrows[i] = Stage.NewSprite("Aim", transform, Stage.Numbers + 1, arrowhead);
            _bar = NewBar(box, new Color32(110, 200, 90, 255));
            _shellBar = NewBar(box, new Color32(170, 225, 255, 255));
            _shield = NewBar(box, new Color32(200, 220, 240, 255));
            _before = _drawnAt = new Vector2((float)hero.X, (float)hero.Y);
        }

        private SpriteRenderer NewBar(Sprite box, Color color)
        {
            var bar = Stage.NewSprite("Bar", transform, Stage.Overlay + 10, box);
            bar.color = color;
            return bar;
        }

        /// <summary>Call before each step of the rules, so drawing can glide between the last two places.</summary>
        public void Remember(HeroBody hero) => _before = new Vector2((float)hero.X, (float)hero.Y);

        public void SwingNow(int casts, float time)
        {
            _swungAt = time;
            _swing = (casts - 1) % 3;
        }

        /// <summary>The first skill takes turns between three poses, so it does not look the same each time.</summary>
        public void SkillNow(float time) => Pose(_drawings.Shape.FirstSkill[++_skills % _drawings.Shape.FirstSkill.Count], time);
        public void SecondNow(int road, float time) => Pose(_drawings.Shape.SecondSkill[road], time);

        private void Pose(string pose, float time)
        {
            _skillPose = pose;
            _skilledAt = time;
        }

        private void OnDestroy() => _drawings?.Destroy();

        public void Draw(HeroBody hero, double fullHealth, float between, float time)
        {
            var place = Vector2.Lerp(_before, new Vector2((float)hero.X, (float)hero.Y), between);
            MoveLegs(place, hero.Face);
            _drawnAt = place;

            var feet = Stage.At(place.x, place.y + FeetBelowMiddle);
            var shake = hero.HurtFor > .1 ? Mathf.Sin(time * 60) * 2 : 0;
            _body.transform.localPosition = feet + new Vector3(shake, 0, 0);
            _body.flipX = hero.Face < 0;
            _now = Pick(hero, time);
            _body.sprite = _now.Body;
            _body.sortingOrder = Stage.Depth(place.y);
            _body.color = hero.HurtFor > 0 ? new Color(1, .55f, .5f) : Color.white;
            _shadow.transform.localPosition = feet;
            DrawRing(hero);

            DrawGhosts(hero, feet, time);
            DrawWatch(hero);
            DrawBars(hero, fullHealth, place);
            DrawAim(hero, place);
        }

        /// <summary>A light line around him that lies over the crowd: he can be found even with thirty foes in front of him.</summary>
        private void DrawRing(HeroBody hero)
        {
            Follow(_ringBed, true);
            Follow(_ring, false);
            void Follow(SpriteRenderer ring, bool thick)
            {
                ring.enabled = !hero.Dead;
                ring.sprite = thick ? _now.Thick : _now.Thin;
                ring.flipX = _body.flipX;
                ring.transform.localPosition = _body.transform.localPosition;
            }
        }

        /// <summary>Two arrowheads that point where the next blow goes. They lie over everything, so no crowd can hide them.</summary>
        private void DrawAim(HeroBody hero, Vector2 place)
        {
            for (var i = 0; i < _arrows.Length; i++)
            {
                var arrow = _arrows[i];
                arrow.enabled = !hero.Dead && _aim.HasValue;
                if (!arrow.enabled) continue;
                var reach = 36 + i * 7;
                arrow.transform.localPosition = Stage.At(place.x + Mathf.Cos(_aim.Value) * reach, place.y - 4 + Mathf.Sin(_aim.Value) * reach * .92f);
                arrow.transform.localRotation = Stage.Turn(_aim.Value);
            }
        }

        /// <param name="angle">Where the mouse is, seen from the hero. Null: nobody aims.</param>
        public void PointAt(float? angle) => _aim = angle;

        /// <summary>Health over his head, so the eyes can stay on the fight. The small square is the shield: it shows when it is ready.</summary>
        private void DrawBars(HeroBody hero, double fullHealth, Vector2 place)
        {
            const float width = 26;
            void Fill(SpriteRenderer bar, float part, float y, float height)
            {
                part = Mathf.Clamp01(part);
                bar.enabled = !hero.Dead && part > 0;
                bar.transform.localScale = new Vector3(width * part, height, 1);
                bar.transform.localPosition = Stage.At(place.x - width / 2 + width * part / 2, y);
            }
            Fill(_barBack, 1, place.y - 38, 5);
            Fill(_bar, (float)(hero.Hp / fullHealth), place.y - 38, 3);
            Fill(_shellBar, (float)(hero.Shell / fullHealth), place.y - 42, 2);
            _shield.enabled = _isKnight && !hero.Dead && hero.BlockIn <= 0;
            _shield.transform.localScale = new Vector3(4, 5, 1);
            _shield.transform.localPosition = Stage.At(place.x - width / 2 - 5, place.y - 38);
        }

        /// <summary>The legs move as fast as the body does, and backwards when he backs away from what he is looking at.</summary>
        private void MoveLegs(Vector2 place, int face)
        {
            var way = place - _drawnAt;
            if (way.magnitude > 40) return;
            if (way.magnitude > .05f) _backwards = Mathf.Abs(way.x) > way.magnitude * .35f ? way.x * face < 0 : _backwards && Mathf.Abs(way.x) > .02f;
            _stride = Mathf.Repeat(_stride + way.magnitude / PixelsPerStride * (_backwards ? -1 : 1), 1);
        }

        private HeroDrawings.Drawing Pick(HeroBody hero, float time)
        {
            if (hero.Dead)
            {
                if (_diedAt < 0) _diedAt = time;
                return _drawings.Take("death", Mathf.Min(4, (int)((time - _diedAt) * 8)), -1);
            }
            var legs = hero.Walking ? (int)(_stride * Wardrobe.StepsOfAWalk) % Wardrobe.StepsOfAWalk : -1;
            HeroDrawings.Drawing Take(string pose, int frame) => _drawings.Take(pose, frame, legs);

            if (hero.Act == Act.Whirl)
            {
                _body.flipX = (int)(time * 12) % 2 == 0;
                return Take("spin", 1 + (int)(time * 14) % 3);
            }
            var since = time - _skilledAt;
            var holds = hero.Act != Act.None && hero.Act != Act.Gust;
            if (_skillPose != "" && since >= 0 && (since < SkillShows || holds))
                return Take(_skillPose, holds && since > .24f ? 2 + (int)(time * 3) % 2 : Mathf.Min(4, (int)(since * (since < .1f ? 11 : 12))));
            if (hero.Dash != null) return Take("skill", hero.Dash.IsStep ? 1 : (int)(time * 12) % 2);

            since = time - _swungAt;
            if (since < SwingShows) return Take(_drawings.Style + _swing, 2 + Mathf.Min(3, (int)(since * 12)));
            if (hero.HurtFor > 0) return Take("hurt", hero.HurtFor > .1 ? 0 : 1);
            // The arm goes up just before the blow, so the blade comes down exactly when the hit lands.
            if (hero.AttackIn > 0 && hero.AttackIn < .2 && since < 2.5f) return Take(_drawings.Style + hero.Casts % 3, hero.AttackIn < .11 ? 1 : 0);
            if (!hero.Walking) return Take("idle", (int)(time * 4) % 4);
            return _backwards ? Take("idle", (int)(_stride * 4) % 4) : Take("walk", (int)(_stride * 6) % 6);
        }

        private void DrawGhosts(HeroBody hero, Vector3 feet, float time)
        {
            if (hero.Dash != null && time > _ghostAt)
            {
                _ghostAt = time + .035f;
                var ghost = _ghosts[_nextGhost++ % GhostCount];
                ghost.sprite = _body.sprite;
                ghost.flipX = _body.flipX;
                ghost.sortingOrder = _body.sortingOrder - 1;
                ghost.transform.localPosition = feet;
                ghost.color = new Color(_stepColor.r, _stepColor.g, _stepColor.b, .5f);
            }
            foreach (var ghost in _ghosts)
            {
                var color = ghost.color;
                color.a = Mathf.Max(0, color.a - Time.deltaTime * 2.5f);
                ghost.color = color;
            }
        }

        private void DrawWatch(HeroBody hero)
        {
            var shows = hero.HasPost && !hero.Dead;
            _post.enabled = _watch.enabled = shows;
            if (!shows) return;
            var watch = (float)hero.Vigil;
            _post.transform.localPosition = _watch.transform.localPosition = Stage.At(hero.PostX, hero.PostY);
            _watch.transform.localScale = Vector3.one * Mathf.Max(.02f, watch);
            _post.color = new Color(.5f, .7f, 1, .35f + .5f * watch);
            _watch.color = new Color(.5f, .7f, 1, .04f + .07f * watch);
        }
    }
}
