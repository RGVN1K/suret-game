using Suret.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Suret.Game
{
    /// <summary>What stands around the arena during a fight: health, watch, time, gold, the task and the two buttons.</summary>
    public sealed class Hud
    {
        private const float MessageShows = 2.6f, TipShows = 5;
        private const float BarWidth = 316, BossBarWidth = 796;

        private readonly Ui _ui;
        private readonly RectTransform _page;
        private Text _where, _health, _watchText, _time, _gold, _goal, _tip, _message;
        private RectTransform _healthBar, _shellBar, _watchBar;
        private PowerButton _step, _charge, _second;
        private GameObject _bossFrame;
        private RectTransform _bossBar;
        private Text _bossName;
        private float _messageAt = -9, _messageShows = MessageShows;

        /// <summary>A button that fills up while its power comes back.</summary>
        private sealed class PowerButton
        {
            public RectTransform Cover;
            public Text Name;
            public string Label;
        }

        public Hud(Ui ui)
        {
            _ui = ui;
            _page = Ui.NewPage("Hud", 0);
        }

        public void Begin(Fight fight)
        {
            Ui.Clear(_page);
            var climb = fight.Climb;
            var hero = climb.Loadout;
            _ui.Picture(_ui.Framed(_page, 76, 14, 52, 58, Ui.Edge, Ui.Panel).transform, 0, 0, 48, 54, "Faces/" + hero.HeroId);
            _where = _ui.Body(_page, 136, 10, 400, 20, 15, Ui.Dim, hero.Hero.Name.En + " · " + PlaceName(climb) + " " + climb.Round + "/10");
            var health = _ui.Framed(_page, 136, 32, BarWidth + 4, 19, Ui.Edge, new Color32(40, 16, 18, 255));
            _healthBar = _ui.Box(health.transform, 0, 0, BarWidth, 15, new Color32(222, 72, 72, 255)).rectTransform;
            _shellBar = _ui.Box(health.transform, 0, 0, 0, 4, new Color32(170, 225, 255, 255)).rectTransform;
            _health = _ui.Bold(health.transform, 0, -1, BarWidth, 16, 13, Color.white, "", TextAnchor.MiddleCenter);
            var watch = _ui.Framed(_page, 136, 54, BarWidth + 4, 17, Ui.Edge, new Color32(18, 22, 34, 255));
            _watchBar = _ui.Box(watch.transform, 0, 0, 0, 13, Color.Lerp(SinView.ColorOf(hero.HeroId), Color.black, .38f)).rectTransform;   // darker than on the hero, so the words on it can be read
            _watchText = _ui.Bold(watch.transform, 0, -1, BarWidth, 14, 12, Color.white, "", TextAnchor.MiddleCenter);
            _watchText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .8f);   // some bars are as light as the words

            _time = _ui.Title(_page, 540, 6, 200, 60, 52, Ui.Paper, "", TextAnchor.UpperCenter);
            _gold = _ui.Bold(_page, 860, 14, 344, 22, 16, Ui.Gold, "", TextAnchor.UpperRight);
            _goal = _ui.Body(_page, 760, 36, 444, 22, 16, Ui.Paper, "", TextAnchor.UpperRight);
            _message = _ui.Title(_page, 240, 92, 800, 34, 28, Ui.Gold, "", TextAnchor.UpperCenter);
            _tip = _ui.Body(_page, 240, 612, 800, 24, 17, Ui.Paper, fight.Arena.Def.Tip.En == "" ? fight.Arena.Def.Name.En : fight.Arena.Def.Name.En + " · " + fight.Arena.Def.Tip.En, TextAnchor.UpperCenter);
            foreach (var text in new[] { _message, _tip })
            {
                var edge = text.gameObject.AddComponent<Outline>();   // these two lie on the picture
                edge.effectColor = new Color(.05f, .03f, .05f, .9f);
                edge.effectDistance = new Vector2(1.5f, -1.5f);
            }

            _step = NewButton(76, 176, "boots", hero.Hero.Step.Name.En + " (Space)");
            _charge = NewButton(260, 196, "w_" + hero.WeaponId, hero.Hero.Skill.Name.En + " (left click)");
            var road = hero.Path;
            _second = road == null ? null : NewButton(464, 236, "c_neck4", climb.Rules.Paths[hero.HeroId][road.Value].Second.Name.En + " (right click)");
            _ui.Body(_page, road == null ? 470 : 712, 668, 120, 24, 15, Ui.Dim, "Pause (P)");
            DrawWorn(hero);
            DrawBossBar(fight);
            _message.text = "";
        }

        /// <summary>The gate and the summit are named after the one who holds them.</summary>
        public string PlaceName(Climb climb) =>
            climb.BossAt(climb.Round) is string boss ? climb.Rules.Boss(boss).Place.En : climb.Rules.Places[climb.Road.Place].Name.En;

        private void DrawBossBar(Fight fight)
        {
            if (!(fight.Climb.BossAt(fight.Round) is string boss)) return;
            var bar = _ui.Framed(_page, 240, 80, BossBarWidth + 4, 14, Ui.Edge, new Color32(12, 23, 22, 255));
            _bossBar = _ui.Box(bar.transform, 0, 0, BossBarWidth, 10, new Color32(229, 72, 77, 255)).rectTransform;
            foreach (var part in fight.IsSummit ? new[] { .33f, .66f } : new[] { .5f })   // here it loses its temper
                _ui.Box(bar.transform, BossBarWidth * part, 0, 2, 10, new Color32(12, 23, 22, 255));
            _bossName = _ui.Title(_page, 240, 94, BossBarWidth, 28, 22, Ui.Paper, fight.Climb.Rules.Boss(boss).Name.En, TextAnchor.UpperCenter);
            var edge = _bossName.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(.05f, .03f, .05f, .9f);
            _bossFrame = bar.transform.parent.gameObject;
            _message.rectTransform.anchoredPosition += Vector2.down * 34;
        }

        private void DrawWorn(Loadout hero)
        {
            var x = 1204f;
            void Add(string icon, int rarity)
            {
                x -= 42;
                var box = _ui.Framed(_page, x, 656, 38, 38, Ui.Rarity(rarity), Ui.Panel);
                _ui.Picture(box.transform, 1, 1, 32, 32, "Icons/" + icon);
            }
            foreach (var piece in hero.Gear.Values) Add(piece.Id, piece.Rarity);
            Add("w_" + hero.WeaponId, hero.WeaponRarity);
        }

        private PowerButton NewButton(float x, float width, string icon, string label)
        {
            var box = _ui.Framed(_page, x, 654, width, 44, Ui.Edge, Ui.Panel);
            _ui.Picture(box.transform, 4, 4, 32, 32, "Icons/" + icon);
            var cover = _ui.Box(box.transform, 0, 0, 0, 40, new Color(0, 0, 0, .6f)).rectTransform;
            var name = _ui.Bold(box.transform, 42, 0, width - 48, 38, 15, Ui.Paper, label, TextAnchor.MiddleLeft);
            name.resizeTextForBestFit = true;   // "Oath of protection (right click)" is a long name
            name.resizeTextMinSize = 9;
            name.resizeTextMaxSize = 15;
            return new PowerButton { Cover = cover, Name = name, Label = label };
        }

        public void Say(string message, float time, float shows = MessageShows)
        {
            _messageShows = shows;
            _message.text = message;
            _messageAt = time;
        }

        /// <summary>Between climbs nothing stands around the arena.</summary>
        public void Hide() => Ui.Clear(_page);

        public void Draw(Fight fight, float time)
        {
            var hero = fight.Hero;
            var whole = (float)fight.Now.MaxHp;
            _healthBar.sizeDelta = new Vector2(BarWidth * Mathf.Clamp01((float)hero.Hp / whole), 15);
            _shellBar.sizeDelta = new Vector2(BarWidth * Mathf.Clamp01((float)hero.Shell / whole), 4);
            _health.text = Mathf.Min(Mathf.CeilToInt((float)hero.Hp), Mathf.RoundToInt(whole)) + " / " + Mathf.RoundToInt(whole);
            _watchBar.sizeDelta = new Vector2(BarWidth * Mathf.Clamp01((float)fight.SinNow), 13);
            _watchText.text = SinView.Say(fight, out var hot);
            _watchText.color = hot && Mathf.Sin(time * 12) > 0 ? Ui.Gold : Color.white;
            _time.text = Mathf.Max(0, Mathf.CeilToInt((float)(fight.Length - fight.Time))).ToString();
            _gold.text = Mathf.FloorToInt((float)fight.Climb.Gold) + " gold   " + fight.Climb.Kills + " kills";
            _goal.text = GoalText(fight);
            if (fight.IsBossRound)
            {
                var stands = fight.Boss != null && fight.Boss.Alive;
                _bossFrame.SetActive(stands);
                _bossName.enabled = stands;
                if (stands) _bossBar.sizeDelta = new Vector2(BossBarWidth * (float)(fight.Boss.Hp / fight.Boss.MaxHp), 10);
            }
            Fill(_step, hero.StepIn, fight.Climb.Loadout.Hero.Step.Rests, 172);
            Fill(_charge, hero.SkillIn, fight.Now.SkillCooldown, 192);
            if (_second != null) Fill(_second, hero.SecondIn, fight.SecondRests ?? 1, 232);
            Fade(_tip, TipShows - (float)fight.Time);
            Fade(_message, (_messageShows - (time - _messageAt)) * 2);
        }

        private static string GoalText(Fight fight)
        {
            var goal = fight.Goal;
            var name = fight.Climb.Rules.Tasks[goal.Task].Name.En;
            switch (goal.Task)
            {
                case "survive": return "";
                case "curse": return name;
                case "guard": return goal.Hp > 0 ? name + ": " + Mathf.CeilToInt((float)(goal.Hp / goal.MaxHp * 100)) + "%" : name + ": out";
                default: return goal.Done ? name + ": done" : name + ": " + goal.Have + " / " + Goal.Needed;
            }
        }

        private static void Fill(PowerButton button, double left, double whole, float width)
        {
            button.Cover.sizeDelta = new Vector2(left > 0 ? width * Mathf.Clamp01((float)(left / whole)) : 0, 40);
            button.Name.text = left > 0 ? button.Label.Substring(0, button.Label.IndexOf('(')) + Mathf.CeilToInt((float)left) : button.Label;
        }

        private static void Fade(Text text, float alpha)
        {
            var color = text.color;
            color.a = Mathf.Clamp01(alpha);
            text.color = color;
        }
    }
}
