using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    public sealed class StoryEventModalView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private Action _onResolved;
        private Text _titleText;
        private Text _bodyText;
        private RectTransform _optionsBox;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action onResolved)
        {
            _gateway = gateway;
            _onResolved = onResolved;

            var modal = UiStyleFactory.CreateCenteredModal(canvasRoot, "StoryEventModal", 680f, 410f, UiStyleFactory.PanelBg);
            var card = modal.transform.Find("Card");

            _titleText = UiStyleFactory.CreateAnchoredText(card, "", 22, UiStyleFactory.WarmAmber,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -64f), new Vector2(-26f, -18f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            _bodyText = UiStyleFactory.CreateAnchoredText(card, "", 15, UiStyleFactory.TextPrimary,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(26f, 150f), new Vector2(-26f, -72f),
                TextAnchor.UpperLeft);

            var box = new GameObject("Options", typeof(RectTransform), typeof(VerticalLayoutGroup));
            box.transform.SetParent(card, false);
            _optionsBox = box.GetComponent<RectTransform>();
            _optionsBox.anchorMin = new Vector2(0f, 0f);
            _optionsBox.anchorMax = new Vector2(1f, 0f);
            _optionsBox.offsetMin = new Vector2(26f, 20f);
            _optionsBox.offsetMax = new Vector2(-26f, 140f);
            var vlg = box.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;
        }

        public void ShowPrompt(StoryEventPrompt prompt)
        {
            if (prompt == null || _titleText == null) return;
            _titleText.text = prompt.Title;
            _bodyText.text = prompt.Body;

            for (int i = _optionsBox.childCount - 1; i >= 0; i--) Destroy(_optionsBox.GetChild(i).gameObject);

            foreach (var opt in prompt.Options)
            {
                string eid = prompt.EventId;
                string oid = opt.OptionId;
                string label = string.IsNullOrEmpty(opt.Hint) ? opt.Label : $"{opt.Label}  ({opt.Hint})";
                UiStyleFactory.CreateButton(_optionsBox, label, UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 14, () =>
                {
                    _gateway?.ActiveEngine?.Commands.Dispatch(new ResolveStoryChoiceCommand(eid, oid));
                    _onResolved?.Invoke();
                }, 42f);
            }
        }
    }
}
