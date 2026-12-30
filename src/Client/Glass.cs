using System.Linq;
using UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Curling
{
    /// <summary>
    /// The glass of the game's own toasts, the messages it slides in from the right, as the look of everything
    /// curling puts on the screen. Thinner than theirs, as these are there all the time, but darker: behind them is
    /// white ice. Made from the game's toast asset, so it follows whatever the game makes of it.
    /// </summary>
    internal static class Glass
    {
        /// <summary>How much is left of the glass's blur and dots, and how much of our dark is in it.</summary>
        private const float Blur = 0.35f, Darkness = 0.58f;

        private static readonly Color Dark = new Color(0.04f, 0.06f, 0.09f);

        private static readonly ToastTone[] Tones = (ToastTone[])System.Enum.GetValues(typeof(ToastTone));

        private static UIToasts Toasts => Managers.UI ? Managers.UI.GetComponent<UIToasts>() : null;

        public static bool Ready => Toasts && Toasts.toastAsset;

        /// <summary>The glass of a toast, with nothing in it. Add <paramref name="outer"/> to the screen and fill the panel.</summary>
        public static VisualElement Panel(out VisualElement outer, float high, float wide)
        {
            outer = Toasts.toastAsset.Instantiate();
            outer.Q("Toast").style.width = StyleKeyword.Auto;      // all of the game's are equally wide
            var panel = outer.Q("ToastPanel");
            foreach (var part in panel.Children().ToList()) part.style.display = DisplayStyle.None;
            var style = panel.style;
            style.paddingTop = style.paddingBottom = high;
            style.paddingLeft = style.paddingRight = wide;
            style.minWidth = style.minHeight = 0;
            style.width = style.height = StyleKeyword.Auto;
            if (panel is UI.Panel glass) glass.Shadow = false;
            // The game only puts its layers in once the panel has a size, and may take them out again.
            panel.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                foreach (var layer in panel.hierarchy.Children())
                    switch (layer.name)
                    {
                        case "Backdrop":
                            layer.style.backgroundColor = Dark;
                            layer.style.opacity = Darkness;
                            break;
                        case "Blur":
                        case "Dots":
                            layer.style.opacity = Blur;
                            break;
                    }
            });
            return panel;
        }

        /// <summary>A label in the toast's own lettering.</summary>
        public static Label Label(VisualElement panel, string text, int size)
        {
            var label = new Label(text) { enableRichText = true, pickingMode = PickingMode.Ignore };
            foreach (var name in panel.Q<Label>("ContentLabel").GetClasses()) label.AddToClassList(name);
            var style = label.style;
            style.fontSize = size;
            style.paddingTop = style.paddingBottom = style.paddingLeft = style.paddingRight = 0;
            style.marginTop = style.marginBottom = style.marginLeft = style.marginRight = 0;
            style.minHeight = 0;
            style.whiteSpace = WhiteSpace.NoWrap;
            // The game does the same with small letters that have no real background.
            style.textShadow = new TextShadow { blurRadius = 4f, color = new Color(0f, 0f, 0f, 0.8f) };
            return label;
        }

        public static void SetTone(VisualElement panel, ToastTone tone)
        {
            foreach (var other in Tones) panel.EnableInClassList(other.ToString().ToLowerInvariant(), other == tone);
        }
    }
}
