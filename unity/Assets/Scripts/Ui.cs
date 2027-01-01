using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Suret.Game
{
    /// <summary>
    /// The few pieces every screen is built from: boxes, lines of text, pictures and buttons.
    /// Places are counted from the top left corner of the parent on a page of 1280 x 720, like the web version does.
    /// </summary>
    public sealed class Ui
    {
        public const float Width = 1280, Height = 720;

        public static Color32 Ink => new Color32(14, 11, 18, 255);
        public static Color32 Panel => new Color32(33, 28, 41, 255);
        public static Color32 Edge => new Color32(110, 98, 92, 255);
        public static Color32 Paper => new Color32(244, 232, 208, 255);
        public static Color32 Dim => new Color32(172, 160, 152, 255);
        public static Color32 Gold => new Color32(255, 210, 94, 255);
        public static Color32 Fire => new Color32(255, 148, 50, 255);
        public static Color32 Soul => new Color32(190, 150, 255, 255);
        public static Color32 Good => new Color32(143, 216, 122, 255);
        public static Color32 Bad => new Color32(255, 120, 100, 255);

        public static Color32 Rarity(int rarity) =>
            rarity == 0 ? new Color32(168, 158, 146, 255) : rarity == 1 ? new Color32(92, 156, 255, 255) : rarity == 2 ? new Color32(190, 112, 255, 255) : new Color32(255, 170, 50, 255);

        private readonly Font _title, _body, _bold;

        public Ui()
        {
            _title = Resources.Load<Font>("Art/Jersey20");
            _body = Resources.Load<Font>("Art/Atkinson");
            _bold = Resources.Load<Font>("Art/AtkinsonBold");
        }

        /// <summary>A page that keeps its shape on every screen.</summary>
        public static RectTransform NewPage(string name, int order)
        {
            var holder = new GameObject(name);
            var canvas = holder.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = holder.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            holder.AddComponent<GraphicRaycaster>();
            var page = new GameObject("Page", typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(holder.transform, false);
            page.sizeDelta = new Vector2(Width, Height);
            return page;
        }

        /// <summary>Fills the whole screen behind a page, also where the page does not reach.</summary>
        public Image Backdrop(Transform page, Color color)
        {
            var image = Box(page, 0, 0, Width, Height, color);
            image.rectTransform.sizeDelta = new Vector2(Width * 3, Height * 3);
            image.rectTransform.anchoredPosition = new Vector2(-Width, Height);
            image.raycastTarget = true;
            return image;
        }

        public Image Box(Transform parent, float x, float y, float width, float height, Color color)
        {
            var image = Place<Image>("Box", parent, x, y, width, height);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A box with a line around it. Returns the inside.</summary>
        public Image Framed(Transform parent, float x, float y, float width, float height, Color edge, Color inside, float thick = 2)
        {
            var frame = Box(parent, x, y, width, height, edge);
            return Box(frame.transform, thick, thick, width - thick * 2, height - thick * 2, inside);
        }

        public RawImage Picture(Transform parent, float x, float y, float width, float height, string file)
        {
            var image = Place<RawImage>("Picture", parent, x, y, width, height);
            image.texture = Resources.Load<Texture2D>("Art/" + file);
            image.raycastTarget = false;
            return image;
        }

        public Text Title(Transform parent, float x, float y, float width, float height, int size, Color color, string text = "", TextAnchor align = TextAnchor.UpperLeft) =>
            Write(_title, parent, x, y, width, height, size, color, text, align);

        public Text Body(Transform parent, float x, float y, float width, float height, int size, Color color, string text = "", TextAnchor align = TextAnchor.UpperLeft) =>
            Write(_body, parent, x, y, width, height, size, color, text, align);

        public Text Bold(Transform parent, float x, float y, float width, float height, int size, Color color, string text = "", TextAnchor align = TextAnchor.UpperLeft) =>
            Write(_bold, parent, x, y, width, height, size, color, text, align);

        /// <summary>What a press may be heard with.</summary>
        public Speakers Sounds { get; set; }

        /// <summary>A button. Null for the action: it shows, but cannot be pressed now.</summary>
        public Button Button(Transform parent, float x, float y, float width, float height, string label, Action press, bool main = false, int size = 17)
        {
            var can = press != null;
            var inside = Framed(parent, x, y, width, height, can ? main ? Paper : Edge : new Color32(60, 54, 58, 255), main && can ? Fire : Panel);
            var text = Bold(inside.transform, 8, 0, width - 20, height - 4, size, main && can ? Ink : can ? Paper : new Color32(110, 102, 104, 255), label, TextAnchor.MiddleCenter);
            text.lineSpacing = .95f;
            return Pressable(inside, press);
        }

        /// <summary>Makes any box a button that lights up under the mouse.</summary>
        public static Button Pressable(Image box, Action press)
        {
            box.raycastTarget = true;
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            button.interactable = press != null;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.35f, 1.3f, 1.25f, 1);
            colors.pressedColor = new Color(.8f, .8f, .8f, 1);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (press != null) button.onClick.AddListener(() => press());
            return button;
        }

        public static void WhenPointed(GameObject at, Action enter)
        {
            var trigger = at.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            entry.callback.AddListener(_ => enter());
            trigger.triggers.Add(entry);
        }

        public static void Clear(Transform page)
        {
            for (var i = page.childCount - 1; i >= 0; i--)
            {
                var child = page.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        private static Text Write(Font font, Transform parent, float x, float y, float width, float height, int size, Color color, string text, TextAnchor align)
        {
            var line = Place<Text>("Text", parent, x, y, width, height);
            line.font = font;
            line.fontSize = size;
            line.color = color;
            line.text = text;
            line.alignment = align;
            line.raycastTarget = false;
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            line.verticalOverflow = VerticalWrapMode.Overflow;
            line.supportRichText = true;
            return line;
        }

        private static T Place<T>(string name, Transform parent, float x, float y, float width, float height) where T : Graphic
        {
            var holder = new GameObject(name, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            var graphic = holder.AddComponent<T>();
            var rect = graphic.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return graphic;
        }
    }
}
