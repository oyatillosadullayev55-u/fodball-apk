using FootballLegends.Core;
using FootballLegends.Input;
using FootballLegends.View;
using UnityEngine;
using UnityEngine.UIElements;
using static FootballLegends.UI.Ui;

namespace FootballLegends.UI
{
    /// <summary>
    /// Penalti seriyasi: sichqoncha yoki barmoq bilan nishonga olish, bosib turib kuch yig'ish,
    /// qo'yib yuborib zarba. Klaviaturada: strelkalar + Space (yoki J).
    /// </summary>
    public sealed class PenaltyScreen : GameScreen
    {
        private PenaltyEngine _game;
        private PenaltyView _view;
        private readonly GameInput _input = new GameInput();
        private VisualElement _overlay, _shots, _power, _powerFill;
        private Label _goals, _shot, _streak, _banner;
        private int _pointer = -1;
        private ShotResult? _shownResult;

        protected override void Build()
        {
            Root.AddToClassList("screen--transparent");
            _game = new PenaltyEngine(App.State.Data.settings.difficulty);
            App.World.SetVisible(true);
            _view = PenaltyView.Create(App.World, _game);
            _view.SnapCamera();
            App.Sound.StartCrowd();

            _game.Kick += p => App.Sound.Kick((float)p);
            _game.Result += r =>
            {
                if (r == ShotResult.Goal)
                {
                    App.Sound.Cheer(1);
                    App.Vibrate();
                }
                else if (r == ShotResult.Post) App.Sound.Post();
                else App.Sound.Cheer(0.3f);
            };
            _game.Over += ShowResults;

            _goals = Text("0", "h2");
            _shot = Text("1/10", "h2");
            _streak = Text("x0", "h2", "gold");
            _banner = Text("", "banner__title");
            _shots = Div("shots");
            for (var i = 0; i < PenaltyEngine.TotalShots; i++) _shots.Add(Div("shots__dot"));
            _powerFill = Div("power__fill");
            _power = Div("power").Kids(_powerFill);

            var hud = Div("hud").Kids(
                Div("penalty-score").Kids(ScoreCell("GOALS", _goals), ScoreCell("SHOT", _shot), ScoreCell("STREAK", _streak)),
                _shots,
                Div("banner").Kids(_banner),
                _power,
                Text("Aim with mouse or finger · hold to charge · release to shoot · keyboard: arrows + SPACE", "hint"),
                IconBtn(IconKind.Back, () => App.Router.Show(Route.Home), "btn--ghost", "pause-btn"));
            hud.pickingMode = PickingMode.Position;

            hud.RegisterCallback<PointerDownEvent>(e =>
            {
                if (_overlay != null || _pointer >= 0 || e.target is Button) return;
                _pointer = e.pointerId;
                hud.CapturePointer(_pointer);
                Aim(e.position);
                _game.BeginAim();
            });
            hud.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (_overlay != null) return;
                // Sensorda faqat bosib turilganda, sichqonchada har doim.
                if (e.pointerId == _pointer || e.pointerType == UnityEngine.UIElements.PointerType.mouse) Aim(e.position);
            });
            hud.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != _pointer) return;
                hud.ReleasePointer(_pointer);
                _pointer = -1;
                if (_game.Phase == PenaltyPhase.Aiming) _game.Shoot();
            });
            Root.Add(hud);
        }

        private static VisualElement ScoreCell(string label, Label value) =>
            Div("penalty-score__cell").Kids(Text(label, "label"), value);

        /// <summary>Panel koordinatasidan ekran pikseliga, so'ng darvoza tekisligiga.</summary>
        private void Aim(Vector2 panelPosition)
        {
            var size = Root.panel.visualTree.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var screen = new Vector2(
                panelPosition.x / size.x * UnityEngine.Screen.width,
                (1 - panelPosition.y / size.y) * UnityEngine.Screen.height);
            if (_view.ScreenToGoal(screen, out var x, out var y)) _game.SetAim(x, y);
        }

        public override void Tick(float dt)
        {
            _input.Poll();
            if (_input.Pressed(GameAction.Pause))
            {
                App.Router.Show(Route.Home);
                return;
            }
            if (_overlay == null)
            {
                var move = _input.Move;
                if (move.sqrMagnitude > 0.01f) _game.SetAim(_game.Aim.X + move.x * 4 * dt, _game.Aim.Y + move.y * 2.2 * dt);
                if (_input.Pressed(GameAction.Primary)) _game.BeginAim();
                if (_input.Released(GameAction.Primary) && _game.Phase == PenaltyPhase.Aiming) _game.Shoot();
            }
            _game.Step(dt);
            _view.Render(dt);

            _goals.text = _game.Goals.ToString();
            var current = _game.History.Count + (_game.Phase == PenaltyPhase.Result || _game.Phase == PenaltyPhase.Over ? 0 : 1);
            _shot.text = $"{Mathf.Min(PenaltyEngine.TotalShots, current)}/{PenaltyEngine.TotalShots}";
            _streak.text = $"x{_game.Streak}";
            for (var i = 0; i < PenaltyEngine.TotalShots; i++)
            {
                var dot = _shots[i];
                var result = i < _game.History.Count ? _game.History[i] : (ShotResult?)null;
                dot.EnableInClassList("shots__dot--goal", result == ShotResult.Goal);
                dot.EnableInClassList("shots__dot--saved", result == ShotResult.Saved || result == ShotResult.Post);
                dot.EnableInClassList("shots__dot--miss", result == ShotResult.Miss);
            }
            _power.style.display = _game.Phase == PenaltyPhase.Aiming ? DisplayStyle.Flex : DisplayStyle.None;
            _powerFill.style.width = Length.Percent((float)((_game.Power - PenaltyEngine.MinPower) / (1 - PenaltyEngine.MinPower)) * 100);

            var shown = _game.Phase == PenaltyPhase.Result ? _game.LastResult : null;
            if (shown != _shownResult)
            {
                _shownResult = shown;
                _banner.text = shown switch
                {
                    ShotResult.Goal => "GOAL!",
                    ShotResult.Saved => "SAVED",
                    ShotResult.Post => "POST!",
                    ShotResult.Miss => "MISS",
                    _ => "",
                };
                _banner.EnableInClassList("banner__title--goal", shown == ShotResult.Goal);
                _banner.EnableInClassList("banner__title--away", shown != null && shown != ShotResult.Goal);
            }
        }

        private void ShowResults()
        {
            App.Sound.WhistleBlast(3);
            var reward = App.State.RecordPenalties(_game.Goals, _game.BestStreak);
            var body = Div("col").Kids(
                Text($"{_game.Goals}/{PenaltyEngine.TotalShots}", "h-hero", "gold", "center"),
                Text($"ACCURACY {_game.Accuracy}% · BEST STREAK {_game.BestStreak}", "title", "center"),
                Text($"+{Conv.Thousands(reward.Coins)} COINS · +{reward.Xp} XP", "title", "green", "center"));
            body.style.alignItems = Align.Center;
            _overlay = App.Router.Modal("FULL TIME", body,
                Btn("PLAY AGAIN", () =>
                {
                    _overlay.RemoveFromHierarchy();
                    _overlay = null;
                    _game.Restart();
                }),
                Btn("TRAINING CENTER", () => App.Router.Show(Route.Training), "btn--ghost"));
        }

        protected override void Dispose()
        {
            _overlay?.RemoveFromHierarchy();
            if (_view != null) Object.Destroy(_view.gameObject);
            App.World.SetVisible(false);
            App.Sound.StopCrowd();
        }
    }
}
