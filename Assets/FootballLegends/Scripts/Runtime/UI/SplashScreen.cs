using UnityEngine;
using UnityEngine.UIElements;
using static FootballLegends.UI.Ui;

namespace FootballLegends.UI
{
    /// <summary>
    /// Ishga tushish ekrani: koddan chizilgan logotip, aylanuvchi to'p va yuklanish chizig'i.
    /// 3D dunyo shu paytda fonda tayyorlanadi.
    /// </summary>
    public sealed class SplashScreen : GameScreen
    {
        private const float Duration = 1.8f;
        private float _time;
        private Icon _ball;
        private VisualElement _fill;

        protected override void Build()
        {
            Root.AddToClassList("splash");
            Root.Gradient("#0E2147", "#03070F", 90);
            _ball = new Icon(IconKind.Ball, 120, Color.white);
            _fill = Div("bar__fill", "bar__fill--gold");
            _fill.style.width = Length.Percent(0);
            var bar = Div("bar", "splash__bar").Kids(_fill);

            Root.Kids(
                Gfx.GlowLayer("#2F80ED", 0.45f).Classes("splash__glow"),
                Div("col", "splash__center").Kids(
                    _ball.Classes("gap-b"),
                    Div("row").Kids(new Icon(IconKind.Crown, 40, Hex.Color("#F5C518")).Classes("gap-r"), Text("FOOTBALL", "splash__title")),
                    Text("LEGENDS", "splash__title", "gold"),
                    Text("BUILD YOUR LEGACY", "label").Classes("gap-b"),
                    bar));
        }

        public override void Tick(float dt)
        {
            // Yuklanish paytidagi uzun birinchi kadrlar splash'ni "yutib" yubormasin.
            _time += Mathf.Min(dt, 1f / 20f);
            var t = Mathf.Clamp01(_time / Duration);
            // Yumshoq "ease-out" bilan to'ladi.
            _fill.style.width = Length.Percent((1 - Mathf.Pow(1 - t, 3)) * 100);
            _ball.style.rotate = new Rotate(_time * 240);
            _ball.style.translate = new Translate(0, -Mathf.Abs(Mathf.Sin(_time * 5)) * 18);
            if (_time >= Duration) App.Router.Show(Route.Home);
        }
    }
}
