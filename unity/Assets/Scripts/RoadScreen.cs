using System;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>Where to next? Two roads, and sometimes somebody standing on them.</summary>
    public sealed class RoadScreen
    {
        private readonly Ui _ui;
        private readonly Transform _page;
        private readonly Climb _climb;
        private readonly Action _back;
        private readonly Action<RoadChoice> _go;
        private Action _first;

        public RoadScreen(Ui ui, Transform page, Climb climb, Action back, Action<RoadChoice> go)
        {
            _ui = ui;
            _page = page;
            _climb = climb;
            _back = back;
            _go = go;
        }

        /// <summary>Presses whatever comes first on the open page. This is how the bot walks through.</summary>
        public void PressFirst() => _first();

        public void Draw()
        {
            _first = () => Choose(_climb.Roads[0]);
            Ui.Clear(_page);
            _ui.Backdrop(_page, Ui.Ink);
            var stop = _climb.Round + 1;
            _ui.Title(_page, 72, 14, 700, 44, 34, Ui.Paper, "Stop " + stop);
            _ui.Button(_page, 1000, 12, 208, 44, "Back to the shop", _back);
            _ui.Box(_page, 72, 64, 1136, 2, Ui.Gold);
            var ends = stop > Climb.LastStop;
            var gate = stop == Climb.GateStop;
            _ui.Bold(_page, 72, 76, 900, 24, 17, Ui.Paper, ends ? "The gate is behind you." : gate ? "There is only one pass, and its owner is awake." : "There are two roads.");
            _ui.Framed(_page, 72, 104, 1136, 256, Ui.Paper, Ui.Ink);
            _ui.Picture(_page, 74, 106, 1132, 252, "road_" + (ends ? stop - 1 : stop)).uvRect = new Rect(0, .07f, 1, .86f);
            if (ends) DrawEnd();
            else if (gate) DrawGate();
            else for (var i = 0; i < _climb.Roads.Count; i++) DrawRoad(_climb.Roads[i], 72 + i * 576);
        }

        private void DrawRoad(RoadChoice road, float x)
        {
            var rules = _climb.Rules;
            var place = rules.Places[road.Place];
            var arena = rules.Arenas[road.Place][road.Variant ?? 0];
            var task = rules.Tasks[road.Task];
            var box = _ui.Framed(_page, x, 372, 560, 332, Ui.Paper, Ui.Panel);
            Ui.Pressable(box, () => Choose(road));
            _ui.Picture(box.transform, 0, 0, 556, 128, road.Place + road.Variant + "_ground").uvRect = new Rect(0, .32f, 1, .41f);
            _ui.Box(box.transform, 0, 96, 556, 32, new Color(0, 0, 0, .6f));
            _ui.Title(box.transform, 14, 97, 520, 32, 26, Ui.Paper, place.Name.En);

            var effect = Armor.EffectAt(rules, road.Place, _climb.Round + 1, _climb.Loadout.Blow);
            var color = effect >= 1.03 ? "#8fd87a" : effect < .85 ? "#ff7864" : "#f4e8d0";
            _ui.Body(box.transform, 14, 134, 528, 190, 16, Ui.Paper,
                "<i>" + place.Story.En + "</i>\n<b>" + task.Name.En + ": " + task.Text.En + ".</b>\nDanger: " + place.Danger.En.ToLowerInvariant() + ". " + arena.Tip.En + ".\n"
                + "Effect of your weapon (" + ShopScreen.StyleName(_climb.Loadout.Weapon.Style).ToLowerInvariant() + ") here: <color=" + color + "><b>" + Math.Round(effect * 100) + "%</b></color>"
                + (road.Task == "curse" ? "" : "\n<color=#aca098>If you fail, a small penalty at the next stop.</color>")
                + "\n<color=#ffd25e><b>Reward: " + (road.Task == "curse" ? "double gold this round" : GiftText(road.Gift, _climb.Round + 1)) + "</b></color>");
        }

        private void DrawGate()
        {
            var boss = _climb.Rules.GateBoss(_climb.GateBoss);
            var box = _ui.Framed(_page, 72, 372, 1136, 200, Ui.Paper, Ui.Panel);
            _ui.Title(box.transform, 20, 14, 900, 36, 30, Ui.Paper, boss.Place.En);
            _ui.Body(box.transform, 20, 54, 1080, 70, 17, Ui.Paper, "<i>" + boss.Story.En + "</i>\nDanger: " + boss.Name.En + ". " + boss.Tip.En + ".");
            _ui.Button(box.transform, 20, 138, 260, 44, "Into the pass", () => _go(_climb.Roads[0]), true);
        }

        private void DrawEnd()
        {
            var box = _ui.Framed(_page, 72, 372, 1136, 200, Ui.Paper, Ui.Panel);
            _ui.Title(box.transform, 20, 14, 900, 36, 30, Ui.Paper, "The upper half of the mountain");
            _ui.Body(box.transform, 20, 54, 1080, 70, 17, Ui.Paper, "It has not been brought to this version yet. This climb ends here.");
            _ui.Button(box.transform, 20, 138, 260, 44, "End the climb here", () => _go(_climb.Roads[0]), true);
        }

        private void Choose(RoadChoice road)
        {
            if (_climb.Encounter == null) _go(road);
            else DrawEncounter(_climb.Encounter, road, null);
        }

        /// <param name="outcome">Null: the question is still open.</param>
        private void DrawEncounter(TalkDef talk, RoadChoice road, string outcome)
        {
            _first = outcome == null ? () => DrawEncounter(talk, road, _climb.Answer(0)) : (Action)(() => _go(road));
            Ui.Clear(_page);
            _ui.Backdrop(_page, Ui.Ink);
            _ui.Title(_page, 72, 14, 900, 44, 34, Ui.Paper, talk.Name.En);
            _ui.Box(_page, 72, 64, 1136, 2, Ui.Gold);
            _ui.Framed(_page, 207, 80, 866, 300, Ui.Gold, Ui.Ink);
            _ui.Picture(_page, 209, 82, 862, 296, "Meet/" + talk.Id);
            _ui.Body(_page, 160, 394, 960, 80, 19, outcome == null ? Ui.Dim : Ui.Paper, outcome ?? talk.Text.En);
            if (outcome != null)
            {
                _ui.Body(_page, 160, 500, 960, 24, 16, Ui.Gold, "Your gold: " + Math.Floor(_climb.Gold));
                _ui.Button(_page, 160, 534, 420, 50, "On to: " + (_climb.Round + 1 == Climb.GateStop ? _climb.Rules.GateBoss(_climb.GateBoss).Place : _climb.Rules.Places[road.Place].Name).En, () => _go(road), true, 18);
                return;
            }
            for (var i = 0; i < talk.Answers.Count; i++)
            {
                var answer = i;
                _ui.Button(_page, 160, 480 + i * 60, 960, 50, talk.Answers[i].En, () => DrawEncounter(talk, road, _climb.Answer(answer)), false, 18);
            }
            _ui.Body(_page, 160, 668, 960, 24, 15, Ui.Dim, "You only see the outcome of a choice once you have made it.");
        }

        public static string GiftText(string gift, int round)
        {
            switch (gift)
            {
                case "gold": return "+" + (20 + 9 * round) + " gold";
                case "souls": return "+" + (4 + round / 2) + " souls";
                case "card": return "An epic item at half price in the next shop";
                case "smith": return "A blacksmith in the next shop, the first job is free";
                case "hp": return "Maximum health +14 for this climb";
                default: return "nothing";
            }
        }
    }
}
