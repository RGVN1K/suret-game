using Suret.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Suret.Game
{
    /// <summary>Health, time, gold and the two buttons. Built in code, so there is nothing to wire up by hand in the editor.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private const float MessageShows = 2.6f, PlaceShows = 5;

        private static Color32 Ink => new Color32(20, 14, 16, 235);
        private static Color32 Paper => new Color32(244, 230, 200, 255);
        private static Color32 Gold => new Color32(255, 210, 94, 255);
        private static Color32 Red => new Color32(200, 58, 52, 255);
        private static Color32 Blue => new Color32(127, 180, 255, 255);

        private Font _font;
        private Text _health, _time, _purse, _message, _place, _title, _detail;
        private RectTransform _healthBar, _watchBar;
        private Button _skill, _dash, _block;
        private GameObject _panel;
        private CanvasGroup _buttons;
        private float _messageAt = -9;

        /// <summary>A square with a key on it that fills up while the power comes back.</summary>
        private sealed class Button
        {
            public RectTransform Cover;
            public Text Name, Seconds;
            public Image Frame;
        }

        public void Show()
        {
            _font = Resources.Load<Font>("Art/Jersey20");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;

            var topLeft = new Vector2(0, 1);
            Box("Health back", transform, topLeft, new Vector2(20, -20), new Vector2(284, 34), Ink);
            _healthBar = Box("Health", transform, topLeft, new Vector2(24, -24), new Vector2(276, 26), Red).rectTransform;
            _health = Line("Health text", transform, topLeft, new Vector2(24, -22), new Vector2(276, 30), 24, Paper, TextAnchor.MiddleCenter);
            Box("Watch back", transform, topLeft, new Vector2(20, -58), new Vector2(284, 14), Ink);
            _watchBar = Box("Watch", transform, topLeft, new Vector2(23, -61), new Vector2(278, 8), Blue).rectTransform;

            _time = Line("Time", transform, new Vector2(.5f, 1), new Vector2(0, -14), new Vector2(200, 60), 52, Paper, TextAnchor.UpperCenter);
            _place = Line("Place", transform, new Vector2(.5f, 1), new Vector2(0, -68), new Vector2(700, 30), 22, Paper, TextAnchor.UpperCenter);
            _purse = Line("Purse", transform, new Vector2(1, 1), new Vector2(-20, -16), new Vector2(360, 40), 30, Gold, TextAnchor.UpperRight);
            _message = Line("Message", transform, new Vector2(.5f, 1), new Vector2(0, -112), new Vector2(900, 40), 32, Gold, TextAnchor.UpperCenter);

            var corner = new GameObject("Buttons", typeof(RectTransform), typeof(CanvasGroup));
            var area = (RectTransform)corner.transform;
            area.SetParent(transform, false);
            area.anchorMin = area.anchorMax = area.pivot = new Vector2(1, 0);
            area.anchoredPosition = new Vector2(-20, 12);
            area.sizeDelta = new Vector2(240, 104);
            _buttons = corner.GetComponent<CanvasGroup>();
            _block = NewButton(area, "Shield", "", -80);
            _dash = NewButton(area, "Step", "Space", 0);
            _skill = NewButton(area, "Charge", "Q", 80);

            _panel = Box("Panel", transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(620, 240), Ink).gameObject;
            _title = Line("Title", _panel.transform, new Vector2(.5f, 1), new Vector2(0, -30), new Vector2(580, 70), 56, Paper, TextAnchor.UpperCenter);
            _detail = Line("Detail", _panel.transform, new Vector2(.5f, 1), new Vector2(0, -112), new Vector2(580, 110), 28, Paper, TextAnchor.UpperCenter);
            _panel.SetActive(false);
        }

        public void Begin(Fight fight)
        {
            _panel.SetActive(false);
            _place.text = fight.Arena.Def.Name.En + "  ·  " + fight.Arena.Def.Tip.En;
            _message.text = "";
        }

        public void Say(string message, float time)
        {
            _message.text = message;
            _messageAt = time;
        }

        public void ShowPanel(string title, string detail)
        {
            _title.text = title;
            _detail.text = detail;
            _panel.SetActive(true);
        }

        public void HidePanel() => _panel.SetActive(false);

        public void Draw(Fight fight, float time)
        {
            var hero = fight.Hero;
            var most = fight.Now.MaxHp;
            _healthBar.sizeDelta = new Vector2(276 * Mathf.Clamp01((float)(hero.Hp / most)), 26);
            _health.text = Mathf.CeilToInt((float)hero.Hp) + " / " + Mathf.RoundToInt((float)most);
            _watchBar.sizeDelta = new Vector2(278 * (float)hero.Vigil, 8);
            _time.text = Mathf.CeilToInt((float)(fight.Length - fight.Time)).ToString();
            _purse.text = "Gold " + Mathf.FloorToInt((float)fight.Gold) + "    Kills " + fight.Kills;
            Fill(_block, hero.BlockIn, 6);
            Fill(_dash, hero.StepIn, 3.2);
            Fill(_skill, hero.SkillIn, fight.Now.SkillCooldown);

            // The corner is part of the arena. If the hero walks under the buttons, he is what the player needs to see.
            var under = hero.X > Stage.Width - 150 && hero.Y > Stage.Height - 90;
            _buttons.alpha = Mathf.MoveTowards(_buttons.alpha, under ? .25f : 1, Time.deltaTime * 5);

            var place = _place.color;
            place.a = Mathf.Clamp01(PlaceShows - (float)fight.Time);
            _place.color = place;

            var color = _message.color;
            color.a = Mathf.Clamp01((MessageShows - (time - _messageAt)) * 2);
            _message.color = color;
        }

        private static void Fill(Button button, double left, double whole)
        {
            var waiting = left > 0;
            button.Cover.sizeDelta = new Vector2(64, waiting ? 64 * Mathf.Clamp01((float)(left / whole)) : 0);
            button.Seconds.text = waiting ? Mathf.CeilToInt((float)left).ToString() : "";
            button.Name.enabled = !waiting;
            button.Frame.color = waiting ? new Color32(90, 74, 66, 255) : Gold;
        }

        private Button NewButton(Transform parent, string label, string key, float x)
        {
            var bottom = new Vector2(.5f, 0);
            var frame = Box(label, parent, bottom, new Vector2(x, 30), new Vector2(70, 70), Gold);
            var inside = Box("Inside", frame.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(64, 64), new Color32(46, 32, 34, 255));
            var name = Line("Name", inside.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(64, 30), 20, Paper, TextAnchor.MiddleCenter);
            name.text = label;
            var cover = Box("Cover", inside.transform, bottom, Vector2.zero, new Vector2(64, 0), new Color(0, 0, 0, .62f)).rectTransform;
            var seconds = Line("Seconds", inside.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(64, 64), 40, Paper, TextAnchor.MiddleCenter);
            Line("Key", parent, bottom, new Vector2(x, 0), new Vector2(84, 26), 22, Paper, TextAnchor.MiddleCenter).text = key;
            return new Button { Cover = cover, Name = name, Seconds = seconds, Frame = frame };
        }

        /// <param name="corner">The corner of the parent it holds on to, and also its own.</param>
        private static Image Box(string name, Transform parent, Vector2 corner, Vector2 place, Vector2 size, Color color)
        {
            var image = Place<Image>(name, parent, corner, place, size);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text Line(string name, Transform parent, Vector2 corner, Vector2 place, Vector2 size, int fontSize, Color color, TextAnchor align)
        {
            var text = Place<Text>(name, parent, corner, place, size);
            text.font = _font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var edge = text.gameObject.AddComponent<Outline>();   // readable on any ground
            edge.effectColor = new Color(.06f, .04f, .05f, .9f);
            edge.effectDistance = new Vector2(2, -2);
            return text;
        }

        private static T Place<T>(string name, Transform parent, Vector2 corner, Vector2 place, Vector2 size) where T : Graphic
        {
            var holder = new GameObject(name, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            var graphic = holder.AddComponent<T>();
            var rect = graphic.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = place;
            rect.sizeDelta = size;
            return graphic;
        }
    }
}
