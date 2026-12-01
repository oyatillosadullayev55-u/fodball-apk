using System;
using System.Collections.Generic;
using System.Linq;
using FootballLegends.Core;
using FootballLegends.Input;
using FootballLegends.View;
using UnityEngine;
using UnityEngine.UIElements;
using static FootballLegends.UI.Ui;

namespace FootballLegends.UI
{
    /// <summary>
    /// Figma 04 — Live Match HUD. 11×11 o'yinni boshqaradi: qat'iy qadamli sikl (1/120 s),
    /// 3D ko'rinish, HUD, klaviatura/gamepad/sensor boshqaruvi, pauza va natija.
    /// </summary>
    public sealed class MatchScreen : GameScreen
    {
        private const double Step = 1 / 120.0;
        private readonly bool _isFinal;
        private MatchEngine _engine;
        private MatchView _view;
        private readonly GameInput _input = new GameInput();
        private double _accumulator;
        private bool _paused;
        private bool _finished;
        private VisualElement _overlay;

        private Label _score, _clock, _possessionLabel, _bannerTitle, _bannerSub, _nameTag;
        private VisualElement _possessionHome, _feed, _banner, _stamina, _power, _powerFill, _minimap;
        private Button _primary, _secondary, _lob, _skill;
        private string _bannerKey = "";
        private int _feedKey = -1;

        public MatchScreen(bool isFinal) => _isFinal = isFinal;

        protected override void Build()
        {
            Root.AddToClassList("screen--transparent");
            var d = App.State.Data;
            _engine = new MatchEngine(new MatchOptions
            {
                Home = new TeamSetup { Players = d.lineup.Select(p => p.Clone()).ToList(), Formation = d.formation },
                Away = new TeamSetup { Players = GameData.RivalSquad },
                MatchLength = d.settings.matchLength,
                Difficulty = d.settings.difficulty,
            });
            App.World.SetVisible(true);
            _view = MatchView.Create(App.World, _engine);
            _engine.Event += OnEvent;
            App.Sound.StartCrowd();
            BuildHud();
        }

        private void BuildHud()
        {
            var home = GameData.UserClub;
            var away = GameData.RivalClub;
            _score = Text("0 - 0", "scoreboard__score");
            _clock = Text("00:00", "scoreboard__clock");
            _possessionHome = Div("possession__home");
            _possessionLabel = Text("", "possession-label");
            _feed = Div("feed");
            _bannerTitle = Text("", "banner__title");
            _bannerSub = Text("", "banner__sub");
            _banner = Div("banner").Kids(_bannerTitle, _bannerSub);
            _minimap = Div("minimap");
            _minimap.generateVisualContent += DrawMinimap;
            _stamina = Div("bar__fill", "bar__fill--gold");
            _powerFill = Div("power__fill");
            _power = Div("power").Kids(_powerFill);
            _nameTag = Text("", "name-tag");

            var hud = Div("hud").Kids(
                Div("scoreboard").Kids(Crest(home), Text(home.Short, "scoreboard__team"), _score, Text(away.Short, "scoreboard__team"), Crest(away), _clock),
                Div("possession").Kids(_possessionHome),
                _possessionLabel, _feed, _banner, _minimap,
                Div("stamina").Kids(_stamina),
                _power, _nameTag,
                Text("WASD move · SHIFT sprint · J/SPACE shoot (hold) or tackle · K pass/switch · L lob · I skill · ESC pause", "hint"));
            foreach (var e in new[] { _possessionLabel, _feed, _banner, _nameTag }) e.pickingMode = PickingMode.Ignore;
            hud.pickingMode = PickingMode.Ignore;

            var pause = IconBtn(IconKind.Pause, () => SetPaused(true), "btn--ghost", "pause-btn");
            hud.Add(pause);

            if (Application.isMobilePlatform) BuildTouchControls(hud);
            Root.Add(hud);
        }

        private void BuildTouchControls(VisualElement hud)
        {
            var zone = Div("joystick-zone");
            var knob = Div("joystick__knob");
            var stick = Div("joystick").Kids(knob);
            stick.style.display = DisplayStyle.None;
            zone.Add(stick);
            var origin = Vector2.zero;
            var pointer = -1;
            zone.RegisterCallback<PointerDownEvent>(e =>
            {
                if (pointer >= 0) return;
                pointer = e.pointerId;
                zone.CapturePointer(pointer);
                origin = zone.WorldToLocal(e.position);
                stick.style.left = origin.x;
                stick.style.top = origin.y;
                stick.style.display = DisplayStyle.Flex;
            });
            zone.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != pointer) return;
                var delta = Vector2.ClampMagnitude((Vector2)zone.WorldToLocal(e.position) - origin, 70);
                knob.style.translate = new Translate(delta.x, delta.y);
                // Ekranda yuqoriga = +z (maydonning uzoq tomoni).
                _input.SetStick(new Vector2(delta.x, -delta.y) / 70f);
            });
            EventCallback<PointerUpEvent> release = e =>
            {
                if (e.pointerId != pointer) return;
                zone.ReleasePointer(pointer);
                pointer = -1;
                stick.style.display = DisplayStyle.None;
                knob.style.translate = new Translate(0, 0);
                _input.SetStick(Vector2.zero);
            };
            zone.RegisterCallback(release);
            hud.Add(zone);

            Button Pad(string text, string cls, GameAction action)
            {
                var b = new Button { text = text };
                b.AddToClassList("pad");
                b.AddToClassList(cls);
                b.RegisterCallback<PointerDownEvent>(e => { _input.SetTouchButton(action, true); b.AddToClassList("pad--down"); }, TrickleDown.TrickleDown);
                b.RegisterCallback<PointerUpEvent>(e => { _input.SetTouchButton(action, false); b.RemoveFromClassList("pad--down"); });
                b.RegisterCallback<PointerLeaveEvent>(e => { _input.SetTouchButton(action, false); b.RemoveFromClassList("pad--down"); });
                return b;
            }
            _primary = Pad("SHOOT", "pad--primary", GameAction.Primary);
            _secondary = Pad("PASS", "pad--secondary", GameAction.Secondary);
            _lob = Pad("LOB", "pad--lob", GameAction.Lob);
            _skill = Pad("SKILL", "pad--skill", GameAction.Skill);
            var sprint = new Button { text = "SPRINT" };
            sprint.AddToClassList("pad");
            sprint.AddToClassList("pad--sprint");
            sprint.RegisterCallback<PointerDownEvent>(e => _input.SetTouchSprint(true), TrickleDown.TrickleDown);
            sprint.RegisterCallback<PointerUpEvent>(e => _input.SetTouchSprint(false));
            sprint.RegisterCallback<PointerLeaveEvent>(e => _input.SetTouchSprint(false));
            hud.Add(Div("pads").Kids(_skill, _lob, _secondary, _primary, sprint));
        }

        private void OnEvent(MatchEvent e)
        {
            switch (e.Type)
            {
                case MatchEventType.Kick:
                    App.Sound.Kick((float)e.Strength);
                    break;
                case MatchEventType.Post:
                    App.Sound.Post();
                    App.Sound.Cheer(0.5f);
                    break;
                case MatchEventType.Save:
                    App.Sound.Cheer(0.45f);
                    break;
                case MatchEventType.Goal:
                    App.Sound.Cheer(1);
                    App.Sound.WhistleBlast(1);
                    App.Vibrate();
                    break;
                case MatchEventType.Whistle:
                    App.Sound.WhistleBlast(e.Whistle == WhistleKind.Full ? 3 : e.Whistle == WhistleKind.Half ? 2 : 1);
                    break;
            }
        }

        public override void Tick(float dt)
        {
            _input.Poll();
            if (_input.Pressed(GameAction.Pause) && !_finished) SetPaused(!_paused);

            if (!_paused && !_finished)
            {
                HandleActions();
                _engine.SetInput(new MoveInput(_input.Move.x, _input.Move.y, _input.Sprint));
                _accumulator += Math.Min(0.1, dt);
                while (_accumulator >= Step)
                {
                    _engine.Step(Step);
                    _accumulator -= Step;
                }
                if (_engine.Phase == Phase.FullTime) Finish();
            }
            _view.Render(_paused ? 0 : dt);
            UpdateHud();
        }

        /// <summary>Kontekstli tugmalar: to'p bizda — hujum, aks holda — himoya.</summary>
        private void HandleActions()
        {
            var attacking = _engine.UserHasBall;
            if (_input.Pressed(GameAction.Primary))
            {
                if (attacking) _engine.StartCharge();
                else _engine.Tackle();
            }
            if (_input.Released(GameAction.Primary)) _engine.ReleaseShot();
            if (_input.Pressed(GameAction.Secondary))
            {
                if (attacking) _engine.Pass();
                else _engine.SwitchPlayer();
            }
            if (_input.Pressed(GameAction.Lob)) _engine.LongPass();
            if (_input.Pressed(GameAction.Skill)) _engine.SkillMove();
            if (_input.Pressed(GameAction.Switch)) _engine.SwitchPlayer();
        }

        private void UpdateHud()
        {
            var (minute, second) = _engine.Clock;
            _score.text = $"{_engine.Score[0]} - {_engine.Score[1]}";
            _clock.text = $"{minute:00}:{second:00}";
            var possession = _engine.PossessionPercent(0);
            _possessionHome.style.width = Length.Percent(possession);
            _possessionLabel.text = $"POSSESSION {possession}% · {100 - possession}%";
            _stamina.style.width = Length.Percent((float)_engine.Stamina * 100);
            _power.style.display = _engine.Charging ? DisplayStyle.Flex : DisplayStyle.None;
            _powerFill.style.width = Length.Percent((float)_engine.Charge * 100);

            string title = "", sub = "";
            if (_engine.Phase == Phase.Kickoff) title = "KICK OFF";
            else if (_engine.Phase == Phase.HalfTime) title = "HALF TIME";
            else if (_engine.Phase == Phase.Goal && _engine.LastGoal != null)
            {
                var g = _engine.LastGoal;
                title = "GOAL!";
                sub = g.OwnGoal ? $"{g.Scorer} (own goal)" : g.Assist != null ? $"{g.Scorer} · assist {g.Assist}" : g.Scorer;
            }
            else if (_engine.DeadBall != null && _engine.DeadBall.Age < 1.4)
            {
                title = _engine.DeadBall.Kind switch
                {
                    RestartKind.ThrowIn => "THROW-IN",
                    RestartKind.Corner => "CORNER",
                    RestartKind.GoalKick => "GOAL KICK",
                    RestartKind.FreeKick => "FREE KICK",
                    _ => "PENALTY!",
                };
            }
            var key = title + sub;
            if (key != _bannerKey)
            {
                _bannerKey = key;
                _bannerTitle.text = title;
                _bannerSub.text = sub;
                _bannerTitle.EnableInClassList("banner__title--goal", _engine.Phase == Phase.Goal);
                _bannerTitle.EnableInClassList("banner__title--away", _engine.Phase == Phase.Goal && _engine.LastGoal?.Team == 1);
            }

            var visible = App.State.Data.settings.subtitles
                ? _engine.Commentary.Where(c => c.Age < 5).Skip(Math.Max(0, _engine.Commentary.Count(c => c.Age < 5) - 3)).ToList()
                : new List<Commentary>();
            var feedKey = visible.Sum(c => c.Id * 31);
            if (feedKey != _feedKey)
            {
                _feedKey = feedKey;
                _feed.Clear();
                foreach (var c in visible)
                {
                    _feed.Add(Text(c.Text, "feed__item", c.Team == 0 ? "feed__item--home" : c.Team == 1 ? "feed__item--away" : null));
                }
            }

            var live = _engine.Phase == Phase.Playing || _engine.Phase == Phase.Kickoff;
            _nameTag.style.display = live ? DisplayStyle.Flex : DisplayStyle.None;
            if (live && Root.panel != null)
            {
                _nameTag.text = _engine.Controlled.Info.name;
                var p = RuntimePanelUtils.CameraTransformWorldToPanel(Root.panel, _view.ControlledHead, _view.Camera);
                _nameTag.style.left = p.x;
                _nameTag.style.top = p.y - 30;
            }

            if (_primary != null)
            {
                var attacking = _engine.UserHasBall;
                _primary.text = attacking ? "SHOOT" : "TACKLE";
                _secondary.text = attacking ? "PASS" : "SWITCH";
                _lob.SetEnabled(attacking);
                _skill.SetEnabled(attacking);
            }
            _minimap.MarkDirtyRepaint();
        }

        private void DrawMinimap(MeshGenerationContext ctx)
        {
            if (_engine == null) return;
            var r = _minimap.contentRect;
            var p = ctx.painter2D;
            p.strokeColor = new Color(1, 1, 1, 0.4f);
            p.lineWidth = 1.5f;
            p.BeginPath();
            p.MoveTo(new Vector2(6, 6));
            p.LineTo(new Vector2(r.width - 6, 6));
            p.LineTo(new Vector2(r.width - 6, r.height - 6));
            p.LineTo(new Vector2(6, r.height - 6));
            p.ClosePath();
            p.MoveTo(new Vector2(r.width / 2, 6));
            p.LineTo(new Vector2(r.width / 2, r.height - 6));
            p.Stroke();

            Vector2 Map(V3 v) => new Vector2(
                6 + (float)((v.X + Pitch.HalfLength) / (Pitch.HalfLength * 2)) * (r.width - 12),
                // Kamera tomoni (-z) minimapning pastida.
                6 + (float)((Pitch.HalfWidth - v.Z) / (Pitch.HalfWidth * 2)) * (r.height - 12));
            void Dot(V3 v, float radius, Color c)
            {
                p.fillColor = c;
                p.BeginPath();
                p.Arc(Map(v), radius, 0, 360);
                p.Fill();
            }
            foreach (var pl in _engine.Players)
            {
                Dot(pl.Pos, 4.5f, pl == _engine.Controlled ? Hex.Color("#F5C518") : pl.Team == 0 ? Color.white : Hex.Color("#FF4D5E"));
            }
            Dot(_engine.Ball.Pos, 3.5f, Hex.Color("#27C281"));
        }

        private void SetPaused(bool paused)
        {
            if (_finished) return;
            _paused = paused;
            _input.Reset();
            _engine.CancelCharge();
            _overlay?.RemoveFromHierarchy();
            _overlay = null;
            if (!paused) return;
            _overlay = App.Router.Modal("PAUSED", StatsTable(),
                Btn("RESUME", () => SetPaused(false)),
                Btn("QUIT MATCH", () => App.Router.Show(Route.Home), "btn--danger"));
        }

        private VisualElement StatsTable()
        {
            var s = _engine.Stats;
            var table = Div("col").Width(520);
            void Row(string label, string a, string b) => table.Add(Div("table-row").Kids(
                Text(a, "title", "center").Width(120), Text(label, "small", "center").Grow(), Text(b, "title", "center").Width(120)));
            Row("", GameData.UserClub.Short, GameData.RivalClub.Short);
            Row("POSSESSION", $"{_engine.PossessionPercent(0)}%", $"{_engine.PossessionPercent(1)}%");
            Row("SHOTS", s.Shots[0].ToString(), s.Shots[1].ToString());
            Row("ON TARGET", s.OnTarget[0].ToString(), s.OnTarget[1].ToString());
            Row("SAVES", s.Saves[0].ToString(), s.Saves[1].ToString());
            Row("CORNERS", s.Corners[0].ToString(), s.Corners[1].ToString());
            Row("TACKLES", s.Tackles[0].ToString(), s.Tackles[1].ToString());
            Row("FOULS", s.Fouls[0].ToString(), s.Fouls[1].ToString());
            return table;
        }

        private void Finish()
        {
            _finished = true;
            _input.Reset();
            int gf = _engine.Score[0], ga = _engine.Score[1];
            var reward = App.State.RecordMatch(new MatchReport { GoalsFor = gf, GoalsAgainst = ga, Assists = _engine.Assists, IsFinal = _isFinal });
            var title = gf > ga ? "VICTORY!" : gf == ga ? "DRAW" : "DEFEAT";
            var body = Div("col").Kids(
                Text($"{gf} - {ga}", "h-hero", "gold", "center"),
                StatsTable(),
                Text($"+{Conv.Thousands(reward.Coins)} COINS · +{reward.Xp} XP" + (reward.Gems > 0 ? $" · +{reward.Gems} GEMS" : ""), "title", "green", "center"));
            body.style.alignItems = Align.Center;
            _overlay = _isFinal && gf > ga
                ? App.Router.Modal(title, body, Btn("LIFT THE TROPHY", () => App.Router.Show(Route.Champions)))
                : App.Router.Modal(title, body,
                    Btn("PLAY AGAIN", () => App.Router.Show(_isFinal ? Route.Final : Route.Match)),
                    Btn("MAIN MENU", () => App.Router.Show(Route.Home), "btn--ghost"));
        }

        public override void OnFocusLost()
        {
            if (!_paused && !_finished) SetPaused(true);
        }

        protected override void Dispose()
        {
            _overlay?.RemoveFromHierarchy();
            _engine.Event -= OnEvent;
            if (_view != null) UnityEngine.Object.Destroy(_view.gameObject);
            App.World.SetVisible(false);
            App.Sound.StopCrowd();
        }
    }
}
