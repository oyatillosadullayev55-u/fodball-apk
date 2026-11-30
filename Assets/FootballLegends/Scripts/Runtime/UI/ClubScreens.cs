using System;
using System.Collections.Generic;
using System.Linq;
using FootballLegends.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static FootballLegends.UI.Ui;

namespace FootballLegends.UI
{
    /// <summary>Maydon chizmasi: chiziqlar va o'yinchi chiplari (My Team va Tactics Board).</summary>
    public static class PitchWidget
    {
        public static VisualElement Build(IReadOnlyList<Player> lineup, string formation, string selected, Action<Player> onPick)
        {
            var pitch = Div("pitch");
            for (var i = 0; i < 5; i++)
            {
                var stripe = Div("pitch__stripe");
                stripe.style.top = Length.Percent(i * 20);
                stripe.style.height = Length.Percent(10);
                pitch.Add(stripe);
            }
            var half = Div("pitch__line");
            half.style.left = 0;
            half.style.right = 0;
            half.style.top = Length.Percent(50);
            half.style.height = 2;
            pitch.Add(half);
            var circle = Div("pitch__circle");
            circle.style.left = Length.Percent(50);
            circle.style.top = Length.Percent(50);
            circle.style.marginLeft = -60;
            circle.style.marginTop = -60;
            pitch.Add(circle);
            foreach (var top in new[] { true, false })
            {
                var box = Div();
                box.style.position = Position.Absolute;
                box.style.left = Length.Percent(25);
                box.style.width = Length.Percent(50);
                box.style.height = Length.Percent(16);
                if (top) box.style.top = 0;
                else box.style.bottom = 0;
                foreach (var side in new[] { "Left", "Right", top ? "Bottom" : "Top" })
                {
                    var c = new Color(1, 1, 1, 0.35f);
                    switch (side)
                    {
                        case "Left": box.style.borderLeftWidth = 2; box.style.borderLeftColor = c; break;
                        case "Right": box.style.borderRightWidth = 2; box.style.borderRightColor = c; break;
                        case "Top": box.style.borderTopWidth = 2; box.style.borderTopColor = c; break;
                        default: box.style.borderBottomWidth = 2; box.style.borderBottomColor = c; break;
                    }
                }
                pitch.Add(box);
            }

            var slots = Formations.All[formation];
            for (var i = 0; i < lineup.Count; i++)
            {
                var p = lineup[i];
                var slot = slots[i];
                var chip = Div("chip-player");
                if (p.id == selected) chip.AddToClassList("chip-player--selected");
                chip.style.left = Length.Percent(50 + (float)slot.X * 42);
                chip.style.top = Length.Percent(50 + (float)slot.Y * 43);
                chip.Kids(
                    Avatar(p.Initials, RoleColor(p.position), "chip-player__avatar"),
                    Text(p.rating.ToString(), "chip-player__rating"),
                    Text(slot.Role, "chip-player__role"),
                    Text(p.name, "chip-player__name", "ellipsis"));
                if (onPick != null) chip.OnClick(() => onPick(p));
                pitch.Add(chip);
            }
            return pitch;
        }
    }

    /// <summary>Figma 02/05 — My Team va Squad Builder: tarkib, sxema, zaxira, kuchaytirish.</summary>
    public sealed class MyTeamScreen : PageScreen
    {
        private string _selected;
        private bool _upgrades;

        protected override string Title => "MY TEAM";
        protected override string Subtitle => "SQUAD BUILDER";

        protected override void Content(VisualElement body)
        {
            var d = App.State.Data;
            var tabs = Div("segmented").Width(360).Classes("gap-b").Kids(
                Tab("LINEUP", !_upgrades, () => _upgrades = false),
                Tab("UPGRADES", _upgrades, () => _upgrades = true));
            body.Add(tabs);

            if (_upgrades)
            {
                var grid = Div("wrap");
                foreach (var p in App.State.AllPlayers)
                {
                    var cost = GameState.UpgradeCost(p);
                    VisualElement footer = p.rating >= GameState.MaxRating
                        ? Text("MAX", "badge")
                        : Btn($"+1  ·  {Conv.Money(cost)}", () => Upgrade(p.id), "btn--small", "btn--blue");
                    if (footer is Button b) b.SetEnabled(d.coins >= cost);
                    grid.Add(PlayerCard(p, footer: footer));
                }
                body.Add(new ScrollView().Kids(grid).Grow());
                return;
            }

            var pitch = PitchWidget.Build(d.lineup, d.formation, _selected, p => Pick(p.id));
            var side = Div("col").Width(520).Kids(
                Div("frame").Classes("gap-b").Kids(
                    Text("TEAM POWER", "label"),
                    Div("row").Kids(Text(App.State.TeamPower.ToString("0.0"), "h1", "gold"), Div("spacer"), Text(d.formation, "badge", "badge--blue")),
                    Div("segmented").Classes("gap-b").Kids(Formations.Names.Select(f =>
                        (VisualElement)Tab(f, f == d.formation, () => { _selected = null; App.State.SetFormation(f); })).ToArray()),
                    Btn("AUTO LINEUP", () => { _selected = null; App.State.AutoLineup(); App.Router.Toast("Best XI selected"); }),
                    Text("Tap a player, then another one to swap them.", "small").Classes("gap-b-s")),
                Div("frame", "grow").Kids(
                    Text($"BENCH ({d.reserves.Count})", "label").Classes("gap-b"),
                    new ScrollView().Kids(Div("wrap").Kids(d.reserves.Select(p =>
                        PlayerCard(p, () => Pick(p.id), p.id == _selected, stats: false)).ToArray())).Grow()));
            var row = Div("row", "grow").Kids(pitch.Classes("gap-r"), side);
            row.style.alignItems = Align.Stretch;
            body.Add(row);
        }

        private Button Tab(string text, bool on, Action action)
        {
            var b = new Button(() =>
            {
                action();
                Refresh();
            }) { text = text };
            b.AddToClassList("segmented__item");
            if (on) b.AddToClassList("segmented__item--on");
            return b;
        }

        private void Pick(string id)
        {
            if (_selected == null || _selected == id)
            {
                _selected = _selected == id ? null : id;
                Refresh();
                return;
            }
            var other = _selected;
            _selected = null;
            if (!App.State.SwapPlayers(other, id))
            {
                App.Router.Toast("Goalkeepers can only play in goal");
                Refresh();
            }
        }

        private void Upgrade(string id)
        {
            if (App.State.UpgradePlayer(id) == PurchaseResult.Ok) App.Router.Toast("Player upgraded +1");
        }
    }

    /// <summary>Figma 11 — Tactics Board.</summary>
    public sealed class TacticsScreen : PageScreen
    {
        protected override string Title => "TACTICS BOARD";
        protected override string Subtitle => "TEAM STRATEGY";

        protected override void Content(VisualElement body)
        {
            var d = App.State.Data;
            var formations = Div("frame", "col").Width(380).Classes("gap-r").Kids(Text("FORMATIONS", "title").Classes("gap-b"));
            foreach (var f in Formations.Names)
            {
                var on = f == d.formation;
                var item = Div("list-item").Kids(Text(f, "title").Classes("gap-r-s"), Text(on ? "ACTIVE" : "SELECT", on ? "green" : "blue", "label"));
                if (on) item.AddToClassList("list-item--on");
                formations.Add(item.OnClick(() => App.State.SetFormation(f)));
            }
            formations.Add(Text("TEAM MENTALITY", "label").Classes("gap-b-s"));
            foreach (var m in new[] { "DEFENSIVE", "BALANCED", "ATTACKING" })
            {
                var item = Div("list-item").Kids(Text(m, "title", m == d.mentality ? "gold" : "muted"));
                if (m == d.mentality) item.AddToClassList("list-item--on");
                formations.Add(item.OnClick(() => App.State.SetMentality(m)));
            }

            var board = Div("card", "card--pitch", "grow").Classes("gap-r").Kids(
                Text($"{d.formation} · {d.mentality}", "title").Classes("gap-b"),
                PitchWidget.Build(d.lineup, d.formation, null, null));
            board.style.flexDirection = FlexDirection.Column;

            var chemistry = Math.Min(99, 80 + d.lineup.Count(p => Formations.Fitness(p.position, Formations.All[d.formation][d.lineup.IndexOf(p)].Role) >= 100) * 2);
            var presets = Div("frame", "col").Width(380).Kids(
                Text("TACTICAL PRESETS", "title").Classes("gap-b"),
                Preset("PRESSING", d.mentality == "DEFENSIVE" ? "MEDIUM" : "HIGH"),
                Preset("BUILD-UP", d.mentality == "ATTACKING" ? "FAST" : "BALANCED"),
                Preset("WIDTH", d.formation == "4-4-2" ? "WIDE" : "NARROW"),
                Div("spacer"),
                Text($"TEAM CHEMISTRY {chemistry}%", "label", "green").Classes("gap-b"),
                Btn("SAVE TACTICS", () => App.Router.Toast("Tactics saved"), "btn--green").Classes("gap-b-s"),
                Btn("AUTO SETUP", () => { App.State.AutoLineup(); App.Router.Toast("Best XI selected"); }, "btn--blue"));

            var row = Div("row", "grow").Kids(formations, board, presets);
            row.style.alignItems = Align.Stretch;
            body.Add(row);
        }

        private static VisualElement Preset(string name, string value) =>
            Div("col").Classes("gap-b").Kids(Text(name, "label"), Text(value, "h3", "gold"));
    }

    /// <summary>Figma 03 — Transfer Market.</summary>
    public sealed class TransfersScreen : PageScreen
    {
        protected override string Title => "TRANSFER MARKET";
        protected override string Subtitle => "BUY & SELL";

        protected override void Content(VisualElement body)
        {
            var d = App.State.Data;
            var market = App.State.Market.ToList();
            var buy = Div("frame", "grow").Classes("gap-r").Kids(Text("AVAILABLE PLAYERS", "title").Classes("gap-b"));
            buy.Add(market.Count == 0
                ? Text("The market is empty — every star is already yours!", "body")
                : new ScrollView().Kids(Div("wrap").Kids(market.Select(t =>
                {
                    var sign = Btn($"SIGN · {Conv.Money(t.Price)}", () => Buy(t.Player.id), "btn--small", "btn--green");
                    sign.SetEnabled(d.coins >= t.Price);
                    return PlayerCard(t.Player, footer: Div("col").Kids(Text(t.SellingClub, "small", "center"), sign));
                }).ToArray())).Grow());

            var sell = Div("frame").Width(560).Kids(Text("SELL FROM BENCH", "title").Classes("gap-b"));
            sell.Add(d.reserves.Count == 0
                ? Text("No bench players to sell.", "body")
                : new ScrollView().Kids(Div("wrap").Kids(d.reserves.Select(p =>
                    PlayerCard(p, footer: Btn($"SELL · {Conv.Money(GameState.SellPrice(p))}", () => Sell(p), "btn--small", "btn--danger"), stats: false)).ToArray())).Grow());

            var row = Div("row", "grow").Kids(buy, sell);
            row.style.alignItems = Align.Stretch;
            body.Add(row);
        }

        private void Buy(string id)
        {
            if (App.State.BuyPlayer(id) == PurchaseResult.Ok) App.Router.Toast("Welcome to the club!");
        }

        private void Sell(Player p)
        {
            VisualElement modal = null;
            modal = App.Router.Modal("SELL PLAYER?",
                Text($"{p.name} will leave for {Conv.Thousands(GameState.SellPrice(p))} coins.", "body"),
                Btn("SELL", () => { modal.RemoveFromHierarchy(); App.State.SellPlayer(p.id); }, "btn--danger"),
                Btn("CANCEL", () => modal.RemoveFromHierarchy(), "btn--ghost"));
        }
    }

    /// <summary>Figma 06 — Store.</summary>
    public sealed class StoreScreen : PageScreen
    {
        protected override string Title => "STORE";
        protected override string Subtitle => "EXCLUSIVE REWARDS";

        protected override void Content(VisualElement body)
        {
            var d = App.State.Data;
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            var claimed = d.dailyClaimedOn == today;

            var hero = Div("row").Height(230).Classes("gap-b");
            hero.style.alignItems = Align.Stretch;
            hero.Kids(
                Div("frame", "grow").Classes("gap-r").Kids(
                    Text("BUILD YOUR", "label"),
                    Text("DREAM SQUAD.", "h1").Classes("gap-b-s"),
                    Text("Unlock legends and grow your club. This is a demo — no real payments.", "body").Classes("gap-b"),
                    Btn(claimed ? "DAILY BONUS CLAIMED" : "CLAIM DAILY BONUS  →", () =>
                    {
                        if (App.State.ClaimDailyBonus(today)) App.Router.Toast("+250,000 coins · +100 gems");
                    }).Width(320)),
                Pack(GameData.Packs[2], d, true).Width(520));
            if (claimed) hero.Q<Button>().SetEnabled(false);
            body.Add(hero);

            var packs = Div("row", "grow");
            packs.style.alignItems = Align.Stretch;
            packs.Kids(Pack(GameData.Packs[0], d, false).Grow().Classes("gap-r"), Pack(GameData.Packs[1], d, false).Grow());
            body.Add(packs);
        }

        private VisualElement Pack(Core.Pack pack, SaveData d, bool featured)
        {
            var balance = pack.Currency == Currency.Coins ? d.coins : d.gems;
            var price = pack.Currency == Currency.Coins ? Coins(pack.Price) : Gems(pack.Price);
            var open = Btn("OPEN PACK", () => Open(pack), featured ? null : "btn--blue");
            open.SetEnabled(balance >= pack.Price);
            var card = Div("frame", featured ? "card--hi" : null).Kids(
                Text(pack.Tag, "badge").Classes("gap-b"),
                Text(pack.Name, "h2").Classes("gap-b-s"),
                Text($"{pack.Count} player card(s) · rating {pack.MinRating}+", "body").Classes("gap-b"),
                price.Classes("gap-b"),
                open);
            card.style.borderTopColor = card.style.borderLeftColor = Hex.Color(pack.Accent);
            card.style.borderTopWidth = 3;
            return card;
        }

        private void Open(Core.Pack pack)
        {
            var result = App.State.OpenPack(pack.Id, out var cards);
            if (result != PurchaseResult.Ok)
            {
                App.Router.Toast("Not enough funds");
                return;
            }
            App.Sound.WhistleBlast(1);
            App.Vibrate();
            VisualElement modal = null;
            var grid = Div("wrap");
            grid.style.justifyContent = Justify.Center;
            foreach (var card in cards)
            {
                grid.Add(PlayerCard(card.Player, footer: Text(card.DuplicateCoins > 0
                    ? $"DUPLICATE +{Conv.Thousands(card.DuplicateCoins)}" : "NEW", "badge", card.DuplicateCoins > 0 ? "badge" : "badge--green")));
            }
            modal = App.Router.Modal(pack.Name, grid, Btn("CONTINUE", () => modal.RemoveFromHierarchy()));
        }
    }
}
