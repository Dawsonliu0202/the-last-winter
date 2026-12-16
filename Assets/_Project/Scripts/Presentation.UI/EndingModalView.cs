using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    public sealed class EndingModalView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private Text _titleText;
        private Text _bodyText;
        private Button _rewindBtn;
        private Button _endlessBtn;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway)
        {
            _gateway = gateway;

            var modal = UiStyleFactory.CreateCenteredModal(canvasRoot, "EndingModal", 740f, 480f, UiStyleFactory.PanelBg);
            var card = modal.transform.Find("Card");

            _titleText = UiStyleFactory.CreateAnchoredText(card, "", 28, UiStyleFactory.WarmAmber,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(30f, -72f), new Vector2(-30f, -20f),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            _bodyText = UiStyleFactory.CreateAnchoredText(card, "", 16, UiStyleFactory.TextPrimary,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(34f, 110f), new Vector2(-34f, -86f),
                TextAnchor.UpperLeft);

            var btnRow = new GameObject("EndingButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            btnRow.transform.SetParent(card, false);
            var brt = btnRow.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.offsetMin = new Vector2(30f, 22f);
            brt.offsetMax = new Vector2(-30f, 70f);
            var hlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            _rewindBtn = UiStyleFactory.CreateButton(btnRow.transform, "回退至清晨自动档", new Color(0.24f, 0.42f, 0.34f, 1f),
                UiStyleFactory.TextPrimary, 15, () => _gateway.RewindToMorningIfAllowed(), 42f);

            _endlessBtn = UiStyleFactory.CreateButton(btnRow.transform, "继续无尽冬夜 (D46+)", new Color(0.55f, 0.31f, 0.14f, 1f),
                UiStyleFactory.TextPrimary, 15, () => _gateway.EnterEndlessFromEnding(), 42f);

            UiStyleFactory.CreateButton(btnRow.transform, "返回标题页", UiStyleFactory.CardBg,
                UiStyleFactory.TextPrimary, 15, () => _gateway.ReturnToTitle(), 42f);
        }

        public void ShowEnding(EndingReachedEvent evt)
        {
            if (_titleText == null) return;
            _titleText.text = evt.Title;

            var eng = _gateway?.ActiveEngine;
            string stats = eng != null
                ? $"\n\n生存天数：{evt.DaysSurvived} 天  |  人性底线：{eng.Survival.Humanity:F0}  |  记忆碎片：{eng.Survival.CollectedMemoryIds.Count}/5  |  现金：¥{eng.Survival.CashYuan:F1}"
                : string.Empty;
            _bodyText.text = evt.Epilogue + stats;

            bool canRewind = evt.Ending == EndingType.NamelessNight
                             && _gateway?.ActiveSlot?.Difficulty.AllowDeathRewindToMorning == true;
            bool canEndless = evt.Ending == EndingType.ConcreteGhost || evt.Ending == EndingType.WalkTheRoadAgain;

            _rewindBtn.gameObject.SetActive(canRewind);
            _endlessBtn.gameObject.SetActive(canEndless);
        }
    }
}
