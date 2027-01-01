using System;
using System.Collections.Generic;
using System.Linq;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>The skill tree: the trunk on top, below it three roads of which only one can be walked.</summary>
    public sealed class TreeScreen
    {
        // The picture of a step shows its most telling power. The first one found in this list wins.
        private static readonly Dictionary<string, string> Signs = new Dictionary<string, string>
        {
            { "startGold", "c_ring4" }, { "revive", "set_priest_head" }, { "startRar", "w_sunlance" }, { "blockBlast", "set_knight_off" }, { "counter", "p_shoulder1" },
            { "lastStand", "p_legs4" }, { "skillWard", "p_off4" }, { "slashwave", "w_dawnsword" }, { "leech", "fang" }, { "big", "w_greataxe" }, { "charge", "c_neck4" },
            { "frenzy", "p_trinket2" }, { "afterburn", "c_chest4" }, { "turret", "c_trinket4" }, { "vortex", "set_warlock_off" }, { "comet", "set_mage_trinket" },
            { "cool", "c_trinket3" }, { "hp", "plate" }, { "dmg", "w_sword" }, { "armor", "p_shoulder1" }, { "crit", "p_off2" }, { "skillDmg", "c_ring3" }, { "regen", "w_holywater" },
            { "rate", "p_trinket2" }, { "area", "c_trinket2" }, { "speed", "l_feet1" }, { "magnet", "magnet" },
        };

        private readonly Ui _ui;
        private readonly Transform _page;
        private readonly Rules _rules;
        private readonly string _hero;
        private readonly HeroRecord _record;
        private readonly SoulTree _tree;
        private readonly Action _back, _climb, _changed;
        private string _chosen = "purse";

        public TreeScreen(Ui ui, Transform page, Rules rules, Saves saves, string hero, Action back, Action climb, Action changed)
        {
            _ui = ui;
            _page = page;
            _rules = rules;
            _hero = hero;
            _record = saves.Of(hero);
            _tree = new SoulTree(rules, hero, _record);
            _back = back;
            _climb = climb;
            _changed = changed;
        }

        public void Draw()
        {
            Ui.Clear(_page);
            _ui.Backdrop(_page, Ui.Ink);
            _ui.Title(_page, 72, 14, 500, 44, 34, Ui.Paper, _rules.Heroes[_hero].Name.En + " tree");
            _ui.Title(_page, 560, 18, 330, 40, 30, Ui.Soul, _record.Souls + " souls", TextAnchor.UpperRight);
            _ui.Button(_page, 910, 12, 140, 42, "Back", _back);
            _ui.Button(_page, 1062, 12, 146, 42, "Climb", _climb, true);
            _ui.Box(_page, 72, 64, 1136, 2, Ui.Gold);

            var trunk = _tree.Steps.Where(step => step.Branch == "root").ToList();
            var left = 640 - (trunk.Count * 96 - 24) / 2f;
            for (var i = 0; i < trunk.Count; i++) DrawStep(trunk[i], left + i * 96, 78, 72);
            for (var i = 0; i < 3; i++) DrawRoad(i, 72 + i * 384);
            DrawChosen(_tree.Step(_chosen));
        }

        private void DrawRoad(int number, float x)
        {
            const float width = 368, top = 174, height = 404;
            var path = _rules.Paths[_hero][number];
            var color = path.Road == "tank" ? new Color32(143, 183, 216, 255) : path.Road == "fighter" ? new Color32(226, 120, 88, 255) : new Color32(190, 140, 240, 255);
            var mine = _tree.Road == number;
            var shut = _tree.Road != null && !mine;
            var box = _ui.Framed(_page, x, top, width, height, mine ? color : new Color32(74, 64, 70, 255), shut ? new Color32(20, 16, 24, 255) : Ui.Panel, 3).transform;
            _ui.Title(box, 8, 4, width - 22, 32, 25, shut ? Ui.Dim : color, path.Name.En, TextAnchor.UpperCenter);
            _ui.Body(box, 8, 34, width - 22, 20, 14, Ui.Dim, path.Text.En, TextAnchor.UpperCenter);
            _ui.Body(box, 8, 53, width - 22, 20, 14, shut ? Ui.Dim : Ui.Paper, "<b>Right click:</b> " + path.Second.Name.En, TextAnchor.UpperCenter);

            var at = "p" + number;
            const float middle = width / 2 - 3;
            void Wire(float from, float to, bool done) => _ui.Box(box, middle - 2, from, 4, to - from, done ? Ui.Gold : new Color32(74, 64, 70, 255));
            void Step(string id, float middleX, float y, float size) => DrawStep(_tree.Step(at + id), middleX - size / 2, y, size, box);
            Wire(130, 142, _tree.IsComplete(at + "k"));
            Wire(192, 204, _tree.IsComplete(at + "a"));
            Wire(254, 266, _tree.IsComplete(at + "A") || _tree.IsComplete(at + "B"));
            Wire(316, 328, _tree.IsComplete(at + "b"));
            Step("k", middle, 76, 54);
            Step("a", middle, 142, 50);
            Step("A", middle - 62, 204, 50);
            _ui.Body(box, middle - 20, 220, 40, 20, 14, Ui.Dim, "or", TextAnchor.UpperCenter);
            Step("B", middle + 62, 204, 50);
            Step("b", middle, 266, 50);
            Step("z", middle, 328, 54);
        }

        private void DrawStep(TreeNode step, float x, float y, float size, Transform parent = null)
        {
            var state = _tree.StateOf(step);
            var rank = _tree.RankOf(step.Id);
            var edge = _chosen == step.Id ? Ui.Paper : rank > 0 ? Ui.Gold : state == StepState.Open ? Ui.Soul : new Color32(80, 70, 74, 255);
            var box = _ui.Framed(parent ?? _page, x, y, size, size, edge, rank > 0 ? new Color32(58, 43, 26, 255) : new Color32(21, 15, 19, 255), 3);
            var icon = size - 18;
            var picture = _ui.Picture(box.transform, 6, 5, icon, icon, "Icons/" + SignOf(step));
            if (rank == 0 && (state == StepState.Closed || state == StepState.Locked)) picture.color = new Color(.42f, .4f, .42f);
            var tag = _ui.Framed(box.transform, size - 30, size - 22, 34, 20, edge, new Color32(18, 14, 18, 255), 1);
            _ui.Bold(tag.transform, 0, 0, 32, 18, 13, rank > 0 ? Ui.Gold : Ui.Soul, step.Cost.Count > 1 ? rank + "/" + step.Cost.Count : rank > 0 ? "ok" : step.Cost[0].ToString(), TextAnchor.MiddleCenter);
            Ui.Pressable(box, () =>
            {
                if (_chosen == step.Id) Learn(step);
                _chosen = step.Id;
                Draw();
            });
        }

        private static string SignOf(TreeNode step)
        {
            foreach (var mod in step.Mods.Keys)
                if (Signs.TryGetValue(mod, out var sign)) return sign;
            return "orb";
        }

        private void DrawChosen(TreeNode step)
        {
            var state = _tree.StateOf(step);
            var rank = _tree.RankOf(step.Id);
            var box = _ui.Framed(_page, 72, 586, 1136, 124, Ui.Edge, Ui.Panel).transform;
            _ui.Picture(box, 14, 14, 64, 64, "Icons/" + SignOf(step));
            _ui.Title(box, 94, 6, 620, 30, 25, Ui.Paper, step.Name.En + (step.Cost.Count > 1 ? " " + rank + "/" + step.Cost.Count : ""));
            var second = step.Opens is int road ? _rules.Paths[_hero][road].Second : null;
            _ui.Body(box, 94, 36, 690, 60, 15, Ui.Paper, step.Text.En + "."
                + (second == null ? "" : "\n<color=#ffd25e><b>Second skill, " + second.Name.En + ":</b></color> " + second.Text.En + ". Ready every " + second.Cooldown + " seconds.")
                + "\n<color=#aca098>" + Why(step, state, rank) + "</color>");
            _ui.Button(box, 810, 16, 146, 44, state == StepState.Full ? "Yours" : "Learn", state == StepState.Open ? () => { Learn(step); Draw(); } : (Action)null, true, 18);
            _ui.Button(box, 968, 16, 150, 44, "Reset the tree", _tree.Spent > 0 ? () => { _tree.Forget(); _changed(); Draw(); } : (Action)null, false, 15);
            _ui.Body(box, 810, 68, 308, 40, 13, Ui.Dim, "Resetting is free. Every soul comes back.");
        }

        private string Why(TreeNode step, StepState state, int rank)
        {
            switch (state)
            {
                case StepState.Full: return "Complete.";
                case StepState.Closed: return step.Opens != null ? "You chose another path. To change it reset the tree, it is free." : "You took the option beside it, so this one closed.";
                case StepState.Locked:
                    if (step.Needs.Count > 1) return "Take one of the two choices above first.";
                    var before = _tree.Step(step.Needs[0]);
                    return "Complete \"" + before.Name.En + "\" first" + (before.Cost.Count > 1 ? " (" + _tree.RankOf(before.Id) + "/" + before.Cost.Count + ")" : "") + ".";
                case StepState.TooDear: return "It takes " + step.Cost[rank] + " souls.";
                default: return step.Cost[rank] + " souls." + (step.Opens != null ? " Once you choose this path the other two close." : "");
            }
        }

        private void Learn(TreeNode step)
        {
            if (!_tree.Learn(step.Id)) return;
            _ui.Sounds.Play("buy", 1.2f);
            _changed();
        }
    }
}
