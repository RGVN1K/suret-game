using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// The rest between two rounds. It is drawn again after every click: with a handful of boxes that costs nothing,
    /// and nothing on the screen can ever be out of date.
    /// </summary>
    public sealed class ShopScreen
    {
        private const float CardWidth = 272, CardTop = 104, CardHeight = 330;
        private static string[] SlotNames => new[] { "Head", "Neck", "Shoulder", "Chest", "Trousers", "Shoes", "Main hand", "Off hand", "Charm", "Charm", "Ring", "Ring" };

        private readonly Ui _ui;
        private readonly Transform _page;
        private readonly Climb _climb;
        private readonly Action _onward, _leave;
        private int _choosing = -1;
        private string _picked;
        private string _forgeAt = "main";

        public ShopScreen(Ui ui, Transform page, Climb climb, Action onward, Action leave)
        {
            _ui = ui;
            _page = page;
            _climb = climb;
            _onward = onward;
            _leave = leave;
        }

        private Loadout Hero => _climb.Loadout;
        private Rules Rules => _climb.Rules;

        private string PlaceBehind =>
            (_climb.BossAt(_climb.Round) is string boss ? Rules.Boss(boss).Place : Rules.Places[_climb.Road.Place].Name).En.ToLowerInvariant();

        public void Draw()
        {
            Ui.Clear(_page);
            _ui.Backdrop(_page, Ui.Ink);
            _ui.Title(_page, 72, 14, 700, 44, 34, Ui.Paper, "The " + PlaceBehind + " is behind you");
            _ui.Button(_page, 660, 12, 136, 44, "Save and leave", _leave, false, 15);
            _ui.Title(_page, 800, 20, 176, 40, 28, Ui.Gold, Mathf.FloorToInt((float)_climb.Gold) + " gold", TextAnchor.UpperRight);
            _ui.Button(_page, 990, 12, 218, 44, "On to the mountain", _onward, true);
            _ui.Box(_page, 72, 64, 1136, 2, Ui.Gold);
            _ui.Body(_page, 72, 74, 1136, 24, 16, _climb.GoalDone ? Ui.Good : Ui.Bad, WhatTheRoadSays());

            for (var i = 0; i < _climb.Shop.Count; i++) DrawCard(i, 72 + i * (CardWidth + 16));
            DrawReroll();
            DrawWorn();
            if (_choosing >= 0 && _climb.Shop[_choosing] != null) DrawChoice(_climb.Shop[_choosing]);
            else if (_climb.Smith != null) DrawSmith(_climb.Smith);
            else DrawPowers();
        }

        private string WhatTheRoadSays()
        {
            var task = Rules.Tasks[_climb.Road.Task];
            var says = _climb.Road.Task == "survive" ? ""
                : _climb.GoalDone ? task.Name.En + " done" + (_climb.Road.Task == "curse" ? ": gold fell twofold." : ": " + RoadScreen.GiftText(_climb.Road.Gift, _climb.Round) + ".")
                : task.Name.En + " was not finished, the reward is lost.";
            if (_climb.NextPenalty != null) says += "  " + Rules.Penalties[_climb.NextPenalty].Name.En + ": " + Rules.Penalties[_climb.NextPenalty].Text.En + ".";
            return says;
        }

        // ---- the four cards

        private void DrawCard(int place, float x)
        {
            var card = _climb.Shop[place];
            if (card == null)
            {
                var empty = _ui.Framed(_page, x, CardTop, CardWidth, CardHeight, new Color32(48, 42, 48, 255), new Color32(20, 16, 24, 255));
                _ui.Body(empty.transform, 0, 0, CardWidth - 4, CardHeight - 4, 16, Ui.Dim, "Taken", TextAnchor.MiddleCenter);
                return;
            }
            var fit = _climb.Fit(card);
            var cost = _climb.CostOf(card);
            var back = fit.Taken.Count > 0 ? fit.Taken.Max(slot => _climb.MoneyBackFor(slot)) : 0;
            var can = fit.Refusal == null && _climb.Gold + back >= cost;
            var edge = card.Kind == CardKind.Risk ? Ui.Bad : fit.Merges ? Ui.Good : place == _choosing ? Ui.Paper : Ui.Rarity(card.Rarity);
            var box = _ui.Framed(_page, x, CardTop, CardWidth, CardHeight, edge, can ? Ui.Panel : new Color32(24, 20, 29, 255), 3);
            Ui.Pressable(box, can ? () => Press(place, fit) : (Action)null);

            var words = Describe(card, fit);
            var inside = box.transform;
            _ui.Body(inside, 12, 8, 150, 20, 14, Ui.Dim, words.Kind);
            _ui.Bold(inside, 120, 8, CardWidth - 138, 20, 14, card.Kind == CardKind.Risk ? Ui.Bad : Ui.Rarity(card.Rarity), card.Kind == CardKind.Risk ? "Cursed" : Rules.Rarities[card.Rarity].Name.En, TextAnchor.UpperRight);
            _ui.Box(inside, 12, 30, CardWidth - 30, 62, new Color32(12, 9, 15, 255));
            _ui.Picture(inside, (CardWidth - 6) / 2 - 28, 33, 56, 56, "Icons/" + words.Icon);
            if (card.Kind == CardKind.Work) _ui.Title(inside, (CardWidth - 6) / 2 + 36, 36, 40, 50, 40, Ui.Gold, "+");
            _ui.Title(inside, 12, 98, CardWidth - 30, 28, 24, Ui.Paper, words.Name);
            _ui.Body(inside, 12, 126, CardWidth - 30, 146, 15, Ui.Paper, words.Text);

            var price = _ui.Title(inside, 12, CardHeight - 42, 180, 32, 28, Ui.Gold, cost < 0 ? "+" + -cost : cost.ToString("0"));
            var why = card.Treat ? "half-price treasure" : fit.Taken.Count > 0 ? "slot is full, sell first" : cost < 0 ? "gold you get on top" : card.Kind == CardKind.Risk ? "free, the price is its curse" : "gold";
            _ui.Body(inside, 14 + price.preferredWidth + 6, CardHeight - 33, 150, 20, 13, Ui.Dim, why);
            _ui.Button(inside, CardWidth - 74, CardHeight - 40, 62, 28, card.Locked ? "Locked" : "Lock", () => { card.Locked = !card.Locked; Draw(); }, card.Locked, 13);
        }

        private void Press(int place, Fitting fit)
        {
            if (fit.Taken.Count > 0) _choosing = _choosing == place ? -1 : place;
            else
            {
                if (_climb.Buy(place)) _ui.Sounds.Play("buy", 1 + _climb.Loadout.Gear.Count * .02f);
                _choosing = -1;
            }
            Draw();
        }

        private struct Words
        {
            public string Kind, Name, Icon, Text;
        }

        private Words Describe(ShopCard card, Fitting fit)
        {
            switch (card.Kind)
            {
                case CardKind.Weapon: return DescribeWeapon(card, fit);
                case CardKind.Risk:
                    var risk = Rules.Risks[card.Id];
                    return new Words
                    {
                        Kind = "Risk", Name = risk.Name.En, Icon = "risk",
                        Text = risk.GiftText.En + ".\n" + Tint(Ui.Bad, "Its curse: " + risk.CurseText.En + ".") + "\n" + Small("Lasts until the climb is over, cannot be sold. Risk " + _climb.Risks.Count + " / " + Climb.MostRisks + "."),
                    };
                case CardKind.Work:
                    return new Words
                    {
                        Kind = "Weapon work", Name = Rules.Upgrades.Find(work => work.Id == card.Id).Name.En, Icon = "w_" + Hero.WeaponId,
                        Text = WorkText(card) + "\n" + Small("Work " + Hero.WorksDone + " → " + (Hero.WorksDone + 1) + ", " + Climb.MostWorks + " at most. Sold together with the weapon.") + Refusal(fit),
                    };
                default: return DescribeItem(card, fit);
            }
        }

        private static string WorkText(ShopCard card)
        {
            switch (card.Id)
            {
                case "dmg": return "Your weapon's damage +" + card.Percent + "%.";
                case "rate": return "Your weapon's speed +" + card.Percent + "%.";
                case "area": return "Your weapon's range and area +" + card.Percent + "%.";
                default: return "Your weapon has a " + card.Percent + "% chance to hit for double.";
            }
        }

        private Words DescribeWeapon(ShopCard card, Fitting fit)
        {
            var weapon = Rules.Weapons[card.Id];
            var power = Rules.Rarities[card.Rarity].WeaponPower;
            string text;
            if (fit.Merges)
                text = Tint(Ui.Good, "Merges: " + Merge(card.Rarity)) + "\nDamage " + Round(weapon.Damage * power) + " → " + Round(weapon.Damage * Rules.Rarities[card.Rarity + 1].WeaponPower) + ". Your work stays.";
            else
            {
                var mine = Hero.Weapon.Damage * Hero.WeaponRarityDef.WeaponPower * (1 + Hero.Work("dmg"));
                text = StyleName(weapon.Style) + (weapon.Pierces > 0 ? ", Pierce " + weapon.Pierces : "") + ". " + weapon.Text.En + ".\n"
                    + Small("Damage " + Round(weapon.Damage * power) + " (yours " + Round(mine) + "), speed " + OneDigit(1 / weapon.Cooldown) + " (yours " + OneDigit((1 + Hero.Work("rate")) / Hero.Weapon.Cooldown) + ")");
                if (_climb.Round < Climb.LastStop)
                    text += "\n" + Small("At the next stop " + Percent(EffectAhead(weapon.Style)) + " (yours " + Percent(EffectAhead(Hero.Weapon.Style)) + ")");
            }
            if (card.Element != null) text += "\n" + ElementLine(card.Element, 1);
            return new Words { Kind = weapon.TwoHanded ? "Weapon, two hands" : "Weapon, one hand", Name = weapon.Name.En, Icon = "w_" + card.Id, Text = text };
        }

        private double EffectAhead(string style) => _climb.Roads.Average(road => Armor.EffectAt(Rules, road.Place, _climb.Round + 1, style));

        private Words DescribeItem(ShopCard card, Fitting fit)
        {
            var item = Rules.Item(card.Id);
            string text;
            if (fit.Merges)
                text = Tint(Ui.Good, "Merges: " + Merge(card.Rarity)) + "\n" + item.TextAt(card.Rarity + 1).En + ".\n" + Small("Now: " + item.TextAt(card.Rarity).En + ".");
            else
            {
                text = item.TextAt(card.Rarity).En + ".";
                if (item.Set != null)
                {
                    Hero.Sets.TryGetValue(item.Set, out var worn);
                    var step = Rules.Sets[item.Set].Steps.Find(next => next.Pieces == worn + 1);
                    text += "\n" + Small(Rules.Sets[item.Set].Name.En + " set " + worn + " → " + (worn + 1)) + (step == null ? "" : "\n" + Tint(Ui.Good, "Opens: " + step.Text.En + "."));
                }
                var now = item.Places.Where(Hero.Gear.Has).Select(place => Hero.Gear[place]).ToList();
                if (fit.Refusal == null)
                    text += "\n" + Small(now.Count == 0 ? "The slot is empty." : "Worn: " + string.Join("; ", now.Select(piece => Rules.Item(piece.Id).Name.En + " (" + Rules.Item(piece.Id).TextAt(piece.Rarity).En + ")")));
            }
            if (card.Element != null)
            {
                Hero.Elements.TryGetValue(card.Element, out var level);
                text += "\n" + ElementLine(card.Element, Math.Min(3, level + 1));
            }
            return new Words { Kind = NameOfSlot(item.Places[0]), Name = item.Name.En, Icon = card.Id, Text = text + Refusal(fit) };
        }

        private static string Refusal(Fitting fit) => fit.Refusal == null ? "" : "\n" + Tint(Ui.Bad, fit.Refusal);
        private string Merge(int rarity) => Rules.Rarities[rarity].Name.En + " → " + Rules.Rarities[rarity + 1].Name.En;
        private string ElementLine(string id, int level) => Paint(Rules.Element(id).Color, "<b>" + Rules.Element(id).Name.En + " " + level + "</b>") + Small(": " + Rules.Element(id).Text[level - 1].En);

        private void DrawReroll()
        {
            const float y = CardTop + CardHeight + 10;
            var price = _climb.RerollPrice();
            _ui.Button(_page, 72, y, 200, 34, "New cards: " + price + " gold", _climb.Gold >= price ? () => { _choosing = -1; _climb.Reroll(); Draw(); } : (Action)null);
            var weights = _climb.RarityWeights;
            var all = weights.Sum();
            var chances = string.Join(", ", weights.Select((weight, i) => Rules.Rarities[i].Name.En.ToLowerInvariant() + " " + Math.Round(weight / all * 100) + "%"));
            _ui.Body(_page, 286, y + 8, 900, 22, 15, Ui.Dim, "Next one " + _climb.RerollPrice(1) + ". Chances: " + chances + ".");
        }

        // ---- what the hero wears

        private void DrawWorn()
        {
            const float left = 72, top = 496, size = 58, step = 66;
            for (var i = 0; i < Rules.Slots.Count; i++)
            {
                var slot = Rules.Slots[i];
                var piece = slot == "main" ? null : Hero.Gear.At(slot);
                var rarity = slot == "main" ? Hero.WeaponRarity : piece?.Rarity ?? -1;
                var full = rarity >= 0;
                var held = slot == "off" && Hero.Weapon.TwoHanded;
                var box = _ui.Framed(_page, left + i % 6 * step, top + i / 6 * step, size, size, slot == _picked ? Ui.Paper : full ? Ui.Rarity(rarity) : new Color32(58, 50, 56, 255), full ? Ui.Panel : new Color32(18, 14, 21, 255));
                if (full) _ui.Picture(box.transform, 3, 3, size - 10, size - 10, "Icons/" + (slot == "main" ? "w_" + Hero.WeaponId : piece.Id));
                else _ui.Body(box.transform, 2, 0, size - 8, size - 4, 12, Ui.Dim, held ? "two hands" : SlotNames[i], TextAnchor.MiddleCenter);
                Ui.Pressable(box, full ? () => { _picked = _picked == slot ? null : slot; Draw(); } : (Action)null);
            }
            DrawPicked(left, top + step * 2 + 2);
        }

        private void DrawPicked(float x, float y)
        {
            if (_picked == null || _picked != "main" && !Hero.Gear.Has(_picked))
            {
                _ui.Body(_page, x, y, 396, 60, 14, Ui.Dim, "Click something you wear to see what it does, or to sell it.");
                return;
            }
            if (_picked == "main")
            {
                var element = Hero.WeaponElement ?? Hero.Weapon.InnateElement;
                _ui.Body(_page, x, y, 396, 60, 14, Ui.Paper, "<b>" + Hero.Weapon.Name.En + "</b>, " + Hero.WeaponRarityDef.Name.En.ToLowerInvariant() + ". " + Hero.Weapon.Text.En + ". Work " + Hero.WorksDone + " / " + Climb.MostWorks + "." + (element == null ? "" : " " + Rules.Element(element).Name.En + "."));
                return;
            }
            var piece = Hero.Gear[_picked];
            var item = Rules.Item(piece.Id);
            _ui.Body(_page, x, y, 300, 60, 14, Ui.Paper, "<b>" + item.Name.En + "</b>: " + item.TextAt(piece.Rarity).En + "." + (piece.Element == null ? "" : " " + Rules.Element(piece.Element).Name.En + "."));
            var slot = _picked;
            _ui.Button(_page, x + 306, y, 90, 34, "Sell +" + _climb.MoneyBackFor(slot), () => { _climb.Sell(slot); _ui.Sounds.Play("buy", .7f); _picked = null; Draw(); }, false, 14);
        }

        /// <summary>The slot of the card is full: which one goes?</summary>
        private void DrawChoice(ShopCard card)
        {
            var box = _ui.Framed(_page, 492, 496, 716, 198, Ui.Gold, Ui.Panel);
            var fit = _climb.Fit(card);
            if (fit.Taken.Count == 0)
            {
                _choosing = -1;
                DrawPowers();
                return;
            }
            _ui.Bold(box.transform, 16, 12, 680, 24, 17, Ui.Paper, card.Kind == CardKind.Weapon ? "You need to empty your off hand for a two-handed weapon." : NameOfSlot(fit.Taken[0]) + " slot is full. Which one should I sell?");
            var y = 42f;
            foreach (var slot in fit.Taken)
            {
                var piece = Hero.Gear[slot];
                var item = Rules.Item(piece.Id);
                var rest = _climb.CostOf(card) - _climb.MoneyBackFor(slot);
                var sold = slot;
                _ui.Button(box.transform, 16, y, 680, 46, "Sell " + item.Name.En + " (" + item.TextAt(piece.Rarity).En + "): +" + _climb.MoneyBackFor(slot) + ". " + (rest >= 0 ? "Pay " + rest + " gold on top" : -rest + " gold left over"),
                    _climb.Gold >= rest ? () => { var place = _choosing; _choosing = -1; _climb.Sell(sold); _climb.Buy(place); _ui.Sounds.Play("buy"); Draw(); } : (Action)null, false, 15);
                y += 50;
            }
            _ui.Button(box.transform, 16, y, 130, 34, "Never mind", () => { _choosing = -1; Draw(); }, false, 15);
        }

        private void DrawSmith(Blacksmith smith)
        {
            var box = _ui.Framed(_page, 492, 496, 716, 198, Ui.Fire, new Color32(42, 26, 18, 255));
            var price = _climb.SmithPrice;
            _ui.Title(box.transform, 14, 6, 200, 28, 24, Ui.Paper, "Blacksmith");
            _ui.Body(box.transform, 130, 12, 320, 22, 14, Ui.Dim, price > 0 ? "The next job costs " + price + " gold." : "The first job is free.");
            var targets = new List<string> { "main" };
            targets.AddRange(new[] { "ring1", "ring2" }.Where(Hero.Gear.Has));
            if (!targets.Contains(_forgeAt)) _forgeAt = "main";
            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                var name = target == "main" ? Hero.Weapon.Name.En : Rules.Item(Hero.Gear[target].Id).Name.En;
                _ui.Button(box.transform, 14 + i * 172, 38, 164, 32, name, () => { _forgeAt = target; Draw(); }, target == _forgeAt, 14);
            }
            var now = _forgeAt == "main" ? Hero.WeaponElement : Hero.Gear[_forgeAt].Element;
            _ui.Body(box.transform, 540, 44, 160, 22, 14, Ui.Dim, now == null ? "No element" : "Now: " + Rules.Element(now).Name.En, TextAnchor.UpperRight);
            for (var i = 0; i < smith.Offer.Count; i++)
            {
                var element = smith.Offer[i];
                Hero.Elements.TryGetValue(element, out var level);
                _ui.Body(box.transform, 14, 78 + i * 38, 590, 38, 14, Ui.Paper, ElementLine(element, Math.Min(3, level + 1)));
                _ui.Button(box.transform, 610, 76 + i * 38, 90, 32, "Work it", now != element && _climb.Gold >= price ? () => { _climb.Forge(_forgeAt, element); _ui.Sounds.Play("buy", 1.3f); Draw(); } : (Action)null, false, 14);
            }
        }

        private void DrawPowers()
        {
            var box = _ui.Framed(_page, 492, 496, 716, 198, Ui.Edge, new Color32(22, 18, 27, 255));
            var stats = Stats.Of(Hero, new Condition());
            var lines = new[]
            {
                ("Health", Round(stats.MaxHp)), ("Damage", Round(stats.Damage)), ("Hits a second", OneDigit(1 / stats.Cooldown)), ("Range", Percent(stats.Area)),
                ("Critical", Percent(stats.Critical)), ("Armor", Round(Hero.Hero.Armor + Hero.Mods["armor"])), ("Walking speed", Round(stats.Speed)), ("Charge every", OneDigit(stats.SkillCooldown) + " s"),
            };
            for (var i = 0; i < lines.Length; i++)
            {
                _ui.Body(box.transform, 14 + i % 2 * 180, 12 + i / 2 * 26, 120, 22, 15, Ui.Dim, lines[i].Item1);
                _ui.Bold(box.transform, 114 + i % 2 * 180, 12 + i / 2 * 26, 60, 22, 15, Ui.Paper, lines[i].Item2, TextAnchor.UpperRight);
            }
            var more = new List<string>();
            foreach (var element in Hero.Elements) more.Add(ElementLine(element.Key, element.Value));
            foreach (var set in Hero.Sets)
            {
                var next = Rules.Sets[set.Key].Steps.Find(step => step.Pieces > set.Value);
                more.Add("<b>" + Rules.Sets[set.Key].Name.En + " set " + set.Value + "</b>" + (next == null ? "" : Small(", at " + next.Pieces + ": " + next.Text.En)));
            }
            foreach (var risk in _climb.Risks) more.Add(Tint(Ui.Bad, Rules.Risks[risk].Name.En) + Small(": " + Rules.Risks[risk].GiftText.En + "; " + Rules.Risks[risk].CurseText.En));
            _ui.Body(box.transform, 384, 12, 316, 176, 14, Ui.Paper, more.Count > 0 ? string.Join("\n", more) : Small("Elements, sets and risks will be listed here."));
            _ui.Body(box.transform, 14, 116, 350, 76, 13, Ui.Dim, Lean());
        }

        private string Lean()
        {
            string Line(Road road, string name, string three, string six)
            {
                var worn = Hero.CountOf(road);
                return worn == 0 ? null : name + " " + worn + (worn >= 6 ? ": " + three + ", " + six : worn >= 3 ? ": " + three : "") + (worn < 3 ? " (3: " + three + ")" : worn < 6 ? " (6: " + six + ")" : "");
            }
            return string.Join("\n", new[]
            {
                Line(Road.Tank, "Endurance", "health +20%", "15% less damage, those who hit you are hurt"),
                Line(Road.Fighter, "Fighting", "damage +12%", "every 5th attack hits for double"),
                Line(Road.Caster, "Magic", "skill back 20% faster", "area +15%, magic bursts when you charge"),
            }.Where(line => line != null));
        }

        // ---- small words

        private string NameOfSlot(string slot) => SlotNames[Rules.Slots.IndexOf(slot)];
        private static string Round(double value) => Math.Round(value).ToString("0");
        /// <summary>With a point, also on a computer that writes decimals with a comma: the texts of the game are English.</summary>
        private static string OneDigit(double value) => value.ToString("0.0", CultureInfo.InvariantCulture);
        private static string Percent(double value) => Math.Round(value * 100) + "%";
        internal static string StyleName(string style) => style == "cut" ? "Slash" : style == "stab" ? "Thrust" : style == "crush" ? "Crush" : style == "reap" ? "Reap" : style == "pierce" ? "Shot" : "Magic";
        private static string Small(string text) => "<color=#aca098>" + text + "</color>";
        private static string Tint(Color32 color, string text) => "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";
        private static string Paint(string color, string text) => "<color=" + color + ">" + text + "</color>";
    }
}
