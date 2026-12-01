using System;
using FootballLegends.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace FootballLegends.UI
{
    /// <summary>
    /// UI Toolkit uchun kichik DSL: ekranlar Figma qatlamlariga o'xshab
    /// ichma-ich bloklar sifatida yoziladi, uslublar <c>Theme.uss</c>da.
    /// </summary>
    public static class Ui
    {
        public static VisualElement Div(params string[] classes)
        {
            var e = new VisualElement();
            foreach (var c in classes) if (!string.IsNullOrEmpty(c)) e.AddToClassList(c);
            return e;
        }

        public static Label Text(string text, params string[] classes)
        {
            var e = new Label(text);
            foreach (var c in classes) if (!string.IsNullOrEmpty(c)) e.AddToClassList(c);
            return e;
        }

        public static Button Btn(string text, Action onClick, params string[] classes)
        {
            var b = new Button(() =>
            {
                App.Instance?.Sound.Click();
                onClick?.Invoke();
            }) { text = text };
            b.AddToClassList("btn");
            foreach (var c in classes) if (!string.IsNullOrEmpty(c)) b.AddToClassList(c);
            return b;
        }

        public static T Kids<T>(this T parent, params VisualElement[] children) where T : VisualElement
        {
            foreach (var child in children)
            {
                if (child != null) parent.Add(child);
            }
            return parent;
        }

        public static T Classes<T>(this T e, params string[] classes) where T : VisualElement
        {
            foreach (var c in classes) if (!string.IsNullOrEmpty(c)) e.AddToClassList(c);
            return e;
        }

        public static T Grow<T>(this T e, float grow = 1) where T : VisualElement
        {
            e.style.flexGrow = grow;
            e.style.flexShrink = 1;
            e.style.flexBasis = 0;
            return e;
        }

        public static T Width<T>(this T e, float px) where T : VisualElement
        {
            e.style.width = px;
            e.style.flexShrink = 0;
            return e;
        }

        public static T Height<T>(this T e, float px) where T : VisualElement
        {
            e.style.height = px;
            return e;
        }

        public static T OnClick<T>(this T e, Action action) where T : VisualElement
        {
            e.RegisterCallback<ClickEvent>(_ =>
            {
                App.Instance?.Sound.Click();
                action();
            });
            return e;
        }

        public static VisualElement Bar(double ratio, string fill = null)
        {
            var bar = Div("bar");
            var f = Div("bar__fill");
            if (fill != null) f.AddToClassList(fill);
            f.style.width = Length.Percent((float)Math.Max(0, Math.Min(1, ratio)) * 100);
            return bar.Kids(f);
        }

        public static VisualElement Coins(long value) =>
            Div("row").Kids(new Icon(IconKind.Coin, 20, Hex.Color("#F5C518")).Classes("gap-r-s"), Text(Conv.Thousands(value), "title"));

        public static VisualElement Gems(long value) =>
            Div("row").Kids(new Icon(IconKind.Gem, 20, Hex.Color("#4FA3FF")).Classes("gap-r-s"), Text(Conv.Thousands(value), "title"));

        /// <summary>Ikonli tugma (matnsiz).</summary>
        public static Button IconBtn(IconKind kind, Action onClick, params string[] classes)
        {
            var b = Btn("", onClick, classes);
            b.AddToClassList("btn--icon");
            b.Add(new Icon(kind, 26));
            return b;
        }

        /// <summary>Rangli doira ichidagi ikon (menyu, kartalar).</summary>
        public static VisualElement IconBadge(IconKind kind, string color, float size = 44)
        {
            var badge = Div("icon-badge").Width(size).Height(size);
            badge.style.backgroundImage = new StyleBackground(Gfx.Linear(Hex.Color(color, 0.95f), Hex.Color(color, 0.45f), 45));
            return badge.Kids(new Icon(kind, size * 0.55f, Color.white));
        }

        public static VisualElement Avatar(string initials, string color, string cls = "player-card__avatar")
        {
            var a = Text(initials, cls);
            a.style.backgroundColor = Hex.Color(color, 0.85f);
            return a;
        }

        public static VisualElement Crest(Club club)
        {
            var c = Div("crest");
            c.style.backgroundColor = Hex.Color(club.Secondary);
            c.style.borderTopColor = c.style.borderBottomColor = c.style.borderLeftColor = c.style.borderRightColor = Hex.Color(club.Primary);
            return c;
        }

        /// <summary>O'yinchi pozitsiyasiga qarab avatar rangi.</summary>
        public static string RoleColor(string position)
        {
            switch (position)
            {
                case "GK": return "#B8860B";
                case "LB": case "CB": case "RB": return "#2F5FB3";
                case "LM": case "CM": case "RM": return "#1F7A55";
                default: return "#A0283C";
            }
        }

        public static VisualElement PlayerCard(Player p, Action onClick = null, bool selected = false, VisualElement footer = null, bool stats = true)
        {
            var card = Div("player-card");
            if (selected) card.AddToClassList("player-card--selected");
            card.Kids(
                Text(p.rating.ToString(), "player-card__rating"),
                Avatar(p.Initials, RoleColor(p.position)),
                Text(p.name.ToUpperInvariant(), "title", "ellipsis", "center").Classes("gap-b-s"),
                Text($"{p.position} · #{p.number}", "small"));
            if (stats)
            {
                card.Add(Div("row").Kids(
                    Text($"PAC {p.pace}", "small").Classes("gap-r-s"),
                    Text($"SHO {p.shooting}", "small")));
                card.Add(Div("row").Kids(
                    Text($"PAS {p.passing}", "small").Classes("gap-r-s"),
                    Text($"DEF {p.defending}", "small")));
            }
            if (footer != null)
            {
                footer.style.marginTop = 10;
                card.Add(footer);
            }
            if (onClick != null) card.OnClick(onClick);
            return card;
        }

        public static Color Alpha(this Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
