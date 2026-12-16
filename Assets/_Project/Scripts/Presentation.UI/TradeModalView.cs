using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Shop & Scrap Trade modal with item pixel icons on both shop stock and scrap selling rows.
    /// </summary>
    public sealed class TradeModalView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private Action _onClose;
        private string _shopId = "hub_laozhou";

        private Text _shopHeaderText;
        private RectTransform _buyContent;
        private RectTransform _sellContent;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action onClose)
        {
            _gateway = gateway;
            _onClose = onClose;

            var modal = UiStyleFactory.CreateCenteredModal(canvasRoot, "TradeModal", 900f, 590f, UiStyleFactory.PanelBg);
            var card = modal.transform.Find("Card");

            UiStyleFactory.CreateAnchoredText(card, "交易与废品回收", 22, UiStyleFactory.WarmAmber,
                new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(22f, -48f), new Vector2(0f, -12f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var closeBtn = UiStyleFactory.CreateButton(card, "离开", UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 14, () => _onClose?.Invoke(), 32f);
            var crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.offsetMin = new Vector2(-110f, -46f);
            crt.offsetMax = new Vector2(-20f, -14f);

            _shopHeaderText = UiStyleFactory.CreateAnchoredText(card, "", 14, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -104f), new Vector2(-22f, -52f), TextAnchor.MiddleLeft);

            UiStyleFactory.CreateAnchoredText(card, "商店货架", 14, UiStyleFactory.ColdCyan,
                new Vector2(0f, 1f), new Vector2(0.49f, 1f), new Vector2(22f, -132f), new Vector2(-6f, -108f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var buyScroll = UiStyleFactory.CreateScrollList(card, out _buyContent);
            var bsrt = buyScroll.GetComponent<RectTransform>();
            bsrt.anchorMin = new Vector2(0f, 0f);
            bsrt.anchorMax = new Vector2(0.49f, 1f);
            bsrt.offsetMin = new Vector2(22f, 20f);
            bsrt.offsetMax = new Vector2(-6f, -136f);

            UiStyleFactory.CreateAnchoredText(card, "随身可售废品", 14, UiStyleFactory.WarmAmber,
                new Vector2(0.51f, 1f), new Vector2(1f, 1f), new Vector2(6f, -132f), new Vector2(-22f, -108f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var sellScroll = UiStyleFactory.CreateScrollList(card, out _sellContent);
            var ssrt = sellScroll.GetComponent<RectTransform>();
            ssrt.anchorMin = new Vector2(0.51f, 0f);
            ssrt.anchorMax = new Vector2(1f, 1f);
            ssrt.offsetMin = new Vector2(6f, 68f);
            ssrt.offsetMax = new Vector2(-22f, -136f);

            var sellAllBtn = UiStyleFactory.CreateButton(card, "全部卖给老周", new Color(0.52f, 0.30f, 0.12f, 1f), UiStyleFactory.TextPrimary, 15, () =>
            {
                _gateway?.ActiveEngine?.Commands.Dispatch(new SellAllScrapCommand());
                Refresh(_shopId);
            }, 40f);
            var sart = sellAllBtn.GetComponent<RectTransform>();
            sart.anchorMin = new Vector2(0.51f, 0f);
            sart.anchorMax = new Vector2(1f, 0f);
            sart.offsetMin = new Vector2(6f, 20f);
            sart.offsetMax = new Vector2(-22f, 60f);
        }

        public void Refresh(string shopId)
        {
            var eng = _gateway?.ActiveEngine;
            if (eng == null) return;
            _shopId = string.IsNullOrEmpty(shopId) ? "hub_laozhou" : shopId;

            bool isLaoZhou = _shopId == "hub_laozhou";
            bool isPharmacy = _shopId == "street_pharmacy";
            string shopName = isLaoZhou ? "老周废品收购摊" : (isPharmacy ? "街角惠民药店" : "24小时便利店");
            float minDecency = eng.Player.IsWearingMask ? 40f : 25f;
            string statusLine = !isLaoZhou
                ? (eng.Survival.Decency < minDecency
                    ? $"<color=#E05555>体面 {eng.Survival.Decency:F0}/{minDecency:F0}：店员不肯让你进门</color>"
                    : $"<color=#66CC88>体面 {eng.Survival.Decency:F0}/100 · 允许入店</color>")
                : $"老周交情 {eng.Economy.LaoZhouTrust:F0}  ·  收购倍率 {eng.Economy.GetScrapPriceMultiplier(eng.Weather.Current):F2}×";

            _shopHeaderText.text = $"<b>{shopName}</b>  ·  现金 <color=#FFAA44>¥{eng.Survival.CashYuan:F1}</color>\n{statusLine}";

            for (int i = _buyContent.childCount - 1; i >= 0; i--) Destroy(_buyContent.GetChild(i).gameObject);
            string[] stock = isLaoZhou
                ? new[] { "fuel_coal_cinder", "tool_lighter", "mat_whetstone" }
                : (isPharmacy
                    ? new[] { "med_antipyretic", "med_antidiarrheal", "med_alcohol", "med_gauze", "med_vaseline" }
                    : new[] { "food_convenience_ramen", "food_hot_soup", "food_steamed_bun", "food_raw_noodles", "food_vinegar", "food_water", "food_cheap_liquor", "tool_lighter", "tool_flashlight" });

            foreach (string itemId in stock)
            {
                if (!eng.Configs.Tables.Items.TryGetValue(itemId, out var cfg)) continue;
                float price = eng.Economy.GetBuyPrice(cfg, eng.Weather.Current);
                if (price < 0f) continue;

                bool canAfford = eng.Survival.CashYuan >= price;
                string iid = itemId;
                UiStyleFactory.CreateIconRowButton(
                    _buyContent,
                    UiIconRegistry.GetItemIcon(itemId),
                    cfg.Name,
                    $"¥{price:F2}  ·  点击购买",
                    UiStyleFactory.CardBg,
                    canAfford ? UiStyleFactory.SafeGreen : UiStyleFactory.DangerRed,
                    () =>
                    {
                        eng.Commands.Dispatch(new BuyShopItemCommand(_shopId, iid, 1));
                        Refresh(_shopId);
                    },
                    48f);
            }

            for (int i = _sellContent.childCount - 1; i >= 0; i--) Destroy(_sellContent.GetChild(i).gameObject);
            float mult = eng.Economy.GetScrapPriceMultiplier(eng.Weather.Current);
            bool hasScrap = false;
            foreach (var slot in eng.Inventory.BuildSnapshots())
            {
                if (!eng.Configs.Tables.Items.TryGetValue(slot.ItemId, out var cfg) || cfg.SellPrice <= 0f) continue;
                hasScrap = true;
                float unit = cfg.SellPrice * mult;
                int idx = slot.SlotIndex;
                UiStyleFactory.CreateIconRowButton(
                    _sellContent,
                    UiIconRegistry.GetItemIcon(slot.ItemId),
                    $"{slot.ItemName} ×{slot.Count}",
                    $"单价 ¥{unit:F2}  ·  点击卖出 1 个",
                    UiStyleFactory.CardBg,
                    UiStyleFactory.WarmAmber,
                    () =>
                    {
                        eng.Commands.Dispatch(new SellScrapCommand(idx, 1));
                        Refresh(_shopId);
                    },
                    48f);
            }
            if (!hasScrap)
            {
                var empty = UiStyleFactory.CreateText(_sellContent, "背包里没有废铜、废铁或旧纸壳", 13, UiStyleFactory.TextMuted, TextAnchor.MiddleCenter);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            }
        }
    }
}
