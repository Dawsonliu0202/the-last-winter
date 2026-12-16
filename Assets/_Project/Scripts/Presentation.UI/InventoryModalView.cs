using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Three-column Backpack & Crafting modal:
    /// Left = 192cm Hero portrait + coat/axe bars + gear & illness tags;
    /// Center = 4x4 pixel-icon backpack grid + selected item detail strip;
    /// Right = Scrollable icon-tagged craft & upgrade list.
    /// </summary>
    public sealed class InventoryModalView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private Action _onClose;

        private UiStyleFactory.StatBarHandle _barCoat;
        private UiStyleFactory.StatBarHandle _barWetness;
        private UiStyleFactory.StatBarHandle _barAxe;
        private Text _gearTagsText;
        private Text _illnessText;
        private Text _capacityText;

        private RectTransform _gridRoot;
        private Image _detailIcon;
        private Text _detailTitle;
        private Text _detailMeta;
        private Button _useBtn;
        private Button _disassembleBtn;
        private Button _dropBtn;
        private RectTransform _craftContent;

        private int _selectedSlotIndex = -1;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action onClose)
        {
            _gateway = gateway;
            _onClose = onClose;

            var modal = UiStyleFactory.CreateCenteredModal(canvasRoot, "InventoryModal", 1040f, 640f, UiStyleFactory.PanelBg);
            var card = modal.transform.Find("Card");

            UiStyleFactory.CreateAnchoredText(card, "背包与随身改装", 22, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(22f, -48f), new Vector2(0f, -12f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var closeBtn = UiStyleFactory.CreateButton(card, "关闭 [Tab]", UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 14, () => _onClose?.Invoke(), 32f);
            var crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.offsetMin = new Vector2(-128f, -46f);
            crt.offsetMax = new Vector2(-20f, -14f);

            // LEFT COLUMN: Portrait & Equipment State
            var left = UiStyleFactory.CreatePanel(card, "LeftProfile", UiStyleFactory.CardBg,
                new Vector2(0f, 0f), new Vector2(0.27f, 1f), new Vector2(20f, 20f), new Vector2(-6f, -58f));
            left.AddComponent<Outline>().effectColor = UiStyleFactory.BorderSteel;

            var portBox = UiStyleFactory.CreatePanel(left.transform, "HeroBox", new Color(0.08f, 0.10f, 0.14f, 0.96f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-56f, -124f), new Vector2(56f, -14f));
            portBox.AddComponent<Outline>().effectColor = UiStyleFactory.WarmAmber;
            var portImg = UiStyleFactory.CreateIconImage(portBox.transform, "Portrait", UiIconRegistry.GetPortrait(), new Vector2(94f, 94f));
            portImg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            portImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            UiStyleFactory.CreateAnchoredText(left.transform, "192cm · 100kg", 14, UiStyleFactory.WarmAmber,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -152f), new Vector2(-12f, -128f),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            var barsHolder = new GameObject("GearBars", typeof(RectTransform), typeof(VerticalLayoutGroup));
            barsHolder.transform.SetParent(left.transform, false);
            var bhRt = barsHolder.GetComponent<RectTransform>();
            bhRt.anchorMin = new Vector2(0f, 1f);
            bhRt.anchorMax = new Vector2(1f, 1f);
            bhRt.offsetMin = new Vector2(12f, -242f);
            bhRt.offsetMax = new Vector2(-12f, -158f);
            var bhVlg = barsHolder.GetComponent<VerticalLayoutGroup>();
            bhVlg.spacing = 6f;
            bhVlg.childControlWidth = true;
            bhVlg.childControlHeight = true;
            bhVlg.childForceExpandHeight = false;

            _barCoat = UiStyleFactory.CreateStatBar(barsHolder.transform, "BarCoat", null, UiStyleFactory.SafeGreen, 22f);
            _barWetness = UiStyleFactory.CreateStatBar(barsHolder.transform, "BarWet", null, UiStyleFactory.ColdCyan, 22f);
            _barAxe = UiStyleFactory.CreateStatBar(barsHolder.transform, "BarAxe", UiIconRegistry.GetUiIcon("ui_axe"), UiStyleFactory.WarmAmber, 22f);

            _gearTagsText = UiStyleFactory.CreateAnchoredText(left.transform, "", 13, UiStyleFactory.TextPrimary,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(14f, 92f), new Vector2(-14f, -252f), TextAnchor.UpperLeft);

            _illnessText = UiStyleFactory.CreateAnchoredText(left.transform, "", 13, UiStyleFactory.DangerRed,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(14f, 14f), new Vector2(-14f, 88f), TextAnchor.LowerLeft);

            // CENTER COLUMN: 4x4 Backpack Grid + Bottom Detail Bar
            _capacityText = UiStyleFactory.CreateAnchoredText(card, "", 14, UiStyleFactory.WarmAmber,
                new Vector2(0.28f, 1f), new Vector2(0.67f, 1f), new Vector2(4f, -84f), new Vector2(-4f, -56f));

            var gridBg = UiStyleFactory.CreatePanel(card, "GridBg", new Color(0.06f, 0.08f, 0.11f, 0.85f),
                new Vector2(0.28f, 0f), new Vector2(0.67f, 1f), new Vector2(4f, 146f), new Vector2(-4f, -88f));
            gridBg.AddComponent<Outline>().effectColor = UiStyleFactory.BorderSteel;

            var gridGo = new GameObject("BackpackGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(gridBg.transform, false);
            _gridRoot = gridGo.GetComponent<RectTransform>();
            _gridRoot.anchorMin = Vector2.zero;
            _gridRoot.anchorMax = Vector2.one;
            _gridRoot.offsetMin = new Vector2(14f, 14f);
            _gridRoot.offsetMax = new Vector2(-14f, -14f);
            var glg = gridGo.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(80f, 80f);
            glg.spacing = new Vector2(10f, 10f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;
            glg.childAlignment = TextAnchor.UpperCenter;

            // Selected Item Detail Bar (Bottom Center)
            var detailBox = UiStyleFactory.CreatePanel(card, "SelectedDetail", UiStyleFactory.CardBg,
                new Vector2(0.28f, 0f), new Vector2(0.67f, 0f), new Vector2(4f, 20f), new Vector2(-4f, 138f));
            detailBox.AddComponent<Outline>().effectColor = UiStyleFactory.BorderSteel;

            _detailIcon = UiStyleFactory.CreateIconImage(detailBox.transform, "DetailIcon", null, new Vector2(54f, 54f));
            _detailIcon.rectTransform.anchorMin = new Vector2(0f, 1f);
            _detailIcon.rectTransform.anchorMax = new Vector2(0f, 1f);
            _detailIcon.rectTransform.pivot = new Vector2(0f, 1f);
            _detailIcon.rectTransform.anchoredPosition = new Vector2(12f, -10f);

            _detailTitle = UiStyleFactory.CreateAnchoredText(detailBox.transform, "点击格子选择物品", 15, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(76f, -34f), new Vector2(-12f, -8f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _detailMeta = UiStyleFactory.CreateAnchoredText(detailBox.transform, "", 12, UiStyleFactory.TextMuted,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(76f, -64f), new Vector2(-12f, -34f), TextAnchor.UpperLeft);

            var actionRow = new GameObject("ItemActions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            actionRow.transform.SetParent(detailBox.transform, false);
            var art = actionRow.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0f, 0f);
            art.anchorMax = new Vector2(1f, 0f);
            art.offsetMin = new Vector2(12f, 10f);
            art.offsetMax = new Vector2(-12f, 44f);
            var ahlg = actionRow.GetComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 8f;
            ahlg.childControlWidth = true;
            ahlg.childControlHeight = true;

            _useBtn = UiStyleFactory.CreateButton(actionRow.transform, "使用", new Color(0.22f, 0.44f, 0.32f, 1f), UiStyleFactory.TextPrimary, 13, OnClickUse, 32f);
            _disassembleBtn = UiStyleFactory.CreateButton(actionRow.transform, "拆解", new Color(0.38f, 0.28f, 0.16f, 1f), UiStyleFactory.TextPrimary, 13, OnClickDisassemble, 32f);
            _dropBtn = UiStyleFactory.CreateButton(actionRow.transform, "丢弃", new Color(0.42f, 0.18f, 0.18f, 1f), UiStyleFactory.TextPrimary, 13, OnClickDrop, 32f);

            // RIGHT COLUMN: Craft / Gear Upgrade List
            UiStyleFactory.CreateAnchoredText(card, "随身制作与改装", 15, UiStyleFactory.WarmAmber,
                new Vector2(0.68f, 1f), new Vector2(1f, 1f), new Vector2(4f, -84f), new Vector2(-20f, -56f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var craftScroll = UiStyleFactory.CreateScrollList(card, out _craftContent);
            var csrt = craftScroll.GetComponent<RectTransform>();
            csrt.anchorMin = new Vector2(0.68f, 0f);
            csrt.anchorMax = new Vector2(1f, 1f);
            csrt.offsetMin = new Vector2(4f, 20f);
            csrt.offsetMax = new Vector2(-20f, -88f);
        }

        private void OnClickUse()
        {
            if (_selectedSlotIndex < 0) return;
            _gateway?.ActiveEngine?.Commands.Dispatch(new ConsumeItemCommand(_selectedSlotIndex));
            Refresh();
        }

        private void OnClickDisassemble()
        {
            if (_selectedSlotIndex < 0) return;
            _gateway?.ActiveEngine?.Commands.Dispatch(new DisassembleItemCommand(_selectedSlotIndex));
            Refresh();
        }

        private void OnClickDrop()
        {
            if (_selectedSlotIndex < 0) return;
            _gateway?.ActiveEngine?.Commands.Dispatch(new DropItemCommand(_selectedSlotIndex, 1));
            Refresh();
        }

        public void Refresh()
        {
            var eng = _gateway?.ActiveEngine;
            if (eng == null || _gridRoot == null) return;

            var s = eng.BuildSurvivalSnapshot();
            var th = eng.Thermal.Current;

            _barCoat.Set(eng.Player.CoatWindproof, $"防风 {eng.Player.CoatWindproof * 100f:F0}%", UiStyleFactory.SafeGreen);
            _barWetness.Set(eng.Player.CoatWetness, $"潮湿 {eng.Player.CoatWetness * 100f:F0}%",
                eng.Player.CoatWetness > 0.6f ? UiStyleFactory.DangerRed : UiStyleFactory.ColdCyan);
            _barAxe.Set(eng.Survival.AxeDurability / 100f, $"斧耐久 {eng.Survival.AxeDurability:F0}%", UiStyleFactory.WarmAmber);

            string lining = eng.Survival.CoatLiningInstalled
                ? (eng.Survival.CoatLiningIsNewspaper ? "旧报纸内衬 (怕水)" : "废棉絮加厚内衬")
                : "未加装内衬";
            _gearTagsText.text =
                $"大衣内衬：{lining}\n" +
                $"小丑面具：{(eng.Player.IsWearingMask ? "已佩戴" : "已摘下")}\n" +
                $"工具：{(eng.Survival.HasWireHook ? "铁丝钩  " : "")}{(eng.Survival.HasIronPot ? "铁盆  " : "")}{(eng.Survival.HasFlashlight ? "手电" : "打火机")}\n" +
                $"体面 {s.Decency:F0}  ·  良心 {s.Humanity:F0}";

            if (eng.Survival.Illnesses.Count > 0)
            {
                string illNames = "伤病：";
                foreach (var ill in eng.Survival.Illnesses)
                {
                    illNames += ill.Type switch
                    {
                        IllnessType.Frostbite => "[冻疮] ",
                        IllnessType.Gastroenteritis => "[肠胃炎] ",
                        IllnessType.Laceration => "[外伤] ",
                        IllnessType.Fever => "[高烧] ",
                        _ => ""
                    };
                }
                _illnessText.text = illNames;
            }
            else
            {
                _illnessText.text = "<color=#57C27A>无伤病</color>";
            }

            _capacityText.text = $"格子 {eng.Inventory.GetUsedSlotUnits()}/{eng.Inventory.SlotCapacity}  ·  负重 {s.CarryWeightKg:F1}/{s.MaxCarryWeightKg:F0} kg";

            // Rebuild 16 cells (4x4)
            for (int i = _gridRoot.childCount - 1; i >= 0; i--) Destroy(_gridRoot.GetChild(i).gameObject);
            var slots = eng.Inventory.BuildSnapshots();
            if (_selectedSlotIndex >= slots.Count) _selectedSlotIndex = slots.Count > 0 ? 0 : -1;
            if (_selectedSlotIndex < 0 && slots.Count > 0) _selectedSlotIndex = 0;

            int totalCells = Math.Max(16, eng.Inventory.SlotCapacity);
            for (int cell = 0; cell < totalCells; cell++)
            {
                bool hasItem = cell < slots.Count;
                bool isSelected = hasItem && slots[cell].SlotIndex == _selectedSlotIndex;
                var cellGo = new GameObject($"Cell_{cell}", typeof(RectTransform), typeof(Image), typeof(Button));
                cellGo.transform.SetParent(_gridRoot, false);

                var bg = cellGo.GetComponent<Image>();
                bg.color = isSelected
                    ? UiStyleFactory.CardSelectedBg
                    : (hasItem ? UiStyleFactory.CardBg : new Color(0.08f, 0.10f, 0.13f, 0.55f));
                cellGo.AddComponent<Outline>().effectColor = isSelected ? UiStyleFactory.WarmAmber : UiStyleFactory.BorderSteel;

                var btn = cellGo.GetComponent<Button>();
                if (hasItem)
                {
                    var slot = slots[cell];
                    int idx = slot.SlotIndex;
                    btn.onClick.AddListener(() =>
                    {
                        _selectedSlotIndex = idx;
                        Refresh();
                    });

                    var ico = UiStyleFactory.CreateIconImage(cellGo.transform, "Icon", UiIconRegistry.GetItemIcon(slot.ItemId), new Vector2(48f, 48f));
                    ico.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                    ico.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    ico.rectTransform.anchoredPosition = new Vector2(0f, 5f);

                    var cntTxt = UiStyleFactory.CreateAnchoredText(cellGo.transform, $"×{slot.Count}", 12, UiStyleFactory.WarmAmber,
                        new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(4f, 2f), new Vector2(-4f, 18f), TextAnchor.LowerRight, FontStyle.Bold);
                    cntTxt.raycastTarget = false;
                }
                else
                {
                    btn.interactable = false;
                }
            }

            RefreshSelectedDetail(eng, slots);

            // Rebuild Craft / Upgrade list
            for (int i = _craftContent.childCount - 1; i >= 0; i--) Destroy(_craftContent.GetChild(i).gameObject);
            foreach (var r in eng.Configs.Tables.RecipeList)
            {
                if (r.Category == RecipeCategory.StoveCook) continue;
                string ings = "";
                bool canCraft = true;
                foreach (var ing in r.Ingredients)
                {
                    string n = eng.Configs.Tables.Items.TryGetValue(ing.Id, out var c) ? c.Name : ing.Id;
                    int have = eng.Inventory.GetItemCount(ing.Id);
                    if (have < ing.Count) canCraft = false;
                    ings += $"{n} {have}/{ing.Count}  ";
                }
                string rid = r.Id;
                Sprite ico = ResolveRecipeIcon(r);
                UiStyleFactory.CreateIconRowButton(
                    _craftContent,
                    ico,
                    r.Name,
                    ings,
                    canCraft ? UiStyleFactory.CardBg : new Color(0.10f, 0.12f, 0.15f, 0.72f),
                    canCraft ? UiStyleFactory.SafeGreen : UiStyleFactory.TextMuted,
                    () =>
                    {
                        eng.Commands.Dispatch(new CraftRecipeCommand(rid));
                        Refresh();
                    },
                    52f);
            }
        }

        private static Sprite ResolveRecipeIcon(CraftRecipeConfig r)
        {
            if (!string.IsNullOrEmpty(r.OutputItemId)) return UiIconRegistry.GetItemIcon(r.OutputItemId);
            string tag = (r.EffectTag ?? r.Id ?? string.Empty).ToLowerInvariant();
            if (tag.Contains("newspaper")) return UiIconRegistry.GetItemIcon("mat_newspaper");
            if (tag.Contains("cotton") || tag.Contains("lining")) return UiIconRegistry.GetItemIcon("mat_cotton");
            if (tag.Contains("bag") || tag.Contains("backpack") || tag.Contains("expand")) return UiIconRegistry.GetUiIcon("ui_bag");
            if (tag.Contains("axe") || tag.Contains("sharpen")) return UiIconRegistry.GetUiIcon("ui_axe");
            return UiIconRegistry.GetUiIcon("ui_build");
        }

        private void RefreshSelectedDetail(Core.Simulation.SimulationEngine eng, IReadOnlyList<InventorySlotSnapshot> slots)
        {
            InventorySlotSnapshot chosen = default;
            bool found = false;
            foreach (var sl in slots)
            {
                if (sl.SlotIndex == _selectedSlotIndex)
                {
                    chosen = sl;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                _detailIcon.enabled = false;
                _detailTitle.text = "背包为空";
                _detailMeta.text = "搜索街道垃圾桶、便利店或废墟以获取物资";
                _useBtn.interactable = false;
                _disassembleBtn.interactable = false;
                _dropBtn.interactable = false;
                return;
            }

            _detailIcon.enabled = true;
            UiIconRegistry.ApplyToImage(_detailIcon, UiIconRegistry.GetItemIcon(chosen.ItemId));
            _detailTitle.text = $"{chosen.ItemName}  ×{chosen.Count}";

            eng.Configs.Tables.Items.TryGetValue(chosen.ItemId, out var cfg);
            string spoil = chosen.RemainingShelfDays >= 0f ? $"  ·  鲜度 {(1f - chosen.Spoilage) * 100f:F0}%" : "";
            string stats = cfg != null && cfg.HungerRestore > 0 ? $"  ·  饱腹+{cfg.HungerRestore:F0}" : "";
            _detailMeta.text = $"重量 {chosen.WeightKg:F1} kg{spoil}{stats}";

            _useBtn.interactable = cfg != null && (cfg.Category == ItemCategory.Food || cfg.Category == ItemCategory.Med);
            _disassembleBtn.interactable = cfg != null && cfg.DisassembleTo != null && cfg.DisassembleTo.Count > 0;
            _dropBtn.interactable = true;
        }
    }
}
