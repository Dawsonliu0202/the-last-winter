using System;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Atmospheric Title Screen over live rotating 3D fire-barrel background.
    /// Zero RPG spec dumps; five crisp, properly proportioned buttons.
    /// </summary>
    public sealed class TitleScreenView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private Button _continueBtn;
        private Text _continueLabel;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action openSaves, Action openNewGame, Action openSettings)
        {
            _gateway = gateway;

            var panel = UiStyleFactory.CreatePanel(canvasRoot, "TitleScreenPanel", new Color(0.05f, 0.07f, 0.10f, 0.80f),
                new Vector2(0.04f, 0.08f), new Vector2(0.32f, 0.92f), Vector2.zero, Vector2.zero);
            panel.AddComponent<Outline>().effectColor = UiStyleFactory.BorderSteel;

            // Hero portrait + Title header
            var header = UiStyleFactory.CreatePanel(panel.transform, "Header", Color.clear,
                new Vector2(0f, 0.56f), new Vector2(1f, 0.96f), new Vector2(26f, 0f), new Vector2(-26f, 0f));
            header.GetComponent<Image>().raycastTarget = false;

            var portraitFrame = UiStyleFactory.CreatePanel(header.transform, "PortraitFrame", new Color(0.10f, 0.13f, 0.18f, 0.90f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -92f), new Vector2(88f, -4f));
            portraitFrame.AddComponent<Outline>().effectColor = UiStyleFactory.WarmAmber;
            var portrait = UiStyleFactory.CreateIconImage(portraitFrame.transform, "HeroPortrait", UiIconRegistry.GetPortrait(), new Vector2(80f, 80f));
            portrait.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            portrait.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            UiStyleFactory.CreateAnchoredText(header.transform, "水泥寒冬", 40, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(104f, -54f), new Vector2(0f, -4f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            UiStyleFactory.CreateAnchoredText(header.transform, "CONCRETE WINTER · 灰港四十五日", 13, UiStyleFactory.WarmAmber,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(104f, -84f), new Vector2(0f, -54f),
                TextAnchor.MiddleLeft);

            UiStyleFactory.CreateAnchoredText(header.transform, "「风雪落下之前，先点着火。」", 15, UiStyleFactory.TextMuted,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 12f), new Vector2(0f, -110f),
                TextAnchor.UpperLeft, FontStyle.Italic);

            // Button column with generous anchored space & VerticalLayoutGroup
            var btnGroup = new GameObject("MenuButtons", typeof(RectTransform), typeof(VerticalLayoutGroup));
            btnGroup.transform.SetParent(panel.transform, false);
            var bRt = btnGroup.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.06f);
            bRt.anchorMax = new Vector2(1f, 0.54f);
            bRt.offsetMin = new Vector2(26f, 0f);
            bRt.offsetMax = new Vector2(-26f, 0f);

            var vlg = btnGroup.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _continueBtn = UiStyleFactory.CreateButton(btnGroup.transform, "继续生存",
                new Color(0.20f, 0.34f, 0.44f, 1f), UiStyleFactory.TextPrimary, 17,
                () => _gateway.ContinueMostRecentSlot(), 46f);
            _continueLabel = _continueBtn.GetComponentInChildren<Text>();

            UiStyleFactory.CreateButton(btnGroup.transform, "开启新游戏",
                new Color(0.68f, 0.37f, 0.13f, 1f), UiStyleFactory.TextPrimary, 17,
                () => openNewGame?.Invoke(), 46f);

            UiStyleFactory.CreateButton(btnGroup.transform, "选择存档",
                UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 16,
                () => openSaves?.Invoke(), 42f);

            UiStyleFactory.CreateButton(btnGroup.transform, "设置",
                UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 16,
                () => openSettings?.Invoke(), 42f);

            UiStyleFactory.CreateButton(btnGroup.transform, "离开灰港",
                new Color(0.24f, 0.12f, 0.12f, 0.95f), UiStyleFactory.TextMuted, 15,
                () => _gateway.QuitGame(), 38f);
        }

        public void Refresh()
        {
            if (_gateway == null) return;
            var slots = _gateway.ListSlots();
            bool hasResumable = false;
            string slotTag = string.Empty;
            foreach (var s in slots)
            {
                if (!s.IsDeadTombstone)
                {
                    hasResumable = true;
                    slotTag = $"{s.SlotName} · 第{s.DayCount}天";
                    break;
                }
            }

            if (_continueBtn != null) _continueBtn.interactable = hasResumable;
            if (_continueLabel != null)
            {
                _continueLabel.text = hasResumable ? $"继续生存  ({slotTag})" : "继续生存";
            }
        }
    }
}
