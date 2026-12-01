using System;
using System.Linq;
using FootballLegends.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static FootballLegends.UI.Ui;

namespace FootballLegends.UI
{
    /// <summary>Figma 03 — Tournaments.</summary>
    public sealed class TournamentsScreen : PageScreen
    {
        protected override string Title => "TOURNAMENTS";
        protected override string Subtitle => "SEASON 2026/27";

        protected override void Content(VisualElement body)
        {
            var d = App.State.Data;
            var top = Div("row").Height(260).Classes("gap-b");
            top.style.alignItems = Align.Stretch;
            top.Kids(
                Div("frame", "grow").Classes("gap-r").Kids(
                    Text("CHASE", "label"),
                    Text("THE GLORY.", "h1", "gold").Classes("gap-b-s"),
                    Text("Compete on the biggest stages in world football.", "h3"),
                    Text("Qualify. Win knockout nights. Lift the trophy.", "body").Classes("gap-b"),
                    Btn("VIEW FIXTURES  →", () => App.Router.Show(Route.Final)).Width(260)),
                Div("frame", "card--hi").Width(560).Kids(
                    Text("FEATURED COMPETITION", "label", "blue"),
                    Text("UEFA CHAMPIONS", "h2"),
                    Text("LEAGUE", "h2", "gold").Classes("gap-b-s"),
                    Text(d.uclChampion ? "CHAMPIONS · TROPHY WON" : "32 CLUBS · THE FINAL AWAITS", "small").Classes("gap-b"),
                    Btn("ENTER TOURNAMENT", () => App.Router.Show(Route.Final)).Width(260)));
            body.Add(top);

            var cups = Div("row").Classes("gap-b");
            cups.style.alignItems = Align.Stretch;
            var list = new[]
            {
                ("CHAMPIONS LEAGUE", "Europe's elite competition", "500,000 COINS + 250 GEMS", "#F5C518", true),
                ("EUROPA LEAGUE", "Prove your strength in Europe", "200,000 COINS + 100 GEMS", "#FF9F12", false),
                ("COPA AMÉRICA", "International football glory", "150,000 COINS + 80 GEMS", "#2F80ED", false),
                ("ASIAN CUP", "Represent your nation", "120,000 COINS + 60 GEMS", "#27C281", false),
            };
            for (var i = 0; i < list.Length; i++)
            {
                var (name, sub, reward, color, open) = list[i];
                var star = IconBadge(IconKind.Trophy, color, 44).Classes("gap-b");
                cups.Add(Div("tile", i == list.Length - 1 ? "tile--last" : null).Kids(
                    star,
                    Text(name, "h3"),
                    Text(sub, "small").Classes("gap-b"),
                    Text("REWARD", "label"),
                    Text(reward, "small", "gold").Classes("gap-b"),
                    open
                        ? Btn("PLAY NOW", () => App.Router.Show(Route.Final), "btn--small")
                        : Btn("VIEW DRAW", () => App.Router.Toast("Draw opens after the Champions League"), "btn--small", "btn--blue")));
            }
            body.Add(cups);
            Footer(Text("UPCOMING FIXTURES", "title").Classes("gap-r"),
                Text($"{GameData.UserClub.Name.ToUpperInvariant()} VS {GameData.RivalClub.Name.ToUpperInvariant()}", "small").Classes("gap-r"),
                Text("NOV 28 · 21:00", "label", "gold").Classes("gap-r"),
                Btn("OPEN MATCH CENTER", () => App.Router.Show(Route.Final), "btn--small", "btn--blue"));
        }
    }

    /// <summary>Figma 07 — Achievements.</summary>
    public sealed class AchievementsScreen : PageScreen
    {
        protected override string Title => "ACHIEVEMENTS";
        protected override string Subtitle => "MISSIONS & REWARDS";

        protected override void Content(VisualElement body)
        {
            var s = App.State;
            var d = s.Data;
            var top = Div("row").Height(170).Classes("gap-b");
            top.style.alignItems = Align.Stretch;
            top.Kids(
                Div("frame").Width(560).Classes("gap-r").Kids(
                    Text("YOUR LEGACY", "label"),
                    Text($"{s.LegacyPercent}%", "h-hero", "gold"),
                    Bar(s.LegacyPercent / 100.0, "bar__fill--gold")),
                Box(Conv.Money(d.coins), "COINS EARNED", "gold"),
                Box(d.career.wins.ToString(), "MATCHES WON", "green"),
                Box(d.career.goals.ToString(), "GOALS SCORED", "blue"),
                Div("spacer"));
            body.Add(top);

            var row = Div("row", "grow");
            row.style.alignItems = Align.Stretch;
            var daily = Div("frame").Width(520).Classes("gap-r").Kids(Text("DAILY MISSIONS", "title"), Text("Resets at 00:00", "small").Classes("gap-b"));
            foreach (var (name, ratio) in new[] { ("Play 1 match", Math.Min(1, d.career.appearances / 25.0)), ("Score 3 goals", Math.Min(1, d.career.seasonGoals / 20.0)), ("Complete 1 training", d.trainingPoints < 12 ? 1.0 : 0.0) })
            {
                daily.Add(Div("card").Classes("gap-b-s").Kids(
                    Div("row").Kids(Bar(ratio, "bar__fill--green").Grow().Classes("gap-r"), Text($"{Math.Round(ratio * 100)}%", "small")),
                    Text(name, "small")));
            }

            var milestones = Div("frame", "grow").Classes("gap-r").Kids(Text("CAREER MILESTONES", "title").Classes("gap-b"));
            foreach (var a in GameData.Achievements)
            {
                var progress = s.ProgressOf(a.Id);
                var claimed = s.IsClaimed(a.Id);
                var done = progress >= a.Target;
                var claim = Btn(claimed ? "CLAIMED" : $"CLAIM {Conv.Money(a.RewardCoins)}", () =>
                {
                    if (s.ClaimAchievement(a.Id)) App.Router.Toast($"+{Conv.Thousands(a.RewardCoins)} coins");
                }, "btn--small", done && !claimed ? null : "btn--ghost");
                claim.SetEnabled(done && !claimed);
                milestones.Add(Div("list-item", done && !claimed ? "list-item--on" : null).Kids(
                    new Icon(claimed ? IconKind.Check : done ? IconKind.Star : IconKind.Lock, 20, Hex.Color(done ? "#F5C518" : "#6B7A9E")).Classes("gap-r"),
                    Text(a.Title, "title").Grow(),
                    Text($"{progress} / {a.Target}", "small", done ? "green" : "muted").Classes("gap-r"),
                    claim));
            }

            var chest = Div("frame", "card--hi").Width(420).Kids(
                Text("SEASON REWARD", "label", "gold"),
                Text("LEGEND CHEST", "h2").Classes("gap-b-s"),
                Text("Unlock at 100% completion", "small").Classes("gap-b"),
                Div("row").Classes("gap-b-s").Kids(new Icon(IconKind.Coin, 20, Hex.Color("#F5C518")).Classes("gap-r-s"), Text("+250,000 COINS", "title", "gold")),
                Div("row").Classes("gap-b").Kids(new Icon(IconKind.Gem, 20, Hex.Color("#4FA3FF")).Classes("gap-r-s"), Text("+500 GEMS", "title", "blue")),
                Bar(s.LegacyPercent / 100.0, "bar__fill--gold").Classes("gap-b"),
                Btn("VIEW REWARD TRACK", () => App.Router.Toast($"{s.LegacyPercent}% of the season completed"), "btn--blue"));
            row.Kids(daily, milestones, chest);
            body.Add(row);
        }

        private static VisualElement Box(string value, string label, string color) =>
            Div("card").Width(200).Classes("gap-r").Kids(Text(value, "big-stat", color), Text(label, "label"));
    }

    /// <summary>Figma 08 — Player Career.</summary>
    public sealed class CareerScreen : PageScreen
    {
        protected override string Title => "PLAYER CAREER";
        protected override string Subtitle => "PLAYER DEVELOPMENT";

        protected override void Content(VisualElement body)
        {
            var d = App.State.Data;
            var star = d.lineup.FirstOrDefault(p => p.position == "ST") ?? d.lineup[d.lineup.Count - 2];
            var top = Div("row").Height(300).Classes("gap-b");
            top.style.alignItems = Align.Stretch;
            var portrait = Div("hero").Width(300).Classes("gap-r");
            portrait.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("Images/hero_player"));
            top.Kids(
                portrait,
                Div("frame", "grow").Classes("gap-r").Kids(
                    Text("YOUR PLAYER", "label", "blue"),
                    Text(star.name.ToUpperInvariant(), "h1"),
                    Text($"{star.position} · #{star.number} · {GameData.UserClub.Name.ToUpperInvariant()}", "small").Classes("gap-b"),
                    Text(star.rating.ToString(), "h-hero", "gold"),
                    Text($"Potential {Math.Min(99, star.rating + 5)} · Form: Excellent", "small", "green").Classes("gap-b"),
                    Btn("EDIT PLAYER", () => App.Router.Show(Route.MyTeam), "btn--blue").Width(220)),
                Div("frame").Width(420).Kids(
                    Text("SEASON STATS", "title").Classes("gap-b"),
                    Stat(d.career.appearances, "APPEARANCES", null),
                    Stat(d.career.seasonGoals, "GOALS", "gold"),
                    Stat(d.career.seasonAssists, "ASSISTS", "green")));
            body.Add(top);

            var row = Div("row", "grow");
            row.style.alignItems = Align.Stretch;
            var attrs = Div("frame").Width(520).Classes("gap-r").Kids(Text("PLAYER ATTRIBUTES", "title").Classes("gap-b"));
            foreach (var (name, value, fill) in new[]
                     {
                         ("PACE", star.pace, null as string), ("SHOOTING", star.shooting, "bar__fill--gold"),
                         ("PASSING", star.passing, "bar__fill--green"), ("DRIBBLING", (star.pace + star.passing) / 2, null),
                         ("DEFENDING", star.defending, "bar__fill--red"),
                     })
            {
                attrs.Add(Div("card").Classes("gap-b-s").Kids(
                    Div("row").Kids(Bar(value / 100.0, fill).Grow().Classes("gap-r"), Text($"{value}%", "small")),
                    Text(name, "label")));
            }
            var journey = Div("frame", "grow").Classes("gap-r").Kids(
                Text("CAREER JOURNEY", "title").Classes("gap-b"),
                Div("list-item").Kids(Text("ACADEMY BREAKTHROUGH", "title").Grow(), Text("OVR 68", "small")),
                Div("list-item").Kids(Text("FIRST TEAM DEBUT", "title").Grow(), Text("OVR 79", "small")),
                Div("list-item", "list-item--on").Kids(Text("LEAGUE STAR", "title").Grow(), Text($"OVR {star.rating}", "small", "gold")),
                Btn("NEXT SEASON GOALS  →", () => App.Router.Show(Route.Achievements), "btn--small"));
            var target = Math.Min(99, (star.rating / 5 + 1) * 5);
            var objective = Div("frame", "card--hi").Width(420).Kids(
                Text("NEXT OBJECTIVE", "label", "gold"),
                Text($"REACH {target} OVERALL", "h2").Classes("gap-b-s"),
                Text("Earn training points to improve your player.", "body").Classes("gap-b"),
                Btn("START TRAINING", () => App.Router.Show(Route.Training), "btn--green"));
            row.Kids(attrs, journey, objective);
            body.Add(row);

            Footer(Text($"MANAGER LEVEL {d.level}", "label").Classes("gap-r"),
                Text($"SKILL POINTS: {d.trainingPoints} AVAILABLE", "label", "gold").Classes("gap-r"),
                Text($"TROPHIES: {d.career.trophies}", "label", "green"));
        }

        private static VisualElement Stat(int value, string label, string color) =>
            Div("card").Classes("gap-b-s").Kids(Text(value.ToString(), "h2", color), Text(label, "label"));
    }

    /// <summary>Figma 09 — Training Center.</summary>
    public sealed class TrainingScreen : PageScreen
    {
        protected override string Title => "TRAINING CENTER";
        protected override string Subtitle => "SQUAD DEVELOPMENT";

        protected override void Content(VisualElement body)
        {
            var d = App.State.Data;
            var top = Div("row").Height(130).Classes("gap-b");
            top.style.alignItems = Align.Stretch;
            var fitness = (int)Math.Round(d.lineup.Average(p => p.pace));
            top.Kids(
                Div("frame", "grow").Classes("gap-r").Kids(
                    Text("MAKE EVERY SESSION COUNT", "h2"),
                    Text("Select drills, manage player condition and prepare for matchday.", "body"),
                    Text("NEXT MATCH · 2 DAYS", "label", "gold")),
                Box($"{fitness}%", "SQUAD FITNESS", "green"),
                Box(d.trainingPoints.ToString(), "TRAINING POINTS", "gold"),
                Box($"{Math.Min(99, 70 + d.career.wins / 5)}%", "TEAM MORALE", "blue"));
            body.Add(top);

            var drills = Div("row").Classes("gap-b");
            drills.style.alignItems = Align.Stretch;
            for (var i = 0; i < GameData.Drills.Count; i++)
            {
                var drill = GameData.Drills[i];
                var start = Btn("SELECT DRILL", () => Train(drill), "btn--small", drill.Accent == "#F5C518" ? null : drill.Accent == "#27C281" ? "btn--green" : "btn--blue");
                start.SetEnabled(d.trainingPoints > 0 && d.coins >= drill.Cost);
                var card = Div("tile", drill.Accent == "#27C281" ? "card--green" : null, i == GameData.Drills.Count - 1 ? "tile--last" : null).Kids(
                    Text(drill.Category, "label"),
                    Text(drill.Title, "h3"),
                    Text(drill.Description, "small").Classes("gap-b-s"),
                    Text($"+1 {drill.Stat.ToUpperInvariant()} (STARTING XI)", "label", "green"),
                    Text($"DURATION {drill.Minutes} MIN · {Conv.Money(drill.Cost)} COINS", "small").Classes("gap-b"),
                    start);
                card.style.borderTopColor = Hex.Color(drill.Accent);
                card.style.borderTopWidth = 3;
                drills.Add(card);
            }
            body.Add(drills);

            var row = Div("row", "grow");
            row.style.alignItems = Align.Stretch;
            var xi = Div("frame", "grow").Classes("gap-r").Kids(Text("STARTING XI", "title").Classes("gap-b"));
            foreach (var p in d.lineup.Skip(6).Take(4))
            {
                xi.Add(Div("list-item").Kids(Text(p.name.ToUpperInvariant(), "title").Grow(), Text($"{Math.Min(99, p.pace + 2)}%", "label", "green")));
            }
            var schedule = Div("frame", "grow").Classes("gap-r").Kids(
                Text("WEEKLY SCHEDULE", "title").Classes("gap-b"),
                Div("list-item").Kids(Text("MON", "label").Width(60), Text("Recovery", "title").Grow(), Text("DONE", "label", "green")),
                Div("list-item", "list-item--on").Kids(Text("TUE", "label").Width(60), Text("Technical drills", "title").Grow(), Text("TODAY", "label", "gold")),
                Div("list-item").Kids(Text("WED", "label").Width(60), Text("Tactical session", "title").Grow(), Text("UPCOMING", "label", "blue")));
            var ready = Div("frame", "card--hi").Width(460).Kids(
                Text("READY TO TRAIN?", "h3"),
                Text("Selected drills will affect player development and fatigue.", "body").Classes("gap-b"),
                Btn("PENALTY PRACTICE  →", () => App.Router.Show(Route.Penalty)));
            row.Kids(xi, schedule, ready);
            body.Add(row);
        }

        private void Train(TrainingDrill drill)
        {
            var result = App.State.Train(drill.Id);
            App.Router.Toast(result == PurchaseResult.Ok ? $"{drill.Title} complete · +1 {drill.Stat}" : "Not enough coins or training points");
        }

        private static VisualElement Box(string value, string label, string color) =>
            Div("card").Width(200).Classes("gap-r").Kids(Text(value, "big-stat", color), Text(label, "label"));
    }

    /// <summary>Figma 10 — Game Settings.</summary>
    public sealed class SettingsScreen : PageScreen
    {
        private string _tab = "GAMEPLAY";

        protected override string Title => "SETTINGS";
        protected override string Subtitle => "PREFERENCES & ACCOUNT";

        protected override void Content(VisualElement body)
        {
            var s = App.State;
            var d = s.Data;
            var menu = Div("frame").Width(380).Classes("gap-r").Kids(Text("SETTINGS MENU", "label").Classes("gap-b"));
            foreach (var tab in new[] { "GAMEPLAY", "CONTROLS", "AUDIO", "GRAPHICS", "ACCOUNT" })
            {
                var item = Div("list-item", tab == _tab ? "list-item--on" : null).Kids(Div("dot"), Text(tab, "title"));
                menu.Add(item.OnClick(() => { _tab = tab; Refresh(); }));
            }

            var panel = Div("frame", "grow").Classes("gap-r").Kids(Text(_tab, "h2"), Text("Customize how Football Legends plays", "small").Classes("gap-b"));
            switch (_tab)
            {
                case "GAMEPLAY":
                    panel.Add(Choice("DIFFICULTY", new[] { "AMATEUR", "PROFESSIONAL", "LEGEND" }, (int)d.settings.difficulty,
                        i => s.UpdateSettings(x => x.difficulty = (Difficulty)i)));
                    panel.Add(Choice("MATCH DURATION", new[] { "2 MINUTES", "4 MINUTES", "6 MINUTES" }, d.settings.matchLength / 120 - 1,
                        i => s.UpdateSettings(x => x.matchLength = (i + 1) * 120)));
                    panel.Add(ToggleRow("COMMENTARY SUBTITLES", d.settings.subtitles, v => s.UpdateSettings(x => x.subtitles = v)));
                    panel.Add(ToggleRow("COLOR ASSIST", d.settings.colorAssist, v => s.UpdateSettings(x => x.colorAssist = v)));
                    break;
                case "CONTROLS":
                    foreach (var (action, keys) in new[]
                             {
                                 ("MOVE", "WASD / ARROWS · LEFT STICK"), ("SPRINT", "SHIFT · RT"), ("SHOOT (HOLD) / TACKLE", "J / SPACE · B"),
                                 ("PASS / SWITCH", "K · A"), ("LOB PASS", "L · X"), ("SKILL MOVE", "I · Y"), ("PAUSE", "ESC · START"),
                             })
                    {
                        panel.Add(Div("toggle-row").Kids(Text(action, "title").Grow(), Text(keys, "label", "gold")));
                    }
                    panel.Add(ToggleRow("VIBRATION", d.settings.haptics, v => s.UpdateSettings(x => x.haptics = v)));
                    break;
                case "AUDIO":
                    panel.Add(ToggleRow("SOUND EFFECTS & CROWD", d.settings.sound, v => s.UpdateSettings(x => x.sound = v)));
                    var slider = new Slider("MASTER VOLUME", 0, 1) { value = d.settings.masterVolume };
                    slider.RegisterValueChangedCallback(e => d.settings.masterVolume = e.newValue);
                    slider.RegisterCallback<PointerCaptureOutEvent>(e => s.UpdateSettings(x => { }));
                    panel.Add(slider);
                    break;
                case "GRAPHICS":
                    panel.Add(Choice("QUALITY", new[] { "LOW", "MEDIUM", "HIGH" }, d.settings.quality, i =>
                    {
                        s.UpdateSettings(x => x.quality = i);
                        App.ApplyQuality(i);
                    }));
                    panel.Add(Text("Low quality disables shadows and reduces the crowd for older devices.", "body"));
                    break;
                default:
                    panel.Add(Text("Progress is stored on this device.", "body").Classes("gap-b"));
                    panel.Add(Btn("RESET PROGRESS", ConfirmReset, "btn--danger").Width(260));
                    break;
            }
            panel.Add(Div("spacer"));
            panel.Add(Btn("SAVE PREFERENCES", () => App.Router.Toast("Preferences saved")).Width(280));

            var account = Div("frame").Width(420).Kids(
                Text("ACCOUNT", "title").Classes("gap-b"),
                Text(GameData.ProfileName, "h3", "gold"),
                Text("Player ID · FL-4349", "small").Classes("gap-b"),
                Btn("MANAGE PROFILE", () => App.Router.Show(Route.Career), "btn--blue", "btn--small").Classes("gap-b"),
                Text("SUPPORT", "title").Classes("gap-b-s"),
                Text("Help center", "small"), Text("Contact support", "small").Classes("gap-b"),
                Text("LEGAL", "title").Classes("gap-b-s"),
                Text("Terms of service", "small"), Text("Privacy policy", "small"),
                Text("VERSION 1.0.0", "label").Classes("gap-b"));

            var row = Div("row", "grow").Kids(menu, panel, account);
            row.style.alignItems = Align.Stretch;
            body.Add(row);
            Footer(Text("FOOTBALL LEGENDS · BUILD 1.0.0", "label").Classes("gap-r"), Text("ALL CHANGES SAVED", "label", "green"));
        }

        private VisualElement Choice(string label, string[] options, int current, Action<int> pick)
        {
            var seg = Div("segmented");
            for (var i = 0; i < options.Length; i++)
            {
                var index = i;
                var b = new Button(() => pick(index)) { text = options[i] };
                b.AddToClassList("segmented__item");
                if (i == current) b.AddToClassList("segmented__item--on");
                seg.Add(b);
            }
            return Div("col").Classes("gap-b").Kids(Text(label, "label").Classes("gap-b-s"), seg);
        }

        private static VisualElement ToggleRow(string label, bool value, Action<bool> set)
        {
            var toggle = new Toggle { value = value };
            toggle.RegisterValueChangedCallback(e => set(e.newValue));
            return Div("toggle-row").Kids(Text(label, "title").Grow(), Text(value ? "ON" : "OFF", "label", value ? "green" : "muted").Classes("gap-r"), toggle);
        }

        private void ConfirmReset()
        {
            VisualElement modal = null;
            modal = App.Router.Modal("RESET PROGRESS?",
                Text("All coins, players and achievements will return to the start.", "body"),
                Btn("RESET", () => { modal.RemoveFromHierarchy(); App.State.Reset(); }, "btn--danger"),
                Btn("CANCEL", () => modal.RemoveFromHierarchy(), "btn--ghost"));
        }
    }

    /// <summary>UCL finalida g'alaba ekrani.</summary>
    public sealed class ChampionsScreen : GameScreen
    {
        protected override void Build()
        {
            Root.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("Images/champions_bg"));
            var box = Div("overlay").Kids(Div("modal").Kids(
                Text("UEFA CHAMPIONS LEAGUE", "label", "gold"),
                Text("CHAMPIONS!", "h-hero", "gold"),
                Text($"{GameData.UserClub.Name} are the kings of Europe", "h3").Classes("gap-b"),
                Text("+650,000 COINS · +250 GEMS · +1 TROPHY", "title", "green").Classes("gap-b"),
                Btn("CONTINUE", () => App.Router.Show(Route.Home)).Width(240)));
            Root.Add(box);
            App.Sound.WhistleBlast(3);
        }
    }
}
