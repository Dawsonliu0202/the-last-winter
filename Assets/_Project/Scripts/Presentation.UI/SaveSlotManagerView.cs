using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    public sealed class SaveSlotManagerView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private RectTransform _listContent;
        private Text _globalInfoText;
        private Action _onClose;
        private string _pendingDeleteSlotId;
        private InputField _renameInput;
        private string _renamingSlotId;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action onClose)
        {
            _gateway = gateway;
            _onClose = onClose;

            var modal = UiStyleFactory.CreateCenteredModal(canvasRoot, "SaveSlotManagerModal", 880f, 610f, UiStyleFactory.PanelBg);
            var card = modal.transform.Find("Card");

            UiStyleFactory.CreateAnchoredText(card, "选择存档", 24, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(24f, -54f), new Vector2(0f, -14f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            _globalInfoText = UiStyleFactory.CreateAnchoredText(card, "", 13, UiStyleFactory.WarmAmber,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -84f), new Vector2(-150f, -56f),
                TextAnchor.MiddleLeft);

            var closeBtn = UiStyleFactory.CreateButton(card, "返回", UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 15, () => _onClose?.Invoke(), 34f);
            var crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.offsetMin = new Vector2(-120f, -54f);
            crt.offsetMax = new Vector2(-20f, -18f);

            var scroll = UiStyleFactory.CreateScrollList(card, out _listContent);
            var srt = scroll.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(20f, 66f);
            srt.offsetMax = new Vector2(-20f, -92f);

            _renameInput = UiStyleFactory.CreateInputField(card, "输入新名称后点击列表中的【确认改名】", "", 36f);
            var rrt = _renameInput.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0f, 0f);
            rrt.anchorMax = new Vector2(1f, 0f);
            rrt.offsetMin = new Vector2(20f, 18f);
            rrt.offsetMax = new Vector2(-20f, 56f);
        }

        public void Refresh()
        {
            if (_gateway == null || _listContent == null) return;
            for (int i = _listContent.childCount - 1; i >= 0; i--) Destroy(_listContent.GetChild(i).gameObject);

            var global = _gateway.LoadGlobalMeta();
            _globalInfoText.text = $"无尽模式：{(global.EndlessModeUnlocked ? "已解锁" : "通关解锁")}  ·  往日遗骸 {global.LegacyCorpseSites.Count} 处";

            var slots = _gateway.ListSlots();
            if (slots.Count == 0)
            {
                var empty = UiStyleFactory.CreateText(_listContent, "尚无档案，请返回标题界面开启新游戏。", 16, UiStyleFactory.TextMuted, TextAnchor.MiddleCenter);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 80f;
                return;
            }

            foreach (var slot in slots)
            {
                BuildSlotCard(slot);
            }
        }

        private void BuildSlotCard(SaveSlotMeta slot)
        {
            Color bg = slot.IsDeadTombstone ? new Color(0.14f, 0.11f, 0.12f, 0.96f) : UiStyleFactory.CardBg;
            var card = UiStyleFactory.CreatePanel(_listContent, $"Slot_{slot.SlotId}", bg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            card.AddComponent<Outline>().effectColor = slot.IsDeadTombstone ? UiStyleFactory.DangerRed : UiStyleFactory.BorderSteel;

            var backups = _gateway.ListBackups(slot.SlotId);
            float cardHeight = backups.Count > 0 ? 118f : 86f;
            var le = card.AddComponent<LayoutElement>();
            le.preferredHeight = cardHeight;
            le.minHeight = cardHeight;

            string diffBadge = slot.Difficulty.Preset switch
            {
                DifficultyPreset.Story => "[宽松]",
                DifficultyPreset.HardcoreIronman => "[极寒·铁人]",
                DifficultyPreset.Custom => "[自定义]",
                _ => "[标准]"
            };
            string modeLabel = slot.GameMode == GameMode.EndlessSandbox ? "无尽冬夜" : "灰港四十五日";
            string tomb = slot.IsDeadTombstone ? $" <color=#E05555>【已殒命：{slot.DeathReason}】</color>" : "";

            UiStyleFactory.CreateAnchoredText(card.transform,
                $"<b>{slot.SlotName}</b>  {diffBadge}  ({modeLabel}){tomb}",
                16, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(0.65f, 1f), new Vector2(14f, -34f), new Vector2(0f, -6f));

            UiStyleFactory.CreateAnchoredText(card.transform,
                $"第 {slot.DayCount} 天  |  所在：{slot.CurrentZoneId}  |  体温 {slot.BodyTemp:F1}℃  |  现金 ¥{slot.CashYuan:F1}",
                13, UiStyleFactory.TextMuted,
                new Vector2(0f, 1f), new Vector2(0.65f, 1f), new Vector2(14f, -60f), new Vector2(0f, -34f));

            // Right side action buttons
            var btnRow = new GameObject("Actions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            btnRow.transform.SetParent(card.transform, false);
            var brt = btnRow.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.58f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.offsetMin = new Vector2(4f, -54f);
            brt.offsetMax = new Vector2(-12f, -12f);
            var hlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            if (!slot.IsDeadTombstone)
            {
                UiStyleFactory.CreateButton(btnRow.transform, "读取", new Color(0.22f, 0.44f, 0.34f, 1f), UiStyleFactory.TextPrimary, 14,
                    () => _gateway.LoadSlot(slot.SlotId), 34f);
            }

            string renameLabel = _renamingSlotId == slot.SlotId ? "确认改名" : "重命名";
            UiStyleFactory.CreateButton(btnRow.transform, renameLabel, UiStyleFactory.PanelBg, UiStyleFactory.TextPrimary, 13, () =>
            {
                if (_renamingSlotId == slot.SlotId && !string.IsNullOrWhiteSpace(_renameInput.text))
                {
                    _gateway.RenameSlot(slot.SlotId, _renameInput.text);
                    _renamingSlotId = null;
                    Refresh();
                }
                else
                {
                    _renamingSlotId = slot.SlotId;
                    _renameInput.text = slot.SlotName;
                    Refresh();
                }
            }, 34f);

            string delLabel = _pendingDeleteSlotId == slot.SlotId ? "确认删除!" : "删除";
            Color delColor = _pendingDeleteSlotId == slot.SlotId ? UiStyleFactory.DangerRed : new Color(0.28f, 0.16f, 0.16f, 1f);
            UiStyleFactory.CreateButton(btnRow.transform, delLabel, delColor, UiStyleFactory.TextPrimary, 13, () =>
            {
                if (_pendingDeleteSlotId == slot.SlotId)
                {
                    _gateway.DeleteSlot(slot.SlotId);
                    _pendingDeleteSlotId = null;
                    Refresh();
                }
                else
                {
                    _pendingDeleteSlotId = slot.SlotId;
                    Refresh();
                }
            }, 34f);

            // Morning backups row
            if (backups.Count > 0 && !slot.IsDeadTombstone)
            {
                var bakRow = new GameObject("Backups", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                bakRow.transform.SetParent(card.transform, false);
                var krt = bakRow.GetComponent<RectTransform>();
                krt.anchorMin = new Vector2(0f, 0f);
                krt.anchorMax = new Vector2(1f, 0f);
                krt.offsetMin = new Vector2(14f, 10f);
                krt.offsetMax = new Vector2(-14f, 44f);
                var khlg = bakRow.GetComponent<HorizontalLayoutGroup>();
                khlg.spacing = 8f;
                khlg.childControlWidth = false;
                khlg.childControlHeight = true;

                var lbl = UiStyleFactory.CreateText(bakRow.transform, "晨间备份：", 12, UiStyleFactory.ColdCyan);
                lbl.gameObject.AddComponent<LayoutElement>().preferredWidth = 72f;

                foreach (var bak in backups)
                {
                    var b = UiStyleFactory.CreateButton(bakRow.transform, $"回档 Day {bak.DayCount}",
                        new Color(0.18f, 0.24f, 0.30f, 1f), UiStyleFactory.ColdCyan, 12,
                        () => _gateway.LoadSlot(slot.SlotId, bak.FileName), 28f);
                    b.gameObject.GetComponent<LayoutElement>().preferredWidth = 110f;
                }
            }
        }
    }
}
