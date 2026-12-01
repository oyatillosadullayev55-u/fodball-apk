using System;
using System.Linq;
using FootballLegends.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static FootballLegends.UI.Ui;

namespace FootballLegends.UI
{
    /// <summary>Barcha sahifalar uchun umumiy yuqori panel (Figma: profil, valyuta, sozlamalar).</summary>
    public static class TopBar
    {
        public static VisualElement Build(App app)
        {
            var d = app.State.Data;
            return Div("topbar").Kids(
                Div("logo").Kids(
                    Div("row").Kids(new Icon(IconKind.Crown, 22, Hex.Color("#F5C518")).Classes("gap-r-s"), Text("FOOTBALL", "logo__top")),
                    Text("LEGENDS", "logo__bottom")),
                Div("chip").Kids(
                    Text("OS", "avatar"),
                    Div("col").Kids(
                        Text(GameData.ProfileName, "title"),
                        Text($"{GameData.ManagerTitle} · Level {d.level}", "small"))),
                Div("chip", "level").Kids(Div("col", "grow").Kids(
                    Div("row").Kids(Text($"LEVEL {d.level}", "label", "gold"), Div("spacer"), Text($"{Conv.Thousands(d.xp)} / {Conv.Thousands(d.xpMax)} XP", "small")),
                    Bar((double)d.xp / d.xpMax).Classes("gap-b-s"))),
                Div("spacer"),
                Div("chip").Kids(Coins(d.coins)).OnClick(() => app.Router.Show(Route.Store)),
                Div("chip").Kids(Gems(d.gems)).OnClick(() => app.Router.Show(Route.Store)),
                Div("chip", "chip--icon").Kids(new Icon(IconKind.Bell, 24), app.State.ClaimableCount > 0 ? Text(app.State.ClaimableCount.ToString(), "notify-dot") : null)
                    .OnClick(() => app.Router.Show(Route.Achievements)),
                Div("chip", "chip--icon").Kids(new Icon(IconKind.Gear, 24)).OnClick(() => app.Router.Show(Route.Settings)));
        }

        /// <summary>Uch chiziqli menyu belgisi (shriftga bog'liq emas).</summary>
        private static VisualElement MenuIcon()
        {
            var icon = Div("col");
            for (var i = 0; i < 3; i++)
            {
                var line = Div().Width(20).Height(3);
                line.style.backgroundColor = Color.white;
                line.style.marginBottom = i < 2 ? 4 : 0;
                icon.Add(line);
            }
            return icon;
        }
    }

    /// <summary>Figma 01 — Home Dashboard.</summary>
    public sealed class HomeScreen : GameScreen
    {
        protected override void Build() => Refresh();

        protected override void Refresh()
        {
            var d = App.State.Data;
            var go = (Action<Route>)(r => App.Router.Show(r));
            Root.Clear();
            Root.Add(TopBar.Build(App));

            var menu = Div("frame", "col").Width(330).Classes("gap-r").Kids(Text("MAIN MENU", "label").Classes("gap-b"));
            foreach (var (title, sub, route, icon, color) in new[]
                     {
                         ("Career Mode", "Build your legacy", Route.Career, IconKind.Career, "#2F80ED"),
                         ("Tournaments", "Win prestigious cups", Route.Tournaments, IconKind.Trophy, "#F5C518"),
                         ("Play Match", "Quick & online", Route.Match, IconKind.Ball, "#27C281"),
                         ("Transfers", "Buy & sell players", Route.Transfers, IconKind.Transfer, "#8B5CF6"),
                         ("My Club", "Manage your team", Route.MyTeam, IconKind.Shield, "#FF4D5E"),
                         ("Training", "Improve your squad", Route.Training, IconKind.Target, "#FF9F12"),
                         ("Settings", "Customize your game", Route.Settings, IconKind.Gear, "#6B7A9E"),
                     })
            {
                menu.Add(Div("menu-item").Kids(
                    IconBadge(icon, color, 40).Classes("gap-r"),
                    Div("col").Kids(Text(title, "menu-item__title"), Text(sub, "menu-item__sub"))).OnClick(() => go(route)));
            }

            var hero = Div("hero", "grow").Classes("gap-r");
            hero.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("Images/hero_player"));
            var squadValue = App.State.AllPlayers.Sum(p => GameState.SellPrice(p)) / 2;
            hero.Kids(
                Div("hero__shade").Gradient("#050B1AF2", "#050B1A00", 0),
                Div("hero__content").Kids(
                    Text($"SEASON 2026/27 · {GameData.UserClub.Name.ToUpperInvariant()} · MANAGER CAREER", "badge", "badge--blue").Classes("gap-b"),
                    Text("BUILD YOUR", "title", "muted"),
                    Text("FOOTBALL", "h-hero"),
                    Text("LEGACY.", "h-hero", "gold").Classes("gap-b"),
                    Text("Every match writes your story.", "h3"),
                    Text("Scout talent. Shape your squad. Own the biggest nights.", "body").Classes("gap-b"),
                    Div("row").Classes("gap-b").Kids(
                        Btn("START CAREER", () => go(Route.Career)).Classes("gap-r"),
                        Btn("VIEW CLUB", () => go(Route.MyTeam), "btn--blue")),
                    Div("row").Kids(
                        Stat(Math.Round(App.State.TeamPower).ToString("0"), "TEAM OVR", "gold"),
                        Stat("€" + Conv.Money(squadValue), "SQUAD VALUE", null),
                        Stat(d.career.appearances.ToString(), "PLAYED", "green"))));

            var rival = GameData.RivalClub;
            var next = Div("frame").Classes("gap-b").Kids(
                Div("row").Classes("gap-b-s").Kids(Text("NEXT MATCH", "title"), Div("spacer"), Text("UPCOMING", "badge", "badge--blue")),
                Text("UEFA CHAMPIONS LEAGUE", "label", "gold").Classes("gap-b"),
                Div("row", "card").Classes("gap-b").Kids(
                    Div("col", "grow").Kids(Crest(GameData.UserClub), Text(GameData.UserClub.Name.ToUpperInvariant(), "small")).Classes("center"),
                    Text("VS", "h2", "gold"),
                    Div("col", "grow").Kids(Crest(rival), Text(rival.Name.ToUpperInvariant(), "small"))),
                Text("SAT, NOV 28 · 21:00", "small").Classes("gap-b-s"),
                Btn(d.uclChampion ? "PLAY AGAIN  →" : "START MATCH  →", () => go(Route.Final), "btn--wide"));

            var table = Div("frame", "grow").Kids(
                Div("row").Classes("gap-b").Kids(Text("LEAGUE TABLE", "title"), Text("LALIGA", "badge").Classes("gap-r-s"), Div("spacer")),
                Row("#", "CLUB", "P", "PTS", "table-row--head"));
            for (var i = 0; i < d.table.Count; i++)
            {
                var s = d.table[i];
                table.Add(Row((i + 1).ToString(), GameData.Clubs[s.clubId].Name, s.played.ToString(), s.Points.ToString(),
                    s.clubId == GameData.UserClub.Id ? "table-row--user" : null));
            }
            var side = Div("col").Width(420).Kids(next, table);

            var main = Div("row", "grow").Classes("gap-b").Kids(menu, hero, side);
            main.style.alignItems = Align.Stretch;
            Root.Add(main);

            var tiles = Div("row").Height(130);
            tiles.style.alignItems = Align.Stretch;
            tiles.Kids(
                Tile("PLAYER CAREER", "Grow into a legend", Route.Career, IconKind.Career, "#2F80ED"),
                Tile("TRANSFERS", "Buy & sell world-class talent", Route.Transfers, IconKind.Transfer, "#8B5CF6"),
                Tile("TRAINING", "Improve every position", Route.Training, IconKind.Target, "#FF9F12"),
                Tile("ACHIEVEMENTS", $"{App.State.ClaimableCount} rewards to claim", Route.Achievements, IconKind.Star, "#F5C518"),
                Div("tile", "tile--last", "card--hi").Kids(
                    Text("THE ROAD TO", "label"),
                    Text("CHAMPIONS LEAGUE", "h3"),
                    Text("The ultimate club competition", "small"),
                    Text("EXPLORE TOURNAMENTS  →", "label", "gold")).OnClick(() => go(Route.Tournaments)));
            Root.Add(tiles);
        }

        private static VisualElement Stat(string value, string label, string color) =>
            Div("stat-box").Kids(Text(value, "h2", color ?? "title"), Text(label, "label"));

        private VisualElement Tile(string title, string sub, Route route, IconKind icon, string color) =>
            Div("tile").Kids(IconBadge(icon, color, 40).Classes("gap-b-s"), Text(title, "title"), Text(sub, "small"))
                .OnClick(() => App.Router.Show(route));

        private static VisualElement Row(string rank, string club, string played, string points, string extra)
        {
            var row = Div("table-row");
            if (extra != null) row.AddToClassList(extra);
            return row.Kids(
                Text(rank, "small").Width(34),
                Text(club, "title", "ellipsis").Grow(),
                Text(played, "small").Width(40),
                Text(points, "title", "gold").Width(44));
        }
    }

    /// <summary>Ichki sahifalar: "‹ TITLE  SUBTITLE  ● coins ◆ gems NAME" sarlavhasi va tarkib.</summary>
    public abstract class PageScreen : GameScreen
    {
        protected abstract string Title { get; }
        protected abstract string Subtitle { get; }
        protected VisualElement Body { get; private set; }

        protected override void Build() => Refresh();

        protected override void Refresh()
        {
            Root.Clear();
            var d = App.State.Data;
            var back = new Button(() => App.Router.Show(Route.Home));
            back.AddToClassList("back");
            back.Add(new Icon(IconKind.Back, 26));
            Root.Add(Div("page-header").Gradient("#13254D", "#0B1530", 0).Kids(
                back,
                Text(Title, "h2").Classes("gap-r"),
                Text(Subtitle, "label", "gold").Classes("gap-r"),
                Div("spacer"),
                Coins(d.coins).Classes("gap-r"),
                Gems(d.gems).Classes("gap-r"),
                Text($"{GameData.ProfileName} · LV {d.level}", "small")));
            Body = Div("col", "grow");
            Root.Add(Body);
            Content(Body);
        }

        protected abstract void Content(VisualElement body);

        protected void Footer(params VisualElement[] items)
        {
            var footer = Div("page-header").Kids(items);
            footer.style.marginTop = 16;
            footer.style.marginBottom = 0;
            Root.Add(footer);
        }
    }
}
