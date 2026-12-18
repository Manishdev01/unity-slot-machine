using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>Creates uGUI objects from code with consistent styling.</summary>
    internal static class UiFactory
    {
        public static readonly Color Gold = new Color(1f, 0.84f, 0.3f);
        public static readonly Color Pale = new Color(0.82f, 0.88f, 1f);
        public static readonly Color Cyan = new Color(0.45f, 0.95f, 1f);

        private const int UiLayer = 5;
        private static Font font;

        public static Font Font
        {
            get
            {
                if (font != null) return font;
                // "LegacyRuntime.ttf" is the built-in font since Unity 2022.2; older versions used "Arial.ttf".
                try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { font = null; }
                if (font == null)
                {
                    try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { font = null; }
                }
                return font;
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = UiLayer };
            var rt = (RectTransform)go.transform;
            if (parent != null) rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Positions relative to an anchor point (pivot centred unless given).</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Center(RectTransform rt, float x, float y, float w, float h)
        {
            return Place(rt, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, h));
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>
        /// Places a rect using pixel coordinates of the 816x624 machine artwork (origin top-left, inclusive bounds),
        /// so reels and the lever line up exactly with the art.
        /// </summary>
        public static RectTransform PlaceInArt(RectTransform rt, int x0, int y0, int x1, int y1)
        {
            float w = x1 - x0 + 1, h = y1 - y0 + 1;
            return Place(rt, new Vector2(0f, 1f), new Vector2(x0 + w * 0.5f, -(y0 + h * 0.5f)), new Vector2(w, h));
        }

        public static Image Image(string name, Transform parent, Sprite sprite, bool raycastTarget = false)
        {
            RectTransform rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = raycastTarget;
            return image;
        }

        public static Text Text(string name, Transform parent, string content, int fontSize, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool outline = true)
        {
            RectTransform rt = Rect(name, parent);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = Font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(10, fontSize / 3);
            text.resizeTextMaxSize = fontSize;

            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.85f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return text;
        }

        /// <summary>Button that swaps between the provided normal / highlighted / pressed / disabled sprites.</summary>
        public static Button SpriteButton(string name, Transform parent, string spriteBase, bool hasDisabledSprite = true)
        {
            Image image = Image(name, parent, EditorUtil.Sprite($"Buttons/{spriteBase}_normal"), true);
            image.preserveAspect = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            Sprite normal = image.sprite;
            button.spriteState = new SpriteState
            {
                highlightedSprite = EditorUtil.Sprite($"Buttons/{spriteBase}_highlighted"),
                pressedSprite = EditorUtil.Sprite($"Buttons/{spriteBase}_pressed"),
                selectedSprite = normal,
                disabledSprite = hasDisabledSprite ? EditorUtil.Sprite($"Buttons/{spriteBase}_disabled") : normal
            };
            DisableNavigation(button);
            return button;
        }

        /// <summary>Button using a colour tint (for panels such as the big SPIN box).</summary>
        public static Button TintButton(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = new Color(1f, 1f, 0.82f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.9f);
            button.colors = colors;
            DisableNavigation(button);
            return button;
        }

        public static void DisableNavigation(Selectable selectable)
        {
            selectable.navigation = new Navigation { mode = Navigation.Mode.None };
        }
    }
}
