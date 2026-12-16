using System;
using ConcreteWinter.Core.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Shared UGUI factory for Concrete Winter's cold-steel & frosted-amber survival interface.
    /// Fixes VerticalLayoutGroup childControlHeight and adds clean pixel icon + stat bar helpers.
    /// </summary>
    public static class UiStyleFactory
    {
        public static readonly Color PanelBg = new Color(0.08f, 0.10f, 0.13f, 0.90f);
        public static readonly Color CardBg = new Color(0.12f, 0.15f, 0.20f, 0.95f);
        public static readonly Color CardSelectedBg = new Color(0.18f, 0.24f, 0.30f, 0.98f);
        public static readonly Color KraftPaperBg = new Color(0.84f, 0.77f, 0.63f, 0.98f);
        public static readonly Color BorderSteel = new Color(0.30f, 0.36f, 0.44f, 0.95f);
        public static readonly Color WarmAmber = new Color(0.95f, 0.60f, 0.20f, 1f);
        public static readonly Color ColdCyan = new Color(0.54f, 0.78f, 0.92f, 1f);
        public static readonly Color DangerRed = new Color(0.84f, 0.28f, 0.26f, 1f);
        public static readonly Color SafeGreen = new Color(0.34f, 0.76f, 0.48f, 1f);
        public static readonly Color TextPrimary = new Color(0.92f, 0.94f, 0.97f, 1f);
        public static readonly Color TextMuted = new Color(0.62f, 0.68f, 0.75f, 1f);
        public static readonly Color TextInk = new Color(0.16f, 0.13f, 0.10f, 1f);

        public struct StatBarHandle
        {
            public GameObject Root;
            public Image Fill;
            public Text ValueText;

            public void Set(float ratio01, string labelText, Color? fillColor = null)
            {
                float r = Mathf.Clamp01(ratio01);
                if (Fill != null)
                {
                    var rt = Fill.rectTransform;
                    rt.anchorMax = new Vector2(r, 1f);
                    if (fillColor.HasValue) Fill.color = fillColor.Value;
                }
                if (ValueText != null && labelText != null)
                {
                    ValueText.text = labelText;
                }
            }
        }

        public static string GetZoneDisplayName(ZoneId zone, int floor = 0)
        {
            string baseName = zone switch
            {
                ZoneId.BridgeHub => "高架桥洞",
                ZoneId.CommercialStreet => "商业主街",
                ZoneId.OldResidential => "老旧居民区",
                ZoneId.NorthWasteland => "北郊荒地",
                ZoneId.UnfinishedBuilding => "北方烂尾楼",
                ZoneId.AbandonedPark => "废弃游乐场",
                ZoneId.AbandonedMall => "废弃商场",
                _ => zone.ToString()
            };
            return floor > 0 ? $"{baseName} · {floor + 1}F" : baseName;
        }

        public static GameObject CreatePanel(Transform parent, string name, Color bgColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.GetComponent<Image>();
            img.color = bgColor;
            return go;
        }

        public static GameObject CreateCenteredModal(Transform parent, string name, float width, float height, Color bgColor)
        {
            var backdrop = CreatePanel(parent, name, new Color(0.02f, 0.03f, 0.05f, 0.68f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var card = CreatePanel(backdrop.transform, "Card", bgColor,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-width * 0.5f, -height * 0.5f), new Vector2(width * 0.5f, height * 0.5f));
            var outline = card.AddComponent<Outline>();
            outline.effectColor = BorderSteel;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return backdrop;
        }

        public static Image CreateIconImage(Transform parent, string name, Sprite sprite, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            UiIconRegistry.ApplyToImage(img, sprite, Color.white);
            return img;
        }

        public static StatBarHandle CreateStatBar(Transform parent, string name, Sprite icon, Color initialFillColor, float height = 22f)
        {
            var row = CreatePanel(parent, name, new Color(0.05f, 0.07f, 0.09f, 0.60f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            row.GetComponent<Image>().raycastTarget = false;
            var le = row.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            float textLeft = 6f;
            if (icon != null)
            {
                var ico = CreateIconImage(row.transform, "Icon", icon, new Vector2(height - 4f, height - 4f));
                var irt = ico.rectTransform;
                irt.anchorMin = new Vector2(0f, 0.5f);
                irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(4f, 0f);
                textLeft = height + 4f;
            }

            var track = CreatePanel(row.transform, "Track", new Color(0.14f, 0.17f, 0.22f, 0.95f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(textLeft, -6f), new Vector2(-62f, 6f));
            track.GetComponent<Image>().raycastTarget = false;

            var fillGo = CreatePanel(track.transform, "Fill", initialFillColor,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.raycastTarget = false;

            var valTxt = CreateAnchoredText(row.transform, "--", 12, TextPrimary,
                new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-60f, 0f), new Vector2(-4f, 0f), TextAnchor.MiddleRight);
            valTxt.raycastTarget = false;

            return new StatBarHandle { Root = row, Fill = fillImg, ValueText = valTxt };
        }

        public static Text CreateText(
            Transform parent, string content, int fontSize, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = UiFontProvider.DefaultFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
            txt.fontStyle = style;
            txt.supportRichText = true;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            return txt;
        }

        public static Text CreateAnchoredText(
            Transform parent, string content, int fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var txt = CreateText(parent, content, fontSize, color, align, style);
            var rt = txt.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return txt;
        }

        public static Button CreateButton(
            Transform parent, string label, Color bgColor, Color textColor, int fontSize, Action onClick,
            float preferredHeight = 38f)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.color = bgColor;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = BorderSteel;
            outline.effectDistance = new Vector2(1f, -1f);

            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;

            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.65f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var txt = CreateAnchoredText(go.transform, label, fontSize, textColor,
                Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f), TextAnchor.MiddleCenter);
            txt.raycastTarget = false;
            return btn;
        }

        public static Button CreateIconRowButton(
            Transform parent, Sprite icon, string title, string subLabel, Color bgColor, Color accentColor,
            Action onClick, float preferredHeight = 46f)
        {
            var go = new GameObject("IconRowBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = bgColor;
            go.AddComponent<Outline>().effectColor = BorderSteel;

            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;

            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var ico = CreateIconImage(go.transform, "Icon", icon, new Vector2(preferredHeight - 10f, preferredHeight - 10f));
            var irt = ico.rectTransform;
            irt.anchorMin = new Vector2(0f, 0.5f);
            irt.anchorMax = new Vector2(0f, 0.5f);
            irt.pivot = new Vector2(0f, 0.5f);
            irt.anchoredPosition = new Vector2(8f, 0f);

            float textLeft = preferredHeight + 4f;
            var t1 = CreateAnchoredText(go.transform, title, 14, TextPrimary,
                new Vector2(0f, 0.45f), new Vector2(1f, 1f), new Vector2(textLeft, 0f), new Vector2(-10f, -4f),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            t1.raycastTarget = false;

            var t2 = CreateAnchoredText(go.transform, subLabel, 12, accentColor,
                new Vector2(0f, 0f), new Vector2(1f, 0.48f), new Vector2(textLeft, 4f), new Vector2(-10f, 0f),
                TextAnchor.MiddleLeft);
            t2.raycastTarget = false;

            return btn;
        }

        public static InputField CreateInputField(Transform parent, string placeholderText, string initialText, float height = 38f)
        {
            var go = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.11f, 1f);
            go.AddComponent<Outline>().effectColor = BorderSteel;
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var text = CreateAnchoredText(go.transform, initialText, 16, TextPrimary,
                Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f), TextAnchor.MiddleLeft);
            text.supportRichText = false;

            var ph = CreateAnchoredText(go.transform, placeholderText, 15, TextMuted,
                Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f), TextAnchor.MiddleLeft);

            var input = go.GetComponent<InputField>();
            input.textComponent = text;
            input.placeholder = ph;
            input.text = initialText;
            return input;
        }

        public static Slider CreateSlider(Transform parent, float min, float max, float value, Action<float> onChanged)
        {
            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 22f;
            le.minHeight = 22f;

            CreatePanel(go.transform, "Background", new Color(0.16f, 0.20f, 0.25f, 1f),
                new Vector2(0f, 0.35f), new Vector2(1f, 0.65f), Vector2.zero, Vector2.zero);
            var fillArea = CreatePanel(go.transform, "FillArea", Color.clear,
                new Vector2(0f, 0.35f), new Vector2(1f, 0.65f), new Vector2(4f, 0f), new Vector2(-4f, 0f));
            fillArea.GetComponent<Image>().raycastTarget = false;
            var fill = CreatePanel(fillArea.transform, "Fill", WarmAmber,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.GetComponent<Image>().raycastTarget = false;

            var handleArea = CreatePanel(go.transform, "HandleArea", Color.clear,
                Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, 0f));
            handleArea.GetComponent<Image>().raycastTarget = false;
            var handle = CreatePanel(handleArea.transform, "Handle", TextPrimary,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-5f, -7f), new Vector2(5f, 7f));
            handle.AddComponent<Outline>().effectColor = BorderSteel;

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }

        public static ScrollRect CreateScrollList(Transform parent, out RectTransform contentRt)
        {
            var root = CreatePanel(parent, "ScrollView", new Color(0.06f, 0.08f, 0.10f, 0.78f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root.AddComponent<Outline>().effectColor = BorderSteel;

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.transform.SetParent(root.transform, false);
            var vrt = viewportGo.GetComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = new Vector2(4f, 4f);
            vrt.offsetMax = new Vector2(-4f, -4f);

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewportGo.transform, false);
            contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = root.AddComponent<ScrollRect>();
            sr.viewport = vrt;
            sr.content = contentRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28f;
            return sr;
        }
    }
}
