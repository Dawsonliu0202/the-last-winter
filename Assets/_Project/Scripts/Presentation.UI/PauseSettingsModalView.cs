using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    public sealed class PauseSettingsModalView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private Action _onClose;
        private Text _saveStatusText;
        private Text _maskToggleLabel;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action onClose)
        {
            _gateway = gateway;
            _onClose = onClose;

            var modal = UiStyleFactory.CreateCenteredModal(canvasRoot, "PauseSettingsModal", 520f, 470f, UiStyleFactory.PanelBg);
            var card = modal.transform.Find("Card");

            UiStyleFactory.CreateAnchoredText(card, "暂停与系统设置", 24, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -56f), new Vector2(-24f, -14f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var box = new GameObject("SettingsStack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            box.transform.SetParent(card, false);
            var rt = box.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(24f, 20f);
            rt.offsetMax = new Vector2(-24f, -66f);
            var vlg = box.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var volLbl = UiStyleFactory.CreateText(box.transform, "环境与音效音量", 14, UiStyleFactory.TextPrimary);
            volLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
            UiStyleFactory.CreateSlider(box.transform, 0f, 1f, _gateway.MasterVolume, v => _gateway.MasterVolume = v);

            var maskBtn = UiStyleFactory.CreateButton(box.transform, "小丑面具眼眶暗角：开", UiStyleFactory.CardBg, UiStyleFactory.WarmAmber, 14, () =>
            {
                _gateway.MaskVignetteEnabled = !_gateway.MaskVignetteEnabled;
                Refresh();
            }, 36f);
            _maskToggleLabel = maskBtn.GetComponentInChildren<Text>();

            UiStyleFactory.CreateButton(box.transform, "切换 全屏 / 窗口化显示", UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 14, () =>
            {
                Screen.fullScreen = !Screen.fullScreen;
            }, 36f);

            UiStyleFactory.CreateButton(box.transform, "保存当前进度", new Color(0.22f, 0.42f, 0.32f, 1f), UiStyleFactory.TextPrimary, 15, () =>
            {
                bool ok = _gateway.SaveCurrentSlot(true);
                _saveStatusText.text = ok ? "进度已保存。" : "当前难度仅允许在庇护所内或退出时保存。";
            }, 40f);

            _saveStatusText = UiStyleFactory.CreateText(box.transform, "", 13, UiStyleFactory.ColdCyan);
            _saveStatusText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            UiStyleFactory.CreateButton(box.transform, "继续求生", new Color(0.24f, 0.34f, 0.44f, 1f), UiStyleFactory.TextPrimary, 15, () => _onClose?.Invoke(), 40f);
            UiStyleFactory.CreateButton(box.transform, "保存并返回标题页", UiStyleFactory.CardBg, UiStyleFactory.TextMuted, 14, () =>
            {
                _gateway.SaveCurrentSlot(false);
                _onClose?.Invoke();
                _gateway.ReturnToTitle();
            }, 36f);
        }

        public void Refresh()
        {
            if (_gateway == null) return;
            if (_maskToggleLabel != null)
            {
                _maskToggleLabel.text = _gateway.MaskVignetteEnabled
                    ? "小丑面具眼眶暗角：开启（照顾晕眩可关闭）"
                    : "小丑面具眼眶暗角：已关闭";
            }
            if (_saveStatusText != null) _saveStatusText.text = string.Empty;
        }
    }
}
