using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Lumen
{
    public static class CourierUi
    {
        public const int Width = 1280;
        public const int Height = 720;
        public static Color Night => Rgb(0x101727);
        public static Color Dark => Rgb(0x182338);
        public static Color Panel => Rgb(0x223148);
        public static Color Line => Rgb(0x384e65);
        public static Color Cream => Rgb(0xfff0d7);
        public static Color Soft => Rgb(0xb9cbd0);
        public static Color Mint => Rgb(0xa6f1d8);
        public static Color Gold => Rgb(0xffc777);
        public static Color Alert => Rgb(0xff8a70);
        private static Font font;

        public static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        public static RectTransform Create(Transform parent)
        {
            var camera = Camera.main;
            if (camera != null)
                camera.backgroundColor = Night;
            var canvas = new GameObject("Courier interface", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(parent, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = canvas.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(Width, Height);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = new GameObject("16:9 interface", typeof(RectTransform), typeof(AspectRatioFitter), typeof(RectMask2D));
            root.transform.SetParent(canvas.transform, false);
            root.AddComponent<MenuFocus>();
            var fit = root.GetComponent<AspectRatioFitter>();
            fit.aspectRatio = Width / (float)Height;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            if (EventSystem.current == null)
            {
                var input = new GameObject("New Input System UI");
                input.transform.SetParent(parent, false);
                input.AddComponent<EventSystem>();
                input.AddComponent<InputSystemUIInputModule>();
            }
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return root.GetComponent<RectTransform>();
        }

        public static void FitCamera(Camera camera)
        {
            var desired = Width / (float)Height;
            var aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            if (aspect >= desired)
            {
                var scale = desired / aspect;
                camera.rect = new Rect((1f - scale) * .5f, 0f, scale, 1f);
            }
            else
            {
                var scale = aspect / desired;
                camera.rect = new Rect(0f, (1f - scale) * .5f, 1f, scale);
            }
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        public static Image Box(Transform parent, float x, float y, float w, float h, Color fill, string name = "Panel")
        {
            var item = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            item.color = fill;
            item.raycastTarget = false;
            return item;
        }

        public static RawImage Texture(Transform parent, Texture texture, float x, float y, float w, float h)
        {
            var item = Rect(parent, texture.name, x, y, w, h).gameObject.AddComponent<RawImage>();
            item.texture = texture;
            item.raycastTarget = false;
            return item;
        }

        public static Text Text(Transform parent, string value, float x, float y, float w, float h, int size,
            Color color, bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var txt = Rect(parent, string.IsNullOrEmpty(value) ? "Live text" : value, x, y, w, h).gameObject.AddComponent<Text>();
            txt.font = font;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.fontSize = size;
            txt.alignment = alignment;
            txt.color = color;
            txt.text = value;
            txt.raycastTarget = false;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            return txt;
        }

        public static Button Button(Transform parent, string label, float x, float y, float w, float h,
            bool primary, UnityEngine.Events.UnityAction action)
        {
            var button = Clickable(parent, label, x, y, w, h, primary ? Mint : Panel, action);
            Text(button.transform, label, 0, 0, w, h, 19, primary ? Night : Cream, true, TextAnchor.MiddleCenter);
            return button;
        }

        public static Button Clickable(Transform parent, string name, float x, float y, float w, float h,
            Color baseColor, UnityEngine.Events.UnityAction action)
        {
            var image = Box(parent, x, y, w, h, Color.white, name);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<MenuButton>();
            button.targetGraphic = image;
            button.colors = new ColorBlock
            {
                normalColor = baseColor,
                highlightedColor = Color.Lerp(baseColor, Color.white, .20f),
                selectedColor = Color.Lerp(baseColor, Gold, .16f),
                pressedColor = Color.Lerp(baseColor, Color.black, .21f),
                disabledColor = baseColor * .65f,
                colorMultiplier = 1f,
                fadeDuration = .11f
            };
            button.onClick.AddListener(action);
            var outline = Rect(image.transform, "Selection outline", 0, 0, w, h);
            var color = Gold;
            Box(outline, 0, 0, w, 3, color);
            Box(outline, 0, h - 3, w, 3, color);
            Box(outline, 0, 0, 3, h, color);
            Box(outline, w - 3, 0, 3, h, color);
            button.SetOutline(outline.gameObject);
            return button;
        }

        public static void Wire(Button button, Button up = null, Button down = null, Button left = null, Button right = null)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down,
                selectOnLeft = left,
                selectOnRight = right
            };
        }

        public static void WireColumn(params Button[] buttons)
        {
            for (var i = 0; i < buttons.Length; i++)
                Wire(buttons[i], up: buttons[(i + buttons.Length - 1) % buttons.Length],
                    down: buttons[(i + 1) % buttons.Length]);
        }
    }
}
