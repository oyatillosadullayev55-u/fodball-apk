using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static FootballLegends.UI.Ui;

namespace FootballLegends.UI
{
    public enum Route
    {
        Splash, Home, MyTeam, Tactics, Tournaments, Transfers, Store, Achievements,
        Career, Training, Settings, Match, Final, Penalty, Champions,
    }

    /// <summary>Ekran asosi: qurilish, holat o'zgarganda yangilanish, kadr va tozalash.</summary>
    public abstract class GameScreen
    {
        protected App App { get; private set; }
        public VisualElement Root { get; private set; }

        public void Attach(App app, VisualElement root)
        {
            App = app;
            Root = root;
            Build();
            App.State.Changed += Refresh;
        }

        public void Detach()
        {
            App.State.Changed -= Refresh;
            Dispose();
        }

        protected abstract void Build();

        /// <summary>O'yin holati o'zgarganda chaqiriladi.</summary>
        protected virtual void Refresh() { }

        public virtual void Tick(float dt) { }

        public virtual void OnFocusLost() { }

        protected virtual void Dispose() { }
    }

    /// <summary>Ekranlar orasida o'tish, toast va modal oynalar.</summary>
    public sealed class Router
    {
        private readonly App _app;
        private readonly VisualElement _root;
        private readonly VisualElement _layer;
        private readonly VisualElement _toasts;
        private GameScreen _current;

        public Route Current { get; private set; }

        private static readonly Dictionary<Route, Func<GameScreen>> Factories = new Dictionary<Route, Func<GameScreen>>
        {
            [Route.Splash] = () => new SplashScreen(),
            [Route.Home] = () => new HomeScreen(),
            [Route.MyTeam] = () => new MyTeamScreen(),
            [Route.Tactics] = () => new TacticsScreen(),
            [Route.Tournaments] = () => new TournamentsScreen(),
            [Route.Transfers] = () => new TransfersScreen(),
            [Route.Store] = () => new StoreScreen(),
            [Route.Achievements] = () => new AchievementsScreen(),
            [Route.Career] = () => new CareerScreen(),
            [Route.Training] = () => new TrainingScreen(),
            [Route.Settings] = () => new SettingsScreen(),
            [Route.Match] = () => new MatchScreen(false),
            [Route.Final] = () => new MatchScreen(true),
            [Route.Penalty] = () => new PenaltyScreen(),
            [Route.Champions] = () => new ChampionsScreen(),
        };

        public Router(App app, VisualElement root)
        {
            _app = app;
            _root = root;
            _layer = Div("grow");
            _toasts = Div("toast-host");
            _toasts.pickingMode = PickingMode.Ignore;
            root.Add(_layer);
            root.Add(_toasts);
        }

        public void Show(Route route)
        {
            _current?.Detach();
            _layer.Clear();
            Current = route;
            var element = Div("screen");
            // Kirish animatsiyasi: shaffoflik va siljish USS transition bilan.
            element.AddToClassList("screen--enter");
            element.schedule.Execute(() => element.RemoveFromClassList("screen--enter")).StartingIn(30);
            _layer.Add(element);
            _current = Factories[route]();
            _current.Attach(_app, element);
        }

        public void Tick(float dt) => _current?.Tick(dt);

        public void OnFocusLost() => _current?.OnFocusLost();

        public void Toast(string message)
        {
            var toast = Text(message, "toast");
            _toasts.Add(toast);
            toast.schedule.Execute(() => toast.RemoveFromHierarchy()).StartingIn(2600);
        }

        /// <summary>Modal oyna. Qaytarilgan element <c>RemoveFromHierarchy()</c> bilan yopiladi.</summary>
        public VisualElement Modal(string title, VisualElement body, params VisualElement[] actions)
        {
            var overlay = Div("overlay");
            var modal = Div("modal").Kids(Text(title, "h1").Classes("gap-b"), body);
            var row = Div("row");
            row.style.marginTop = 20;
            foreach (var a in actions)
            {
                a.style.marginLeft = 6;
                a.style.marginRight = 6;
                row.Add(a);
            }
            modal.Add(row);
            overlay.Add(modal);
            _root.Add(overlay);
            return overlay;
        }
    }
}
