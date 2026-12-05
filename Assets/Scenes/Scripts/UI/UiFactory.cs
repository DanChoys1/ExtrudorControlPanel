using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AuthUI
{
    /// <summary>
    /// Небольшой набор хелперов для создания UI учётных записей в рантайме.
    /// Все элементы строятся в коде, чтобы окна авторизации/администратора
    /// не зависели от ручной разметки сцены.
    /// </summary>
    public static class UiFactory
    {
        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            return rt;
        }

        public static RectTransform CreatePanel(string name, Transform parent, Color color, bool raycastTarget = true)
        {
            RectTransform rt = CreateRect(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            rt.anchoredPosition = Vector2.zero;
        }

        public static void TopLeft(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
        }

        public static void Centered(RectTransform rt, float width, float height)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(width, height);
        }

        public static TextMeshProUGUI CreateText(
            Transform parent,
            string name,
            string value,
            TMP_FontAsset font,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            RectTransform rt = CreateRect(name, parent);
            TextMeshProUGUI text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                text.font = font;
            }

            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.richText = false;
            return text;
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            TMP_FontAsset font,
            Color background,
            Color textColor,
            float fontSize,
            UnityAction onClick = null)
        {
            RectTransform rt = CreateRect(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = background;

            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            TextMeshProUGUI text = CreateText(rt, "Text", label, font, fontSize, textColor, TextAlignmentOptions.Center);
            Stretch((RectTransform)text.transform, 6f, 4f, 6f, 4f);

            return button;
        }

        public static TMP_InputField CreateInput(
            Transform parent,
            string name,
            string placeholderText,
            TMP_FontAsset font,
            bool password = false)
        {
            RectTransform root = CreateRect(name, parent);
            Image background = root.gameObject.AddComponent<Image>();
            background.color = Color.white;

            TMP_InputField input = root.gameObject.AddComponent<TMP_InputField>();

            RectTransform textArea = CreateRect("Text Area", root);
            Stretch(textArea, 12f, 6f, 12f, 6f);
            textArea.gameObject.AddComponent<RectMask2D>();

            RectTransform textRect = CreateRect("Text", textArea);
            Stretch(textRect);
            TextMeshProUGUI text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                text.font = font;
            }
            text.fontSize = 24f;
            text.color = new Color(0.13f, 0.13f, 0.13f, 1f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            text.enableWordWrapping = false;

            RectTransform placeholderRect = CreateRect("Placeholder", textArea);
            Stretch(placeholderRect);
            TextMeshProUGUI placeholder = placeholderRect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                placeholder.font = font;
            }
            placeholder.text = placeholderText;
            placeholder.fontSize = 22f;
            placeholder.fontStyle = FontStyles.Italic;
            placeholder.color = new Color(0.45f, 0.45f, 0.45f, 1f);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.raycastTarget = false;
            placeholder.enableWordWrapping = false;

            input.textViewport = textArea;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.pointSize = 24f;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = password
                ? TMP_InputField.ContentType.Password
                : TMP_InputField.ContentType.Standard;
            input.caretBlinkRate = 0.85f;
            input.caretWidth = 2;
            input.selectionColor = new Color(0.55f, 0.72f, 1f, 0.7f);
            input.ForceLabelUpdate();

            return input;
        }

        public static ScrollRect CreateScrollView(Transform parent, string name, out RectTransform content)
        {
            RectTransform root = CreateRect(name, parent);
            Stretch(root);
            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();

            RectTransform viewport = CreateRect("Viewport", root);
            Stretch(viewport);
            Image viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            content = CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;

            return scroll;
        }
    }
}
