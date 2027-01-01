using System;
using System.Collections.Generic;
using System.Linq;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>The foot of the mountain: who climbs, what he can do, and the climb that was left.</summary>
    public sealed class HomeScreen
    {
        /// <summary>The others stand in the picture already, so one can see who is coming.</summary>
        private static readonly string[] Playable = { "knight" };

        private readonly Ui _ui;
        private readonly Transform _page;
        private readonly Rules _rules;
        private readonly Saves _saves;
        private readonly Action _climb, _goOn, _tree, _changed;

        public HomeScreen(Ui ui, Transform page, Rules rules, Saves saves, Action climb, Action goOn, Action tree, Action changed)
        {
            _ui = ui;
            _page = page;
            _rules = rules;
            _saves = saves;
            _climb = climb;
            _goOn = goOn;
            _tree = tree;
            _changed = changed;
        }

        public void Draw()
        {
            Ui.Clear(_page);
            _ui.Backdrop(_page, Ui.Ink);
            _ui.Title(_page, 72, 10, 500, 52, 42, Ui.Paper, "Suret");
            if (_saves.BestRound > 0) _ui.Body(_page, 190, 30, 400, 22, 15, Ui.Dim, "Highest stop: " + _saves.BestRound);
            LoudnessButtons.Draw(_ui, _page, 768, 14, _saves, () => { _changed(); Draw(); });
            _ui.Button(_page, 1080, 12, 128, 40, "Quit", Application.Quit);
            _ui.Box(_page, 72, 64, 1136, 2, Ui.Gold);

            var top = 78f;
            if (_saves.Run != null) top = DrawRun(_saves.Run);
            DrawHeroes(top);
            DrawSheet(top);
        }

        private float DrawRun(ClimbRecord run)
        {
            var box = _ui.Framed(_page, 72, 78, 1136, 62, Ui.Gold, new Color32(58, 43, 26, 255));
            Ui.Pressable(box, _goOn);
            _ui.Picture(box.transform, 8, 4, 45, 50, "Faces/" + run.HeroId);
            _ui.Bold(box.transform, 68, 7, 700, 24, 19, Ui.Paper, "Go on with the climb");
            _ui.Body(box.transform, 68, 32, 900, 22, 15, Ui.Gold, _rules.Heroes[run.HeroId].Name.En + ", stop " + run.Round + (run.Resting ? " is done, you are at the shop. " : ". ") + Mathf.FloorToInt((float)run.Gold) + " gold.");
            _ui.Title(box.transform, 1080, 8, 40, 40, 34, Ui.Gold, ">");
            return 152;
        }

        private void DrawHeroes(float top)
        {
            const float width = 126, step = 134;
            var height = _saves.Run == null ? 190f : 172f;
            var heroes = _rules.Heroes.Keys.ToList();
            for (var i = 0; i < heroes.Count; i++)
            {
                var id = heroes[i];
                var open = Playable.Contains(id);
                var box = _ui.Framed(_page, 72 + i % 4 * step, top + i / 4 * (height + 10), width, height, open ? Ui.Gold : new Color32(58, 50, 56, 255), open ? Ui.Panel : new Color32(20, 16, 24, 255), 3);
                var face = _ui.Picture(box.transform, 15, 10, 90, 100, "Faces/" + id);
                if (!open) face.color = new Color(.3f, .28f, .32f);
                _ui.Bold(box.transform, 2, 114, width - 10, 22, 16, open ? Ui.Paper : Ui.Dim, _rules.Heroes[id].Name.En, TextAnchor.UpperCenter);
                var souls = _saves.Of(id).Souls;
                _ui.Body(box.transform, 2, 136, width - 10, 20, 13, open ? Ui.Soul : new Color32(110, 102, 104, 255), open ? souls + " souls" : "not here yet", TextAnchor.UpperCenter);
            }
        }

        private void DrawSheet(float top)
        {
            var id = _saves.LastHero;
            var hero = _rules.Heroes[id];
            var tree = new SoulTree(_rules, id, _saves.Of(id));
            var box = _ui.Framed(_page, 620, top, 588, 702 - top, Ui.Paper, Ui.Panel).transform;
            _ui.Title(box, 20, 8, 360, 40, 32, Ui.Paper, hero.Name.En);
            _ui.Bold(box, 330, 18, 234, 24, 17, Ui.Soul, _saves.Of(id).Souls + " souls   (" + tree.Held + " / " + tree.Most + ")", TextAnchor.UpperRight);
            DrawMeters(box, hero);
            var y = 118f;
            void Say(string icon, string name, string text)
            {
                _ui.Picture(box, 20, y, 32, 32, "Icons/" + icon);
                var line = _ui.Body(box, 64, y - 2, 500, 60, 15, Ui.Paper, (name == null ? "" : "<b>" + name + "</b>  ") + "<color=#d8ccbc>" + text + "</color>");
                y += Mathf.Max(38, line.preferredHeight + 7);
            }
            Say("plate", null, hero.Text.En);
            Say("set_knight_off", "Essence", hero.Essence.En);
            Say("w_shield", "Sin: " + hero.Sin.Name.En, hero.Sin.Text.En);
            Say("w_" + hero.Weapons[0], hero.Skill.Name.En + " (left click)", hero.Skill.Text.En);
            Say("l_feet1", hero.Step.Name.En + " (Space)", hero.Step.Text.En);
            var paths = _rules.Paths[id];
            if (tree.Road is int road) Say("c_neck4", paths[road].Second.Name.En + " (right click)", paths[road].Second.Text.En + ".");
            else Say("c_neck4", "Second skill (right click)", "Opens when you choose a road in the tree: " + string.Join(", ", paths.Select(path => path.Second.Name.En)) + ".");
            DrawRunes(box, y + 2);

            var bottom = 702 - top - 62;
            _ui.Button(box, 20, bottom, 320, 48, "Start the climb", _climb, true, 20);
            _ui.Button(box, 352, bottom, 212, 48, "Skill tree", _tree, false, 18);
        }

        private void DrawMeters(Transform box, HeroDef hero)
        {
            string[] names = { "Health", "Defense", "Speed", "Damage", "Mastery" };
            for (var i = 0; i < names.Length; i++)
            {
                float x = 20 + i % 3 * 184, y = 52 + i / 3 * 26;
                _ui.Body(box, x, y, 70, 20, 14, Ui.Dim, names[i]);
                for (var k = 0; k < 5; k++) _ui.Box(box, x + 70 + k * 19, y + 5, 16, 9, k < hero.Meters[i] ? Ui.Gold : new Color32(58, 50, 56, 255));
            }
        }

        private void DrawRunes(Transform box, float y)
        {
            if (_saves.Runes.Count == 0) return;
            _ui.Bold(box, 20, y + 5, 80, 22, 15, Ui.Gold, "Your rune");
            var x = 110f;
            foreach (var id in new List<string>(_saves.Runes.Keys))
            {
                var on = _saves.Rune == id;
                _ui.Button(box, x, y, 88, 30, _rules.Runes[id].Name.En.Replace(" rune", ""), () =>
                {
                    _saves.Rune = on ? null : id;
                    _changed();
                    Draw();
                }, on, 14);
                x += 94;
            }
        }
    }
}
