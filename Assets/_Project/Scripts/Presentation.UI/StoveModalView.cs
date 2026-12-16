using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Clean Shelter Fire-Barrel & Rest modal with fuel icons, cooking recipes, drying & sleep options.
    /// </summary>
    public sealed class StoveModalView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private Action _onClose;
        private string _shelterId = "shelter_bridge_underpass";

        private Text _stoveStatusText;
        private RectTransform _fuelContent;
        private RectTransform _cookContent;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action onClose)
        {
            _gateway = gateway;
            _onClose = onClose;

            var modal = UiStyleFactory.CreateCenteredModal(canvasRoot, "StoveModal", 880f, 590f, UiStyleFactory.PanelBg);
            var card = modal.transform.Find("Card");

            UiStyleFactory.CreateAnchoredText(card, "铁桶火炉与休整", 22, UiStyleFactory.WarmAmber,
                new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(22f, -48f), new Vector2(0f, -12f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var closeBtn = UiStyleFactory.CreateButton(card, "离开火炉", UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 14, () => _onClose?.Invoke(), 32f);
            var crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.offsetMin = new Vector2(-120f, -46f);
            crt.offsetMax = new Vector2(-20f, -14f);

            _stoveStatusText = UiStyleFactory.CreateAnchoredText(card, "", 14, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -104f), new Vector2(-22f, -54f), TextAnchor.MiddleLeft);

            // Quick fire action buttons
            var fireRow = new GameObject("FireQuickRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            fireRow.transform.SetParent(card, false);
            var frt = fireRow.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0f, 1f);
            frt.anchorMax = new Vector2(0.49f, 1f);
            frt.offsetMin = new Vector2(22f, -150f);
            frt.offsetMax = new Vector2(-6f, -110f);
            var fhlg = fireRow.GetComponent<HorizontalLayoutGroup>();
            fhlg.spacing = 8f;
            fhlg.childControlWidth = true;
            fhlg.childControlHeight = true;

            UiStyleFactory.CreateButton(fireRow.transform, "点燃火炉", new Color(0.68f, 0.35f, 0.12f, 1f), UiStyleFactory.TextPrimary, 14, () =>
            {
                _gateway?.ActiveEngine?.Commands.Dispatch(new LightStoveCommand(_shelterId));
                Refresh(_shelterId);
            }, 38f);

            UiStyleFactory.CreateButton(fireRow.transform, "烤火烘衣 (30m)", new Color(0.24f, 0.36f, 0.44f, 1f), UiStyleFactory.TextPrimary, 14, () =>
            {
                _gateway?.ActiveEngine?.Commands.Dispatch(new DryCoatCommand(_shelterId, 30));
                Refresh(_shelterId);
            }, 38f);

            UiStyleFactory.CreateAnchoredText(card, "添柴燃料", 14, UiStyleFactory.WarmAmber,
                new Vector2(0f, 1f), new Vector2(0.49f, 1f), new Vector2(22f, -176f), new Vector2(-6f, -152f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var fuelScroll = UiStyleFactory.CreateScrollList(card, out _fuelContent);
            var fsrt = fuelScroll.GetComponent<RectTransform>();
            fsrt.anchorMin = new Vector2(0f, 0f);
            fsrt.anchorMax = new Vector2(0.49f, 1f);
            fsrt.offsetMin = new Vector2(22f, 76f);
            fsrt.offsetMax = new Vector2(-6f, -180f);

            UiStyleFactory.CreateAnchoredText(card, "铁盆热食与熬煮", 14, UiStyleFactory.ColdCyan,
                new Vector2(0.51f, 1f), new Vector2(1f, 1f), new Vector2(6f, -132f), new Vector2(-22f, -108f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var cookScroll = UiStyleFactory.CreateScrollList(card, out _cookContent);
            var csrt = cookScroll.GetComponent<RectTransform>();
            csrt.anchorMin = new Vector2(0.51f, 0f);
            csrt.anchorMax = new Vector2(1f, 1f);
            csrt.offsetMin = new Vector2(6f, 76f);
            csrt.offsetMax = new Vector2(-22f, -136f);

            // Bottom rest & save bar
            var bot = new GameObject("BottomActions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            bot.transform.SetParent(card, false);
            var brt = bot.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.offsetMin = new Vector2(22f, 20f);
            brt.offsetMax = new Vector2(-22f, 62f);
            var bhlg = bot.GetComponent<HorizontalLayoutGroup>();
            bhlg.spacing = 10f;
            bhlg.childControlWidth = true;
            bhlg.childControlHeight = true;

            UiStyleFactory.CreateButton(bot.transform, "小憩 2 小时", UiStyleFactory.CardBg, UiStyleFactory.ColdCyan, 14, () =>
            {
                _gateway?.ActiveEngine?.Commands.Dispatch(new StartSleepCommand(_shelterId, 2));
                _onClose?.Invoke();
            }, 40f);

            UiStyleFactory.CreateButton(bot.transform, "过夜休息 6 小时", new Color(0.22f, 0.34f, 0.44f, 1f), UiStyleFactory.TextPrimary, 14, () =>
            {
                _gateway?.ActiveEngine?.Commands.Dispatch(new StartSleepCommand(_shelterId, 6));
                _onClose?.Invoke();
            }, 40f);

            UiStyleFactory.CreateButton(bot.transform, "记录当前进度", new Color(0.22f, 0.42f, 0.30f, 1f), UiStyleFactory.TextPrimary, 14, () =>
            {
                _gateway?.SaveCurrentSlot(true);
                Refresh(_shelterId);
            }, 40f);
        }

        public void Refresh(string shelterId)
        {
            var eng = _gateway?.ActiveEngine;
            if (eng == null) return;
            _shelterId = string.IsNullOrEmpty(shelterId)
                ? (eng.FindNearestShelter(8f)?.ShelterId ?? "shelter_bridge_underpass")
                : shelterId;

            var s = eng.FindShelter(_shelterId);
            if (s == null) return;

            string fireInfo = !s.FireAllowed
                ? "<color=#E05555>禁火区域（严禁生火）</color>"
                : (s.IsFireLit
                    ? $"<color=#FF9933>燃烧中 · 剩余 {s.RemainingFuelMinutes / 60f:F1} 小时 · 烟度 {s.CurrentSmokeLevel}</color>"
                    : "<color=#8FA6BA>炉火已熄灭</color>");
            _stoveStatusText.text =
                $"据点：<b>{s.DisplayName}</b>  ·  {fireInfo}\n" +
                $"防风 {s.WindbreakTier} 级 ({s.WindBlockBonus * 100f:F0}%)  ·  睡垫 {s.SleepingTier} 级  ·  大衣湿度 {eng.Player.CoatWetness * 100f:F0}%";

            for (int i = _fuelContent.childCount - 1; i >= 0; i--) Destroy(_fuelContent.GetChild(i).gameObject);
            string[] fuelIds = { "fuel_twig", "fuel_cardboard", "fuel_furniture_wood", "fuel_stump_log", "fuel_coal_cinder", "mat_wood_plank", "mat_newspaper" };
            bool anyFuel = false;
            foreach (string fid in fuelIds)
            {
                int cnt = eng.Inventory.GetItemCount(fid);
                if (cnt <= 0) continue;
                anyFuel = true;
                var cfg = eng.Configs.Tables.Items[fid];
                string smokeTag = cfg.SmokeLevel >= 3 ? "浓烟" : (cfg.SmokeLevel == 0 ? "无烟" : "微烟");
                UiStyleFactory.CreateIconRowButton(
                    _fuelContent,
                    UiIconRegistry.GetItemIcon(fid),
                    $"{cfg.Name} ×{cnt}",
                    $"+{cfg.FuelBurnMinutes / 60f:F1}小时 · +{cfg.FuelHeatBonus:F0}℃ · {smokeTag}",
                    UiStyleFactory.CardBg,
                    cfg.SmokeLevel >= 3 ? UiStyleFactory.DangerRed : UiStyleFactory.WarmAmber,
                    () =>
                    {
                        eng.Commands.Dispatch(new AddFuelCommand(_shelterId, fid));
                        Refresh(_shelterId);
                    },
                    48f);
            }
            if (!anyFuel)
            {
                var empty = UiStyleFactory.CreateText(_fuelContent, "身上暂时没有可燃材料", 13, UiStyleFactory.TextMuted, TextAnchor.MiddleCenter);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            }

            for (int i = _cookContent.childCount - 1; i >= 0; i--) Destroy(_cookContent.GetChild(i).gameObject);
            foreach (var r in eng.Configs.Tables.RecipeList)
            {
                if (r.Category != RecipeCategory.StoveCook) continue;
                string ings = r.Ingredients.Count == 0 ? "雪水 + 铁盆即可" : "";
                bool canCook = true;
                foreach (var ing in r.Ingredients)
                {
                    string n = eng.Configs.Tables.Items.TryGetValue(ing.Id, out var c) ? c.Name : ing.Id;
                    int have = eng.Inventory.GetItemCount(ing.Id);
                    if (have < ing.Count) canCook = false;
                    ings += $"{n} {have}/{ing.Count}  ";
                }
                string rid = r.Id;
                UiStyleFactory.CreateIconRowButton(
                    _cookContent,
                    UiIconRegistry.GetItemIcon(r.OutputItemId),
                    r.Name,
                    ings,
                    UiStyleFactory.CardBg,
                    canCook ? UiStyleFactory.SafeGreen : UiStyleFactory.TextMuted,
                    () =>
                    {
                        eng.Commands.Dispatch(new CraftRecipeCommand(rid, _shelterId));
                        Refresh(_shelterId);
                    },
                    48f);
            }
        }
    }
}
