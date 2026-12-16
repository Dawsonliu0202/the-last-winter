using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Kraft-paper field notebook:
    /// Left page = scrollable chronological diary notes;
    /// Right page = 5 collected memory fragments + clean 7-district Grayport transit schematic (no cheats).
    /// </summary>
    public sealed class JournalModalView : MonoBehaviour
    {
        private static readonly (string Id, string Title, string Hint)[] MemoryCatalog =
        {
            ("quest_memory_bear", "旧黑熊饲养证", "废弃游乐场熊笼"),
            ("quest_memory_mask", "褪色马戏票根", "游乐场坍塌棚"),
            ("quest_memory_lawsuit", "赔偿官司裁决", "商业街旧物"),
            ("quest_memory_axe", "消防队退伍勋章", "北方烂尾楼"),
            ("quest_memory_wolf_note", "老狼字条", "与老狼同行后")
        };

        private static readonly (ZoneId Zone, string ShortName, Vector2 MapPos)[] DistrictNodes =
        {
            (ZoneId.AbandonedPark, "废弃游乐场", new Vector2(-115f, 68f)),
            (ZoneId.NorthWasteland, "北郊荒地", new Vector2(0f, 68f)),
            (ZoneId.UnfinishedBuilding, "北方烂尾楼", new Vector2(115f, 68f)),
            (ZoneId.OldResidential, "老旧居民区", new Vector2(-115f, -4f)),
            (ZoneId.BridgeHub, "高架桥洞", new Vector2(0f, -4f)),
            (ZoneId.AbandonedMall, "废弃商场", new Vector2(115f, -4f)),
            (ZoneId.CommercialStreet, "商业主街", new Vector2(0f, -72f))
        };

        private IGameSessionGateway _gateway;
        private Action _onClose;
        private RectTransform _entriesContent;
        private RectTransform _memoriesBox;
        private readonly Dictionary<ZoneId, (Image Bg, Text Label)> _mapPins = new Dictionary<ZoneId, (Image, Text)>();
        private Text _mapStatusText;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action onClose)
        {
            _gateway = gateway;
            _onClose = onClose;

            var modal = UiStyleFactory.CreateCenteredModal(canvasRoot, "JournalModal", 920f, 600f, UiStyleFactory.KraftPaperBg);
            var card = modal.transform.Find("Card");

            UiStyleFactory.CreateAnchoredText(card, "《城市流浪手记》", 24, UiStyleFactory.TextInk,
                new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(28f, -52f), new Vector2(0f, -12f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var closeBtn = UiStyleFactory.CreateButton(card, "合上手记 [J]", new Color(0.28f, 0.22f, 0.16f, 1f),
                UiStyleFactory.TextPrimary, 14, () => _onClose?.Invoke(), 32f);
            var crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.offsetMin = new Vector2(-130f, -48f);
            crt.offsetMax = new Vector2(-24f, -16f);

            // Spine divider
            UiStyleFactory.CreatePanel(card, "BookSpine", new Color(0.45f, 0.36f, 0.26f, 0.5f),
                new Vector2(0.5f, 0.05f), new Vector2(0.5f, 0.89f), new Vector2(-1f, 0f), new Vector2(1f, 0f));

            // Left page: scrollable diary notes
            UiStyleFactory.CreateAnchoredText(card, "随笔与记事", 15, UiStyleFactory.TextInk,
                new Vector2(0f, 1f), new Vector2(0.49f, 1f), new Vector2(28f, -84f), new Vector2(-14f, -58f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var scroll = UiStyleFactory.CreateScrollList(card, out _entriesContent);
            scroll.GetComponent<Image>().color = new Color(0.79f, 0.72f, 0.58f, 0.88f);
            var srt = scroll.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(0.49f, 1f);
            srt.offsetMin = new Vector2(28f, 22f);
            srt.offsetMax = new Vector2(-14f, -88f);

            // Right page top: 5 Memory Fragments
            UiStyleFactory.CreateAnchoredText(card, "失落记忆碎片", 15, UiStyleFactory.TextInk,
                new Vector2(0.51f, 1f), new Vector2(1f, 1f), new Vector2(14f, -84f), new Vector2(-28f, -58f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var memPanel = UiStyleFactory.CreatePanel(card, "MemoryList", new Color(0.79f, 0.72f, 0.58f, 0.85f),
                new Vector2(0.51f, 0.49f), new Vector2(1f, 1f), new Vector2(14f, 6f), new Vector2(-28f, -88f));
            memPanel.AddComponent<Outline>().effectColor = new Color(0.48f, 0.40f, 0.30f, 0.7f);
            var mVlg = memPanel.AddComponent<VerticalLayoutGroup>();
            mVlg.padding = new RectOffset(10, 10, 8, 8);
            mVlg.spacing = 4f;
            mVlg.childControlWidth = true;
            mVlg.childControlHeight = true;
            mVlg.childForceExpandHeight = false;
            _memoriesBox = memPanel.GetComponent<RectTransform>();

            // Right page bottom: Drawn Grayport 7-district schematic
            UiStyleFactory.CreateAnchoredText(card, "灰港城区手绘路线图", 15, UiStyleFactory.TextInk,
                new Vector2(0.51f, 0.48f), new Vector2(1f, 0.48f), new Vector2(14f, -26f), new Vector2(-28f, 0f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var mapCanvas = UiStyleFactory.CreatePanel(card, "MapSchematic", new Color(0.76f, 0.69f, 0.55f, 0.92f),
                new Vector2(0.51f, 0f), new Vector2(1f, 0.43f), new Vector2(14f, 22f), new Vector2(-28f, 0f));
            mapCanvas.AddComponent<Outline>().effectColor = new Color(0.45f, 0.36f, 0.26f, 0.8f);

            // Connecting lines on schematic
            CreateMapEdge(mapCanvas.transform, new Vector2(-115f, 68f), new Vector2(115f, 68f));
            CreateMapEdge(mapCanvas.transform, new Vector2(-115f, -4f), new Vector2(115f, -4f));
            CreateMapEdge(mapCanvas.transform, new Vector2(0f, -72f), new Vector2(0f, 68f));
            CreateMapEdge(mapCanvas.transform, new Vector2(-115f, -4f), new Vector2(-115f, 68f));
            CreateMapEdge(mapCanvas.transform, new Vector2(115f, -4f), new Vector2(115f, 68f));

            _mapPins.Clear();
            foreach (var (zone, shortName, pos) in DistrictNodes)
            {
                var pin = UiStyleFactory.CreatePanel(mapCanvas.transform, $"Pin_{zone}", new Color(0.26f, 0.22f, 0.17f, 0.92f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(pos.x - 46f, pos.y - 16f), new Vector2(pos.x + 46f, pos.y + 16f));
                pin.AddComponent<Outline>().effectColor = new Color(0.14f, 0.11f, 0.08f, 1f);
                var lbl = UiStyleFactory.CreateAnchoredText(pin.transform, shortName, 12, UiStyleFactory.TextPrimary,
                    Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f), TextAnchor.MiddleCenter);
                _mapPins[zone] = (pin.GetComponent<Image>(), lbl);
            }

            _mapStatusText = UiStyleFactory.CreateAnchoredText(mapCanvas.transform, "沿着各街区路口路牌步行通行", 11, UiStyleFactory.TextInk,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(8f, 4f), new Vector2(-8f, 20f), TextAnchor.MiddleCenter);
        }

        private static void CreateMapEdge(Transform parent, Vector2 a, Vector2 b)
        {
            Vector2 mid = (a + b) * 0.5f;
            Vector2 diff = b - a;
            float len = diff.magnitude;
            var line = UiStyleFactory.CreatePanel(parent, "MapLine", new Color(0.38f, 0.31f, 0.23f, 0.7f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(mid.x - len * 0.5f, mid.y - 1.5f), new Vector2(mid.x + len * 0.5f, mid.y + 1.5f));
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            line.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void Refresh()
        {
            var eng = _gateway?.ActiveEngine;
            if (eng == null || _entriesContent == null) return;

            for (int i = _entriesContent.childCount - 1; i >= 0; i--) Destroy(_entriesContent.GetChild(i).gameObject);
            for (int i = eng.Journal.Entries.Count - 1; i >= 0; i--)
            {
                var e = eng.Journal.Entries[i];
                var card = UiStyleFactory.CreatePanel(_entriesContent, $"Entry_{i}", new Color(0.86f, 0.80f, 0.68f, 0.92f),
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                card.AddComponent<Outline>().effectColor = new Color(0.55f, 0.47f, 0.36f, 0.65f);
                var le = card.AddComponent<LayoutElement>();
                le.preferredHeight = 76f;
                le.minHeight = 64f;

                UiStyleFactory.CreateAnchoredText(card.transform, $"<b>{e.Clock} · {e.Title}</b>\n{e.Text}",
                    12, UiStyleFactory.TextInk, Vector2.zero, Vector2.one, new Vector2(10f, 6f), new Vector2(-10f, -6f), TextAnchor.UpperLeft);
            }

            for (int i = _memoriesBox.childCount - 1; i >= 0; i--) Destroy(_memoriesBox.GetChild(i).gameObject);
            foreach (var (id, title, hint) in MemoryCatalog)
            {
                bool got = eng.Survival.CollectedMemoryIds.Contains(id);
                var row = UiStyleFactory.CreatePanel(_memoriesBox, $"Mem_{id}",
                    got ? new Color(0.72f, 0.64f, 0.48f, 0.95f) : new Color(0.76f, 0.70f, 0.57f, 0.65f),
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                row.AddComponent<LayoutElement>().preferredHeight = 36f;

                var ico = UiStyleFactory.CreateIconImage(row.transform, "MemIco",
                    got ? UiIconRegistry.GetItemIcon(id) : UiIconRegistry.GetUiIcon("ui_journal"),
                    new Vector2(24f, 24f));
                ico.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                ico.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                ico.rectTransform.anchoredPosition = new Vector2(16f, 0f);
                ico.color = got ? Color.white : new Color(0.45f, 0.40f, 0.32f, 0.5f);

                string txt = got ? $"<b>{title}</b> — 已找回" : $"？？？  <color=#5C5244>（线索：{hint}）</color>";
                UiStyleFactory.CreateAnchoredText(row.transform, txt, 13, got ? UiStyleFactory.TextInk : new Color(0.36f, 0.31f, 0.25f, 1f),
                    Vector2.zero, Vector2.one, new Vector2(36f, 2f), new Vector2(-8f, -2f), TextAnchor.MiddleLeft);
            }

            ZoneId cur = eng.Survival.CurrentZone;
            foreach (var kv in _mapPins)
            {
                bool here = kv.Key == cur;
                kv.Value.Bg.color = here ? new Color(0.76f, 0.38f, 0.14f, 1f) : new Color(0.28f, 0.24f, 0.19f, 0.90f);
                kv.Value.Label.fontStyle = here ? FontStyle.Bold : FontStyle.Normal;
            }
            if (_mapStatusText != null)
            {
                _mapStatusText.text = $"当前所在：{UiStyleFactory.GetZoneDisplayName(cur, eng.Survival.CurrentFloor)}";
            }
        }
    }
}
